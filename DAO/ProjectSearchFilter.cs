namespace DAO;

// Dữ liệu bộ lọc từ GUI; BUS chịu trách nhiệm ghép AND/OR/NOT.
public sealed record ProjectSearchFilter
{
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string Status { get; init; } = "";
    public string DepartmentId { get; init; } = "";
    public string ManagerId { get; init; } = "";
    public string Description { get; init; } = "";
    public decimal? BudgetFrom { get; init; }
    public decimal? BudgetTo { get; init; }
    public DateTime? StartFrom { get; init; }
    public DateTime? StartTo { get; init; }
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
