using DAO;
using System.Transactions;

namespace BUS;

// Một lần lưu gồm khoản mới, thành viên dự án và bảng lương; lỗi thì hoàn tác tất cả.
public sealed class PayrollEntryBUS(MyConnection connection, BangLuongBUS payroll)
{
    public async Task<PayrollEntryOptions> GetOptionsAsync() => new()
    {
        Projects=await new ProjectDAO(connection).GetAllAsync(),
        AllowanceRules=await new SeniorityAllowanceRuleDAO(connection).GetAllAsync(),
        RewardRules=await new RewardRuleDAO(connection).GetAllAsync()
    };

    private async Task<(List<EmployeeAllowance> Allowances,List<EmployeeReward> Rewards,DateTime JoinedDate)> PlanAsync(
        Payroll item, PayrollProjectSelection selection)
    {
        var options=await GetOptionsAsync();
        var source=item.SourceDetails ?? throw new InvalidOperationException("Thiếu dữ liệu tính lương.");
        var attendance=source.MonthlyAttendance ?? throw new InvalidOperationException("Thiếu chấm công tháng.");
        var start=new DateTime(item.SalaryYear,item.SalaryMonth,1); var end=start.AddMonths(1).AddDays(-1);
        var plan=PayrollRuleEvaluationBUS.Evaluate(source.EmployeeProfile,attendance,options.AllowanceRules,options.RewardRules,source.Allowance,source.Rewards);
        if (selection.AllowanceAmount>0 && selection.AllowanceRuleId.Length==0 || selection.RewardAmount>0 && selection.RewardRuleId.Length==0)
            throw new ArgumentException("Hãy chọn quy định cho khoản phụ cấp/thưởng dự án đã nhập.");
        DateTime joined=start;
        if (string.IsNullOrEmpty(selection.ProjectId))
        {
            if (selection.AllowanceRuleId.Length>0 || selection.RewardRuleId.Length>0)
                throw new ArgumentException("Hãy chọn dự án cho các khoản phụ cấp/thưởng mới.");
            return (plan.Allowances,plan.Rewards,joined);
        }
        var project=options.Projects.FirstOrDefault(project=>project.Id==selection.ProjectId)
            ?? throw new ArgumentException("Dự án đã chọn không còn tồn tại.");
        if (project.StartDate.Date>end || project.EndDate?.Date<start)
            throw new ArgumentException("Dự án không thuộc thời gian của kỳ lương này.");
        joined=project.StartDate.Date>start?project.StartDate.Date:start;
        if (selection.AllowanceRuleId.Length>0)
        {
            var rule=options.AllowanceRules.FirstOrDefault(rule=>rule.Id==selection.AllowanceRuleId && rule.IsProjectAllowance)
                ?? throw new ArgumentException("Hãy chọn quy định phụ cấp dự án hợp lệ.");
            if (attendance.ActualWorkDays<rule.MinimumWorkDays) throw new ArgumentException("Chưa đủ ngày công hưởng phụ cấp dự án.");
            SalaryValidation.Number(selection.AllowanceAmount,"Phụ cấp dự án",SalaryValidation.MaximumMoney);
            plan.Allowances.Add(new EmployeeAllowance { EmployeeId=item.EmployeeId,ProjectId=project.Id,AllowanceRuleId=rule.Id,
                AllowanceAmount=selection.AllowanceAmount,StartDate=joined,EndDate=end,PaymentStatus=item.Status,Reason=$"{rule.Name} - {project.Name}" });
        }
        if (selection.RewardRuleId.Length>0)
        {
            var rule=options.RewardRules.FirstOrDefault(rule=>rule.Id==selection.RewardRuleId && rule.RewardKind=="PROJECT")
                ?? throw new ArgumentException("Hãy chọn quy định thưởng dự án hợp lệ.");
            if (rule.EffectiveDate.Date>end || attendance.ActualWorkDays<rule.MinimumWorkDays)
                throw new ArgumentException("Chưa đủ ngày công hoặc quy định thưởng chưa có hiệu lực.");
            if (!string.Equals(project.Status.Trim(),"Hoàn thành",StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Dự án chưa hoàn thành để xét thưởng hoàn thành dự án.");
            SalaryValidation.Number(selection.RewardAmount,"Thưởng dự án",SalaryValidation.MaximumMoney);
            plan.Rewards.Add(new EmployeeReward { EmployeeId=item.EmployeeId,ProjectId=project.Id,RewardRuleId=rule.Id,
                RewardAmount=selection.RewardAmount,RewardDate=end,PaymentStatus=item.Status,Reason=$"{rule.Name} - {project.Name}" });
        }
        return (plan.Allowances,plan.Rewards,joined);
    }

    public async Task<Payroll> PreviewAsync(string attendance_id,decimal position_allowance,decimal penalty,string status,
        string penalty_reason,string position_reason,string? penalty_rule,PayrollProjectSelection selection)
    {
        var item=await payroll.TinhLuongAsync(attendance_id,position_allowance,penalty,status,penalty_reason,position_reason,penalty_rule);
        var plan=await PlanAsync(item,selection);
        var source=item.SourceDetails!;
        return item with {
            SeniorityAllowance=item.SeniorityAllowance+plan.Allowances.Where(a=>a.ProjectId is null).Sum(a=>a.AllowanceAmount),
            ProjectAllowance=item.ProjectAllowance+plan.Allowances.Where(a=>a.ProjectId is not null).Sum(a=>a.AllowanceAmount),
            HolidayBonus=item.HolidayBonus+plan.Rewards.Where(a=>a.ProjectId is null).Sum(a=>a.RewardAmount),
            ProjectBonus=item.ProjectBonus+plan.Rewards.Where(a=>a.ProjectId is not null).Sum(a=>a.RewardAmount),
            NetSalary=SalaryValidation.Round(item.NetSalary+plan.Allowances.Sum(a=>a.AllowanceAmount)+plan.Rewards.Sum(a=>a.RewardAmount)),
            SourceDetails=new PayrollSourceDetails { EmployeeProfile=source.EmployeeProfile,MonthlyAttendance=source.MonthlyAttendance,
                PenaltyRule=source.PenaltyRule,Allowance=[..source.Allowance,..plan.Allowances],Rewards=[..source.Rewards,..plan.Rewards] }
        };
    }

    public async Task<string> SaveAsync(string attendance_id,decimal position_allowance,decimal penalty,string status,
        string penalty_reason,string position_reason,string? penalty_rule,PayrollProjectSelection selection)
    {
        using var transaction=new TransactionScope(TransactionScopeOption.Required,new TransactionOptions {
            IsolationLevel=IsolationLevel.Serializable,Timeout=TimeSpan.FromSeconds(90) },TransactionScopeAsyncFlowOption.Enabled);
        var item=await payroll.TinhLuongAsync(attendance_id,position_allowance,penalty,status,penalty_reason,position_reason,penalty_rule);
        CreationPeriodValidation.Period(item.SalaryMonth,item.SalaryYear,"Kỳ bảng lương");
        if (await new BangLuongDAO(connection).PeriodExistsAsync(item.EmployeeId,item.SalaryMonth,item.SalaryYear))
            throw new ArgumentException("Nhân viên đã có bảng lương trong kỳ này. Hãy chọn Sửa; chưa tạo khoản hoặc thành viên mới.");
        var plan=await PlanAsync(item,selection);
        var allowance_bus=new PhuCapNhanVienBUS(new PhuCapNhanVienDAO(connection),new SeniorityAllowanceRuleDAO(connection),new PayrollInputsDAO(connection));
        var reward_bus=new KhenThuongNhanVienBUS(new KhenThuongNhanVienDAO(connection),new RewardRuleDAO(connection),new PayrollInputsDAO(connection));
        foreach(var allowance in plan.Allowances) await allowance_bus.ThemAsync(allowance);
        foreach(var reward in plan.Rewards) await reward_bus.ThemAsync(reward);
        if (selection.ProjectId.Length>0) await new ProjectMemberDAO(connection).JoinAsync(item.EmployeeId,selection.ProjectId,plan.JoinedDate);
        string id=await payroll.ThemAsync(attendance_id,position_allowance,penalty,status,penalty_reason,position_reason,penalty_rule);
        transaction.Complete();
        return id;
    }
}
