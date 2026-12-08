namespace DAO;

// Dùng lại DAO thực thể và cùng MyConnection, không lặp câu SQL trong GUI/BUS.
public sealed class StatisticsDAO(MyConnection connection_factory)
{
    public async Task<StatisticsSourceData> ReadAsync(string report_type, CancellationToken cancellation_token = default)
    {
        cancellation_token.ThrowIfCancellationRequested();
        StatisticsSourceData source = report_type switch
        {
            "PAYROLL" => new() { Payroll = await new BangLuongDAO(connection_factory).DocDanhSachAsync(),
                Employees = await new EmployeeDAO(connection_factory).GetAllAsync(cancellation_token) },
            "PAYROLL_DEPARTMENT" => new()
            {
                Payroll = await new BangLuongDAO(connection_factory).DocDanhSachAsync(),
                Employees = await new EmployeeDAO(connection_factory).GetAllAsync(cancellation_token)
            },
            "EMPLOYEES" => new() { Employees = await new EmployeeDAO(connection_factory).GetAllAsync(cancellation_token) },
            "ATTENDANCE" => new() { Attendance = await new MonthlyAttendanceDAO(connection_factory).GetAllAsync(),
                Employees = await new EmployeeDAO(connection_factory).GetAllAsync(cancellation_token) },
            _ => throw new ArgumentException("Loại thống kê không hợp lệ.")
        };
        cancellation_token.ThrowIfCancellationRequested();
        return source;
    }
}
