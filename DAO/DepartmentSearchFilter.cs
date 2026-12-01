namespace DAO;

// Dữ liệu bộ lọc giao diện, không thêm thuộc tính vào bảng Departments.
public sealed record DepartmentSearchFilter
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
