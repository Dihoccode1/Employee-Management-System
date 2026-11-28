namespace DTO.SalaryInformation.RewardRules;

// Mang dữ liệu quy định thưởng giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed record RewardRuleDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal MinimumWorkDays { get; init; }
    public string RewardConditions { get; init; } = string.Empty;
    public decimal RewardAmount { get; init; }
    public DateTime EffectiveDate { get; init; }
}
