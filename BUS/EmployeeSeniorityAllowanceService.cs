using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của EmployeeSeniorityAllowance; DAO chịu trách nhiệm SQL.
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

    public Task<List<EmployeeSeniorityAllowance>> GetAllAsync() => _allowance_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => _allowance_dao.GetNextIdPreviewAsync();

    public Task<List<SeniorityAllowanceRule>> GetAllowanceRulesAsync() => _allowance_rule_dao.GetAllAsync();

    public Task<List<Lookup>> GetProjectsAsync() => _inputs_dao.GetProjectsAsync();

    public Task<string> SaveAsync(EmployeeSeniorityAllowance item)
    {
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

    public Task DeleteAsync(string id) => _allowance_dao.DeleteAsync(PositiveId(id, "khoản phụ cấp"));
}
