using System.Collections;
using DAO.Infrastructure;
using DAO.SalaryInformation.EmployeeRewards;
using DAO.SalaryInformation.EmployeeSeniorityAllowances;
using DAO.SalaryInformation.MonthlyAttendance;
using DAO.SalaryInformation.Payroll;
using DAO.SalaryInformation.RewardRules;
using DAO.SalaryInformation.SeniorityAllowanceRules;
using DTO.ProjectManagement;
using DTO.SalaryInformation;
using DTO.SalaryInformation.EmployeeRewards;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;
using DTO.SalaryInformation.MonthlyAttendance;
using DTO.SalaryInformation.Payroll;
using DTO.SalaryInformation.RewardRules;
using DTO.SalaryInformation.SeniorityAllowanceRules;

namespace BUS.SalaryInformation;

public sealed class SalaryInformationService
{
    private const decimal MaximumMoney = 9999999999999999.99m;
    private const decimal StandardDailyHours = 8;
    private readonly MonthlyAttendanceDao _monthly_dao;
    private readonly SeniorityAllowanceRuleDao _allowance_rule_dao;
    private readonly EmployeeSeniorityAllowanceDao _allowance_dao;
    private readonly RewardRuleDao _reward_rule_dao;
    private readonly EmployeeRewardDao _reward_dao;
    private readonly PayrollDao _payroll_dao;
    private readonly PayrollInputsDao _inputs_dao;

    public SalaryInformationService(MyConnection connection_factory)
    {
        _monthly_dao = new(connection_factory);
        _allowance_rule_dao = new(connection_factory);
        _allowance_dao = new(connection_factory);
        _reward_rule_dao = new(connection_factory);
        _reward_dao = new(connection_factory);
        _payroll_dao = new(connection_factory);
        _inputs_dao = new(connection_factory);
    }

    public Task<List<MonthlyAttendanceDto>> GetMonthlyAttendanceAsync() => _monthly_dao.GetAllAsync();
    public Task<List<SeniorityAllowanceRuleDto>> GetAllowanceRulesAsync() => _allowance_rule_dao.GetAllAsync();
    public Task<List<EmployeeSeniorityAllowanceDto>> GetAllowancesAsync() => _allowance_dao.GetAllAsync();
    public Task<List<RewardRuleDto>> GetRewardRulesAsync() => _reward_rule_dao.GetAllAsync();
    public Task<List<EmployeeRewardDto>> GetRewardsAsync() => _reward_dao.GetAllAsync();
    public Task<List<PayrollDto>> GetPayrollAsync() => _payroll_dao.GetAllAsync();
    public Task<List<LookupDto>> GetProjectsAsync() => _inputs_dao.GetProjectsAsync();

    // Lưu kết quả tổng hợp theo từng nhân viên/tháng. SQL kiểm tra trùng kỳ.
    public async Task<MonthlyAttendanceDto> CalculateMonthlyAttendanceAsync(
        int employee_id, int month, int year, decimal standard_days)
    {
        PositiveId(employee_id, "nhân viên");
        var (start_date, end_date) = MonthRange(month, year);
        Number(standard_days, "Ngày công chuẩn", DateTime.DaysInMonth(year, month));
        if (standard_days == 0)
            throw new ArgumentException("Ngày công chuẩn phải lớn hơn 0.");

        var records = await _inputs_dao.GetDailyAttendanceAsync(employee_id, start_date, end_date);
        if (records.Count == 0)
            throw new InvalidOperationException("Nhân viên chưa có dữ liệu chấm công trong tháng.");

        decimal actual_days = 0;
        decimal paid_days = 0;
        decimal unpaid_days = 0;
        decimal approved_days = 0;
        decimal unapproved_days = 0;
        decimal overtime = 0;
        foreach (var record in records)
        {
            switch (record.AttendanceStatus.Trim().ToUpperInvariant())
            {
                case "CÓ MẶT":
                case "ĐI LÀM":
                    actual_days++;
                    double hours = (record.CheckOut - record.CheckIn).TotalHours;
                    if (hours < 0)
                        hours += 24; // Ca làm có thể kết thúc sau nửa đêm.
                    overtime += Math.Max(0, (decimal)hours - StandardDailyHours);
                    break;
                case "NGHỈ HƯỞNG LƯƠNG":
                    paid_days++;
                    approved_days++;
                    break;
                case "NGHỈ KHÔNG LƯƠNG":
                    unpaid_days++;
                    break;
                case "NGHỈ CÓ PHÉP":
                    approved_days++;
                    unpaid_days++;
                    break;
                case "NGHỈ KHÔNG PHÉP":
                    unapproved_days++;
                    unpaid_days++;
                    break;
                default:
                    throw new InvalidOperationException($"Chưa có quy tắc tổng hợp cho trạng thái \"{record.AttendanceStatus}\" ngày {record.WorkDate:dd/MM/yyyy}.");
            }
        }

        return new MonthlyAttendanceDto
        {
            EmployeeId = employee_id, Month = month, Year = year, StandardWorkDays = standard_days,
            ActualWorkDays = actual_days, PaidLeaveDays = paid_days, UnpaidLeaveDays = unpaid_days,
            ApprovedLeaveDays = approved_days, UnapprovedLeaveDays = unapproved_days,
            OvertimeHours = Round(overtime), PayrollWorkDays = actual_days + paid_days
        };
    }

