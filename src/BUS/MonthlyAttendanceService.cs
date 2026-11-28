using BUS.Common;
using DAO;
using DAO.Common;
using DTO.SalaryInformation.MonthlyAttendance;
using static BUS.Common.SalaryValidation;

namespace BUS;

// BUS riêng của MonthlyAttendance: kiểm tra và xử lý nghiệp vụ trước khi gọi DAO.
public sealed class MonthlyAttendanceService
{
    private const decimal StandardDailyHours = 8;
    private readonly MonthlyAttendanceDao _monthly_dao;
    private readonly PayrollInputsDao _inputs_dao;

    public MonthlyAttendanceService(MonthlyAttendanceDao monthly_dao, PayrollInputsDao inputs_dao)
    {
        _monthly_dao = monthly_dao;
        _inputs_dao = inputs_dao;
    }

    // TƯ DUY: Trả về danh sách chấm công theo tháng.
    public Task<List<MonthlyAttendanceDto>> GetAllAsync()
    {
        // Bước 1: Lấy dữ liệu đã lưu từ DAO.
        return _monthly_dao.GetAllAsync();
    }

    // Lưu kết quả tổng hợp theo từng nhân viên/tháng. SQL kiểm tra trùng kỳ.
    // TƯ DUY: Nhận nhân viên, kỳ và công chuẩn, trả về kết quả tổng hợp.
    public async Task<MonthlyAttendanceDto> CalculateAsync(
        int employee_id, int month, int year, decimal standard_days)
    {
        // Bước 1: Kiểm tra nhân viên, kỳ và số công chuẩn.
        PositiveId(employee_id, "nhân viên");
        var (start_date, end_date) = MonthRange(month, year);
        Number(standard_days, "Ngày công chuẩn", DateTime.DaysInMonth(year, month));
        if (standard_days == 0)
            throw new ArgumentException("Ngày công chuẩn phải lớn hơn 0.");

        // Bước 2: Lấy dữ liệu từng ngày để tính tổng theo kỳ.
        var records = await _inputs_dao.GetDailyAttendanceAsync(employee_id, start_date, end_date);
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
    private static void AddAttendanceDay(AttendanceTotals totals, string status, DateTime work_date,
        TimeSpan check_in, TimeSpan check_out)
    {
        // Bước 1: Cộng đúng loại ngày công và chỉ tính tăng ca với ngày đi làm.
        switch (status.Trim().ToUpperInvariant())
        {
            case "CÓ MẶT":
            case "ĐI LÀM":
                totals.ActualDays++;
                totals.OvertimeHours += CalculateOvertimeHours(check_in, check_out);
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
                throw new InvalidOperationException($"Chưa có quy tắc tổng hợp cho trạng thái \"{status}\" ngày {work_date:dd/MM/yyyy}.");
        }
    }

    // TƯ DUY: Nhận giờ vào và ra, trả về số giờ vượt công chuẩn trong ngày.
    private static decimal CalculateOvertimeHours(TimeSpan check_in, TimeSpan check_out)
    {
        // Bước 1: Nếu giờ ra nhỏ hơn giờ vào, ca làm kéo dài qua nửa đêm.
        double hours = (check_out - check_in).TotalHours;
        if (hours < 0)
        {
            hours += 24;
        }

        // Bước 2: Chỉ cộng phần vượt tám giờ.
        return Math.Max(0, (decimal)hours - StandardDailyHours);
    }

    // Giữ các tổng được cộng dồn trong CalculateAsync.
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
    public async Task<int> SaveAsync(
        int id, int employee_id, int month, int year, decimal standard_days)
    {
        // Bước 1: Tổng hợp lại số công trước khi lưu theo Id.
        RecordId(id);
        var item = await CalculateAsync(employee_id, month, year, standard_days);
        return await _monthly_dao.SaveAsync(item with { Id = id });
    }

    // TƯ DUY: Nhận Id và trả về tác vụ xóa bản chấm công tháng.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO xóa.
        return _monthly_dao.DeleteAsync(PositiveId(id, "bản chấm công tháng"));
    }
}
