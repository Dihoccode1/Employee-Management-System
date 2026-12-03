namespace DAO;

public sealed class ChamCong
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("attendanceStatusId")]
    public string MaTrangThaiChamCong { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("workDate")]
    public DateTime NgayLamViec { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("checkIn")]
    public TimeSpan GioVao { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("checkOut")]
    public TimeSpan GioRa { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("attendanceStatus")]
    public string ChamCongTrangThai { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]

    // Hai giá trị từ bảng DanhSachNhanVien dùng để hiển thị và tìm kiếm.
    public string TenNhanVien { get; init; } = string.Empty;
}
