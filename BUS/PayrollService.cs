using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của Payroll; DAO chịu trách nhiệm SQL.
public sealed class PayrollService
{
    private readonly PayrollDao _payroll_dao;
    private readonly MonthlyAttendanceDao _monthly_dao;
    private readonly PayrollInputsDao _inputs_dao;

    public PayrollService(PayrollDao payroll_dao, MonthlyAttendanceDao monthly_dao, PayrollInputsDao inputs_dao)
    {
        _payroll_dao = payroll_dao;
        _monthly_dao = monthly_dao;
        _inputs_dao = inputs_dao;
    }

    public Task<List<Payroll>> GetAllAsync() => _payroll_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => _payroll_dao.GetNextIdPreviewAsync();

    public Task<List<MonthlyAttendance>> GetMonthlyAttendanceAsync() => _monthly_dao.GetAllAsync();

    public async Task<Payroll> CalculateAsync(string monthly_attendance_id, decimal position_allowance,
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

        decimal base_salary = await _inputs_dao.GetBaseSalaryAsync(attendance.EmployeeId)
            ?? throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên để lấy lương cơ bản.");
        var allowances = await _inputs_dao.GetAllowancesAsync(attendance.EmployeeId, start_date, end_date);
        var rewards = await _inputs_dao.GetRewardsAsync(attendance.EmployeeId, start_date, end_date);

        decimal seniority_allowance = allowances.Where(item => item.ProjectId is null).Sum(item => item.AllowanceAmount);
        decimal project_allowance = allowances.Where(item => item.ProjectId is not null).Sum(item => item.AllowanceAmount);
        decimal holiday_bonus = rewards.Where(item => item.ProjectId is null).Sum(item => item.RewardAmount);
        decimal project_bonus = rewards.Where(item => item.ProjectId is not null).Sum(item => item.RewardAmount);

        // Công thức tính lương: lương theo công + các khoản thưởng/phụ cấp - tiền phạt.
        decimal salary_by_days = Round(base_salary * (attendance.PayrollWorkDays / attendance.StandardWorkDays));
        decimal net_salary = Round(salary_by_days + holiday_bonus + project_bonus + position_allowance +
            seniority_allowance + project_allowance - penalty);
        Number(net_salary, "Lương thực nhận", MaximumMoney);
        Number(project_allowance, "Tổng phụ cấp dự án", MaximumMoney);
        Number(seniority_allowance, "Tổng phụ cấp thâm niên", MaximumMoney);
        Number(holiday_bonus, "Tổng thưởng lễ/Tết", MaximumMoney);
        Number(project_bonus, "Tổng thưởng dự án", MaximumMoney);

        return new Payroll
        {
            EmployeeId = attendance.EmployeeId,
            EmployeeName = attendance.EmployeeName,
            // Một cột khóa ngoại chỉ biểu diễn được một khoản. Tổng tiền vẫn gồm mọi khoản trong kỳ.
            AllowanceId = allowances.Count == 1 ? allowances[0].Id : null,
            MonthlyAttendanceId = attendance.Id,
            SalaryMonth = attendance.Month,
            SalaryYear = attendance.Year,
            SalaryQuarter = (attendance.Month - 1) / 3 + 1,
            WorkDays = attendance.PayrollWorkDays,
            BaseSalary = base_salary,
            HolidayBonus = holiday_bonus,
            ProjectBonus = project_bonus,
            PositionAllowance = position_allowance,
            SeniorityAllowance = seniority_allowance,
            ProjectAllowance = project_allowance,
            Penalty = penalty,
            NetSalary = net_salary,
            Status = status
        };
    }

    public async Task<string> SaveAsync(string id, string monthly_attendance_id, decimal position_allowance,
        decimal penalty, string status)
    {
        RecordId(id);
        var item = await CalculateAsync(monthly_attendance_id, position_allowance, penalty, status);
        return await _payroll_dao.SaveAsync(item with { Id = id });
    }

    public Task DeleteAsync(string id) => _payroll_dao.DeleteAsync(PositiveId(id, "bảng lương"));
}
