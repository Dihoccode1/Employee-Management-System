namespace DAO;

public sealed record EmployeeReward
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("rewardRuleId")]
    public string RewardRuleId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string? ProjectId { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("rewardDate")]
    public DateTime RewardDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("rewardAmount")]
    public decimal RewardAmount { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("paymentStatus")]
    public string PaymentStatus { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string EmployeeName { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("ruleName")]
    public string RuleName { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string ProjectName { get; init; } = string.Empty;
}
