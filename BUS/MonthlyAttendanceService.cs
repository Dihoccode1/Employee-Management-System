using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của MonthlyAttendance; DAO chịu trách nhiệm SQL.
public sealed class MonthlyAttendanceService
{
    private readonly MonthlyAttendanceDao _monthly_dao;
    private readonly PayrollInputsDao _inputs_dao;
    private readonly SystemParameterService? _parameter_service;

    public MonthlyAttendanceService(MonthlyAttendanceDao monthly_dao, PayrollInputsDao inputs_dao,
        ISystemParameterDao? parameter_dao = null)
    {
        _monthly_dao = monthly_dao;
        _inputs_dao = inputs_dao;
        _parameter_service = parameter_dao is null ? null : new SystemParameterService(parameter_dao);
    }

    public Task<List<MonthlyAttendance>> GetAllAsync() => _monthly_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => _monthly_dao.GetNextIdPreviewAsync();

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
        var item = await CalculateAsync(employee_id, month, year, standard_days);
        return await _monthly_dao.SaveAsync(item with { Id = id });
    }

    public Task DeleteAsync(string id) => _monthly_dao.DeleteAsync(PositiveId(id, "bản chấm công tháng"));
}
