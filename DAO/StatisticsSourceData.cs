namespace DAO;

// Chỉ nạp các nguồn cần cho loại báo cáo được chọn.
public sealed class StatisticsSourceData
{
    public IReadOnlyList<Payroll> Payroll { get; init; } = [];
    public IReadOnlyList<Employee> Employees { get; init; } = [];
    public IReadOnlyList<MonthlyAttendance> Attendance { get; init; } = [];
}
