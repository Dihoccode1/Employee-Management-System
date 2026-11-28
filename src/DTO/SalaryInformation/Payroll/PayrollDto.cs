namespace DTO.SalaryInformation.Payroll;

// Mang dữ liệu bảng lương giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed record PayrollDto
{
    public int Id { get; init; }
    public int EmployeeId { get; init; }
    public int? AllowanceId { get; init; }
    public int MonthlyAttendanceId { get; init; }
    public int SalaryMonth { get; init; }
    public int SalaryYear { get; init; }
    public int SalaryQuarter { get; init; }
    public decimal WorkDays { get; init; }
    public decimal HolidayBonus { get; init; }
    public decimal ProjectBonus { get; init; }
    public decimal PositionAllowance { get; init; }
    public decimal SeniorityAllowance { get; init; }
    public decimal ProjectAllowance { get; init; }
    public decimal Penalty { get; init; }
    public decimal BaseSalary { get; init; }
    public decimal NetSalary { get; init; }
    public string Status { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
}
