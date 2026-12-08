namespace DAO;

public sealed record ProjectTaskSearchFilter
{
    public bool ExactMatch {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string ProjectId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectDetailId")]
    public string ProjectDetailId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("type")]
    public string Type { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("priority")]
    public string Priority { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("progressFrom")]
    public decimal? ProgressFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("progressTo")]
    public decimal? ProgressTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startFrom")]
    public DateTime? StartFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startTo")]
    public DateTime? StartTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
