namespace DAO;

// Bộ lọc Chức vụ dùng cho GUI/BUS; không thêm cột vào cơ sở dữ liệu.
public sealed record BoLocChucVu
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceFrom")]
    public decimal? PhuCapTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceTo")]
    public decimal? PhuCapDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
