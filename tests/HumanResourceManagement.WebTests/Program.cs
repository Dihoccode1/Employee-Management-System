using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

if(args.Length!=1 || !File.Exists(args[0]))throw new ArgumentException("Pass the built Web.dll path. SQL tests use an isolated generated database.");
string root=Directory.GetCurrentDirectory();
string database_name="EMS_WebPayrollTests_"+Guid.NewGuid().ToString("N");
if(!Regex.IsMatch(database_name,@"^EMS_WebPayrollTests_[0-9a-f]{32}$"))throw new InvalidOperationException("Test database guard.");
string server=Environment.GetEnvironmentVariable("HRM_TEST_SQL_SERVER")??@".\SQL0405";
var builder=new SqlConnectionStringBuilder {DataSource=server,InitialCatalog="master",IntegratedSecurity=true,Encrypt=true,TrustServerCertificate=true,ConnectTimeout=5};
string master=builder.ConnectionString;builder.InitialCatalog=database_name;string connection_string=builder.ConnectionString;
Process? web=null;bool created=false;
try
{
    await Execute(master,$"CREATE DATABASE [{database_name}];");created=true;
    foreach(string file in new[] {"01_CreateDatabase.sql","02_SeedData.sql","03_ProjectManagement.sql","04_ProjectManagementSeed.sql","05_SalaryInformation.sql","07_HumanResourcesAndSettingsUpgrade.sql","09_SingleBusinessKeys.sql","14_PayrollSourceDetails.sql","15_PenaltyRules.sql","21_PayrollRuleEligibilityAndProjectMembers.sql"})
    {
        string script=File.ReadAllText(Path.Combine(root,"database",file)).Replace("HumanResourceManagement",database_name);
        foreach(string batch in Regex.Split(script,@"^\s*GO\s*$",RegexOptions.IgnoreCase|RegexOptions.Multiline))
            if(!string.IsNullOrWhiteSpace(batch))await Execute(connection_string,batch);
    }
    var factory=new MyConnection(connection_string);
    var employee_records=await new EmployeeDAO(factory).GetAllAsync();
    var attendance_dao=new MonthlyAttendanceDAO(factory);
    foreach(var employee in employee_records.Where(item=>item.IsActive && item.HireDate<new DateTime(2026,12,1)))
        foreach(int month in new[] {10,11})
        {
            decimal days=MonthlyAttendanceBUS.CalculateStandardWorkDays(month,2026);
            await attendance_dao.SaveAsync(new MonthlyAttendance {EmployeeId=employee.Id,Month=month,Year=2026,StandardWorkDays=days,ActualWorkDays=days,PayrollWorkDays=days});
        }
    var payroll=ServiceFactory.CreatePayrollService(connection_string);
    var expected=await payroll.CompanyPayroll.PreviewAsync(11,2026);
    Assert(expected.NewCount>0 && expected.MissingCount==0,"Fixture has complete attendance.");
    int attendance_count=(await attendance_dao.GetAllAsync()).Count;
    var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();int port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
    var start=new ProcessStartInfo("dotnet") {WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true};
    start.ArgumentList.Add(Path.GetFullPath(args[0]));start.ArgumentList.Add("--urls");start.ArgumentList.Add($"http://localhost:{port}");start.ArgumentList.Add("--contentRoot");start.ArgumentList.Add(Path.Combine(root,"Web"));
    start.Environment["HRM_CONNECTION_STRING"]=connection_string;start.Environment["ASPNETCORE_ENVIRONMENT"]="Development";
    web=Process.Start(start)!;
    var logs=new System.Text.StringBuilder();
    web.OutputDataReceived+=(_,e)=>{if(e.Data is not null)lock(logs)logs.AppendLine(e.Data);};
    web.ErrorDataReceived+=(_,e)=>{if(e.Data is not null)lock(logs)logs.AppendLine(e.Data);};
    web.BeginOutputReadLine();web.BeginErrorReadLine();
    using var client=Client(port);using var other=Client(port);
    for(int attempt=0;attempt<100;attempt++)
    {
        try {if((await client.GetAsync("/health")).IsSuccessStatusCode)break;}
        catch(HttpRequestException){}
        if(web.HasExited)throw new InvalidOperationException(logs.ToString());
        await Task.Delay(100);
    }
    string page=await Get(client,"/?mode=add&month=11&year=2026&period_type=month");
    Assert(page.Contains("Hiện chưa có bảng lương tháng 11/2026"),"Period selection does not calculate automatically.");
    var form=Form(page,"add",11);
    string rejected=await Post(client,"SaveCompany",form);
    Assert(rejected.Contains("Bản tính tạm đã hết hạn"),"Save requires a server draft.");
    Assert((await payroll.LayDanhSachAsync()).Count==0,"Opening and rejected Save write nothing.");
    var csrf=await client.PostAsync("/?handler=Calculate",new FormUrlEncodedContent(new Dictionary<string,string>{{"mode","add"},{"month","11"},{"year","2026"}}));
    Assert(csrf.StatusCode==HttpStatusCode.BadRequest,"Antiforgery rejects POST without token.");
    page=await Post(client,"Calculate",form);
    string draft=Input(page,"draft_id");
    Assert(draft.Length==32 && page.Contains("draft-notice"),"Calculation creates a temporary server snapshot.");
    Assert((await payroll.LayDanhSachAsync()).Count==0,"Calculate does not save.");
    var save=Form(page,"add",11);save["draft_id"]=draft;
    var other_form=Form(await Get(other,"/"),"add",11);other_form["draft_id"]=draft;
    rejected=await Post(other,"SaveCompany",other_form);
    Assert(rejected.Contains("Bản tính tạm đã hết hạn")&&(await payroll.LayDanhSachAsync()).Count==0,"A different session cannot use the snapshot.");
    var wrong_period=new Dictionary<string,string>(save){{"NetSalary","1"}};wrong_period["month"]="10";
    rejected=await Post(client,"SaveCompany",wrong_period);
    Assert(rejected.Contains("Bản tính tạm đã hết hạn")&&(await payroll.LayDanhSachAsync()).Count==0,"Changing month cannot save another period's snapshot.");
    await Execute(connection_string,"UPDATE dbo.NhanVien SET CurrentBaseSalary=CurrentBaseSalary+111;");
    page=await Post(client,"SaveCompany",save);
    var stored=await payroll.CompanyPayroll.GetPeriodAsync(11,2026);
    Assert(stored.Count==expected.NewCount && stored.All(item=>item.NetSalary==expected.Rows.Single(row=>row.EmployeeId==item.EmployeeId).NetSalary),"Save persists preview amounts exactly, even if profile changes afterwards.");
    await Post(client,"SaveCompany",save);
    Assert((await payroll.CompanyPayroll.GetPeriodAsync(11,2026)).Count==stored.Count,"Repeated save cannot duplicate records.");
    page=await Get(client,$"/?mode=edit&period_type=month&month=11&year=2026&selected_id={stored[0].Id}");
    Assert(page.Contains("Lưu thay đổi") && page.Contains("payroll-edit-form"),"Selecting a saved payroll opens its Edit form.");
    var edit=Form(page,"edit",11);edit["selected_id"]=stored[0].Id;
    edit["edit_input.PositionAllowance"]=(stored[0].PositionAllowance+5000).ToString(System.Globalization.CultureInfo.InvariantCulture);
    edit["edit_input.Penalty"]=(stored[0].Penalty+200).ToString(System.Globalization.CultureInfo.InvariantCulture);
    edit["edit_input.Status"]="Đã chi trả";edit["edit_input.PenaltyReason"]="Kiểm thử sửa";edit["edit_input.PositionAllowanceReason"]="Điều chỉnh thử";
    var invalid_edit=new Dictionary<string,string>(edit);invalid_edit["edit_input.Penalty"]="-1";
    rejected=await Post(client,"Edit",invalid_edit);
    Assert(rejected.Contains("Tiền phạt phải là số tiền không âm") && (await payroll.CompanyPayroll.GetPeriodAsync(11,2026)).Single(item=>item.Id==stored[0].Id).NetSalary==stored[0].NetSalary,"Invalid Edit keeps database values unchanged.");
    await Execute(connection_string,"UPDATE dbo.BangLuong SET NetSalary=NetSalary+1 WHERE SalaryMonth=11 AND SalaryYear=2026;");
    rejected=await Post(client,"Edit",edit);
    Assert(rejected.Contains("đã thay đổi"),"Edit rejects stale snapshots.");
    await Execute(connection_string,"UPDATE dbo.BangLuong SET NetSalary=NetSalary-1 WHERE SalaryMonth=11 AND SalaryYear=2026;");
    page=await Get(client,$"/?mode=edit&period_type=month&month=11&year=2026&selected_id={stored[0].Id}");
    edit["draft_id"]=Input(page,"draft_id");edit["__RequestVerificationToken"]=Input(page,"__RequestVerificationToken");
    page=await Post(client,"Edit",edit);
    var updated=(await payroll.CompanyPayroll.GetPeriodAsync(11,2026)).Single(item=>item.Id==stored[0].Id);
    Assert(updated.PositionAllowance==stored[0].PositionAllowance+5000 && updated.Penalty==stored[0].Penalty+200 && updated.NetSalary==stored[0].NetSalary+4800
        && updated.Status=="Đã chi trả" && updated.EmployeeId==stored[0].EmployeeId && updated.SalaryMonth==11,"Edit calls BUS, recalculates net salary, preserves identity and updates SQL.");
    Assert((await payroll.CompanyPayroll.GetPeriodAsync(11,2026)).Count==stored.Count,"Edit does not add rows.");
    await payroll.CompanyPayroll.SaveAsync(10,2026);
    string search=await Get(client,"/?mode=search&month=12&year=2026&quarter=4");
    Assert(GridCount(search)==stored.Count*2,"Company period fields do not become advanced filters.");
    string employee_id=stored[0].EmployeeId;
    search=await Get(client,$"/?mode=search&filter.Year=2026&filter.Month=11&filter.EmployeeId={employee_id}");
    Assert(GridCount(search)==1,"Advanced employee/year/month filter works.");
    string empty=await Get(client,"/?mode=search&filter.EmployeeId=NOT_FOUND");
    Assert(GridCount(empty)==0 && empty.Contains("Không tìm thấy bảng lương phù hợp"),"No results explained.");
    string annual=await Get(client,"/?mode=add&period_type=year&year=2026");
    Assert(annual.Contains("data-month-field hidden") && !annual.Contains("formaction=\"/?handler=SaveCompany\""),"Year summary hides month and cannot create duplicate annual payrolls.");
    var export=await client.GetAsync("/?handler=Export&mode=add&period_type=month&month=11&year=2026");
    var bytes=await export.Content.ReadAsByteArrayAsync();
    Assert(export.IsSuccessStatusCode && bytes[0]=='P' && bytes[1]=='K',"Company Excel download is XLSX.");
    string detail=await Get(client,$"/?mode=search&selected_id={stored[0].Id}&details=true");
    Assert(detail.Contains("id=\"payroll-details\"") && detail.Contains("data-auto-open=\"true\""),"Details modal includes the selected saved payroll.");
    page=await Get(client,"/?mode=delete&period_type=month&month=11&year=2026");
    page=await Post(client,"ConfirmDelete",Form(page,"delete",11));
    Assert(page.Contains("Có, xóa cả kỳ"),"Delete requires explicit whole-period confirmation.");
    var deletion=Form(page,"delete",11);deletion["draft_id"]=Input(page,"draft_id");
    await Execute(connection_string,"UPDATE dbo.BangLuong SET NetSalary=NetSalary+1 WHERE SalaryMonth=11 AND SalaryYear=2026;");
    rejected=await Post(client,"DeleteCompany",deletion);
    Assert(rejected.Contains("đã thay đổi") && (await payroll.CompanyPayroll.GetPeriodAsync(11,2026)).Count==stored.Count,"Changed data blocks whole-period deletion atomically.");
    page=await Get(client,"/?mode=delete&period_type=month&month=11&year=2026");
    page=await Post(client,"ConfirmDelete",Form(page,"delete",11));
    deletion=Form(page,"delete",11);deletion["draft_id"]=Input(page,"draft_id");
    await Post(client,"DeleteCompany",deletion);
    Assert((await payroll.CompanyPayroll.GetPeriodAsync(11,2026)).Count==0,"Confirmed Delete removes the whole company period.");
    Assert((await payroll.CompanyPayroll.GetPeriodAsync(10,2026)).Count==stored.Count && (await attendance_dao.GetAllAsync()).Count==attendance_count,"Other periods and monthly attendance are preserved.");
    Console.WriteLine("PASS: Web HTTP + SQL isolation; CSRF, temporary calculation, owner/period guard, exact Save, duplicate guard, advanced search, empty state, yearly view, Excel, details, stale Delete guard and whole-period Delete.");
}
finally
{
    if(web is {HasExited:false}){web.Kill(true);await web.WaitForExitAsync();}web?.Dispose();
    SqlConnection.ClearAllPools();
    if(created && Regex.IsMatch(database_name,@"^EMS_WebPayrollTests_[0-9a-f]{32}$"))
        await Execute(master,$"ALTER DATABASE [{database_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database_name}];");
}

