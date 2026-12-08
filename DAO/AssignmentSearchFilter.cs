namespace DAO;

public sealed record AssignmentSearchFilter
{
    public bool ExactMatch {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string ProjectId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectDetailId")]
    public string ProjectDetailId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("taskId")]
    public string TaskId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("progressFrom")]
    public decimal? ProgressFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("progressTo")]
    public decimal? ProgressTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("scoreFrom")]
    public decimal? ScoreFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("scoreTo")]
    public decimal? ScoreTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("assignedFrom")]
    public DateTime? AssignedFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("assignedTo")]
    public DateTime? AssignedTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
