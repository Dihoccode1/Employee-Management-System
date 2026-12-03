namespace DAO;

public sealed record BoLocChiTietDuAn
{
    public bool LuaChonChinhXac {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("progressFrom")]
    public decimal? TienDoTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("progressTo")]
    public decimal? TienDoDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceFrom")]
    public decimal? PhuCapTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceTo")]
    public decimal? PhuCapDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("bonusFrom")]
    public decimal? ThuongTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("bonusTo")]
    public decimal? ThuongDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
