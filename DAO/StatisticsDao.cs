namespace DAO;

// Dùng lại DAO thực thể và cùng MyConnection, không lặp câu SQL trong GUI/BUS.
public sealed class StatisticsDao(MyConnection connection_factory)
{
    public async Task<StatisticsSourceData> ReadAsync(string report_type, CancellationToken cancellation_token = default)
    {
        cancellation_token.ThrowIfCancellationRequested();
        StatisticsSourceData source = report_type switch
        {
            "PAYROLL" => new() { Payroll = await new BangLuongDAO(connection_factory).DocDanhSachAsync() },
            "PAYROLL_DEPARTMENT" => new()
            {
                Payroll = await new BangLuongDAO(connection_factory).DocDanhSachAsync(),
                Employees = await new EmployeeDao(connection_factory).GetAllAsync(cancellation_token)
            },
            "EMPLOYEES" => new() { Employees = await new EmployeeDao(connection_factory).GetAllAsync(cancellation_token) },
            "ATTENDANCE" => new() { Attendance = await new MonthlyAttendanceDao(connection_factory).GetAllAsync() },
            _ => throw new ArgumentException("Loại thống kê không hợp lệ.")
        };
        cancellation_token.ThrowIfCancellationRequested();
        return source;
    }
}
