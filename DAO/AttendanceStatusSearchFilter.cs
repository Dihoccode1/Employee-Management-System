namespace DAO;

public sealed record AttendanceStatusSearchFilter
{
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
