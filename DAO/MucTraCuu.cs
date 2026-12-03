namespace DAO;

// Dữ liệu nhỏ dùng cho ô chọn phòng ban và nhân viên.
public sealed class MucTraCuu
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; set; } = "";
}
