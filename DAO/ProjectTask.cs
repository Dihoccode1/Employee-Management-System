namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class ProjectTask
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectDetailId")]
    public string ProjectDetailId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("type")]
    public string Type { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("priority")]
    public string Priority { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime StartDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("deadline")]
    public DateTime Deadline { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completedDate")]
    public DateTime? CompletedDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("estimatedHours")]
    public decimal EstimatedHours { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("completionPercentage")]
    public decimal CompletionPercentage { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("notes")]
    public string Notes { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]

    // Mã và tên dự án chỉ dùng để hiển thị, không ghi vào bảng.
    public string ProjectId { get; set; } = "";
    public string ProjectName { get; set; } = "";
}
