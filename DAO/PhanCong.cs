namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class PhanCong
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("taskId")]
    public string CongViecMa { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("assignedDate")]
    public DateTime NgayPhanCong { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime NgayBatDau { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("deadline")]
    public DateTime HanHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completedDate")]
    public DateTime? NgayHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completionPercentage")]
    public decimal PhanTramHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("contributionScore")]
    public decimal DiemDongGop { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("notes")]
    public string GhiChu { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("taskName")]

    // Các mã/tên này dùng để đồng bộ tra cứu và hiển thị, không ghi vào bảng.
    public string TenCongViec { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string TenNhanVien { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string TenDuAn { get; set; } = "";
}
