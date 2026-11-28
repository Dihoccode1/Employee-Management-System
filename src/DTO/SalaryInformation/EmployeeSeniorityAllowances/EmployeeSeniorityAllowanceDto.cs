namespace DTO.SalaryInformation.EmployeeSeniorityAllowances;

// Mang dữ liệu phụ cấp thâm niên của nhân viên giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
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
