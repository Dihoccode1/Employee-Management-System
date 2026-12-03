namespace DAO;

public sealed record MonthlyAttendance
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("month")]
    public int Month { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Year { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("standardWorkDays")]
    public decimal StandardWorkDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("actualWorkDays")]
    public decimal ActualWorkDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("paidLeaveDays")]
    public decimal PaidLeaveDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("unpaidLeaveDays")]
    public decimal UnpaidLeaveDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("approvedLeaveDays")]
    public decimal ApprovedLeaveDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("unapprovedLeaveDays")]
    public decimal UnapprovedLeaveDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("overtimeHours")]
    public decimal OvertimeHours { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("payrollWorkDays")]
    public decimal PayrollWorkDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string EmployeeName { get; init; } = string.Empty;
}
