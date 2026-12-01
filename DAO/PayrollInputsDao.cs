using System.Data;

namespace DAO;

public sealed class PayrollInputsDao(MyConnection connection_factory)
{
    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<Attendance>> GetDailyAttendanceAsync(string employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT WorkDate, CheckIn, CheckOut, AttendanceStatus
            FROM dbo.Attendance
            WHERE Employee_ID = @EmployeeId AND WorkDate >= @StartDate AND WorkDate <= @EndDate
            ORDER BY WorkDate;
            """, reader => new Attendance
        {
            WorkDate = reader.GetDateTime(0),
            CheckIn = reader.GetTimeSpan(1),
            CheckOut = reader.GetTimeSpan(2),
            AttendanceStatus = reader.GetString(3)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    // Lương hiện hành được quản lý tại hồ sơ nhân viên; không cần lập hợp đồng.
    public async Task<decimal?> GetBaseSalaryAsync(string employee_id)
    {
        var salaries = await _sql.ReadAsync("""
            SELECT CurrentBaseSalary
            FROM dbo.Employees
            WHERE Employee_ID = @EmployeeId;
            """, reader => reader.GetDecimal(0), command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
        });

        return salaries.Count == 0 ? null : salaries[0];
    }

    public Task<List<EmployeeSeniorityAllowance>> GetAllowancesAsync(string employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT EmployeeAllowance_ID, Project_ID, AllowanceAmount
            FROM dbo.EmployeeSeniorityAllowances
            WHERE Employee_ID = @EmployeeId AND StartDate <= @EndDate
                AND (EndDate IS NULL OR EndDate >= @StartDate)
            ORDER BY EmployeeAllowance_ID;
            """, reader => new EmployeeSeniorityAllowance
        {
            Id = reader.GetString(0),
            ProjectId = reader.IsDBNull(1) ? null : reader.GetString(1),
            AllowanceAmount = reader.GetDecimal(2)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    public Task<List<EmployeeReward>> GetRewardsAsync(string employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT Project_ID, RewardAmount
            FROM dbo.EmployeeRewards
            WHERE Employee_ID = @EmployeeId AND RewardDate >= @StartDate AND RewardDate <= @EndDate;
            """, reader => new EmployeeReward
        {
            ProjectId = reader.IsDBNull(0) ? null : reader.GetString(0),
            RewardAmount = reader.GetDecimal(1)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    public Task<List<Lookup>> GetProjectsAsync() =>
        _sql.ReadAsync("SELECT Project_ID, Name FROM dbo.Projects ORDER BY Name;",
            reader => new Lookup { Id = reader.GetString(0), Name = reader.GetString(1) });
}
