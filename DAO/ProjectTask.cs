namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class ProjectTask
{
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Id { get; set; } = string.Empty;
    public string ProjectDetailId { get; set; } = string.Empty;
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "";
    public string Priority { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime? CompletedDate { get; set; }
    public decimal EstimatedHours { get; set; }
    public decimal CompletionPercentage { get; set; }
    public string Status { get; set; } = "";
    public string Notes { get; set; } = "";

    // Mã và tên dự án chỉ dùng để hiển thị, không ghi vào bảng.
    public string ProjectId { get; set; } = "";
    public string ProjectName { get; set; } = "";
}
