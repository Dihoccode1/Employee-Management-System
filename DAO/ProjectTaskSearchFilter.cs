namespace DAO;

public sealed record ProjectTaskSearchFilter
{
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string ProjectDetailId { get; init; } = "";
    public string Type { get; init; } = "";
    public string Priority { get; init; } = "";
    public string Status { get; init; } = "";
    public decimal? ProgressFrom { get; init; }
    public decimal? ProgressTo { get; init; }
    public DateTime? StartFrom { get; init; }
    public DateTime? StartTo { get; init; }
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
