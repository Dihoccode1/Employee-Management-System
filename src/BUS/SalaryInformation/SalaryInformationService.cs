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

// Kiểm tra và tính công, phụ cấp, thưởng và lương cho các form nhóm lương
// và PayrollController.cs. Các DAO nhóm SalaryInformation lưu và đọc dữ liệu.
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

    // TƯ DUY: Nhận nguồn tạo kết nối và chuẩn bị các DAO phục vụ bảng lương.
    public SalaryInformationService(MyConnection connection_factory)
    {
        // Bước 1: Tạo các DAO bằng cùng cấu hình kết nối.
        _monthly_dao = new(connection_factory);
        _allowance_rule_dao = new(connection_factory);
        _allowance_dao = new(connection_factory);
        _reward_rule_dao = new(connection_factory);
        _reward_dao = new(connection_factory);
        _payroll_dao = new(connection_factory);
        _inputs_dao = new(connection_factory);
    }

    // TƯ DUY: Trả về danh sách chấm công theo tháng.
    public Task<List<MonthlyAttendanceDto>> GetMonthlyAttendanceAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _monthly_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách quy định phụ cấp.
    public Task<List<SeniorityAllowanceRuleDto>> GetAllowanceRulesAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _allowance_rule_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách khoản phụ cấp.
    public Task<List<EmployeeSeniorityAllowanceDto>> GetAllowancesAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _allowance_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách quy định thưởng.
    public Task<List<RewardRuleDto>> GetRewardRulesAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _reward_rule_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách khoản thưởng.
    public Task<List<EmployeeRewardDto>> GetRewardsAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _reward_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách bảng lương.
    public Task<List<PayrollDto>> GetPayrollAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _payroll_dao.GetAllAsync();
    }

    // TƯ DUY: Trả về danh sách dự án có thể chọn.
    public Task<List<LookupDto>> GetProjectsAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _inputs_dao.GetProjectsAsync();
    }


    // Lưu kết quả tổng hợp theo từng nhân viên/tháng. SQL kiểm tra trùng kỳ.
    // TƯ DUY: Nhận nhân viên, kỳ và công chuẩn, trả về kết quả tổng hợp.
    public async Task<MonthlyAttendanceDto> CalculateMonthlyAttendanceAsync(
        int employee_id, int month, int year, decimal standard_days)
    {
        // Bước 1: Kiểm tra nhân viên, kỳ và số công chuẩn.
        PositiveId(employee_id, "nhân viên");
        var (startDate, endDate) = MonthRange(month, year);
        Number(standard_days, "Ngày công chuẩn", DateTime.DaysInMonth(year, month));
        if (standard_days == 0)
            throw new ArgumentException("Ngày công chuẩn phải lớn hơn 0.");

        // Bước 2: Lấy dữ liệu từng ngày để tính tổng theo kỳ.
        var records = await _inputs_dao.GetDailyAttendanceAsync(employee_id, startDate, endDate);
        if (records.Count == 0)
            throw new InvalidOperationException("Nhân viên chưa có dữ liệu chấm công trong tháng.");

        // Bước 3: Cộng công và tăng ca theo trạng thái của từng ngày.
        AttendanceTotals totals = new AttendanceTotals();
        foreach (var record in records)
        {
            AddAttendanceDay(totals, record.AttendanceStatus, record.WorkDate, record.CheckIn, record.CheckOut);
        }

        return new MonthlyAttendanceDto
        {
            EmployeeId = employee_id, Month = month, Year = year, StandardWorkDays = standard_days,
            ActualWorkDays = totals.ActualDays, PaidLeaveDays = totals.PaidDays, UnpaidLeaveDays = totals.UnpaidDays,
            ApprovedLeaveDays = totals.ApprovedDays, UnapprovedLeaveDays = totals.UnapprovedDays,
            OvertimeHours = Round(totals.OvertimeHours), PayrollWorkDays = totals.ActualDays + totals.PaidDays
        };
    }

    // TƯ DUY: Nhận trạng thái và thời gian một ngày để cộng vào kết quả chấm công.
    private static void AddAttendanceDay(AttendanceTotals totals, string status, DateTime workDate,
        TimeSpan checkIn, TimeSpan checkOut)
    {
        // Bước 1: Cộng đúng loại ngày công và chỉ tính tăng ca với ngày đi làm.
        switch (status.Trim().ToUpperInvariant())
        {
            case "CÓ MẶT":
            case "ĐI LÀM":
                totals.ActualDays++;
                totals.OvertimeHours += CalculateOvertimeHours(checkIn, checkOut);
                break;
            case "NGHỈ HƯỞNG LƯƠNG":
                totals.PaidDays++;
                totals.ApprovedDays++;
                break;
            case "NGHỈ KHÔNG LƯƠNG":
                totals.UnpaidDays++;
                break;
            case "NGHỈ CÓ PHÉP":
                totals.ApprovedDays++;
                totals.UnpaidDays++;
                break;
            case "NGHỈ KHÔNG PHÉP":
                totals.UnapprovedDays++;
                totals.UnpaidDays++;
                break;
            default:
                throw new InvalidOperationException($"Chưa có quy tắc tổng hợp cho trạng thái \"{status}\" ngày {workDate:dd/MM/yyyy}.");
        }
    }

    // TƯ DUY: Nhận giờ vào và ra, trả về số giờ vượt công chuẩn trong ngày.
    private static decimal CalculateOvertimeHours(TimeSpan checkIn, TimeSpan checkOut)
    {
        // Bước 1: Nếu giờ ra nhỏ hơn giờ vào, ca làm kéo dài qua nửa đêm.
        double hours = (checkOut - checkIn).TotalHours;
        if (hours < 0)
        {
            hours += 24;
        }

        // Bước 2: Chỉ cộng phần vượt tám giờ.
        return Math.Max(0, (decimal)hours - StandardDailyHours);
    }

    // Giữ các tổng được cộng dồn trong CalculateMonthlyAttendanceAsync.
    private sealed class AttendanceTotals
    {
        public decimal ActualDays { get; set; }
        public decimal PaidDays { get; set; }
        public decimal UnpaidDays { get; set; }
        public decimal ApprovedDays { get; set; }
        public decimal UnapprovedDays { get; set; }
        public decimal OvertimeHours { get; set; }
    }

    // TƯ DUY: Nhận hồ sơ kỳ cần lưu và trả về Id sau khi lưu.
    public async Task<int> SaveMonthlyAttendanceAsync(
        int id, int employee_id, int month, int year, decimal standard_days)
    {
        // Bước 1: Tổng hợp lại số công trước khi lưu theo Id.
        RecordId(id);
        var item = await CalculateMonthlyAttendanceAsync(employee_id, month, year, standard_days);
        return await _monthly_dao.SaveAsync(item with { Id = id });
    }

    // TƯ DUY: Nhận quy định phụ cấp và trả về Id đã lưu.
    public Task<int> SaveAllowanceRuleAsync(SeniorityAllowanceRuleDto item)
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

    // TƯ DUY: Nhận khoản phụ cấp nhân viên và trả về Id đã lưu.
    public Task<int> SaveAllowanceAsync(EmployeeSeniorityAllowanceDto item)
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

    // TƯ DUY: Nhận quy định thưởng và trả về Id đã lưu.
    public Task<int> SaveRewardRuleAsync(RewardRuleDto item)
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

    // TƯ DUY: Nhận khoản thưởng và trả về Id đã lưu.
    public async Task<int> SaveRewardAsync(EmployeeRewardDto item)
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

    // TƯ DUY: Nhận kỳ công và các khoản nhập tay, trả về bảng lương đã tính.
    public async Task<PayrollDto> CalculatePayrollAsync(int monthly_attendance_id, decimal position_allowance,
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
        var (startDate, endDate) = MonthRange(attendance.Month, attendance.Year);
        if (attendance.StandardWorkDays <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");

        decimal baseSalary = await _inputs_dao.GetBaseSalaryAsync(attendance.EmployeeId, startDate, endDate)
            ?? throw new InvalidOperationException("Nhân viên chưa có hợp đồng hiệu lực trong kỳ lương.");
        var allowances = await _inputs_dao.GetAllowancesAsync(attendance.EmployeeId, startDate, endDate);
        var rewards = await _inputs_dao.GetRewardsAsync(attendance.EmployeeId, startDate, endDate);

        // Bước 3: Tính các khoản theo nhóm và lập bảng lương để trả về.
        return BuildPayroll(attendance, baseSalary, allowances, rewards, position_allowance, penalty, status);
    }

    // TƯ DUY: Nhận dữ liệu kỳ lương đã tải và trả về bảng lương đã tính hoàn chỉnh.
    private static PayrollDto BuildPayroll(MonthlyAttendanceDto attendance, decimal baseSalary,
        List<EmployeeSeniorityAllowanceDto> allowances, List<EmployeeRewardDto> rewards,
        decimal position_allowance, decimal penalty, string status)
    {
        // Bước 1: Cộng riêng các khoản có dự án và các khoản còn lại.
        PayrollAmounts amounts = CalculatePayrollAmounts(attendance, baseSalary, allowances, rewards, position_allowance, penalty);
        int? allowanceId = null;
        if (allowances.Count == 1)
        {
            allowanceId = allowances[0].Id;
        }

        // Bước 2: Gắn số tiền và thông tin kỳ vào bản ghi kết quả.
        return new PayrollDto
        {
            EmployeeId = attendance.EmployeeId, EmployeeName = attendance.EmployeeName,
            // Một cột khóa ngoại chỉ biểu diễn được một khoản. Tổng tiền vẫn gồm mọi khoản trong kỳ.
            AllowanceId = allowanceId,
            MonthlyAttendanceId = attendance.Id,
            SalaryMonth = attendance.Month, SalaryYear = attendance.Year, SalaryQuarter = (attendance.Month - 1) / 3 + 1,
            WorkDays = attendance.PayrollWorkDays, BaseSalary = baseSalary,
            HolidayBonus = amounts.HolidayBonus, ProjectBonus = amounts.ProjectBonus, PositionAllowance = position_allowance,
            SeniorityAllowance = amounts.SeniorityAllowance, ProjectAllowance = amounts.ProjectAllowance,
            Penalty = penalty, NetSalary = amounts.NetSalary, Status = status
        };
    }

    // TƯ DUY: Nhận công, lương gốc và khoản bổ sung, trả về tổng tiền theo từng nhóm.
    private static PayrollAmounts CalculatePayrollAmounts(MonthlyAttendanceDto attendance, decimal baseSalary,
        List<EmployeeSeniorityAllowanceDto> allowances, List<EmployeeRewardDto> rewards,
        decimal position_allowance, decimal penalty)
    {
        // Bước 1: Cộng từng nhóm theo thứ tự tính ban đầu.
        decimal seniorityAllowance = SumAllowances(allowances, false);
        decimal projectAllowance = SumAllowances(allowances, true);
        decimal holidayBonus = SumRewards(rewards, false);
        decimal projectBonus = SumRewards(rewards, true);

        // Bước 2: Tính lương theo công, cộng khoản bổ sung và kiểm tra các tổng.
        // Công thức demo: lương theo công + các khoản thưởng/phụ cấp - tiền phạt.
        decimal salaryByDays = Round(baseSalary * (attendance.PayrollWorkDays / attendance.StandardWorkDays));
        decimal netSalary = Round(salaryByDays + holidayBonus + projectBonus + position_allowance +
            seniorityAllowance + projectAllowance - penalty);
        Number(netSalary, "Lương thực nhận", MaximumMoney);
        Number(projectAllowance, "Tổng phụ cấp dự án", MaximumMoney);
        Number(seniorityAllowance, "Tổng phụ cấp thâm niên", MaximumMoney);
        Number(holidayBonus, "Tổng thưởng lễ/Tết", MaximumMoney);
        Number(projectBonus, "Tổng thưởng dự án", MaximumMoney);
        return new PayrollAmounts
        {
            SeniorityAllowance = seniorityAllowance, ProjectAllowance = projectAllowance,
            HolidayBonus = holidayBonus, ProjectBonus = projectBonus, NetSalary = netSalary
        };
    }

    // TƯ DUY: Nhận các khoản phụ cấp và nhóm cần cộng, trả về tổng tiền nhóm đó.
    private static decimal SumAllowances(List<EmployeeSeniorityAllowanceDto> allowances, bool forProject)
    {
        // Bước 1: Chỉ cộng khoản mang đúng loại liên kết dự án.
        decimal total = 0m;
        foreach (EmployeeSeniorityAllowanceDto allowance in allowances)
        {
            if (allowance.ProjectId.HasValue == forProject)
            {
                total += allowance.AllowanceAmount;
            }
        }
        return total;
    }

    // TƯ DUY: Nhận các khoản thưởng và nhóm cần cộng, trả về tổng tiền nhóm đó.
    private static decimal SumRewards(List<EmployeeRewardDto> rewards, bool forProject)
    {
        // Bước 1: Chỉ cộng khoản thưởng mang đúng loại liên kết dự án.
        decimal total = 0m;
        foreach (EmployeeRewardDto reward in rewards)
        {
            if (reward.ProjectId.HasValue == forProject)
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
    public async Task<int> SavePayrollAsync(int id, int monthly_attendance_id, decimal position_allowance,
        decimal penalty, string status)
    {
        // Bước 1: Tính lại số tiền trước khi lưu bảng lương.
        RecordId(id);
        var item = await CalculatePayrollAsync(monthly_attendance_id, position_allowance, penalty, status);
        return await _payroll_dao.SaveAsync(item with { Id = id });
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa bản chấm công tháng.
    public Task DeleteMonthlyAttendanceAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _monthly_dao.DeleteAsync(PositiveId(id, "bản chấm công tháng"));
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa quy định phụ cấp.
    public Task DeleteAllowanceRuleAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _allowance_rule_dao.DeleteAsync(PositiveId(id, "quy định phụ cấp"));
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa khoản phụ cấp.
    public Task DeleteAllowanceAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _allowance_dao.DeleteAsync(PositiveId(id, "khoản phụ cấp"));
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa quy định thưởng.
    public Task DeleteRewardRuleAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _reward_rule_dao.DeleteAsync(PositiveId(id, "quy định thưởng"));
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa khoản thưởng.
    public Task DeleteRewardAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _reward_dao.DeleteAsync(PositiveId(id, "khoản thưởng"));
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa bảng lương.
    public Task DeletePayrollAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _payroll_dao.DeleteAsync(PositiveId(id, "bảng lương"));
    }


    // TƯ DUY: Nhận danh sách và bộ lọc, trả về các dòng khớp tìm kiếm lương.
    public static List<T> Search<T>(ArrayList source, SalarySearchFilter filter,
        Func<T, string> text, Func<T, decimal> amount)
    {
        // Bước 1: Chuẩn hóa từ khóa và chuẩn bị danh sách trả về.
        string keyword = filter.Keyword.Trim();
        ArgumentNullException.ThrowIfNull(source);
        List<T> matches = new List<T>();

        // Bước 2: Chỉ xét các dòng đúng kiểu và dùng quy tắc lọc cho từng dòng.
        foreach (object? entry in source)
        {
            if (entry is T item && MatchesSalaryFilter(item, filter, keyword, text, amount))
            {
                matches.Add(item);
            }
        }

        return matches;
    }

    // TƯ DUY: Nhận một dòng dữ liệu và bộ lọc, trả về true khi dòng khớp.
    private static bool MatchesSalaryFilter<T>(T item, SalarySearchFilter filter, string keyword,
        Func<T, string> text, Func<T, decimal> amount)
    {
        // Bước 1: Tìm từ khóa trước, kể cả khi người dùng chỉ nhập điều kiện số.
        bool matchesText = text(item).Contains(keyword, StringComparison.OrdinalIgnoreCase);
        bool matches = matchesText;

        // Bước 2: Nếu có giá trị số, dùng kết quả số hoặc ghép với từ khóa.
        if (filter.Value.HasValue)
        {
            bool matchesNumber = MatchesSalaryNumber(amount(item), filter.Value.Value, filter.Comparison);
            if (keyword.Length == 0)
            {
                matches = matchesNumber;
            }
            else if (filter.Join == SalarySearchJoin.All)
            {
                matches = matchesText && matchesNumber;
            }
            else
            {
                matches = matchesText || matchesNumber;
            }
        }

        // Bước 3: Phủ định sau khi đã ghép xong các điều kiện.
        return filter.Negate ? !matches : matches;
    }

    // TƯ DUY: Nhận hai số và toán tử, trả về kết quả so sánh.
    private static bool MatchesSalaryNumber(decimal actual, decimal expected, SalarySearchOperator comparison)
    {
        // Bước 1: Chọn phép so sánh đúng với toán tử trên form.
        switch (comparison)
        {
            case SalarySearchOperator.Equal: return actual == expected;
            case SalarySearchOperator.NotEqual: return actual != expected;
            case SalarySearchOperator.Greater: return actual > expected;
            case SalarySearchOperator.GreaterOrEqual: return actual >= expected;
            case SalarySearchOperator.Less: return actual < expected;
            case SalarySearchOperator.LessOrEqual: return actual <= expected;
            default: throw new ArgumentException("Toán tử tìm kiếm không hợp lệ.");
        }
    }

    // TƯ DUY: Nhận tháng và năm, trả về hai ngày đầu và cuối tháng.
    private static (DateTime StartDate, DateTime EndDate) MonthRange(int month, int year)
    {
        // Bước 1: Kiểm tra phạm vi SQL Server hỗ trợ rồi lập khoảng ngày.
        if (month < 1 || month > 12 || year < 1753 || year > 9999)
            throw new ArgumentException("Kỳ phải có tháng từ 1 đến 12 và năm từ 1753 đến 9999.");
        return (new DateTime(year, month, 1), new DateTime(year, month, DateTime.DaysInMonth(year, month)));
    }

    // TƯ DUY: Nhận Id và tên trường, trả về Id đã kiểm tra.
    private static int PositiveId(int id, string field)
    {
        // Bước 1: Giá trị dương xác định một bản ghi đã có.
        if (id <= 0)
        {
            throw new ArgumentException($"Hãy chọn {field}.");
        }
        return id;
    }

    // TƯ DUY: Nhận Id và báo lỗi nếu Id âm.
    private static void RecordId(int id)
    {
        // Bước 1: Giữ Id bằng 0 cho thao tác thêm mới.
        if (id < 0)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    // TƯ DUY: Nhận nội dung, tên trường và giới hạn, trả về chuỗi đã kiểm tra.
    private static string CleanText(string value, string field, int length, bool required = false)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu trước khi kiểm tra độ dài.
        string clean = value.Trim();
        if (clean.Length > length || (required && clean.Length == 0))
            throw new ArgumentException($"{field} phải hợp lệ và có tối đa {length} ký tự.");
        return clean;
    }

    // TƯ DUY: Nhận số tiền hoặc công và báo lỗi nếu vượt giới hạn.
    private static void Number(decimal value, string field, decimal maximum)
    {
        // Bước 1: Kiểm tra phạm vi và số chữ số thập phân.
        if (value < 0 || value > maximum || Round(value) != value)
            throw new ArgumentException($"{field} phải từ 0 đến {maximum:N2}, tối đa hai chữ số thập phân.");
    }

    // TƯ DUY: Nhận một số và trả về kết quả làm tròn hai chữ số thập phân.
    private static decimal Round(decimal value)
    {
        // Bước 1: Khi đúng giữa hai mức, làm tròn theo hướng ra xa số 0.
        return decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
