namespace DAO;

public sealed record PenaltyRule
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public decimal PenaltyAmount { get; init; }
    public DateTime EffectiveDate { get; init; }
}
