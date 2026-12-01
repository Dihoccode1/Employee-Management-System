namespace DAO;

public sealed record Payroll
{
    public string Id { get; init; } = string.Empty;
    public string EmployeeId { get; init; } = string.Empty;
    public string? AllowanceId { get; init; }
    public string MonthlyAttendanceId { get; init; } = string.Empty;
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
