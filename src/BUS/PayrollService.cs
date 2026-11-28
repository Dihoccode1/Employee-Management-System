using BUS.Common;
using DAO;
using DAO.Common;
using DTO.SalaryInformation.EmployeeRewards;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;
using DTO.SalaryInformation.MonthlyAttendance;
using DTO.SalaryInformation.Payroll;
using static BUS.Common.SalaryValidation;

namespace BUS;

// BUS riêng của Payroll: kiểm tra và xử lý nghiệp vụ trước khi gọi DAO.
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

    // TƯ DUY: Trả về danh sách bảng lương.
    public Task<List<PayrollDto>> GetAllAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _payroll_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách chấm công theo tháng.
    public Task<List<MonthlyAttendanceDto>> GetMonthlyAttendanceAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _monthly_dao.GetAllAsync();
    }

    // TƯ DUY: Nhận kỳ công và các khoản nhập tay, trả về bảng lương đã tính.
    public async Task<PayrollDto> CalculateAsync(int monthly_attendance_id, decimal position_allowance,
        decimal penalty, string status)
    {
        // Bước 1: Kiểm tra kỳ công, số tiền nhập tay và trạng thái.
        PositiveId(monthly_attendance_id, "bản chấm công tháng");
        Number(position_allowance, "Phụ cấp chức vụ", MaximumMoney);
        Number(penalty, "Tiền phạt", MaximumMoney);
        status = CleanText(status, "Trạng thái bảng lương", 50, true);

        // Bước 2: Lấy chấm công, hợp đồng và các khoản phát sinh trong kỳ.
        var attendance = await _monthly_dao.GetByIdAsync(monthly_attendance_id)
            ?? throw new InvalidOperationException("Bản chấm công tháng không còn tồn tại.");
        var (start_date, end_date) = MonthRange(attendance.Month, attendance.Year);
        if (attendance.StandardWorkDays <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");

        decimal base_salary = await _inputs_dao.GetBaseSalaryAsync(attendance.EmployeeId, start_date, end_date)
            ?? throw new InvalidOperationException("Nhân viên chưa có hợp đồng hiệu lực trong kỳ lương.");
        var allowances = await _inputs_dao.GetAllowancesAsync(attendance.EmployeeId, start_date, end_date);
        var rewards = await _inputs_dao.GetRewardsAsync(attendance.EmployeeId, start_date, end_date);

        // Bước 3: Tính các khoản theo nhóm và lập bảng lương để trả về.
        return BuildPayroll(attendance, base_salary, allowances, rewards, position_allowance, penalty, status);
    }

    // TƯ DUY: Nhận dữ liệu kỳ lương đã tải và trả về bảng lương đã tính hoàn chỉnh.
    private static PayrollDto BuildPayroll(MonthlyAttendanceDto attendance, decimal base_salary,
        List<EmployeeSeniorityAllowanceDto> allowances, List<EmployeeRewardDto> rewards,
        decimal position_allowance, decimal penalty, string status)
    {
        // Bước 1: Cộng riêng các khoản có dự án và các khoản còn lại.
        PayrollAmounts amounts = CalculatePayrollAmounts(attendance, base_salary, allowances, rewards, position_allowance, penalty);
        int? allowance_id = null;
        if (allowances.Count == 1)
        {
            allowance_id = allowances[0].Id;
        }

        // Bước 2: Gắn số tiền và thông tin kỳ vào bản ghi kết quả.
        return new PayrollDto
        {
            EmployeeId = attendance.EmployeeId, EmployeeName = attendance.EmployeeName,
            // Một cột khóa ngoại chỉ biểu diễn được một khoản. Tổng tiền vẫn gồm mọi khoản trong kỳ.
            AllowanceId = allowance_id,
            MonthlyAttendanceId = attendance.Id,
            SalaryMonth = attendance.Month, SalaryYear = attendance.Year, SalaryQuarter = (attendance.Month - 1) / 3 + 1,
            WorkDays = attendance.PayrollWorkDays, BaseSalary = base_salary,
            HolidayBonus = amounts.HolidayBonus, ProjectBonus = amounts.ProjectBonus, PositionAllowance = position_allowance,
            SeniorityAllowance = amounts.SeniorityAllowance, ProjectAllowance = amounts.ProjectAllowance,
            Penalty = penalty, NetSalary = amounts.NetSalary, Status = status
        };
    }

    // TƯ DUY: Nhận công, lương gốc và khoản bổ sung, trả về tổng tiền theo từng nhóm.
    private static PayrollAmounts CalculatePayrollAmounts(MonthlyAttendanceDto attendance, decimal base_salary,
        List<EmployeeSeniorityAllowanceDto> allowances, List<EmployeeRewardDto> rewards,
        decimal position_allowance, decimal penalty)
    {
        // Bước 1: Cộng từng nhóm theo thứ tự tính ban đầu.
        decimal seniority_allowance = SumAllowances(allowances, false);
        decimal project_allowance = SumAllowances(allowances, true);
        decimal holiday_bonus = SumRewards(rewards, false);
        decimal project_bonus = SumRewards(rewards, true);

        // Bước 2: Tính lương theo công, cộng khoản bổ sung và kiểm tra các tổng.
        // Công thức tính lương: lương theo công + các khoản thưởng/phụ cấp - tiền phạt.
        decimal salary_by_days = Round(base_salary * (attendance.PayrollWorkDays / attendance.StandardWorkDays));
        decimal net_salary = Round(salary_by_days + holiday_bonus + project_bonus + position_allowance +
            seniority_allowance + project_allowance - penalty);
        Number(net_salary, "Lương thực nhận", MaximumMoney);
        Number(project_allowance, "Tổng phụ cấp dự án", MaximumMoney);
        Number(seniority_allowance, "Tổng phụ cấp thâm niên", MaximumMoney);
        Number(holiday_bonus, "Tổng thưởng lễ/Tết", MaximumMoney);
        Number(project_bonus, "Tổng thưởng dự án", MaximumMoney);
        return new PayrollAmounts
        {
            SeniorityAllowance = seniority_allowance, ProjectAllowance = project_allowance,
            HolidayBonus = holiday_bonus, ProjectBonus = project_bonus, NetSalary = net_salary
        };
    }

    // TƯ DUY: Nhận các khoản phụ cấp và nhóm cần cộng, trả về tổng tiền nhóm đó.
    private static decimal SumAllowances(List<EmployeeSeniorityAllowanceDto> allowances, bool for_project)
    {
        // Bước 1: Chỉ cộng khoản mang đúng loại liên kết dự án.
        decimal total = 0m;
        foreach (EmployeeSeniorityAllowanceDto allowance in allowances)
        {
            if (allowance.ProjectId.HasValue == for_project)
            {
                total += allowance.AllowanceAmount;
            }
        }
        return total;
    }

    // TƯ DUY: Nhận các khoản thưởng và nhóm cần cộng, trả về tổng tiền nhóm đó.
    private static decimal SumRewards(List<EmployeeRewardDto> rewards, bool for_project)
    {
        // Bước 1: Chỉ cộng khoản thưởng mang đúng loại liên kết dự án.
        decimal total = 0m;
        foreach (EmployeeRewardDto reward in rewards)
        {
            if (reward.ProjectId.HasValue == for_project)
            {
                total += reward.RewardAmount;
            }
        }
        return total;
    }

    // Giữ các tổng trung gian để BuildPayroll ghép thành bản ghi trả về.
    private sealed class PayrollAmounts
    {
        public decimal SeniorityAllowance { get; set; }
        public decimal ProjectAllowance { get; set; }
        public decimal HolidayBonus { get; set; }
        public decimal ProjectBonus { get; set; }
        public decimal NetSalary { get; set; }
    }

    // TƯ DUY: Nhận dữ liệu kỳ lương và trả về Id sau khi lưu.
    public async Task<int> SaveAsync(int id, int monthly_attendance_id, decimal position_allowance,
        decimal penalty, string status)
    {
        // Bước 1: Tính lại số tiền trước khi lưu bảng lương.
        RecordId(id);
        var item = await CalculateAsync(monthly_attendance_id, position_allowance, penalty, status);
        return await _payroll_dao.SaveAsync(item with { Id = id });
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa bảng lương.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _payroll_dao.DeleteAsync(PositiveId(id, "bảng lương"));
    }
}
