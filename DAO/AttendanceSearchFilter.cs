namespace DAO;

public sealed record AttendanceSearchFilter
{
    public string Code { get; init; } = "";
    public string Employee { get; init; } = "";
    public DateTime? WorkFrom { get; init; }
    public DateTime? WorkTo { get; init; }
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
