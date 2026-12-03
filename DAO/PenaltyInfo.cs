namespace DAO;

// Một khoản phạt của nhân viên trong một kỳ lương; dùng lại khóa bảng lương đang có.
public sealed record PenaltyInfo
{
    public string Id { get; init; } = "";
    public string EmployeeId { get; init; } = "";
    public string EmployeeName { get; init; } = "";
    public int Month { get; init; }
    public int Year { get; init; }
    public string? PenaltyRuleId { get; init; }
    public string RuleName { get; init; } = "";
    public decimal PenaltyAmount { get; init; }
    public string Reason { get; init; } = "";
    public decimal NetSalary { get; init; }
    public string Status { get; init; } = "";
}