static HttpClient Client(int port)=>new(new HttpClientHandler {CookieContainer=new(),AllowAutoRedirect=true}) {BaseAddress=new Uri($"http://localhost:{port}"),Timeout=TimeSpan.FromSeconds(45)};
static async Task<string> Get(HttpClient client,string path)
{var response=await client.GetAsync(path);response.EnsureSuccessStatusCode();return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());}
static async Task<string> Post(HttpClient client,string handler,Dictionary<string,string> form)
{var response=await client.PostAsync("/?handler="+handler,new FormUrlEncodedContent(form));response.EnsureSuccessStatusCode();return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());}
static string Input(string html,string name)
{
    foreach(Match input in Regex.Matches(html,@"<input\b[^>]*>"))
        if(Regex.IsMatch(input.Value,"\\bname=\""+Regex.Escape(name)+"\""))return Regex.Match(input.Value,"\\bvalue=\"([^\"]*)\"").Groups[1].Value;
    return "";
}
static Dictionary<string,string> Form(string html,string mode,int month)=>new()
{["__RequestVerificationToken"]=Input(html,"__RequestVerificationToken"),["mode"]=mode,["period_type"]="month",["month"]=month.ToString(),["year"]="2026",["quarter"]="4",["draft_id"]=Input(html,"draft_id")};
static int GridCount(string html)=>Regex.Matches(html,"data-details-url=").Count;
static async Task Execute(string connection_string,string sql)
{using var connection=new SqlConnection(connection_string);await connection.OpenAsync();using var command=new SqlCommand(sql,connection);await command.ExecuteNonQueryAsync();}
static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);Console.WriteLine("PASS: "+message);}
