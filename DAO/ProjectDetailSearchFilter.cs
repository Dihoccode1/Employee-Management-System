namespace DAO;

public sealed record ProjectDetailSearchFilter
{
    public bool ExactMatch {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("progressFrom")]
    public decimal? ProgressFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("progressTo")]
    public decimal? ProgressTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceFrom")]
    public decimal? AllowanceFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceTo")]
    public decimal? AllowanceTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("bonusFrom")]
    public decimal? BonusFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("bonusTo")]
    public decimal? BonusTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
