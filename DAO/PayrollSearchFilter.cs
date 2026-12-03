namespace DAO;

public enum PenaltyReasonMatchMode { All, AccordingToRule, MultipleReasons, Other }

// Bộ lọc giao diện; không thêm cột hoặc thay đổi dữ liệu lương trong DB.
public sealed record PayrollSearchFilter
{
    public string Keyword { get; init; } = "";
    public string EmployeeId { get; init; } = "";
    public string Status { get; init; } = "";
    public PenaltyReasonMatchMode PenaltyReason { get; init; } = PenaltyReasonMatchMode.All;
    public string PenaltyRuleId { get; init; } = "";
    public int? Month { get; init; }
    public int? Year { get; init; }
    public int? Quarter { get; init; }
    public bool? HasPenalty { get; init; }
    public decimal? PenaltyFrom { get; init; }
    public decimal? PenaltyTo { get; init; }
    public decimal? NetSalaryFrom { get; init; }
    public decimal? NetSalaryTo { get; init; }
    public SalarySearchJoin Join { get; init; } = SalarySearchJoin.All;
    public bool Negate { get; init; }
}
