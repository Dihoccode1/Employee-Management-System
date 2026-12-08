namespace DAO;

public sealed record PayrollProjectSelection
{
    public string ProjectId { get; init; } = "";
    public string AllowanceRuleId { get; init; } = "";
    public string RewardRuleId { get; init; } = "";
    public decimal AllowanceAmount { get; init; }
    public decimal RewardAmount { get; init; }
}

public sealed class PayrollEntryOptions
{
    public List<Project> Projects { get; init; } = [];
    public List<SeniorityAllowanceRule> AllowanceRules { get; init; } = [];
    public List<RewardRule> RewardRules { get; init; } = [];
}

public sealed record ProjectMember(string EmployeeId, string EmployeeName, DateTime JoinedDate);
