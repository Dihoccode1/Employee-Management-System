namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class Project
{
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime Deadline { get; set; }
    public string Description { get; set; } = "";
    public decimal Budget { get; set; }
    public string DepartmentId { get; set; } = string.Empty;
    public string ManagerId { get; set; } = string.Empty;
    public string Status { get; set; } = "";

    // Các mã/tên này dùng để đồng bộ tra cứu và hiển thị, không ghi trực tiếp vào bảng Projects.
    public string DepartmentName { get; set; } = "";
    public string ManagerName { get; set; } = "";
}
