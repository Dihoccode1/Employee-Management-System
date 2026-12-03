namespace DAO;

public sealed record AttendanceStatusSearchFilter
{
    public bool ExactMatch {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
