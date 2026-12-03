namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class ChiTietDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string MaDuAn { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("completionPercentage")]
    public decimal PhanTramHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("allowance")]
    public decimal PhuCap { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonus")]
    public decimal Thuong { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]

    // Các tên này chỉ dùng để hiển thị, không ghi vào bảng.
    public string TenDuAn { get; set; } = "";
}
