namespace DAO;

public sealed record ProjectDetailSearchFilter
{
    public string Code { get; init; } = "";
    public string Status { get; init; } = "";
    public decimal? ProgressFrom { get; init; }
    public decimal? ProgressTo { get; init; }
    public decimal? AllowanceFrom { get; init; }
    public decimal? AllowanceTo { get; init; }
    public decimal? BonusFrom { get; init; }
    public decimal? BonusTo { get; init; }
    public bool MatchAny { get; init; }
    public bool ExcludeMatches { get; init; }
}
