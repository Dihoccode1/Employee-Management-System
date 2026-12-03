namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class CongViecDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectDetailId")]
    public string MaChiTietDuAn { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("type")]
    public string Loai { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("priority")]
    public string DoUuTien { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime NgayBatDau { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("deadline")]
    public DateTime HanHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completedDate")]
    public DateTime? NgayHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("estimatedHours")]
    public decimal GioDuKien { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completionPercentage")]
    public decimal PhanTramHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("notes")]
    public string GhiChu { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]

    // Các tên này chỉ dùng để hiển thị, không ghi vào bảng.
    public string TenDuAn { get; set; } = "";
}
