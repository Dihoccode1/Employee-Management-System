namespace DTO.SalaryInformation.EmployeeSeniorityAllowances;

public sealed record EmployeeSeniorityAllowanceDto
{
    public int Id { get; init; }
    public int EmployeeId { get; init; }
    public int AllowanceRuleId { get; init; }
    public int? ProjectId { get; init; }
    public decimal AllowanceAmount { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string PaymentStatus { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
    public string RuleName { get; init; } = string.Empty;
    public string ProjectName { get; init; } = string.Empty;
}
