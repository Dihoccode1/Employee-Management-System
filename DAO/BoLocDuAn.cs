namespace DAO;

// Dữ liệu bộ lọc từ GUI; BUS chịu trách nhiệm ghép AND/OR/NOT.
public sealed record BoLocDuAn
{
    public bool LuaChonChinhXac {get;init;}
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string MaPhongBan { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("managerId")]
    public string QuanLyMa { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; init; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("budgetFrom")]
    public decimal? NganSachTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("budgetTo")]
    public decimal? NganSachDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startFrom")]
    public DateTime? BatDauTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startTo")]
    public DateTime? BatDauDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
