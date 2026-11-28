namespace DTO.SalaryInformation.EmployeeRewards;

// Mang dữ liệu khoản thưởng nhân viên giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed record EmployeeRewardDto
{
    public int Id { get; init; }
    public int EmployeeId { get; init; }
    public int RewardRuleId { get; init; }
    public int? ProjectId { get; init; }
    public DateTime RewardDate { get; init; }
    public string Reason { get; init; } = string.Empty;
    public decimal RewardAmount { get; init; }
    public string PaymentStatus { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
    public string RuleName { get; init; } = string.Empty;
    public string ProjectName { get; init; } = string.Empty;
}
