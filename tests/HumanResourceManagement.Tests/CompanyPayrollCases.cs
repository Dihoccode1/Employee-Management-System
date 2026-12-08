using System.IO.Compression;
using System.Text.Json;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace HumanResourceManagement.Tests;

internal static class CompanyPayrollCases
{
    public static async Task RunAsync()
    {
        var data=new CompanyPayrollInputs
        {
            NextPayrollId="BL999",
            Employees=[new() {Id="NV001",LastName="Nguyễn",FirstName="An",HireDate=new(2020,1,1),CurrentBaseSalary=10000000,PositionId="CV001"},
                new() {Id="NV002",FullName="Trần Bình",HireDate=new(2020,1,1)},new() {Id="NV003",FullName="Mai",HireDate=new(2027,1,1)},
                new() {Id="NV004",FullName="Người có công lỗi",HireDate=new(2020,1,1)}],
            Positions=[new() {Id="CV001",AllowanceAmount=500000}],
            Attendance=[new() {Id="CCT001",EmployeeId="NV001",Month=9,Year=2026,StandardWorkDays=26,ActualWorkDays=26,PayrollWorkDays=26},
                new() {Id="CCT004",EmployeeId="NV004",Month=9,Year=2026,StandardWorkDays=0}],
            AllowanceRules=[new() {Id="TN",MinimumTenureMonths=12,AllowanceAmount=300000},new() {Id="DA",IsProjectAllowance=true,AllowanceAmount=200000}],
            RewardRules=[new() {Id="LE",RewardKind="HOLIDAY",RewardMonth=9,RewardDay=2,RepeatAnnually=true,EffectiveDate=new(2020,1,1),RewardAmount=1000000},
                new() {Id="KTDA",RewardKind="PROJECT",EffectiveDate=new(2020,1,1),RewardAmount=2000000}],
            Projects=[new("NV001","DA001","Dự án A",new(2026,9,1),new(2026,9,1),new(2026,9,30),"Hoàn thành"),
                new("NV001","DA001","Dự án A",new(2026,9,1),new(2026,9,1),new(2026,9,30),"Hoàn thành"),
                new("NV001","DAKHAC","Ngoài kỳ",new(2026,10,1),new(2026,10,1),null,"Đang thực hiện")]
        };
        var saved_view=CompanyPayrollBUS.ReadSaved(9,2026,data);
        Program.Assert(!saved_view.IsCalculated && saved_view.Rows.Count==0,"Chọn kỳ chỉ đọc bảng lương đã lưu, chưa tính các công tháng chưa lập lương.");
        await Program.Reject<InvalidOperationException>(()=>new CompanyPayrollBUS(null!).SaveCalculatedAsync(saved_view));
        var report=CompanyPayrollBUS.Calculate(9,2026,data);
        Program.Assert(report.IsCalculated,"Bấm tính mới tạo báo cáo tạm có thể lưu.");
        Program.Assert(report.Rows.Count==3 && report.Quarter==3 && report.NewCount==1 && report.MissingCount==2
            && report.Rows.All(row=>row.EmployeeId!="NV003"),"Bấm tính hiện cả người thiếu công tháng, loại người chưa vào làm và báo công tháng lỗi.");
        Program.Assert(report.UnsavedCount==3 && report.SavedCount+report.UnsavedCount==report.Rows.Count,"Chưa lưu phải tính cả dòng thiếu dữ liệu, không chỉ dòng đủ điều kiện lưu.");
        var no_attendance=report.Rows.Single(row=>row.EmployeeId=="NV002");
        Program.Assert(no_attendance.MissingMonthlyAttendance && no_attendance.Status=="Chưa có công tháng"
            && no_attendance.WorkDays is null && no_attendance.BaseSalary is null && no_attendance.NetSalary is null
            && no_attendance.HolidayBonus is null && no_attendance.Penalty is null,
            "Dòng thiếu công vẫn có nhân viên và mã tạm nhưng số liệu để trống, không bịa số 0.");
        await Program.Reject<InvalidOperationException>(()=>new CompanyPayrollBUS(null!).SaveCalculatedAsync(report));
        var item=report.Rows.Single(row=>row.EmployeeId=="NV001");
        Program.Assert(report.Rows.Select(row=>row.Id).SequenceEqual(new[] {"BL999","BL1000","BL1001"})
            && item.Payroll!.Id.Length==0 && data.SavedPayrolls.Count==0,
            "Các dòng có dữ liệu đều hiện mã tạm, kể cả công tháng lỗi; không gán mã vào dữ liệu chờ INSERT.");
        Program.Assert(CompanyPayrollBUS.Calculate(9,2026,data).Rows.Select(row=>row.Id).SequenceEqual(report.Rows.Select(row=>row.Id)),
            "Tính lại không tiêu thụ mã hoặc làm thay đổi dữ liệu đầu vào.");
        Program.Assert(item.NetSalary==14000000 && item.ProjectBonus==2000000 && item.ProjectAllowance==200000 && item.SeniorityAllowance==300000,
            "Cộng đúng lương công, chức vụ, thâm niên, dự án và thưởng lễ; thành viên trùng không nhân đôi tiền.");
        Program.Assert(!item.Projects.Contains("DAKHAC") && report.Rows.Single(row=>row.EmployeeId=="NV004").NetSalary is null,"Không lấy dự án ngoài kỳ hoặc bịa tiền khi công tháng sai.");
        data.Allowances.AddRange(item.NewAllowances.Select((a,i)=>a with {Id="PC"+i}));
        data.Rewards.AddRange(item.NewRewards.Select((r,i)=>r with {Id="KT"+i}));
        var repeated=CompanyPayrollBUS.Calculate(9,2026,data).Rows.Single(row=>row.EmployeeId=="NV001");
        Program.Assert(repeated.NetSalary==item.NetSalary && repeated.NewAllowances.Count==0 && repeated.NewRewards.Count==0,"Khoản đã ghi nhận trong kỳ không tự cộng lại.");
        var saved=item.Payroll! with {Id="BL001",Penalty=100000,NetSalary=13900000,Status="Đã chi trả"};
        data.SavedPayrolls.Add(saved);
        var history=CompanyPayrollBUS.ReadSaved(9,2026,data);
        Program.Assert(!history.IsCalculated && history.Rows.Count==1 && ReferenceEquals(history.Rows[0].Payroll,saved)
            && history.NewCount==0,"Chế độ xem giữ đúng số cũ và không tự tính công tháng khác.");
        var preserved=CompanyPayrollBUS.Calculate(9,2026,data);
        Program.Assert(preserved.UnsavedCount==2 && preserved.NewCount==0,"Dòng thiếu công vẫn chưa lưu dù không có dòng đủ dữ liệu để lưu.");
        Program.Assert(ReferenceEquals(preserved.Rows[0].Payroll,saved) && preserved.SavedCount==1 && preserved.TotalNetSalary==13900000,"Giữ đúng tiền phạt, trạng thái và số tiền lịch sử đã lưu.");
        Program.Assert(preserved.Rows[0].Id=="BL001" && preserved.Rows[1].Id=="BL999","Mã đã lưu giữ nguyên, mã tạm chỉ cấp cho dòng chưa lưu.");
        data.SavedPayrolls.Add(saved with {Id="BL999",SalaryYear=2025});
        Program.Assert(CompanyPayrollBUS.Calculate(9,2026,data).Rows[1].Id=="BL1000","Mã tạm không trùng mã đã lưu ở kỳ khác.");
        await Program.Reject<ArgumentException>(()=>Task.FromResult(CompanyPayrollBUS.Calculate(13,2026,data)));
        var future=DateTime.Today.AddMonths(1);
        await Program.Reject<ArgumentException>(()=>new CompanyPayrollBUS(null!).SaveAsync(future.Month,future.Year));
        string path=Path.Combine(AppContext.BaseDirectory,"CompanyPayrollChecks","company.xlsx");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        new CompanyPayrollBUS(null!).ExportExcel(path,preserved);
        using var archive=ZipFile.OpenRead(path);
        using var reader=new StreamReader(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        string xml=await reader.ReadToEndAsync();
        Program.Assert(xml.Contains("TỔNG CỘNG") && xml.Contains("13900000") && xml.Contains("NV002") && xml.Contains("Chưa có công tháng")
            && xml.Contains("NV004") && xml.Contains("Ngày công chuẩn"),"Excel giữ dòng nhân viên thiếu công với số liệu trống và ghi rõ nguyên nhân.");
        var first=saved with {SalaryMonth=1,BaseSalary=10000000,NetSalary=10000000,WorkDays=25};
        var second=saved with {Id="BL002",SalaryMonth=2,BaseSalary=999999999,NetSalary=20000000,WorkDays=26};
        var year_data=new CompanyPayrollInputs {Employees=data.Employees,SavedPayrolls=[first,second,saved with {Id="OLD",SalaryYear=2025,NetSalary=999}],Projects=data.Projects};
        var annual=CompanyPayrollBUS.CalculateAnnual(2026,year_data);
        var annual_row=annual.Rows.Single(row=>row.EmployeeId=="NV001");
        Program.Assert(annual.Rows.All(row=>row.Id.Length==0),"Tổng hợp năm không tạo mã bảng lương mới.");
        Program.Assert(annual.IsAnnual && annual.Month==0 && annual.Rows.Count==1 && annual_row.MonthCount==2
            && annual_row.NetSalary==30000000 && annual_row.WorkDays==51 && annual.MissingCount==0 && annual.NewCount==0,
            "Bảng lương năm gom đúng mỗi người một dòng, cộng tháng đã lưu và bỏ năm khác.");
        Program.Assert(annual_row.BaseSalary==annual_row.AnnualSummary!.AttendanceSalary && annual_row.BaseSalary!=1009999999,
            "Lương năm dùng tiền lương theo công đã hưởng, không cộng mức lương tham chiếu hoặc nhân 12.");
        Program.Assert(annual.Rows.All(row=>row.EmployeeId!="NV002") && annual_row.Note.Contains("2/12"),
            "Năm thiếu kỳ ghi rõ số tháng có lương; người chưa có tháng được ẩn khỏi tổng hợp.");
        string annual_path=Path.Combine(Path.GetDirectoryName(path)!,"company-year.xlsx");
        new CompanyPayrollBUS(null!).ExportExcel(annual_path,annual);
        using var annual_archive=ZipFile.OpenRead(annual_path);
        using var annual_reader=new StreamReader(annual_archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        string annual_xml=await annual_reader.ReadToEndAsync();
        Program.Assert(annual_xml.Contains("BẢNG LƯƠNG NĂM TOÀN CÔNG TY") && annual_xml.Contains("30000000")
            && annual_xml.Contains("Số tháng đã có lương") && !annual_xml.Contains(">Quý<") && !annual_xml.Contains(">Tháng<"),
            "Excel năm đúng tiêu đề, tổng và số tháng, không xuất cột kỳ tháng/quý gây nhầm.");
        await Program.Reject<ArgumentException>(()=>Task.FromResult(CompanyPayrollBUS.CalculateAnnual(10000,year_data)));
        var quarter_data=new CompanyPayrollInputs
        {
            Employees=data.Employees,
            SavedPayrolls=[first,second,saved with {Id="BL003",SalaryMonth=3,NetSalary=30000000},
                saved with {Id="BL004",SalaryMonth=4,NetSalary=40000000},saved with {Id="OLD",SalaryYear=2025,SalaryMonth=1,NetSalary=999}],
            Projects=[new("NV001","DAQUY1","Dự án quý 1",new(2026,2,1),new(2026,1,1),new(2026,3,31),"Hoàn thành"),
                new("NV001","DAQUY2","Dự án quý 2",new(2026,4,1),new(2026,4,1),new(2026,6,30),"Hoàn thành")]
        };
        var quarter_report=CompanyPayrollBUS.CalculateQuarter(1,2026,quarter_data);
        var quarter_row=quarter_report.Rows.Single(row=>row.EmployeeId=="NV001");
        Program.Assert(quarter_report.IsQuarterly && quarter_report.IsSummary && !quarter_report.IsAnnual && quarter_report.Quarter==1
            && quarter_row.IsSummary && !quarter_row.IsAnnual && quarter_row.MonthCount==3 && quarter_row.NetSalary==60000000
            && quarter_row.AnnualSummary!.MonthlyPayrolls.Select(p=>p.SalaryMonth).SequenceEqual(new[] {1,2,3}) && quarter_row.Id.Length==0,
            "Quý 1 chỉ cộng tháng 1–3 đúng năm, không tạo mã mới hoặc lấy tiền quý khác.");
        Program.Assert(quarter_row.Projects.Contains("DAQUY1") && !quarter_row.Projects.Contains("DAQUY2")
            && quarter_row.Note.Contains("3/3") && quarter_row.AnnualSummary!.ExpectedMonthCount==3,
            "Dự án và số tháng bao phủ đúng quý được chọn.");
        var second_quarter=CompanyPayrollBUS.CalculateQuarter(2,2026,quarter_data);
        Program.Assert(second_quarter.TotalNetSalary==40000000 && second_quarter.Rows[0].Note.Contains("1/3"),"Quý thiếu tháng cộng đúng số đã có, ghi rõ số tháng.");
        var empty_quarter=CompanyPayrollBUS.CalculateQuarter(4,2026,quarter_data);
        Program.Assert(empty_quarter.Rows.Count==0,"Quý chưa có dữ liệu không tạo dòng trống.");
        var employment_data=new CompanyPayrollInputs
        {
            Employees=[new() {Id="LATE",HireDate=new(2026,10,1)},new() {Id="LEFT",HireDate=new(2020,1,1),IsActive=false}],
            SavedPayrolls=[saved with {Id="BEFORE_HIRE",EmployeeId="LATE"},saved with {Id="AFTER_HIRE",EmployeeId="LATE",SalaryMonth=10},
                saved with {Id="HISTORICAL",EmployeeId="LEFT"}]
        };
        var employment_month=CompanyPayrollBUS.Calculate(9,2026,employment_data);
        Program.Assert(employment_month.Rows.Count==1&&employment_month.Rows[0].EmployeeId=="LEFT",
            "Ẩn kỳ trước ngày vào làm, nhưng giữ lương đã ghi nhận của người hiện đã nghỉ việc.");
        var employment_year=CompanyPayrollBUS.CalculateAnnual(2026,employment_data);
        Program.Assert(employment_year.Rows.Single(row=>row.EmployeeId=="LATE").MonthCount==1
            && employment_year.Rows.Single(row=>row.EmployeeId=="LATE").AnnualSummary!.MonthlyPayrolls[0].SalaryMonth==10,
            "Tổng hợp năm cũng loại tháng trước khi vào làm, không cộng số tiền không hợp lệ.");
        var empty_month=CompanyPayrollBUS.Calculate(8,2026,data);
        Program.Assert(empty_month.Rows.Count==3 && empty_month.Rows.All(row=>row.MissingMonthlyAttendance && row.Payroll is null)
            && CompanyPayrollBUS.ReadSaved(8,2026,data).Rows.Count==0,
            "Tháng chưa có dữ liệu chỉ hiện dòng nhân viên sau khi bấm tính; không lấy tiền hoặc công từ tháng khác.");
        var details=AnnualPayrollBUS.CreateReport(quarter_row.AnnualSummary!);
        Program.Assert(details.SourceNote.Contains("Quý 1/2026") && details.Components.Any(row=>row.ComponentName=="LƯƠNG THỰC NHẬN QUÝ")
            && details.Sources[0].Rows.Count==3,"Chi tiết quý và nguồn từng tháng đúng phạm vi.");
        string quarter_path=Path.Combine(Path.GetDirectoryName(path)!,"company-quarter.xlsx");
        new CompanyPayrollBUS(null!).ExportExcel(quarter_path,quarter_report);
        using var quarter_archive=ZipFile.OpenRead(quarter_path);
        using var quarter_reader=new StreamReader(quarter_archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        string quarter_xml=await quarter_reader.ReadToEndAsync();
        Program.Assert(quarter_xml.Contains("BẢNG LƯƠNG QUÝ TOÀN CÔNG TY") && quarter_xml.Contains("Quý 1/2026")
            && quarter_xml.Contains("60000000") && !quarter_xml.Contains(">Tháng<"),"Excel quý đúng kỳ, tổng tiền và các cột tổng hợp.");
        await Program.Reject<ArgumentException>(()=>Task.FromResult(CompanyPayrollBUS.CalculateQuarter(0,2026,quarter_data)));
        await Program.Reject<ArgumentException>(()=>Task.FromResult(CompanyPayrollBUS.CalculateQuarter(5,2026,quarter_data)));
        await Program.Reject<InvalidOperationException>(()=>new CompanyPayrollBUS(null!).DeletePeriodAsync(9,2026,[]));
        await Program.Reject<ArgumentException>(()=>new CompanyPayrollBUS(null!).DeletePeriodAsync(13,2026,[saved]));
        await Program.Reject<ArgumentException>(()=>new CompanyPayrollBUS(null!).DeletePeriodAsync(10,2026,[saved]));
        await Program.Reject<ArgumentException>(()=>new CompanyPayrollBUS(null!).DeletePeriodAsync(9,2026,[saved,saved]));
    }

    public static async Task RunSqlAsync(string connection_string)
    {
        string target=new SqlConnectionStringBuilder(connection_string).InitialCatalog;
        if(!System.Text.RegularExpressions.Regex.IsMatch(target,@"^EMS_ProjectTests_[0-9a-f]{32}$"))
            throw new InvalidOperationException("Kiểm thử ghi dữ liệu chỉ được chạy trong database EMS_ProjectTests_GUID do SqlIntegration tạo.");
        Console.WriteLine("Company payroll SQL target (isolated test only): "+target);
        var connection=new MyConnection(connection_string);
        var company=ServiceFactory.CreatePayrollService(connection_string).CompanyPayroll;
        var employee_service=ServiceFactory.CreateEmployeeService(connection_string);
        var position=(await ServiceFactory.CreatePositionService(connection_string).GetAllAsync()).First();
        var department=(await ServiceFactory.CreateDepartmentService(connection_string).GetAllAsync()).First();
        var employee=new Employee {LastName="Kiểm thử công ty",FirstName="An",DateOfBirth=new(1990,1,1),HireDate=new(2020,1,1),CurrentBaseSalary=8000000,
            DepartmentId=department.Id,PositionId=position.Id};
        await employee_service.AddAsync(employee);
        var initial=await company.PreviewAsync(5,2025);
        var saved_view=await company.GetSavedAsync(5,2025);
        Program.Assert(!saved_view.IsCalculated && saved_view.Rows.All(row=>row.IsSaved),"SQL chọn kỳ chỉ đọc chứng từ đã lưu.");
        await Program.Reject<InvalidOperationException>(()=>company.SaveCalculatedAsync(saved_view));
        long before=await CountAsync(connection_string,"dbo.BangLuong");
        var payroll_dao=new BangLuongDAO(connection);
        string next_id=await payroll_dao.XemMaKeTiepAsync();
        var repeated_preview=await company.PreviewAsync(5,2025);
        Program.Assert(initial.Rows.All(row=>row.Id.StartsWith("BL",StringComparison.Ordinal))
            && initial.Rows.Any(row=>row.EmployeeId==employee.Id && row.Payroll is null && row.Status=="Chưa có công tháng")
            && initial.Rows.Select(row=>row.Id).Distinct().Count()==initial.Rows.Count
            && initial.Rows.Select(row=>row.Id).SequenceEqual(repeated_preview.Rows.Select(row=>row.Id))
            && await payroll_dao.XemMaKeTiepAsync()==next_id && await CountAsync(connection_string,"dbo.BangLuong")==before,
            "Bấm tính tạo dòng trống cho người thiếu công, không ghi DB hoặc tăng sequence.");
        await Program.Reject<InvalidOperationException>(()=>company.SaveAsync(5,2025));
        Program.Assert(await CountAsync(connection_string,"dbo.BangLuong")==before,"Thiếu công thì không lưu dở dang công ty.");
        var attendance=await new MonthlyAttendanceDAO(connection).GetAllAsync();
        foreach(var worker in (await employee_service.GetAllAsync()).Where(worker=>worker.HireDate<=new DateTime(2025,5,31)
            && !attendance.Any(work=>work.EmployeeId==worker.Id && work.Month==5 && work.Year==2025)))
            await new MonthlyAttendanceDAO(connection).SaveAsync(new() {EmployeeId=worker.Id,Month=5,Year=2025,StandardWorkDays=27,ActualWorkDays=27,PayrollWorkDays=27});
        await ServiceFactory.CreateSeniorityAllowanceRuleService(connection_string).SaveAsync(new()
        {Name="Phụ cấp thử bảng lương công ty",MinimumTenureMonths=60,AllowanceAmount=1987654});
        await ServiceFactory.CreateRewardRuleService(connection_string).SaveAsync(new()
        {Name="Thưởng dự án thử công ty",RewardKind="PROJECT",EffectiveDate=new(2020,1,1),RewardAmount=765432});
        string project=await ServiceFactory.CreateProjectService(connection_string).SaveAsync(new()
        {Name="Dự án thử công ty",DepartmentId=department.Id,ManagerId=employee.Id,StartDate=new(2025,5,1),Deadline=new(2025,5,25),EndDate=new(2025,5,25),Status="Hoàn thành"});
        var preview=await company.PreviewAsync(5,2025);
        var own=preview.Rows.Single(row=>row.EmployeeId==employee.Id);
        var view_after_attendance=await company.GetSavedAsync(5,2025);
        Program.Assert(!view_after_attendance.IsCalculated && view_after_attendance.Rows.Count==saved_view.Rows.Count
            && preview.IsCalculated && await CountAsync(connection_string,"dbo.BangLuong")==before,
            "Có công tháng vẫn chưa tạo bản lương khi chỉ chọn kỳ; tính thử không ghi bảng lương.");
        Program.Assert(preview.Rows.Where(row=>!row.IsSaved).All(row=>row.Payroll!.Id.Length==0),"Mã tạm không được dùng làm mã INSERT.");
        Program.Assert(preview.MissingCount==0 && own.Projects.Contains(project) && own.ProjectBonus>=765432,
            "SQL tự tìm dự án quản lý, quy định thưởng và phụ cấp theo đúng kỳ/nhân viên.");
        long allowances_before=await CountAsync(connection_string,"dbo.PhuCapNhanVien");
        long rewards_before=await CountAsync(connection_string,"dbo.KhenThuongNhanVien");
        string failing_id=preview.Rows.Last().EmployeeId.Replace("'","''");
        await ExecuteAsync(connection_string,$"ALTER TABLE dbo.BangLuong ADD CONSTRAINT CK_CompanyPayrollRollback CHECK(SalaryYear<>2025 OR SalaryMonth<>5 OR Employee_ID<>'{failing_id}');");
        try
        {
            await Program.Reject<InvalidOperationException>(()=>company.SaveCalculatedAsync(preview));
            Program.Assert(await CountAsync(connection_string,"dbo.BangLuong")==before
                && await CountAsync(connection_string,"dbo.PhuCapNhanVien")==allowances_before
                && await CountAsync(connection_string,"dbo.KhenThuongNhanVien")==rewards_before,"Lỗi giữa lô rollback cả bảng lương và các khoản tự xét.");
        }
        finally {await ExecuteAsync(connection_string,"ALTER TABLE dbo.BangLuong DROP CONSTRAINT CK_CompanyPayrollRollback;");}
        await ExecuteAsync(connection_string,$"UPDATE dbo.NhanVien SET CurrentBaseSalary=CurrentBaseSalary+100000 WHERE Employee_ID='{employee.Id.Replace("'","''")}';");
        var first=await company.SaveCalculatedAsync(preview);
        Program.Assert(first.Created==preview.NewCount && first.Report.NewCount==0 && first.Report.SavedCount==preview.Rows.Count,
            "Lưu toàn công ty tạo mỗi nhân viên một mã BL, cùng các khoản đã xét.");
        Program.Assert(first.Report.Rows.All(row=>row.Id==row.Payroll!.Id && row.PreviewId.Length==0),"Sau khi lưu hiển thị mã chính thức do SQL cấp.");
        var saved=first.Report.Rows.Single(row=>row.EmployeeId==employee.Id).Payroll!;
        Program.Assert(!first.Report.IsCalculated && saved.NetSalary==own.NetSalary && saved.BaseSalary==own.BaseSalary,
            "Bấm Lưu ghi đúng bản tính đã xem, không tự tính lại theo lương hồ sơ vừa đổi.");
        Program.Assert(saved.SourceDetails!.Rewards.All(item=>item.Id.Length>0)
            && saved.SourceDetails.Allowance.All(item=>item.Id.Length>0),"Nguồn lương lưu đủ mã khoản thưởng/phụ cấp đã tạo.");
        string snapshot=JsonSerializer.Serialize(first.Report.Rows.Select(row=>row.Payroll));
        long allowances_after=await CountAsync(connection_string,"dbo.PhuCapNhanVien");
        long rewards_after=await CountAsync(connection_string,"dbo.KhenThuongNhanVien");
        var repeated=await company.SaveAsync(5,2025);
        Program.Assert(repeated.Created==0 && JsonSerializer.Serialize(repeated.Report.Rows.Select(row=>row.Payroll))==snapshot
            && await CountAsync(connection_string,"dbo.PhuCapNhanVien")==allowances_after
            && await CountAsync(connection_string,"dbo.KhenThuongNhanVien")==rewards_after,"Lưu lần hai không tạo trùng hoặc đổi tiền lịch sử.");
        var repeated_draft=await company.SaveCalculatedAsync(preview);
        Program.Assert(repeated_draft.Created==0 && JsonSerializer.Serialize(repeated_draft.Report.Rows.Select(row=>row.Payroll))==snapshot,
            "Bấm lưu lại cùng bản tính tạm không tạo trùng hoặc đổi số đã lưu.");
        var deleting=await company.GetPeriodAsync(5,2025);
        long total_before_delete=await CountAsync(connection_string,"dbo.BangLuong");
        long attendance_before_delete=await CountAsync(connection_string,"dbo.ChamCongThang");
        if(deleting.Count>1)
            await Program.Reject<InvalidOperationException>(()=>company.DeletePeriodAsync(5,2025,deleting.Skip(1).ToList()));
        string changed_id=deleting[0].Id.Replace("'","''");
        await ExecuteAsync(connection_string,$"UPDATE dbo.BangLuong SET NetSalary=NetSalary+1 WHERE Payroll_ID='{changed_id}';");
        try
        {
            await Program.Reject<InvalidOperationException>(()=>company.DeletePeriodAsync(5,2025,deleting));
            Program.Assert(await CountAsync(connection_string,"dbo.BangLuong")==total_before_delete,"Dữ liệu thay đổi thì không xóa dở dang cả kỳ.");
        }
        finally {await ExecuteAsync(connection_string,$"UPDATE dbo.BangLuong SET NetSalary=NetSalary-1 WHERE Payroll_ID='{changed_id}';");}
        int removed=await company.DeletePeriodAsync(5,2025,deleting);
        Program.Assert(removed==deleting.Count && (await company.GetPeriodAsync(5,2025)).Count==0
            && await CountAsync(connection_string,"dbo.BangLuong")==total_before_delete-removed
            && await CountAsync(connection_string,"dbo.ChamCongThang")==attendance_before_delete
            && await CountAsync(connection_string,"dbo.PhuCapNhanVien")==allowances_after
            && await CountAsync(connection_string,"dbo.KhenThuongNhanVien")==rewards_after,
            "Xóa một lần toàn bộ tháng/năm đã xác nhận, giữ các kỳ khác và công/phụ cấp/thưởng.");
        Console.WriteLine("PASS SQL delete company payroll: exact period, complete confirmed list, stale snapshot rejected, atomic deletion, related data preserved.");
        Console.WriteLine("PASS SQL company payroll: period scope, employee/project/rules, all-or-nothing save and idempotency.");
    }

    private static async Task<long> CountAsync(string connection_string,string table)
    {
        using var connection=new SqlConnection(connection_string);await connection.OpenAsync();
        using var command=new SqlCommand("SELECT COUNT_BIG(*) FROM "+table,connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(string connection_string,string sql)
    {
        using var connection=new SqlConnection(connection_string);await connection.OpenAsync();
        using var command=new SqlCommand(sql,connection);await command.ExecuteNonQueryAsync();
    }
}
