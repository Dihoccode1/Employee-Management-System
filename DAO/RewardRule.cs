namespace DAO;

public sealed record RewardRule
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal MinimumWorkDays { get; init; }
    public string RewardConditions { get; init; } = string.Empty;
    public decimal RewardAmount { get; init; }
    public DateTime EffectiveDate { get; init; }
}
