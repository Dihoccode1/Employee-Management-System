namespace DAO;

public sealed record MonthlyAttendance
{
    public string Id { get; init; } = string.Empty;
    public string EmployeeId { get; init; } = string.Empty;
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
