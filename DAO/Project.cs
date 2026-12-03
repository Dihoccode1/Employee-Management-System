namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class Project
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime StartDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("endDate")]
    public DateTime? EndDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("deadline")]
    public DateTime Deadline { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("budget")]
    public decimal Budget { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string DepartmentId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("managerId")]
    public string ManagerId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("departmentName")]

    // Các mã/tên này dùng để đồng bộ tra cứu và hiển thị, không ghi trực tiếp vào bảng Projects.
    public string DepartmentName { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("managerName")]
    public string ManagerName { get; set; } = "";
}
