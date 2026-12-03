namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class Assignment
{
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Id { get; set; } = string.Empty;
    public string TaskId { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime? CompletedDate { get; set; }
    public decimal CompletionPercentage { get; set; }
    public decimal ContributionScore { get; set; }
    public string Status { get; set; } = "";
    public string Notes { get; set; } = "";

    // Các mã/tên này dùng để đồng bộ tra cứu và hiển thị, không ghi vào bảng.
    public string TaskName { get; set; } = "";
    public string EmployeeName { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string ProjectName { get; set; } = "";
}
