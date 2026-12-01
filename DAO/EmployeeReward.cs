namespace DAO;

public sealed record EmployeeReward
{
    public string Id { get; init; } = string.Empty;
    public string EmployeeId { get; init; } = string.Empty;
    public string RewardRuleId { get; init; } = string.Empty;
    public string? ProjectId { get; init; }
    public DateTime RewardDate { get; init; }
    public string Reason { get; init; } = string.Empty;
    public decimal RewardAmount { get; init; }
    public string PaymentStatus { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
    public string RuleName { get; init; } = string.Empty;
    public string ProjectName { get; init; } = string.Empty;
}
