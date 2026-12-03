namespace DAO;

public sealed record EmployeeAllowance
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceRuleId")]
    public string AllowanceRuleId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string? ProjectId { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceAmount")]
    public decimal AllowanceAmount { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime StartDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("endDate")]
    public DateTime? EndDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("paymentStatus")]
    public string PaymentStatus { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string EmployeeName { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("ruleName")]
    public string RuleName { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string ProjectName { get; init; } = string.Empty;
}
