using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của RewardRule; DAO chịu trách nhiệm SQL.
public sealed class RewardRuleService
{
    private readonly RewardRuleDao _reward_rule_dao;

    public RewardRuleService(RewardRuleDao reward_rule_dao)
    {
        _reward_rule_dao = reward_rule_dao;
    }

    public Task<List<RewardRule>> GetAllAsync() => _reward_rule_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => _reward_rule_dao.GetNextIdPreviewAsync();

    public Task<string> SaveAsync(RewardRule item)
    {
        RecordId(item.Id);
        Number(item.MinimumWorkDays, "Số ngày công tối thiểu", 999.99m);
        Number(item.RewardAmount, "Mức thưởng", MaximumMoney);
        return _reward_rule_dao.SaveAsync(item with
        {
            Name = CleanText(item.Name, "Tên quy định thưởng", 100, true),
            Description = CleanText(item.Description, "Mô tả", 500),
            RewardConditions = CleanText(item.RewardConditions, "Điều kiện thưởng", 500)
        });
    }

    public Task DeleteAsync(string id) => _reward_rule_dao.DeleteAsync(PositiveId(id, "quy định thưởng"));
}
