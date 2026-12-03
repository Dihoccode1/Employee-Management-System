namespace DAO;

// Dữ liệu bộ lọc giao diện, không thêm thuộc tính vào bảng Departments.
public sealed record BoLocPhongBan
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
