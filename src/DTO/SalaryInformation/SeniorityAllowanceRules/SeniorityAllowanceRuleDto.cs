namespace DTO.SalaryInformation.SeniorityAllowanceRules;

// Mang dữ liệu quy định phụ cấp thâm niên giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed record SeniorityAllowanceRuleDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal MinimumWorkDays { get; init; }
    public string EligibilityConditions { get; init; } = string.Empty;
    public decimal AllowanceAmount { get; init; }
}
