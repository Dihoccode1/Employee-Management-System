using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BUS;
using DAO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Configuration;
using Web.Models;

namespace Web.Pages;

// Lớp giao diện Web: nhận GET/POST rồi gọi BUS; không viết SQL hoặc công thức lương ở đây.
public sealed class PayrollModel(
    PayrollBUS payroll_service,
    DatabaseSettings database,
    ILogger<PayrollModel> logger) : PageModel
{
    private static readonly CultureInfo display_culture = CultureInfo.GetCultureInfo("vi-VN");

    // Razor tự liên kết các ô ten="du_lieu_nhap.…" khi người dùng gửi màn hình POST.
    [BindProperty]
    public PayrollFormInput input { get; set; } = new();

    // Bộ lọc và mã lựa chọn được giữ trên URL để chọn dòng và tải lại trang.
    [BindProperty(SupportsGet = true)]
    public PayrollPageFilter filter { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? selected_id { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool show_search { get; set; }

    // Bốn chế độ giao diện giống ung_dung; thay đổi bằng GET, không thay đổi dữ liệu SQL.
    [BindProperty(SupportsGet = true)]
    public string? mode { get; set; } = "add";

    // Tìm nhanh độc lập với các điều kiện nâng cao, giống ô Tìm nhanh trong WinForms.
    [BindProperty(SupportsGet = true), StringLength(200, ErrorMessage = "Từ khóa tối đa 200 ký tự.")]
    public string? quick_search { get; set; }

    public List<Payroll> payrolls { get; private set; } = [];
    public List<MonthlyAttendance> monthly_attendance_records { get; private set; } = [];
    public List<PenaltyRule> penalty_rules { get; private set; } = [];
    public Payroll? selected_record { get; private set; }
    public Payroll? result { get; private set; }
    public bool data_loaded { get; private set; }
    public bool confirm_delete { get; private set; }
    public int total_count { get; private set; }
    public string? message { get; private set; }
    public string next_id { get; private set; } = string.Empty;
    public string id => mode == "add" ? next_id : selected_record?.Id ?? string.Empty;
    public bool search_mode => mode == "search";
    public bool can_edit => data_loaded && (mode == "add" || mode == "edit" && selected_record is not null);
    public bool can_save => can_edit && monthly_attendance_records.Count > 0;
    public string save_button_label => mode switch
    {
        "edit" => "Lưu thay đổi",
        "delete" => "Xác nhận xóa",
        _ => "Lưu bảng lương mới"
    };
    public string record_label => mode switch
    {
        "edit" => selected_record is null ? "Sửa: chọn bảng lương trong bảng bên dưới" : $"Sửa bảng lương [{selected_record.Id}]",
        "delete" => selected_record is null ? "Xóa: chọn bảng lương trong bảng bên dưới" : $"Xóa bảng lương [{selected_record.Id}]",
        "search" => "Tìm kiếm bảng lương",
        _ => "Thêm bảng lương mới"
    };

    // GET chỉ tải dữ liệu và hiển thị lựa chọn; không thay đổi cơ sở dữ liệu.
    public async Task OnGetAsync()
    {
        if (await LoadPageDataAsync())
            ShowSelectedRecord();
    }

    // Tính thử bằng đúng BangLuongBUS mà WinForms đang sử dụng; chưa lưu vào SQL Server.
    public async Task<IActionResult> OnPostPreviewAsync()
    {
        if (!await LoadPageDataAsync() || !ModelState.IsValid || !ValidateModeInput())
            return Page();

        try
        {
            result = await payroll_service.CalculatePayrollAsync(input.MonthlyAttendanceId,
                input.PositionAllowance, input.Penalty, input.Status, input.PenaltyReason, input.PositionAllowanceReason, input.PenaltyRuleId);
            message = "Đã tính lương. Kết quả chưa được lưu.";
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
        return Page();
    }

    // Lưu luôn tính lại trong BUS, bỏ qua mọi giá trị lương tự tính giả mạo từ trình duyệt.
    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!await LoadPageDataAsync() || !ModelState.IsValid || !ValidateModeInput())
            return Page();

        try
        {
            string saved_id = mode == "add"
                ? await payroll_service.AddAsync(input.MonthlyAttendanceId, input.PositionAllowance, input.Penalty, input.Status, input.PenaltyReason, input.PositionAllowanceReason, input.PenaltyRuleId)
                : await payroll_service.UpdateAsync(selected_id ?? string.Empty,
                    input.MonthlyAttendanceId, input.PositionAllowance, input.Penalty, input.Status, input.PenaltyReason, input.PositionAllowanceReason, input.PenaltyRuleId);
            TempData["SuccessMessage"] = $"Đã lưu bảng lương mã {saved_id}.";
            // POST/Redirect/GET: F5 sau khi lưu chỉ tải lại GET, tránh gửi lại lệnh thêm.
            return RedirectToPage("/BangLuong", mode == "add" ? GetPathValue() : GetPathValue(saved_id));
        }
        catch (Exception exception)
        {
            ShowError(exception);
            return Page();
        }
    }

    // Bước đầu chỉ hiện xác nhận xóa; những ô nhập chưa hoàn thành không cản việc chọn xóa.
    public async Task<IActionResult> OnPostConfirmDeleteAsync()
    {
        IgnoreEditorValidation();
        if (await LoadPageDataAsync() && ValidateDeleteMode())
        {
            ShowSelectedRecord();
            confirm_delete = true;
        }
        return Page();
    }

    // Chỉ màn hình xác nhận POST có token chống giả mạo mới gọi nghiệp vụ xóa thực tế.
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        IgnoreEditorValidation();
        if (!await LoadPageDataAsync() || !ModelState.IsValid || !ValidateDeleteMode())
            return Page();

        try
        {
            string deleting_id = selected_record!.Id;
            await payroll_service.DeleteAsync(deleting_id);
            TempData["SuccessMessage"] = $"Đã xóa bảng lương mã {deleting_id}.";
            return RedirectToPage("/BangLuong", GetPathValue());
        }
        catch (Exception exception)
        {
            ShowError(exception);
            ShowSelectedRecord();
            return Page();
        }
    }

    // Nạp qua BUS; luôn tra lựa chọn từ toàn bộ danh sách trước khi áp dụng bộ lọc.
    private async Task<bool> LoadPageDataAsync()
    {
        NormalizeMode();
        if (!database.IsConfigured)
        {
            ModelState.AddModelError(string.Empty, "Chưa cấu hình kết nối SQL Server. Hãy thiết lập HRM_CONNECTION_STRING.");
            return false;
        }
        try
        {
            var all_records = await payroll_service.GetAllAsync();
            monthly_attendance_records = await payroll_service.GetMonthlyAttendanceAsync();
            penalty_rules = await payroll_service.GetPenaltyRulesAsync();
            // Chỉ xem mã tiếp theo; SQL Server vẫn tự sinh mã thực tế khi INSERT.
            if (mode == "add") next_id = await payroll_service.GetNextIdPreviewAsync();
            total_count = all_records.Count;
            selected_record = all_records.FirstOrDefault(record => record.Id == selected_id);
            payrolls = FilterRecords(all_records);
            data_loaded = true;
            return true;
        }
        catch (Exception exception)
        {
            ShowError(exception);
            return false;
        }
    }

    // Giữ ô nhập hợp lệ khi mở lại bản ghi; chỉ gọi khi muốn hiển thị dữ liệu đã lưu.
    private void ShowSelectedRecord()
    {
        if (mode is "add" or "search" || !ValidateSelection() || selected_record is null)
            return;
        input = new PayrollFormInput
        {
            MonthlyAttendanceId = selected_record.MonthlyAttendanceId,
            PositionAllowance = selected_record.PositionAllowance,
            Penalty = selected_record.Penalty,
            PenaltyRuleId = selected_record.PenaltyRuleId,
            PenaltyReason = selected_record.PenaltyReason,
            PositionAllowanceReason = selected_record.PositionAllowanceReason,
            Status = selected_record.Status
        };
        result = selected_record;
    }

    // Không cho một mã đã bị người khác xóa chuyển thành thao tác thêm mới ngoài ý muốn.
    private bool ValidateSelection(bool existing_request = false)
    {
        if (selected_record is not null || (!existing_request && string.IsNullOrEmpty(selected_id)))
            return true;
        ModelState.AddModelError(string.Empty, "Bảng lương đã chọn không còn tồn tại. Hãy tải lại hoặc chọn Thêm mới.");
        return false;
    }

    // Giữ tương thích liên kết cũ chưa có mode; chỉ chấp nhận bốn chế độ đã định nghĩa.
    private void NormalizeMode()
    {
        bool has_mode = Request.Query.ContainsKey(nameof(mode))
            || Request.HasFormContentType && Request.Form.ContainsKey(nameof(mode));
        if (!has_mode)
            mode = show_search ? "search" : string.IsNullOrEmpty(selected_id) ? "add" : "edit";
        if (mode is not ("add" or "edit" or "delete" or "search"))
        {
            ModelState.AddModelError(nameof(mode), "Chế độ thao tác không hợp lệ.");
            mode = "add";
        }
        show_search = search_mode;
    }

    // Tách Thêm/Sửa khỏi Xóa/Tìm kiếm cả ở server, tránh nút ẩn vẫn gửi lệnh lưu được.
    private bool ValidateModeInput()
    {
        if (mode == "add" && string.IsNullOrEmpty(selected_id)) return true;
        if (mode == "edit") return ValidateSelection(existing_request: true);
        ModelState.AddModelError(string.Empty, "Hãy chọn chế độ Thêm hoặc Sửa để lưu hoặc tính lương.");
        return false;
    }

    private bool ValidateDeleteMode()
    {
        if (mode == "delete") return ValidateSelection(existing_request: true);
        ModelState.AddModelError(string.Empty, "Hãy chọn chế độ Xóa và chọn bảng lương cần xóa.");
        return false;
    }

    // Chuyển lựa chọn trên màn hình sang bộ lọc BUS dùng chung với WinForms, tìm trên ArrayList.
    private List<Payroll> FilterRecords(List<Payroll> all_records)
    {
        // Giữ danh sách khi số tiền/từ khóa liên kết không hợp lệ; validation tổng hợp giải thích lỗi.
        if (ModelState.Any(item => item.Key.StartsWith("filter.", StringComparison.OrdinalIgnoreCase)
            && item.Value?.Errors.Count > 0))
            return all_records;
        var search_filter = new SalarySearchFilter(filter.Keyword ?? string.Empty,
            filter.Join switch
            {
                "and" => SalarySearchJoin.All,
                "or" => SalarySearchJoin.Any,
                _ => throw new ArgumentException("Hãy chọn AND hoặc OR.")
            }, filter.Negate,
            filter.Comparison switch
            {
                "eq" => SalarySearchOperator.Grid,
                "ne" => SalarySearchOperator.NotEqual,
                "gt" => SalarySearchOperator.GreaterThan,
                "ge" => SalarySearchOperator.GreaterOrEqual,
                "lt" => SalarySearchOperator.LessThan,
                "le" => SalarySearchOperator.LessOrEqual,
                _ => throw new ArgumentException("Toán tử so sánh không hợp lệ.")
            }, filter.UseAmount ? filter.Amount : null);
        // BUS so sánh decimal và ghép AND/OR/NOT; PageModel chỉ cung cấp các trường hiển thị.
        string SearchText(Payroll record) => $"{record.Id} {record.EmployeeName} {record.SalaryMonth:00}/{record.SalaryYear} {record.Status}";
        var filtered = SalarySearch.Search<Payroll>(new ArrayList(all_records), search_filter, SearchText, record => record.NetSalary);
        var quick_filter = new SalarySearchFilter(quick_search ?? string.Empty, SalarySearchJoin.All,
            false, SalarySearchOperator.Grid, null);
        return SalarySearch.Search<Payroll>(new ArrayList(filtered), quick_filter, SearchText, record => record.NetSalary);
    }

    // Các handler xóa chỉ cần mã bản ghi, không yêu cầu ô chấm công/tiền của màn hình sửa.
    private void IgnoreEditorValidation()
    {
        // Khi POST không có nhóm du_lieu_nhap, model binder có thể dùng tên trường không kèm tiền tố.
        string[] input_keys = [nameof(input), nameof(PayrollFormInput.MonthlyAttendanceId),
            nameof(PayrollFormInput.PositionAllowance), nameof(PayrollFormInput.Penalty), nameof(PayrollFormInput.Status),
            nameof(PayrollFormInput.PenaltyRuleId)];
        foreach (string key in ModelState.Keys.Where(key => key.StartsWith("input.", StringComparison.OrdinalIgnoreCase)
            || input_keys.Contains(key, StringComparer.OrdinalIgnoreCase)).ToArray())
            ModelState.Remove(key);
    }

    // Lỗi nghiệp vụ hiển thị cho người dùng; lỗi kết nối/kỹ thuật được ghi log phía server.
    private void ShowError(Exception exception)
    {
        logger.LogError(exception, "Không thể thực hiện thao tác bảng lương.");
        string error = exception is ArgumentException or InvalidOperationException
            ? exception.Message : "Không thể truy cập dữ liệu. Hãy kiểm tra kết nối SQL Server và thử lại.";
        ModelState.AddModelError(string.Empty, error);
    }

    // Tái sử dụng bộ lọc khi chọn dòng, tính lương, xác nhận xóa và chuyển hướng sau khi lưu.
    public Dictionary<string, string> GetPathValue(string? record_id = null, string? action_mode = null, bool clear_filter = false) => new()
    {
        ["selected_id"] = record_id ?? string.Empty,
        ["mode"] = action_mode ?? mode ?? "add",
        ["quick_search"] = clear_filter ? string.Empty : quick_search ?? string.Empty,
        ["filter.Keyword"] = clear_filter ? string.Empty : filter.Keyword ?? string.Empty,
        ["filter.UseAmount"] = (!clear_filter && filter.UseAmount).ToString().ToLowerInvariant(),
        ["filter.Join"] = clear_filter ? "and" : filter.Join,
        ["filter.Comparison"] = clear_filter ? "eq" : filter.Comparison,
        ["filter.Amount"] = clear_filter ? string.Empty : filter.Amount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
        ["filter.Negate"] = (!clear_filter && filter.Negate).ToString().ToLowerInvariant()
    };

    // Chỉ định dạng tiếng Việt khi hiển thị; giá trị nhập so vẫn dùng dấu chấm thập phân.
    public static string NumberFormat(decimal? value) => value?.ToString("N2", display_culture) ?? string.Empty;
}
