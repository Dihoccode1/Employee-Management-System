using System.ComponentModel.DataAnnotations;

namespace Web.Models;

// Chỉ nhận những ô được phép nhập; các khoản lương tự tính luôn lấy từ BUS.
public sealed class PayrollFormInput
{
    [Required(ErrorMessage = "Hãy chọn chấm công tháng."), StringLength(25)]
    [RegularExpression(@"^CCT[0-9]+$", ErrorMessage = "Mã chấm công tháng không hợp lệ.")]
    public string MonthlyAttendanceId { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Phụ cấp chức vụ phải là số tiền không âm hợp lệ.")]
    public decimal PositionAllowance { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Tiền phạt phải là số tiền không âm hợp lệ.")]
    public decimal Penalty { get; set; }
    [StringLength(25), RegularExpression(@"^QDP[0-9]+$")]
    public string? PenaltyRuleId { get; set; }
    [StringLength(500), DisplayFormat(ConvertEmptyStringToNull = false)]
    public string PenaltyReason { get; set; } = "";
    [StringLength(500), DisplayFormat(ConvertEmptyStringToNull = false)]
    public string PositionAllowanceReason { get; set; } = "";

    [Required(ErrorMessage = "Hãy nhập trạng thái."), StringLength(50, ErrorMessage = "Trạng thái tối đa 50 ký tự.")]
    public string Status { get; set; } = "Chờ chi trả";
}

public sealed class PayrollEditInput
{
    [Range(typeof(decimal),"0","9999999999999999.99",ErrorMessage="Phụ cấp chức vụ phải là số tiền không âm.")]
    public decimal PositionAllowance { get; set; }
    [Range(typeof(decimal),"0","9999999999999999.99",ErrorMessage="Tiền phạt phải là số tiền không âm.")]
    public decimal Penalty { get; set; }
    [Required(ErrorMessage="Hãy chọn trạng thái."),StringLength(50)]
    public string Status { get; set; }="Chờ chi trả";
    [StringLength(500),DisplayFormat(ConvertEmptyStringToNull=false)]
    public string PenaltyReason { get; set; }="";
    [StringLength(500),DisplayFormat(ConvertEmptyStringToNull=false)]
    public string PositionAllowanceReason { get; set; }="";
}

// Dữ liệu tìm kiếm trên URL; GET cho phép tải lại hoặc gửi liên kết có bộ lọc.
public sealed class PayrollPageFilter
{
    [StringLength(25)] public string? EmployeeId { get; set; }
    [StringLength(50)] public string? Status { get; set; }
    [Range(1, 12)] public int? Month { get; set; }
    [Range(1753, 9999)] public int? Year { get; set; }
    [Range(1, 4)] public int? Quarter { get; set; }
    public bool? HasPenalty { get; set; }
    [StringLength(25)] public string? PenaltyReason { get; set; }
    public decimal? PenaltyFrom { get; set; }
    public decimal? PenaltyTo { get; set; }
    public decimal? NetSalaryFrom { get; set; }
    public decimal? NetSalaryTo { get; set; }
    [StringLength(200, ErrorMessage = "Từ khóa tối đa 200 ký tự.")]
    public string? Keyword { get; set; }
    public bool UseAmount { get; set; }
    public string Join { get; set; } = "and";
    public string Comparison { get; set; } = "eq";

    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Mức lương lọc phải là số tiền không âm hợp lệ.")]
    public decimal? Amount { get; set; }
    public bool Negate { get; set; }
}
