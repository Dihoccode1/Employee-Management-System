namespace DAO;

// Dữ liệu nhỏ dùng cho ô chọn phòng ban và nhân viên.
public sealed class LookupItem
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; set; } = "";
}
