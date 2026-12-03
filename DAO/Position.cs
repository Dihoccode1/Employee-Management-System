namespace DAO;

/// <summary>Thông tin chức vụ theo ERD (bao gồm mô tả và mức phụ cấp chức vụ).</summary>
public sealed class Position
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceAmount")]
    public decimal AllowanceAmount { get; set; }
}
