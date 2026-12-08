using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BUS;
using DAO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using Web.Configuration;
using Web.Models;

namespace Web.Pages;

public sealed class PayrollModel(BangLuongBUS payroll_service,DatabaseSettings database,
    IMemoryCache cache,ILogger<PayrollModel> logger) : PageModel
{
    [BindProperty(SupportsGet=true)] public string? mode { get; set; }="add";
    [BindProperty(SupportsGet=true)] public string? period_type { get; set; }="month";
    [BindProperty(SupportsGet=true),Range(1,12)] public int month { get; set; }=DateTime.Today.Month;
    [BindProperty(SupportsGet=true),Range(1753,9999)] public int year { get; set; }=DateTime.Today.Year;
    [BindProperty(SupportsGet=true),Range(1,4)] public int quarter { get; set; }=(DateTime.Today.Month-1)/3+1;
    [BindProperty(SupportsGet=true),StringLength(200)] public string? quick_search { get; set; }
    [BindProperty(SupportsGet=true),StringLength(25)] public string? selected_employee_id { get; set; }
    [BindProperty(SupportsGet=true),StringLength(25)] public string? selected_id { get; set; }
    [BindProperty(SupportsGet=true),StringLength(25)] public string? employee_id { get; set; }
    [BindProperty(SupportsGet=true)] public bool details { get; set; }
    [BindProperty(SupportsGet=true),Range(1,int.MaxValue)] public int page_index { get; set; }=1;
    [BindProperty(SupportsGet=true),StringLength(32)] public string? draft_id { get; set; }
    [BindProperty(Name="filter",SupportsGet=true)] public PayrollPageFilter filter { get; set; }=new();
    [BindProperty] public PayrollEditInput? edit_input { get; set; }
    public CompanyPayrollReport? report { get; private set; }
    public List<CompanyPayrollRow> rows { get; private set; }=[];
    public List<LookupItem> employees { get; private set; }=[];
    public List<string> payment_statuses { get; private set; }=[];
    public List<PenaltyRule> penalty_rules { get; private set; }=[];
    public CompanyPayrollRow? selected_row { get; private set; }
    public bool data_loaded { get; private set; }
    public bool confirm_delete { get; private set; }
    public int total_count { get; private set; }
    public int page_count=>Math.Max(1,(rows.Count+199)/200);
    public IEnumerable<CompanyPayrollRow> visible_rows=>search_mode?rows.Skip((page_index-1)*200).Take(200):rows;
    public bool search_mode=>mode=="search";
    public bool summary_mode=>period_type!="month" && mode=="add";
    public bool can_save=>report is {IsSummary:false,IsCalculated:true,UnsavedCount:>0};
    public string period_label=>summary_mode?(period_type=="year"?$"năm {year}":$"quý {quarter}/{year}"):$"tháng {month:00}/{year}";
    public string empty_message=>!data_loaded?"Chưa tải được bảng lương. Bấm Tải lại để thử lại."
        :total_count>0?"Không tìm thấy bảng lương phù hợp. Thay đổi điều kiện hoặc xóa bộ lọc."
        :search_mode?"Hiện chưa có bảng lương đã lưu để tìm kiếm."
        :mode=="delete"?$"Hiện chưa có bảng lương {period_label} để xóa."
        :mode=="edit"?$"Hiện chưa có bảng lương {period_label} để sửa."
        :$"Hiện chưa có bảng lương {period_label}."+(summary_mode?" Chưa có lương tháng đã lưu trong kỳ này.":" Bấm Tính lương để lập bản tính tạm.");

    private sealed class PayrollSnapshot(string owner,string kind,int month,int year,CompanyPayrollReport? report=null,List<Payroll>? records=null)
    {
        public string Owner { get; }=owner;
        public string Kind { get; }=kind;
        public int Month { get; }=month;
        public int Year { get; }=year;
        public CompanyPayrollReport? Report { get; }=report;
        public List<Payroll> Records { get; }=records??[];
        public SemaphoreSlim Gate { get; }=new(1,1);
        public bool Consumed { get; set; }
    }

    public async Task OnGetAsync()=>await LoadPageAsync();
    public async Task<IActionResult> OnPostCalculateAsync()
    {
        if(!ValidateCompanyMode("add"))return await ReloadPageAsync();
        try
        {
            report=period_type switch
            {
                "year"=>await payroll_service.CompanyPayroll.PreviewAnnualAsync(year),
                "quarter"=>await payroll_service.CompanyPayroll.PreviewQuarterAsync(quarter,year),
                _=>await payroll_service.CompanyPayroll.PreviewAsync(month,year)
            };
            draft_id=summary_mode?null:StoreSnapshot(new(Owner(),"save",month,year,report));
            ModelState.Remove(nameof(draft_id));
            await LoadPageAsync(report);
        }
        catch(Exception error){ShowError(error);await LoadPageAsync();}
        return Page();
    }

    public async Task<IActionResult> OnPostSaveCompanyAsync()
    {
        if(!ValidateCompanyMode("add") || summary_mode)return await ReloadPageAsync();
        try
        {
            var snapshot=GetSnapshot("save")??throw new InvalidOperationException("Bản tính tạm đã hết hạn hoặc kỳ đã đổi. Bấm Tính lương lại trước khi lưu.");
            await snapshot.Gate.WaitAsync();
            try
            {
                if(snapshot.Consumed)throw new InvalidOperationException("Bản tính này đã được lưu. Hãy tải lại bảng lương.");
                // 1. THÊM: CompanyPayrollBUS.SaveCalculatedAsync() gọi DAO lưu đúng bản tính tạm đang xem.
                var result=await payroll_service.CompanyPayroll.SaveCalculatedAsync(snapshot.Report!);
                snapshot.Consumed=true;cache.Remove(CacheKey(draft_id!));draft_id=null;
                TempData["SuccessMessage"]=$"Đã lưu {result.Created} bảng lương mới của tháng {month:00}/{year}.";
                return RedirectToPage("/Payroll",GetPathValue());
            }
            finally{snapshot.Gate.Release();}
        }
        catch(Exception error){ShowError(error);return await ReloadPageAsync();}
    }

    public async Task<IActionResult> OnPostConfirmDeleteAsync()
    {
        if(!ValidateCompanyMode("delete"))return await ReloadPageAsync();
        try
        {
            var records=await payroll_service.CompanyPayroll.GetPeriodAsync(month,year);
            if(records.Count==0)throw new InvalidOperationException("Kỳ này chưa có bảng lương để xóa.");
            draft_id=StoreSnapshot(new(Owner(),"delete",month,year,records:records));
            ModelState.Remove(nameof(draft_id));confirm_delete=true;
            await LoadPageAsync(ToReport(records));
        }
        catch(Exception error){ShowError(error);await LoadPageAsync();}
        return Page();
    }

    public async Task<IActionResult> OnPostEditAsync()
    {
        if(!ValidateCompanyMode("edit") || !ModelState.IsValid || edit_input is null)
        {
            if(edit_input is null)ModelState.AddModelError(string.Empty,"Hãy chọn bảng lương đã lưu để sửa.");
            return await ReloadPageAsync();
        }
        try
        {
            var snapshot=GetSnapshot("edit")??throw new InvalidOperationException("Phiên sửa đã hết hạn hoặc kỳ đã đổi. Hãy chọn lại bảng lương.");
            await snapshot.Gate.WaitAsync();
            try
            {
                if(snapshot.Consumed || snapshot.Records.Count!=1 || snapshot.Records[0].Id!=selected_id)
                    throw new InvalidOperationException("Bảng lương đang sửa không hợp lệ. Hãy chọn lại.");
                var original=snapshot.Records[0];
                var edited=original with {PositionAllowance=edit_input.PositionAllowance,Penalty=edit_input.Penalty,
                    Status=edit_input.Status,PenaltyReason=edit_input.PenaltyReason,PositionAllowanceReason=edit_input.PositionAllowanceReason};
                // 2. SỬA: giao diện gọi BangLuongBUS.SuaCaKyAsync() để sửa bảng lương đã chọn, BUS tự tính lại thực nhận và gọi DAO.
                await payroll_service.SuaCaKyAsync([original],[edited]);
                snapshot.Consumed=true;cache.Remove(CacheKey(draft_id!));draft_id=null;
                TempData["SuccessMessage"]=$"Đã sửa bảng lương {original.Id}.";
                return RedirectToPage("/Payroll",GetPathValue(record_id:original.Id));
            }
            finally{snapshot.Gate.Release();}
        }
        catch(Exception error){ShowError(error);return await ReloadPageAsync();}
    }

    public async Task<IActionResult> OnPostDeleteCompanyAsync()
    {
        if(!ValidateCompanyMode("delete"))return await ReloadPageAsync();
        try
        {
            var snapshot=GetSnapshot("delete")??throw new InvalidOperationException("Xác nhận xóa đã hết hạn hoặc kỳ đã đổi. Hãy mở bảng lương và xác nhận lại.");
            await snapshot.Gate.WaitAsync();
            try
            {
                if(snapshot.Consumed)throw new InvalidOperationException("Kỳ lương này đã được xử lý. Hãy tải lại.");
                // 3. XÓA: CompanyPayrollBUS.DeletePeriodAsync() gọi DAO xóa cả kỳ, đối chiếu dữ liệu đã xác nhận trong transaction.
                int deleted=await payroll_service.CompanyPayroll.DeletePeriodAsync(month,year,snapshot.Records);
                snapshot.Consumed=true;cache.Remove(CacheKey(draft_id!));draft_id=null;
                TempData["SuccessMessage"]=$"Đã xóa {deleted} bảng lương công ty tháng {month:00}/{year}.";
                return RedirectToPage("/Payroll",GetPathValue());
            }
            finally{snapshot.Gate.Release();}
        }
        catch(Exception error){ShowError(error);draft_id=null;return await ReloadPageAsync();}
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        if(!await LoadPageAsync())return Page();
        string path=Path.GetTempFileName();
        try
        {
            if(!search_mode && report is not null)
            {
                payroll_service.CompanyPayroll.ExportExcel(path,report);
                return File(await System.IO.File.ReadAllBytesAsync(path),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"BangLuongCongTy_{(summary_mode?period_type=="year"?"Nam":"Quy_"+quarter:month.ToString("00"))}_{year}.xlsx");
            }
            new RecordListExcelBUS().ExportXls(path,"BẢNG LƯƠNG NHÂN VIÊN","Kết quả tìm kiếm",
                ["Mã","Nhân viên","Tháng","Năm","Ngày công","Lương cơ bản","Thưởng lễ/Tết","Thưởng dự án","Phụ cấp thâm niên","Phụ cấp dự án","Lương thực nhận","Phụ cấp chức vụ","Tiền phạt","Trạng thái"],
                rows.Select(row=>new object?[] {row.Id,row.EmployeeName,row.SalaryMonth,row.SalaryYear,row.WorkDays,row.BaseSalary,row.HolidayBonus,row.ProjectBonus,row.SeniorityAllowance,row.ProjectAllowance,row.NetSalary,row.PositionAllowance,row.Penalty,row.Status}).ToList());
            return File(await System.IO.File.ReadAllBytesAsync(path),"application/vnd.ms-excel","BangLuongTimKiem.xls");
        }
        finally{System.IO.File.Delete(path);}
    }

    private async Task<bool> LoadPageAsync(CompanyPayrollReport? preview=null)
    {
        if(!ValidateRequest())return false;
        try
        {
            if(search_mode)
            {
                var all=await payroll_service.LayDanhSachAsync();
                payment_statuses=all.Select(item=>item.Status).Distinct().Order().ToList();
                penalty_rules=await payroll_service.LayQuyDinhPhatAsync();
                employees=EmployeeQuickSearchBUS.GetEmployees(all);total_count=all.Count;
                rows=FilterRecords(all).Select(ToRow).ToList();
            }
            else
            {
                var snapshot=GetSnapshot(mode=="delete"?"delete":"save");
                if(preview is not null)report=preview;
                else if(mode is "delete" or "edit")report=ToReport(await payroll_service.CompanyPayroll.GetPeriodAsync(month,year));
                else if(!summary_mode && snapshot is {Consumed:false,Report:not null})report=snapshot.Report;
                else
                {
                    if(!string.IsNullOrEmpty(draft_id))ModelState.AddModelError(string.Empty,"Bản tính tạm đã hết hạn hoặc không thuộc kỳ này. Bấm Tính lương để lập lại; dữ liệu chưa lưu không được ghi vào database.");
                    draft_id=null;
                    report=period_type switch
                    {
                        "year"=>await payroll_service.CompanyPayroll.PreviewAnnualAsync(year),
                        "quarter"=>await payroll_service.CompanyPayroll.PreviewQuarterAsync(quarter,year),
                        _=>await payroll_service.CompanyPayroll.GetSavedAsync(month,year)
                    };
                }
                employees=report.Rows.Select(row=>new LookupItem {Id=row.EmployeeId,Name=row.EmployeeName}).DistinctBy(item=>item.Id).ToList();
                total_count=report.Rows.Count;
                var ids=EmployeeQuickSearchBUS.Search(report.Rows.Select(row=>new Payroll {EmployeeId=row.EmployeeId,EmployeeName=row.EmployeeName}),quick_search??"",selected_employee_id??"").Select(item=>item.EmployeeId).ToHashSet(StringComparer.OrdinalIgnoreCase);
                rows=mode=="delete"?report.Rows:report.Rows.Where(row=>ids.Contains(row.EmployeeId)).ToList();
            }
            page_index=Math.Min(page_index,page_count);
            selected_row=!string.IsNullOrEmpty(selected_id)?rows.FirstOrDefault(row=>row.Id==selected_id):rows.FirstOrDefault(row=>row.EmployeeId==employee_id);
            if(search_mode && selected_row is {} selected)
            {
                var period=await payroll_service.CompanyPayroll.GetSavedAsync(selected.SalaryMonth,selected.SalaryYear);
                if(period.Rows.FirstOrDefault(row=>row.EmployeeId==selected.EmployeeId) is {} enriched)
                {
                    rows[rows.IndexOf(selected)]=enriched;
                    selected_row=enriched;
                }
            }
            if(mode=="edit" && selected_row?.Payroll is {} editing)
            {
                var snapshot=GetSnapshot("edit");
                if(snapshot is null || snapshot.Consumed || snapshot.Records.Count!=1 || snapshot.Records[0].Id!=editing.Id)
                {
                    draft_id=StoreSnapshot(new(Owner(),"edit",month,year,records:[editing]));
                    ModelState.Remove(nameof(draft_id));
                }
                if(Request.Method=="GET" || edit_input is null)
                    edit_input=new() {PositionAllowance=editing.PositionAllowance,Penalty=editing.Penalty,Status=editing.Status,
                        PenaltyReason=editing.PenaltyReason,PositionAllowanceReason=editing.PositionAllowanceReason};
            }
            data_loaded=true;return true;
        }
        catch(Exception error){ShowError(error);return false;}
    }

    private List<Payroll> FilterRecords(List<Payroll> all)
    {
        var found=PayrollSearchBUS.Search(new ArrayList(all),new PayrollSearchFilter
        {
            Keyword=filter.Keyword??"",EmployeeId=filter.EmployeeId??"",Status=filter.Status??"",
            Month=filter.Month,Year=filter.Year,Quarter=filter.Quarter,HasPenalty=filter.HasPenalty,
            PenaltyFrom=filter.PenaltyFrom,PenaltyTo=filter.PenaltyTo,NetSalaryFrom=filter.NetSalaryFrom,NetSalaryTo=filter.NetSalaryTo,
            PenaltyReason=filter.PenaltyReason switch {null or ""=>PenaltyReasonMatchMode.All,"multiple"=>PenaltyReasonMatchMode.MultipleReasons,"other"=>PenaltyReasonMatchMode.Other,_=>PenaltyReasonMatchMode.AccordingToRule},
            PenaltyRuleId=filter.PenaltyReason??"",Join=filter.Join=="or"?SalarySearchJoin.Any:SalarySearchJoin.All,Negate=filter.Negate
        });
        return EmployeeQuickSearchBUS.Search(found,quick_search??"",selected_employee_id??"");
    }

    private bool ValidateRequest()
    {
        mode=string.IsNullOrEmpty(mode)?"add":mode;
        period_type=string.IsNullOrEmpty(period_type)?"month":period_type;
        if(mode is not ("add" or "edit" or "delete" or "search"))ModelState.AddModelError(nameof(mode),"Chế độ không hợp lệ.");
        if(period_type is not ("month" or "quarter" or "year"))ModelState.AddModelError(nameof(period_type),"Loại bảng lương không hợp lệ.");
        if(filter.Join is not ("and" or "or"))ModelState.AddModelError("filter.Join","Cách khớp điều kiện không hợp lệ.");
        if(!database.IsConfigured)ModelState.AddModelError(string.Empty,"Chưa cấu hình kết nối SQL Server (HRM_CONNECTION_STRING).");
        return database.IsConfigured && ModelState.Where(item=>item.Key.Length>0 && !item.Key.StartsWith("edit_input.",StringComparison.OrdinalIgnoreCase)).All(item=>item.Value?.Errors.Count==0);
    }
    private bool ValidateCompanyMode(string expected)
    {
        if(mode!=expected)ModelState.AddModelError(nameof(mode),"Chọn đúng chế độ thao tác trước khi tiếp tục.");
        if(mode is "delete" or "edit" && period_type!="month")ModelState.AddModelError(nameof(period_type),"Sửa/xóa bảng lương theo tháng/năm.");
        return ValidateRequest();
    }
    private async Task<IActionResult> ReloadPageAsync(){await LoadPageAsync();return Page();}
    private string Owner()
    {
        string? owner=HttpContext.Session.GetString("payroll-owner");
        if(owner is null){owner=Guid.NewGuid().ToString("N");HttpContext.Session.SetString("payroll-owner",owner);}
        return owner;
    }
    private static string CacheKey(string token)=>"company-payroll:"+token;
    private string StoreSnapshot(PayrollSnapshot snapshot)
    {
        string token=Guid.NewGuid().ToString("N");cache.Set(CacheKey(token),snapshot,TimeSpan.FromMinutes(20));return token;
    }
    private PayrollSnapshot? GetSnapshot(string kind)=>!string.IsNullOrEmpty(draft_id)
        && cache.TryGetValue<PayrollSnapshot>(CacheKey(draft_id),out var snapshot)
        && snapshot is not null && snapshot.Owner==Owner() && snapshot.Kind==kind && snapshot.Month==month && snapshot.Year==year?snapshot:null;
    private CompanyPayrollReport ToReport(List<Payroll> records)=>new() {Month=month,Year=year,Rows=records.Select(ToRow).ToList()};
    private static CompanyPayrollRow ToRow(Payroll item)=>new()
    {
        Payroll=item,IsSaved=true,EmployeeId=item.EmployeeId,EmployeeName=item.EmployeeName,
        SalaryMonth=item.SalaryMonth,SalaryYear=item.SalaryYear,Note="Bảng lương đã lưu trong database."
    };
    private void ShowError(Exception error)
    {
        logger.LogError(error,"Không thể xử lý bảng lương web.");
        ModelState.AddModelError(string.Empty,error is ArgumentException or InvalidOperationException?error.Message:"Không thể tải dữ liệu SQL Server. Bấm Tải lại để thử lại.");
    }
    public Dictionary<string,string> GetPathValue(string? record_id=null,string? action_mode=null,bool clear_filter=false,string? employee=null,bool open_details=false,int? page=null)
    {
        string target=action_mode??mode??"add";
        var values=new Dictionary<string,string>
        {
            ["mode"]=target,["period_type"]=target is "delete" or "edit"?"month":period_type??"month",["month"]=month.ToString(),["year"]=year.ToString(),["quarter"]=quarter.ToString(),["page_index"]=(clear_filter?1:page??page_index).ToString(),
            ["draft_id"]=target==mode && !clear_filter?draft_id??"":"",["quick_search"]=clear_filter?"":quick_search??"",["selected_employee_id"]=clear_filter?"":selected_employee_id??"",
            ["selected_id"]=record_id??"",["employee_id"]=employee??"",["details"]=open_details.ToString().ToLowerInvariant()
        };
        if(!clear_filter)foreach(var property in typeof(PayrollPageFilter).GetProperties())
            if(property.GetValue(filter) is {} value)values["filter."+property.Name]=Convert.ToString(value,CultureInfo.InvariantCulture)??"";
        return values;
    }
    public static string NumberFormat(decimal? value)=>value?.ToString("N2",CultureInfo.GetCultureInfo("vi-VN"))??"";
}
