namespace DAO;

// Bộ lọc màn hình, không phải cột bổ sung của bảng DanhSachNhanVien.
public sealed record BoLocNhanVien
{
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string MaPhongBan { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("positionId")]
    public string MaChucVu { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("salaryFrom")]
    public decimal? LuongTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("salaryTo")]
    public decimal? LuongDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("hiredFrom")]
    public DateTime? VaoLamTu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("hiredTo")]
    public DateTime? VaoLamDen { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool KhopBatKy { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool LoaiTruKetQuaKhop { get; init; }
}
