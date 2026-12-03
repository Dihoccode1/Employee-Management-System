namespace DAO;

// Dữ liệu bộ lọc giao diện, không thêm thuộc tính vào bảng Departments.
public sealed record DepartmentSearchFilter
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