    public async Task<int> SaveMonthlyAttendanceAsync(
        int id, int employee_id, int month, int year, decimal standard_days)
    {
        RecordId(id);
        var item = await CalculateMonthlyAttendanceAsync(employee_id, month, year, standard_days);
        return await _monthly_dao.SaveAsync(item with { Id = id });
    }

    public Task<int> SaveAllowanceRuleAsync(SeniorityAllowanceRuleDto item)
    {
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

    public Task<int> SaveAllowanceAsync(EmployeeSeniorityAllowanceDto item)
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

    public Task<int> SaveRewardRuleAsync(RewardRuleDto item)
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

    public async Task<int> SaveRewardAsync(EmployeeRewardDto item)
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

    public async Task<PayrollDto> CalculatePayrollAsync(int monthly_attendance_id, decimal position_allowance,
        decimal penalty, string status)
    {
        PositiveId(monthly_attendance_id, "bản chấm công tháng");
        Number(position_allowance, "Phụ cấp chức vụ", MaximumMoney);
        Number(penalty, "Tiền phạt", MaximumMoney);
        status = CleanText(status, "Trạng thái bảng lương", 50, true);

        var attendance = await _monthly_dao.GetByIdAsync(monthly_attendance_id)
            ?? throw new InvalidOperationException("Bản chấm công tháng không còn tồn tại.");
        var (start_date, end_date) = MonthRange(attendance.Month, attendance.Year);
        if (attendance.StandardWorkDays <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");

        decimal base_salary = await _inputs_dao.GetBaseSalaryAsync(attendance.EmployeeId, start_date, end_date)
            ?? throw new InvalidOperationException("Nhân viên chưa có hợp đồng hiệu lực trong kỳ lương.");
        var allowances = await _inputs_dao.GetAllowancesAsync(attendance.EmployeeId, start_date, end_date);
        var rewards = await _inputs_dao.GetRewardsAsync(attendance.EmployeeId, start_date, end_date);

        decimal seniority_allowance = allowances.Where(item => item.ProjectId is null).Sum(item => item.AllowanceAmount);
        decimal project_allowance = allowances.Where(item => item.ProjectId is not null).Sum(item => item.AllowanceAmount);
        decimal holiday_bonus = rewards.Where(item => item.ProjectId is null).Sum(item => item.RewardAmount);
        decimal project_bonus = rewards.Where(item => item.ProjectId is not null).Sum(item => item.RewardAmount);

        // Công thức demo: lương theo công + các khoản thưởng/phụ cấp - tiền phạt.
        decimal salary_by_days = Round(base_salary * (attendance.PayrollWorkDays / attendance.StandardWorkDays));
        decimal net_salary = Round(salary_by_days + holiday_bonus + project_bonus + position_allowance +
            seniority_allowance + project_allowance - penalty);
        Number(net_salary, "Lương thực nhận", MaximumMoney);
        Number(project_allowance, "Tổng phụ cấp dự án", MaximumMoney);
        Number(seniority_allowance, "Tổng phụ cấp thâm niên", MaximumMoney);
        Number(holiday_bonus, "Tổng thưởng lễ/Tết", MaximumMoney);
        Number(project_bonus, "Tổng thưởng dự án", MaximumMoney);

        return new PayrollDto
        {
            EmployeeId = attendance.EmployeeId, EmployeeName = attendance.EmployeeName,
            // Một cột khóa ngoại chỉ biểu diễn được một khoản. Tổng tiền vẫn gồm mọi khoản trong kỳ.
            AllowanceId = allowances.Count == 1 ? allowances[0].Id : null,
            MonthlyAttendanceId = attendance.Id,
            SalaryMonth = attendance.Month, SalaryYear = attendance.Year, SalaryQuarter = (attendance.Month - 1) / 3 + 1,
            WorkDays = attendance.PayrollWorkDays, BaseSalary = base_salary,
            HolidayBonus = holiday_bonus, ProjectBonus = project_bonus, PositionAllowance = position_allowance,
            SeniorityAllowance = seniority_allowance, ProjectAllowance = project_allowance,
            Penalty = penalty, NetSalary = net_salary, Status = status
        };
    }

    public async Task<int> SavePayrollAsync(int id, int monthly_attendance_id, decimal position_allowance,
        decimal penalty, string status)
    {
        RecordId(id);
        var item = await CalculatePayrollAsync(monthly_attendance_id, position_allowance, penalty, status);
        return await _payroll_dao.SaveAsync(item with { Id = id });
    }

    public Task DeleteMonthlyAttendanceAsync(int id) => _monthly_dao.DeleteAsync(PositiveId(id, "bản chấm công tháng"));
    public Task DeleteAllowanceRuleAsync(int id) => _allowance_rule_dao.DeleteAsync(PositiveId(id, "quy định phụ cấp"));
    public Task DeleteAllowanceAsync(int id) => _allowance_dao.DeleteAsync(PositiveId(id, "khoản phụ cấp"));
    public Task DeleteRewardRuleAsync(int id) => _reward_rule_dao.DeleteAsync(PositiveId(id, "quy định thưởng"));
    public Task DeleteRewardAsync(int id) => _reward_dao.DeleteAsync(PositiveId(id, "khoản thưởng"));
    public Task DeletePayrollAsync(int id) => _payroll_dao.DeleteAsync(PositiveId(id, "bảng lương"));

    // Một từ khóa và một điều kiện số, kết hợp bằng AND/OR và có thể phủ định.
    public static List<T> Search<T>(ArrayList source, SalarySearchFilter filter,
        Func<T, string> text, Func<T, decimal> amount)
    {
        string keyword = filter.Keyword.Trim();
        return source.OfType<T>().Where(item =>
        {
            bool matches_text = text(item).Contains(keyword, StringComparison.OrdinalIgnoreCase);
            if (filter.Value is not decimal value)
                return filter.Negate ? !matches_text : matches_text;

            decimal item_value = amount(item);
            bool matches_number = filter.Comparison switch
            {
                SalarySearchOperator.Equal => item_value == value,
                SalarySearchOperator.NotEqual => item_value != value,
                SalarySearchOperator.Greater => item_value > value,
                SalarySearchOperator.GreaterOrEqual => item_value >= value,
                SalarySearchOperator.Less => item_value < value,
                SalarySearchOperator.LessOrEqual => item_value <= value,
                _ => throw new ArgumentException("Toán tử tìm kiếm không hợp lệ.")
            };
            bool matches = keyword.Length == 0 ? matches_number : filter.Join == SalarySearchJoin.All
                ? matches_text && matches_number
                : matches_text || matches_number;
            return filter.Negate ? !matches : matches;
        }).ToList();
    }

    private static (DateTime StartDate, DateTime EndDate) MonthRange(int month, int year)
    {
        if (month is < 1 or > 12 || year is < 1753 or > 9999)
            throw new ArgumentException("Kỳ phải có tháng từ 1 đến 12 và năm từ 1753 đến 9999.");
        return (new DateTime(year, month, 1), new DateTime(year, month, DateTime.DaysInMonth(year, month)));
    }

    private static int PositiveId(int id, string field) =>
        id > 0 ? id : throw new ArgumentException($"Hãy chọn {field}.");

    private static void RecordId(int id)
    {
        if (id < 0)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    private static string CleanText(string value, string field, int length, bool required = false)
    {
        string clean = value.Trim();
        if (clean.Length > length || (required && clean.Length == 0))
            throw new ArgumentException($"{field} phải hợp lệ và có tối đa {length} ký tự.");
        return clean;
    }

    private static void Number(decimal value, string field, decimal maximum)
    {
        if (value < 0 || value > maximum || Round(value) != value)
            throw new ArgumentException($"{field} phải từ 0 đến {maximum:N2}, tối đa hai chữ số thập phân.");
    }

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
