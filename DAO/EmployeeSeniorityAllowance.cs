namespace DAO;

public sealed record EmployeeSeniorityAllowance
{
    public string Id { get; init; } = string.Empty;
    public string EmployeeId { get; init; } = string.Empty;
    public string AllowanceRuleId { get; init; } = string.Empty;
    public string? ProjectId { get; init; }
    public decimal AllowanceAmount { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string PaymentStatus { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
    public string RuleName { get; init; } = string.Empty;
    public string ProjectName { get; init; } = string.Empty;
}
