namespace DAO;

public sealed record BoLocChamCong
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("employee")]
    public string NhanVien { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("workFrom")]
    public DateTime? LamViecTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("workTo")]
    public DateTime? LamViecDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
