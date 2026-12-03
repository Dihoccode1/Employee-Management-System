namespace DAO;

// Bộ lọc Chức vụ dùng cho GUI/BUS; không thêm cột vào cơ sở dữ liệu.
public sealed record PositionSearchFilter
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceFrom")]
    public decimal? AllowanceFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceTo")]
    public decimal? AllowanceTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
