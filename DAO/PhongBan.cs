namespace DAO;

/// <summary>Thông tin phòng ban theo ERD (một mã khóa chính duy nhất).</summary>
public sealed class PhongBan
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; set; } = string.Empty;
}
