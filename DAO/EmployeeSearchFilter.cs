namespace DAO;

// Bộ lọc màn hình, không phải cột bổ sung của bảng Employees.
public sealed record EmployeeSearchFilter
{
    public string Name { get; init; } = string.Empty;
    public string EmployeeId { get; init; } = string.Empty;
    public string DepartmentId { get; init; } = string.Empty;
    public string PositionId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal? SalaryFrom { get; init; }
    public decimal? SalaryTo { get; init; }
    public DateTime? HiredFrom { get; init; }
    public DateTime? HiredTo { get; init; }
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
