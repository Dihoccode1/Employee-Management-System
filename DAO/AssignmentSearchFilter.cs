namespace DAO;

public sealed record AssignmentSearchFilter
{
    public string Code { get; init; } = "";
    public string TaskId { get; init; } = "";
    public string EmployeeId { get; init; } = "";
    public string Status { get; init; } = "";
    public decimal? ProgressFrom { get; init; }
    public decimal? ProgressTo { get; init; }
    public decimal? ScoreFrom { get; init; }
    public decimal? ScoreTo { get; init; }
    public DateTime? AssignedFrom { get; init; }
    public DateTime? AssignedTo { get; init; }
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
