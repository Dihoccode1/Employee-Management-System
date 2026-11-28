using BUS.Common;
using DAO;
using DTO.SalaryInformation.RewardRules;
using static BUS.Common.SalaryValidation;

namespace BUS;

// BUS riêng của RewardRule: kiểm tra và xử lý nghiệp vụ trước khi gọi DAO.
public sealed class RewardRuleService
{
    private readonly RewardRuleDao _reward_rule_dao;

    public RewardRuleService(RewardRuleDao reward_rule_dao)
    {
        _reward_rule_dao = reward_rule_dao;
    }

    // TƯ DUY: Trả về danh sách quy định thưởng.
    public Task<List<RewardRuleDto>> GetAllAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _reward_rule_dao.GetAllAsync();
    }

    // TƯ DUY: Nhận quy định thưởng và trả về Id đã lưu.
    public Task<int> SaveAsync(RewardRuleDto item)
    {
        // Bước 1: Kiểm tra số công, mức thưởng và làm sạch nội dung.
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

    // TƯ DUY: Nhận Id và trả về tác vụ xóa quy định thưởng.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _reward_rule_dao.DeleteAsync(PositiveId(id, "quy định thưởng"));
    }
}
