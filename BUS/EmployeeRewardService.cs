using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của EmployeeReward; DAO chịu trách nhiệm SQL.
public sealed class EmployeeRewardService
{
    private readonly EmployeeRewardDao _reward_dao;
    private readonly RewardRuleDao _reward_rule_dao;
    private readonly PayrollInputsDao _inputs_dao;

    public EmployeeRewardService(EmployeeRewardDao reward_dao, RewardRuleDao reward_rule_dao, PayrollInputsDao inputs_dao)
    {
        _reward_dao = reward_dao;
        _reward_rule_dao = reward_rule_dao;
        _inputs_dao = inputs_dao;
    }

    public Task<List<EmployeeReward>> GetAllAsync() => _reward_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => _reward_dao.GetNextIdPreviewAsync();

    public Task<List<RewardRule>> GetRewardRulesAsync() => _reward_rule_dao.GetAllAsync();

    public Task<List<Lookup>> GetProjectsAsync() => _inputs_dao.GetProjectsAsync();

    public async Task<string> SaveAsync(EmployeeReward item)
    {
        RecordId(item.Id);
        PositiveId(item.EmployeeId, "nhân viên");
        PositiveId(item.RewardRuleId, "quy định thưởng");
        Number(item.RewardAmount, "Số tiền thưởng", MaximumMoney);
        var rules = await _reward_rule_dao.GetAllAsync();
        var rule = rules.SingleOrDefault(rule => rule.Id == item.RewardRuleId)
            ?? throw new InvalidOperationException("Quy định thưởng không còn tồn tại.");
        if (item.RewardDate.Date < rule.EffectiveDate.Date)
            throw new ArgumentException("Ngày thưởng phải từ ngày áp dụng quy định trở đi.");

        return await _reward_dao.SaveAsync(item with
        {
            Reason = CleanText(item.Reason, "Lý do", 500),
            PaymentStatus = CleanText(item.PaymentStatus, "Trạng thái chi trả", 50, true)
        });
    }

    public Task DeleteAsync(string id) => _reward_dao.DeleteAsync(PositiveId(id, "khoản thưởng"));
}
