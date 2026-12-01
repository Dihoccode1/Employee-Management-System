namespace DAO;

public sealed record SeniorityAllowanceRule
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal MinimumWorkDays { get; init; }
    public string EligibilityConditions { get; init; } = string.Empty;
    public decimal AllowanceAmount { get; init; }
}
