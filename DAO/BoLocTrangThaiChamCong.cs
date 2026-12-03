namespace DAO;

public sealed record BoLocTrangThaiChamCong
{
    public bool LuaChonChinhXac {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
