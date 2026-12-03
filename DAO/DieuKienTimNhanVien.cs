namespace DAO;

// Lưu một điều kiện lọc nâng cao. ManHinhNhanVien.cs tạo điều kiện từ dữ liệu nhập,
// rồi NhanVienBUS.cs đọc và áp dụng điều kiện khi lọc danh sách nhân viên.
public sealed class DieuKienTimNhanVien
{
    [System.Text.Json.Serialization.JsonPropertyName("logicalOperator")]
    // Phép kết hợp với các điều kiện đã xét, gồm AND, OR và NOT. Mặc định là AND.
    public string ToanTuLogic { get; set; } = "AND";
    [System.Text.Json.Serialization.JsonPropertyName("fieldName")]

    // Tên thuộc tính nhân viên cần lọc. Mặc định là HoTen (họ tên đầy đủ).
    public string TenTruong { get; set; } = "HoTen";
    [System.Text.Json.Serialization.JsonPropertyName("comparisonOperator")]

    // Cách so sánh thuộc tính với giá trị nhập. LIKE mặc định tìm chuỗi có chứa giá trị đó.
    public string ToanTuSoSanh { get; set; } = "LIKE";
    [System.Text.Json.Serialization.JsonPropertyName("value")]

    // Giá trị người dùng nhập để so sánh. Chuỗi rỗng là giá trị ban đầu.
    public string GiaTri { get; set; } = string.Empty;
}
