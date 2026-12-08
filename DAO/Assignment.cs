namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class Assignment
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("taskId")]
    public string TaskId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("assignedDate")]
    public DateTime AssignedDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime StartDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("deadline")]
    public DateTime Deadline { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completedDate")]
    public DateTime? CompletedDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completionPercentage")]
    public decimal CompletionPercentage { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("contributionScore")]
    public decimal ContributionScore { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("notes")]
    public string Notes { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("taskName")]

    // Các mã/tên này dùng để đồng bộ tra cứu và hiển thị, không ghi vào bảng.
    public string TaskName { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string EmployeeName { get; set; } = "";
    public string ProjectId { get; set; } = "";
    // Lấy từ công việc được phân công, không thêm cột vào bảng Assignments.
    [System.Text.Json.Serialization.JsonPropertyName("projectDetailId")]
    public string ProjectDetailId { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string ProjectName { get; set; } = "";
}
