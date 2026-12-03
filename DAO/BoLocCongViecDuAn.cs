namespace DAO;

public sealed record BoLocCongViecDuAn
{
    public bool LuaChonChinhXac {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectDetailId")]
    public string MaChiTietDuAn { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("type")]
    public string Loai { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("priority")]
    public string DoUuTien { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("progressFrom")]
    public decimal? TienDoTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("progressTo")]
    public decimal? TienDoDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startFrom")]
    public DateTime? BatDauTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startTo")]
    public DateTime? BatDauDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
