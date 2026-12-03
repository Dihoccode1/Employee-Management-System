using DAO;
using static BUS.SalaryValidation;

namespace BUS;

public sealed class PenaltyInfoBUS(PenaltyInfoDAO dao, PenaltyRuleDAO rule_dao)
{
    public Task<List<PenaltyInfo>> GetPayrollAsync() => dao.GetPayrollAsync();
    public Task<List<PenaltyRule>> GetRulesAsync() => rule_dao.GetAllAsync();

    // Một nhân viên ở Main tương ứng nhiều kỳ có phạt ở Sub.
    public List<PenaltyEmployeeSummary> SummarizeEmployees(IEnumerable<PenaltyInfo> payroll_records) => payroll_records
        .GroupBy(item => item.EmployeeId, StringComparer.OrdinalIgnoreCase)
        .Select(group => new PenaltyEmployeeSummary
        {
            EmployeeId = group.Key, EmployeeName = group.First().EmployeeName,
            PenaltyPeriodCount = group.Count(item => item.PenaltyAmount > 0),
            TotalPenalty = group.Sum(item => item.PenaltyAmount)
        }).OrderBy(item => item.EmployeeId, StringComparer.OrdinalIgnoreCase).ToList();

    public List<PenaltyInfo> GetEmployeePenalties(IEnumerable<PenaltyInfo> payroll_records, string employee_id) => payroll_records
        .Where(item => string.Equals(item.EmployeeId, employee_id, StringComparison.OrdinalIgnoreCase) && item.PenaltyAmount > 0)
        .OrderByDescending(item => item.Year).ThenByDescending(item => item.Month).ThenBy(item => item.Id).ToList();

    public List<PenaltyInfo> GetAvailablePayroll(IEnumerable<PenaltyInfo> payroll_records, string employee_id) => payroll_records
        .Where(item => string.Equals(item.EmployeeId, employee_id, StringComparison.OrdinalIgnoreCase) && item.PenaltyAmount == 0)
        .OrderByDescending(item => item.Year).ThenByDescending(item => item.Month).ThenBy(item => item.Id).ToList();

    public Task<string> AddAsync(PenaltyInfo original_record, decimal amount, string reason, string? rule_id)
    {
        ArgumentNullException.ThrowIfNull(original_record);
        if (original_record.PenaltyAmount > 0)
            throw new ArgumentException("Kỳ lương đã có khoản phạt. Hãy dùng chức năng Sửa.");
        return SaveAsync(original_record, amount, reason, rule_id);
    }

    public Task<string> UpdateAsync(PenaltyInfo original_record, decimal amount, string reason, string? rule_id)
    {
        ValidateExistingPenalty(original_record);
        return SaveAsync(original_record, amount, reason, rule_id);
    }

    // Xóa khoản phạt, hoàn lại đúng số tiền vào thực nhận; không xóa bảng lương của nhân viên.
    public async Task DeleteAsync(PenaltyInfo original_record)
    {
        ValidateExistingPenalty(original_record);
        Number(original_record.NetSalary + original_record.PenaltyAmount, "Lương sau khi bỏ phạt", MaximumMoney);
        await dao.SaveAsync(original_record, 0, "", null);
    }

    private async Task<string> SaveAsync(PenaltyInfo original_record, decimal amount, string reason, string? rule_id)
    {
        PositiveId(original_record.Id, "bảng lương của nhân viên");
        Number(amount, "Tiền phạt", MaximumMoney);
        if (amount == 0) throw new ArgumentException("Tiền phạt phải lớn hơn 0. Dùng Xóa để bỏ khoản phạt.");
        reason = CleanText(reason, "Lý do phạt", 500, true);
        Number(original_record.NetSalary + original_record.PenaltyAmount - amount, "Lương sau khi phạt", MaximumMoney);
        PenaltyRule? rule = null;
        if (!string.IsNullOrWhiteSpace(rule_id))
        {
            rule = await rule_dao.GetByCodeAsync(rule_id)
                ?? throw new ArgumentException("Quy định phạt không còn tồn tại.");
            if (rule.EffectiveDate.Date > MonthRange(original_record.Month, original_record.Year).EndDate)
                throw new ArgumentException("Quy định phạt chưa có hiệu lực trong kỳ lương này.");
        }
        return await dao.SaveAsync(original_record, amount, reason, rule);
    }

    private static void ValidateExistingPenalty(PenaltyInfo original_record)
    {
        ArgumentNullException.ThrowIfNull(original_record);
        if (original_record.PenaltyAmount <= 0) throw new ArgumentException("Hãy chọn khoản phạt trong bảng bên dưới.");
    }
}
