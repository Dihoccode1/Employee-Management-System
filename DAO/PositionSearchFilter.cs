namespace DAO;

// Bộ lọc Chức vụ dùng cho GUI/BUS; không thêm cột vào database.
public sealed record PositionSearchFilter
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal? AllowanceFrom { get; init; }
    public decimal? AllowanceTo { get; init; }
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
