namespace DAO;

// Model chỉ mang dữ liệu giữa GUI, BUS và DAO.
public sealed class ProjectDetail
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string ProjectId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("completionPercentage")]
    public decimal CompletionPercentage { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("allowance")]
    public decimal Allowance { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonus")]
    public decimal Bonus { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]

    // Các tên này chỉ dùng để hiển thị, không ghi vào bảng.
    public string ProjectName { get; set; } = "";
}
