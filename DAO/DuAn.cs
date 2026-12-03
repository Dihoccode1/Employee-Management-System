namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class DuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime NgayBatDau { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("endDate")]
    public DateTime? NgayKetThuc { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("deadline")]
    public DateTime HanHoanThanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("budget")]
    public decimal NganSach { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string MaPhongBan { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("managerId")]
    public string QuanLyMa { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("departmentName")]

    // Các mã/tên này dùng để đồng bộ tra cứu và hiển thị, không ghi trực tiếp vào bảng Projects.
    public string TenPhongBan { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("managerName")]
    public string TenQuanLy { get; set; } = "";
}
