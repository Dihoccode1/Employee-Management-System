namespace DAO;

public sealed record AttendanceSearchFilter
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("employee")]
    public string Employee { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("workFrom")]
    public DateTime? WorkFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("workTo")]
    public DateTime? WorkTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
