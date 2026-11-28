namespace DTO.SalaryInformation.MonthlyAttendance;

// Mang dữ liệu chấm công theo tháng giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed record MonthlyAttendanceDto
{
    public int Id { get; init; }
    public int EmployeeId { get; init; }
    public int Month { get; init; }
    public int Year { get; init; }
    public decimal StandardWorkDays { get; init; }
    public decimal ActualWorkDays { get; init; }
    public decimal PaidLeaveDays { get; init; }
    public decimal UnpaidLeaveDays { get; init; }
    public decimal ApprovedLeaveDays { get; init; }
    public decimal UnapprovedLeaveDays { get; init; }
    public decimal OvertimeHours { get; init; }
    public decimal PayrollWorkDays { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
}
