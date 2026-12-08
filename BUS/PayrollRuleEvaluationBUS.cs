using DAO;

namespace BUS;

public static class PayrollRuleEvaluationBUS
{
    public static (List<EmployeeAllowance> Allowances,List<EmployeeReward> Rewards) Evaluate(
        PayrollEmployeeProfile employee, MonthlyAttendance attendance, IReadOnlyList<SeniorityAllowanceRule> allowances,
        IReadOnlyList<RewardRule> rewards, IReadOnlyList<EmployeeAllowance> existing_allowances, IReadOnlyList<EmployeeReward> existing_rewards)
    {
        var start=new DateTime(attendance.Year,attendance.Month,1);
        var end=start.AddMonths(1).AddDays(-1);
        var result_allowances=new List<EmployeeAllowance>();
        var result_rewards=new List<EmployeeReward>();
        if (!employee.IsActive || employee.HireDate.Date>end) return (result_allowances,result_rewards);
        var tier=allowances.Where(rule=>!rule.IsProjectAllowance && rule.MinimumTenureMonths is >=0 and <=1200
            && employee.HireDate.AddMonths(rule.MinimumTenureMonths.Value).Date<=end
            && attendance.ActualWorkDays>=rule.MinimumWorkDays)
            .OrderByDescending(rule=>rule.MinimumTenureMonths).ThenByDescending(rule=>rule.AllowanceAmount).FirstOrDefault();
        var tenure_ids=allowances.Where(rule=>rule.MinimumTenureMonths.HasValue).Select(rule=>rule.Id).ToHashSet();
        if (tier is not null && !existing_allowances.Any(item=>item.ProjectId is null && tenure_ids.Contains(item.AllowanceRuleId)))
            result_allowances.Add(new EmployeeAllowance { EmployeeId=employee.EmployeeId,AllowanceRuleId=tier.Id,
                AllowanceAmount=tier.AllowanceAmount,StartDate=start,EndDate=end,PaymentStatus="Chờ chi trả",
                Reason=$"{tier.Name}; kỳ {attendance.Month:00}/{attendance.Year}; tối thiểu {tier.MinimumWorkDays:0.##} ngày công." });
        foreach (var rule in rewards.Where(rule=>rule.RewardKind is "HOLIDAY" or "ATTENDANCE"))
        {
            if (attendance.ActualWorkDays<rule.MinimumWorkDays || rule.EffectiveDate.Date>end
                || existing_rewards.Any(item=>item.ProjectId is null && item.RewardRuleId==rule.Id)) continue;
            DateTime date=end;
            if (rule.RewardKind=="HOLIDAY")
            {
                if (rule.RewardMonth!=attendance.Month || rule.RewardDay is not (>=1 and <=31)
                    || rule.RewardDay>DateTime.DaysInMonth(attendance.Year,attendance.Month)
                    || !rule.RepeatAnnually && rule.EffectiveDate.Year!=attendance.Year) continue;
                date=new DateTime(attendance.Year,attendance.Month,rule.RewardDay.Value);
                if (rule.EffectiveDate.Date>date || employee.HireDate.Date>date) continue;
            }
            else if (attendance.UnapprovedLeaveDays>0) continue;
            result_rewards.Add(new EmployeeReward { EmployeeId=employee.EmployeeId,RewardRuleId=rule.Id,
                RewardAmount=rule.RewardAmount,RewardDate=date,PaymentStatus="Chờ chi trả",
                Reason=$"{rule.Name}; xét theo quy định kỳ {attendance.Month:00}/{attendance.Year}." });
        }
        return (result_allowances,result_rewards);
    }
}
