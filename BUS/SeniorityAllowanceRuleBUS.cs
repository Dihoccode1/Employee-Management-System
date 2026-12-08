using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của QuyDinhPhuCapThamNien; DAO chịu trách nhiệm SQL.
public sealed class SeniorityAllowanceRuleBUS
{
    private readonly SeniorityAllowanceRuleDAO _allowance_rule_dao;

    public SeniorityAllowanceRuleBUS(SeniorityAllowanceRuleDAO allowance_rule_dao)
    {
        _allowance_rule_dao = allowance_rule_dao;
    }

    public Task<List<SeniorityAllowanceRule>> GetAllAsync() => _allowance_rule_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => _allowance_rule_dao.GetNextIdPreviewAsync();

    public Task<string> SaveAsync(SeniorityAllowanceRule item)
    {
        RecordId(item.Id);
        if (item.MinimumTenureMonths is < 0 or > 1200 || item.IsProjectAllowance && item.MinimumTenureMonths.HasValue)
            throw new ArgumentException("Chọn phụ cấp dự án hoặc bậc thâm niên 0–1200 tháng, không chọn đồng thời.");
        Number(item.MinimumWorkDays, "Số ngày công tối thiểu", 999.99m);
        Number(item.AllowanceAmount, "Mức phụ cấp", MaximumMoney);
        return _allowance_rule_dao.SaveAsync(item with
        {
            Name = CleanText(item.Name, "Tên quy định phụ cấp", 100, true),
            Description = CleanText(item.Description, "Mô tả", 500),
            EligibilityCondition = CleanText(item.EligibilityCondition, "Điều kiện hưởng", 500)
        });
    }

    public Task DeleteAsync(string id) => _allowance_rule_dao.DeleteAsync(PositiveId(id, "quy định phụ cấp"));
}
