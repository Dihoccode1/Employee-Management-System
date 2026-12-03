namespace DAO;

public sealed record Payroll
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceId")]
    public string? AllowanceId { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("monthlyAttendanceId")]
    public string MonthlyAttendanceId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("salaryMonth")]
    public int SalaryMonth { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("salaryYear")]
    public int SalaryYear { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("salaryQuarter")]
    public int SalaryQuarter { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("workDays")]
    public decimal WorkDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("holidayBonus")]
    public decimal HolidayBonus { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("projectBonus")]
    public decimal ProjectBonus { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("positionAllowance")]
    public decimal PositionAllowance { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("seniorityAllowance")]
    public decimal SeniorityAllowance { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("projectAllowance")]
    public decimal ProjectAllowance { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("penalty")]
    public decimal Penalty { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("penaltyRuleId")]
    public string? PenaltyRuleId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public PenaltyRule? PenaltyRule { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("penaltyReason")]
    public string PenaltyReason { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("positionAllowanceReason")]
    public string PositionAllowanceReason { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonIgnore]
    public PayrollSourceDetails? SourceDetails { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("baseSalary")]
    public decimal BaseSalary { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("netSalary")]
    public decimal NetSalary { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string EmployeeName { get; init; } = string.Empty;
}
