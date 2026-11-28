using BUS.Common;
using DAO;
using DAO.Common;
using DTO.ProjectManagement;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;
using DTO.SalaryInformation.SeniorityAllowanceRules;
using static BUS.Common.SalaryValidation;

namespace BUS;

// BUS riêng của EmployeeSeniorityAllowance: kiểm tra và xử lý nghiệp vụ trước khi gọi DAO.
public sealed class EmployeeSeniorityAllowanceService
{
    private readonly EmployeeSeniorityAllowanceDao _allowance_dao;
    private readonly SeniorityAllowanceRuleDao _allowance_rule_dao;
    private readonly PayrollInputsDao _inputs_dao;

    public EmployeeSeniorityAllowanceService(EmployeeSeniorityAllowanceDao allowance_dao, SeniorityAllowanceRuleDao allowance_rule_dao, PayrollInputsDao inputs_dao)
    {
        _allowance_dao = allowance_dao;
        _allowance_rule_dao = allowance_rule_dao;
        _inputs_dao = inputs_dao;
    }

    // TƯ DUY: Trả về danh sách khoản phụ cấp.
    public Task<List<EmployeeSeniorityAllowanceDto>> GetAllAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _allowance_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách quy định phụ cấp.
    public Task<List<SeniorityAllowanceRuleDto>> GetAllowanceRulesAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _allowance_rule_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách dự án có thể chọn.
    public Task<List<LookupDto>> GetProjectsAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _inputs_dao.GetProjectsAsync();
    }

    // TƯ DUY: Nhận khoản phụ cấp nhân viên và trả về Id đã lưu.
    public Task<int> SaveAsync(EmployeeSeniorityAllowanceDto item)
    {
        // Bước 1: Kiểm tra liên kết, hiệu lực và số tiền trước khi lưu.
        RecordId(item.Id);
        PositiveId(item.EmployeeId, "nhân viên");
        PositiveId(item.AllowanceRuleId, "quy định phụ cấp");
        if (item.EndDate?.Date < item.StartDate.Date)
            throw new ArgumentException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        Number(item.AllowanceAmount, "Số tiền phụ cấp", MaximumMoney);
        return _allowance_dao.SaveAsync(item with
        {
            Reason = CleanText(item.Reason, "Lý do", 500),
            PaymentStatus = CleanText(item.PaymentStatus, "Trạng thái chi trả", 50, true)
        });
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa khoản phụ cấp.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _allowance_dao.DeleteAsync(PositiveId(id, "khoản phụ cấp"));
    }
}
