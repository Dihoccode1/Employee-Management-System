using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của ChamCongThang; DAO chịu trách nhiệm SQL.
public sealed class MonthlyAttendanceBUS
{
    private readonly MonthlyAttendanceDAO _monthly_dao;
    private readonly PayrollInputsDAO _inputs_dao;
    private readonly SystemParameterBUS? _parameter_service;

    public MonthlyAttendanceBUS(MonthlyAttendanceDAO monthly_dao, PayrollInputsDAO inputs_dao,
        ISystemParameterDAO? parameter_dao = null)
    {
        _monthly_dao = monthly_dao;
        _inputs_dao = inputs_dao;
        _parameter_service = parameter_dao is null ? null : new SystemParameterBUS(parameter_dao);
    }

    public Task<List<MonthlyAttendance>> GetAllAsync() => _monthly_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => _monthly_dao.GetNextIdPreviewAsync();

    // Lịch làm việc thứ Hai đến thứ Bảy, cùng quy tắc với dữ liệu chấm công hiện có.
    public static int CalculateStandardWorkDays(int month, int year)
    {
        var (head, last) = MonthRange(month, year);
        return Enumerable.Range(0, last.Day).Count(n => head.AddDays(n).DayOfWeek != DayOfWeek.Sunday);
    }

    public static MonthlyAttendance ValidateManualEntry(MonthlyAttendance item)
    {
        ArgumentNullException.ThrowIfNull(item);
        RecordId(item.Id);
        string employee_id = CleanText(item.EmployeeId, "Mã nhân viên", 25, true).ToUpperInvariant();
        decimal standard = CalculateStandardWorkDays(item.Month, item.Year);
        foreach (var (number, label) in new[] { (item.ActualWorkDays,"Ngày đi làm"), (item.PaidLeaveDays,"Nghỉ hưởng lương"),
            (item.UnpaidLeaveDays,"Nghỉ không lương"), (item.ApprovedLeaveDays,"Nghỉ có phép"), (item.UnapprovedLeaveDays,"Nghỉ không phép") })
            Number(number, label, standard);
        Number(item.OvertimeHours, "Giờ tăng ca", DateTime.DaysInMonth(item.Year, item.Month) * 24);
        if (item.ActualWorkDays + item.PaidLeaveDays + item.UnpaidLeaveDays != standard)
            throw new ArgumentException($"Đi làm + nghỉ hưởng lương + nghỉ không lương phải bằng {standard} ngày công chuẩn.");
        if (item.ApprovedLeaveDays < item.PaidLeaveDays
            || item.ApprovedLeaveDays - item.PaidLeaveDays + item.UnapprovedLeaveDays != item.UnpaidLeaveDays)
            throw new ArgumentException("Nghỉ có phép phải bao gồm nghỉ hưởng lương. Nghỉ có phép - nghỉ hưởng lương + nghỉ không phép phải bằng nghỉ không lương.");
        if (item.ActualWorkDays == 0 && item.OvertimeHours > 0)
            throw new ArgumentException("Không có ngày đi làm thì không được nhập giờ tăng ca.");
        return item with { EmployeeId = employee_id, StandardWorkDays = standard,
            PayrollWorkDays = item.ActualWorkDays + item.PaidLeaveDays };
    }

    // Lưu đúng số người dùng nhập, không ghi đè bằng dữ liệu chấm công ngày.
    public async Task<string> SaveAsync(MonthlyAttendance item)
    {
        item = ValidateManualEntry(item);
        if(string.IsNullOrEmpty(item.Id)) CreationPeriodValidation.Period(item.Month,item.Year,"Kỳ chấm công tháng");
        if (await _inputs_dao.GetPayrollProfileAsync(item.EmployeeId) is null)
            throw new ArgumentException("Mã nhân viên không tồn tại. Hãy nhập mã hoặc chọn từ gợi ý.");
        if (await _monthly_dao.PeriodExistsAsync(item.EmployeeId, item.Month, item.Year, item.Id))
            throw new InvalidOperationException("Nhân viên đã có chấm công tháng này. Hãy chọn Sửa để cập nhật.");
        return await _monthly_dao.SaveAsync(item);
    }

    public async Task<MonthlyAttendance> CalculateAsync(
        string employee_id, int month, int year, decimal standard_days)
    {
        PositiveId(employee_id, "nhân viên");
        var (start_date, end_date) = MonthRange(month, year);
        Number(standard_days, "Ngày công chuẩn", DateTime.DaysInMonth(year, month));
        if (standard_days == 0)
            throw new ArgumentException("Ngày công chuẩn phải lớn hơn 0.");

        var records = await _inputs_dao.GetDailyAttendanceAsync(employee_id, start_date, end_date);
        if (records.Count == 0)
            throw new InvalidOperationException("Nhân viên chưa có dữ liệu chấm công trong tháng.");

        // Đọc tham số đang lưu trong SQL Server thay vì cố định 8 giờ cho mọi cấu hình.
        decimal standard_daily_hours = _parameter_service is null ? 8
            : await _parameter_service.GetDecimalValueAsync("STANDARD_WORK_HOURS", 8, CancellationToken.None);
        if (standard_daily_hours is <= 0 or > 24)
            throw new InvalidOperationException("Tham số giờ làm việc chuẩn phải lớn hơn 0 và không quá 24 giờ.");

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
                    overtime += Math.Max(0, (decimal)hours - standard_daily_hours);
                    break;
                case "NGHỈ HƯỞNG LƯƠNG":
                    paid_days++;
                    approved_days++;
                    break;
                case "NGHỈ KHÔNG LƯƠNG":
                    // Có giờ làm thì đây là nghỉ một phần ngày; 00:00–00:00 vẫn là nghỉ cả ngày.
                    decimal worked_hours = (decimal)(record.CheckOut - record.CheckIn).TotalHours;
                    if (worked_hours < 0) worked_hours += 24;
                    decimal worked_fraction = Math.Round(Math.Min(worked_hours / standard_daily_hours, 1m), 2,
                        MidpointRounding.AwayFromZero);
                    actual_days += worked_fraction;
                    unpaid_days += 1m - worked_fraction;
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

        return new MonthlyAttendance
        {
            EmployeeId = employee_id,
            Month = month,
            Year = year,
            StandardWorkDays = standard_days,
            ActualWorkDays = actual_days,
            PaidLeaveDays = paid_days,
            UnpaidLeaveDays = unpaid_days,
            ApprovedLeaveDays = approved_days,
            UnapprovedLeaveDays = unapproved_days,
            OvertimeHours = Round(overtime),
            PayrollWorkDays = actual_days + paid_days
        };
    }

    public async Task<string> SaveAsync(
        string id, string employee_id, int month, int year, decimal standard_days)
    {
        RecordId(id);
        if(string.IsNullOrEmpty(id)) CreationPeriodValidation.Period(month,year,"Kỳ chấm công tháng");
        var item = await CalculateAsync(employee_id, month, year, standard_days);
        return await _monthly_dao.SaveAsync(item with { Id = id });
    }

    public Task DeleteAsync(string id) => _monthly_dao.DeleteAsync(PositiveId(id, "bản chấm công tháng"));
}
