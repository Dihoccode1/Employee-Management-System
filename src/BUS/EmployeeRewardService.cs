using BUS.Common;
using DAO;
using DAO.Common;
using DTO.ProjectManagement;
using DTO.SalaryInformation.EmployeeRewards;
using DTO.SalaryInformation.RewardRules;
using static BUS.Common.SalaryValidation;

namespace BUS;

// BUS riêng của EmployeeReward: kiểm tra và xử lý nghiệp vụ trước khi gọi DAO.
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

    // TƯ DUY: Trả về danh sách khoản thưởng.
    public Task<List<EmployeeRewardDto>> GetAllAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _reward_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách quy định thưởng.
    public Task<List<RewardRuleDto>> GetRewardRulesAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _reward_rule_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách dự án có thể chọn.
    public Task<List<LookupDto>> GetProjectsAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _inputs_dao.GetProjectsAsync();
    }

    // TƯ DUY: Nhận khoản thưởng và trả về Id đã lưu.
    public async Task<int> SaveAsync(EmployeeRewardDto item)
    {
        // Bước 1: Kiểm tra số tiền và quy định còn được sử dụng.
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

    // TƯ DUY: Nhận Id và trả về tác vụ xóa khoản thưởng.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _reward_dao.DeleteAsync(PositiveId(id, "khoản thưởng"));
    }
}
