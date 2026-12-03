namespace DAO;

// Bộ lọc màn hình, không phải cột bổ sung của bảng DanhSachNhanVien.
public sealed record EmployeeSearchFilter
{
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string DepartmentId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("positionId")]
    public string PositionId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("salaryFrom")]
    public decimal? SalaryFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("salaryTo")]
    public decimal? SalaryTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("hiredFrom")]
    public DateTime? HiredFrom { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("hiredTo")]
    public DateTime? HiredTo { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("matchAny")]
    public bool MatchAny { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("excludeMatches")]
    public bool ExcludeMatches { get; init; }
}
