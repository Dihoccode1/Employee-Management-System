namespace DAO;

public sealed record SeniorityAllowanceRule
{
    public int? MinimumTenureMonths { get; init; }
    public bool IsProjectAllowance { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("minimumWorkDays")]
    public decimal MinimumWorkDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("eligibilityConditions")]
    public string EligibilityCondition { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceAmount")]
    public decimal AllowanceAmount { get; init; }
}
