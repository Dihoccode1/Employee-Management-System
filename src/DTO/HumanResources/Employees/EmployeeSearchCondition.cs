namespace DTO.HumanResources.Employees;

// Lưu một điều kiện lọc nâng cao. EmployeeForm.cs tạo điều kiện từ dữ liệu nhập,
// rồi EmployeeService.cs đọc và áp dụng điều kiện khi lọc danh sách nhân viên.
public sealed class EmployeeSearchCondition
{
    // Phép kết hợp với các điều kiện đã xét, gồm AND, OR và NOT. Mặc định là AND.
    public string LogicalOperator { get; set; } = "AND";

    // Tên thuộc tính nhân viên cần lọc. Mặc định là FullName (họ tên đầy đủ).
    public string FieldName { get; set; } = "FullName";

    // Cách so sánh thuộc tính với giá trị nhập. LIKE mặc định tìm chuỗi có chứa giá trị đó.
    public string ComparisonOperator { get; set; } = "LIKE";

    // Giá trị người dùng nhập để so sánh. Chuỗi rỗng là giá trị ban đầu.
    public string Value { get; set; } = string.Empty;
}
