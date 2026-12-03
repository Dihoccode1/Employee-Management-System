namespace DAO;

// Dữ liệu bộ lọc từ GUI; BUS chịu trách nhiệm ghép AND/OR/NOT.
public sealed record ProjectSearchFilter
{
    public bool ExactMatch {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string DepartmentId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("managerId")]
    public string ManagerId { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("budgetFrom")]
    public decimal? BudgetFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("budgetTo")]
    public decimal? BudgetTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startFrom")]
    public DateTime? StartFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startTo")]
    public DateTime? StartTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
