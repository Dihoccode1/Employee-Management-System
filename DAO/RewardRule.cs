namespace DAO;

public sealed record RewardRule
{
    public string RewardKind { get; init; } = "MANUAL";
    public int? RewardMonth { get; init; }
    public int? RewardDay { get; init; }
    public bool RepeatAnnually { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("minimumWorkDays")]
    public decimal MinimumWorkDays { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("rewardConditions")]
    public string RewardCondition { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("rewardAmount")]
    public decimal RewardAmount { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("effectiveDate")]
    public DateTime EffectiveDate { get; init; }
}
