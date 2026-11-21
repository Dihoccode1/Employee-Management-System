namespace DTO.SalaryInformation.SeniorityAllowanceRules;

public sealed record SeniorityAllowanceRuleDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal MinimumWorkDays { get; init; }
    public string EligibilityConditions { get; init; } = string.Empty;
    public decimal AllowanceAmount { get; init; }
}
