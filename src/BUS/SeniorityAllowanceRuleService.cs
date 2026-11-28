using BUS.Common;
using DAO;
using DTO.SalaryInformation.SeniorityAllowanceRules;
using static BUS.Common.SalaryValidation;

namespace BUS;

// BUS riêng của SeniorityAllowanceRule: kiểm tra và xử lý nghiệp vụ trước khi gọi DAO.
public sealed class SeniorityAllowanceRuleService
{
    private readonly SeniorityAllowanceRuleDao _allowance_rule_dao;

    public SeniorityAllowanceRuleService(SeniorityAllowanceRuleDao allowance_rule_dao)
    {
        _allowance_rule_dao = allowance_rule_dao;
    }

    // TƯ DUY: Trả về danh sách quy định phụ cấp.
    public Task<List<SeniorityAllowanceRuleDto>> GetAllAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _allowance_rule_dao.GetAllAsync();
    }

    // TƯ DUY: Nhận quy định phụ cấp và trả về Id đã lưu.
    public Task<int> SaveAsync(SeniorityAllowanceRuleDto item)
    {
        // Bước 1: Kiểm tra số công, mức phụ cấp và làm sạch nội dung.
        RecordId(item.Id);
        Number(item.MinimumWorkDays, "Số ngày công tối thiểu", 999.99m);
        Number(item.AllowanceAmount, "Mức phụ cấp", MaximumMoney);
        return _allowance_rule_dao.SaveAsync(item with
        {
            Name = CleanText(item.Name, "Tên quy định phụ cấp", 100, true),
            Description = CleanText(item.Description, "Mô tả", 500),
            EligibilityConditions = CleanText(item.EligibilityConditions, "Điều kiện hưởng", 500)
        });
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa quy định phụ cấp.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _allowance_rule_dao.DeleteAsync(PositiveId(id, "quy định phụ cấp"));
    }
}
