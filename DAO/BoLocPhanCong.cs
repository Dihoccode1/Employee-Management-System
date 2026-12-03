namespace DAO;

public sealed record BoLocPhanCong
{
    public bool LuaChonChinhXac {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("taskId")]
    public string CongViecMa { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("progressFrom")]
    public decimal? TienDoTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("progressTo")]
    public decimal? TienDoDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("scoreFrom")]
    public decimal? DiemTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("scoreTo")]
    public decimal? DiemDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("assignedFrom")]
    public DateTime? DuocGiaoTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("assignedTo")]
    public DateTime? DuocGiaoDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
