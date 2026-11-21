using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.Attendance;
using DTO.SalaryInformation.EmployeeRewards;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;

namespace DAO.SalaryInformation.Payroll;

public sealed class PayrollInputsDao(MyConnection connection_factory)
{
    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<AttendanceDto>> GetDailyAttendanceAsync(int employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT WorkDate, CheckIn, CheckOut, AttendanceStatus
            FROM dbo.Attendance
            WHERE EmployeeId = @EmployeeId AND WorkDate >= @StartDate AND WorkDate <= @EndDate
            ORDER BY WorkDate;
            """, reader => new AttendanceDto
        {
            WorkDate = reader.GetDateTime(0),
            CheckIn = reader.GetTimeSpan(1),
            CheckOut = reader.GetTimeSpan(2),
            AttendanceStatus = reader.GetString(3)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    public async Task<decimal?> GetBaseSalaryAsync(int employee_id, DateTime start_date, DateTime end_date)
    {
        var salaries = await _sql.ReadAsync("""
            SELECT TOP (1) BaseSalary
            FROM dbo.Contracts
            WHERE EmployeeId = @EmployeeId AND StartDate <= @EndDate
                AND (EndDate IS NULL OR EndDate >= @StartDate)
            ORDER BY StartDate DESC, Id DESC;
            """, reader => reader.GetDecimal(0), command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

        return salaries.Count == 0 ? null : salaries[0];
    }

    public Task<List<EmployeeSeniorityAllowanceDto>> GetAllowancesAsync(int employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT Id, ProjectId, AllowanceAmount
            FROM dbo.EmployeeSeniorityAllowances
            WHERE EmployeeId = @EmployeeId AND StartDate <= @EndDate
                AND (EndDate IS NULL OR EndDate >= @StartDate)
            ORDER BY Id;
            """, reader => new EmployeeSeniorityAllowanceDto
        {
            Id = reader.GetInt32(0),
            ProjectId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
            AllowanceAmount = reader.GetDecimal(2)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    public Task<List<EmployeeRewardDto>> GetRewardsAsync(int employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT ProjectId, RewardAmount
            FROM dbo.EmployeeRewards
            WHERE EmployeeId = @EmployeeId AND RewardDate >= @StartDate AND RewardDate <= @EndDate;
            """, reader => new EmployeeRewardDto
        {
            ProjectId = reader.IsDBNull(0) ? null : reader.GetInt32(0),
            RewardAmount = reader.GetDecimal(1)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    public Task<List<DTO.ProjectManagement.LookupDto>> GetProjectsAsync() =>
        _sql.ReadAsync("SELECT Id, Name FROM dbo.Projects ORDER BY Name;",
            reader => new DTO.ProjectManagement.LookupDto { Id = reader.GetInt32(0), Name = reader.GetString(1) });
}
