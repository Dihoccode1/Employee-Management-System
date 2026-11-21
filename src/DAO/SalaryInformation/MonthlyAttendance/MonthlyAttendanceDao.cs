using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.MonthlyAttendance;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.MonthlyAttendance;

public sealed class MonthlyAttendanceDao(MyConnection connection_factory)
{
    private readonly SalarySql _sql = new(connection_factory);

    private const string SelectSql = """
        SELECT s.Id, s.EmployeeId, s.[Month], s.[Year],
               s.StandardWorkDays, s.ActualWorkDays, s.PaidLeaveDays, s.UnpaidLeaveDays,
               s.ApprovedLeaveDays, s.UnapprovedLeaveDays, s.OvertimeHours, s.PayrollWorkDays,
               e.EmployeeCode + N' - ' + e.FullName AS EmployeeName
        FROM dbo.MonthlyAttendance AS s
        JOIN dbo.Employees AS e ON e.Id = s.EmployeeId
        """;

    public Task<List<MonthlyAttendanceDto>> GetAllAsync() =>
        _sql.ReadAsync(SelectSql + " ORDER BY s.Id DESC;", ReadItem);

    public async Task<MonthlyAttendanceDto?> GetByIdAsync(int id)
    {
        var items = await _sql.ReadAsync(SelectSql + " WHERE s.Id = @Id;", ReadItem,
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);
        return items.SingleOrDefault();
    }

    public Task<int> SaveAsync(MonthlyAttendanceDto item) => _sql.SaveAsync(
        item.Id == 0
            ? """
            INSERT dbo.MonthlyAttendance (EmployeeId, [Month], [Year], StandardWorkDays,
                ActualWorkDays, PaidLeaveDays, UnpaidLeaveDays, ApprovedLeaveDays,
                UnapprovedLeaveDays, OvertimeHours, PayrollWorkDays)
            OUTPUT INSERTED.Id
            VALUES (@EmployeeId, @Month, @Year, @StandardWorkDays,
                @ActualWorkDays, @PaidLeaveDays, @UnpaidLeaveDays, @ApprovedLeaveDays,
                @UnapprovedLeaveDays, @OvertimeHours, @PayrollWorkDays);
            """
            : """
            UPDATE dbo.MonthlyAttendance
            SET EmployeeId = @EmployeeId, [Month] = @Month, [Year] = @Year,
                StandardWorkDays = @StandardWorkDays, ActualWorkDays = @ActualWorkDays, PaidLeaveDays = @PaidLeaveDays,
                UnpaidLeaveDays = @UnpaidLeaveDays, ApprovedLeaveDays = @ApprovedLeaveDays, UnapprovedLeaveDays = @UnapprovedLeaveDays,
                OvertimeHours = @OvertimeHours, PayrollWorkDays = @PayrollWorkDays
            OUTPUT INSERTED.Id
            WHERE Id = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(int id) => _sql.DeleteAsync("DELETE dbo.MonthlyAttendance WHERE Id = @Id;", id);

    private static MonthlyAttendanceDto ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        EmployeeId = reader.GetInt32(1),
        Month = reader.GetInt32(2),
        Year = reader.GetInt32(3),
        StandardWorkDays = reader.GetDecimal(4),
        ActualWorkDays = reader.GetDecimal(5),
        PaidLeaveDays = reader.GetDecimal(6),
        UnpaidLeaveDays = reader.GetDecimal(7),
        ApprovedLeaveDays = reader.GetDecimal(8),
        UnapprovedLeaveDays = reader.GetDecimal(9),
        OvertimeHours = reader.GetDecimal(10),
        PayrollWorkDays = reader.GetDecimal(11),
        EmployeeName = reader.GetString(12)
    };

    private static void AddParameters(SqlCommand command, MonthlyAttendanceDto item)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@Month", SqlDbType.Int).Value = item.Month;
        command.Parameters.Add("@Year", SqlDbType.Int).Value = item.Year;
        SqlParameterHelper.AddDecimal(command, "@StandardWorkDays", item.StandardWorkDays, 5);
        SqlParameterHelper.AddDecimal(command, "@ActualWorkDays", item.ActualWorkDays, 5);
        SqlParameterHelper.AddDecimal(command, "@PaidLeaveDays", item.PaidLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@UnpaidLeaveDays", item.UnpaidLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@ApprovedLeaveDays", item.ApprovedLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@UnapprovedLeaveDays", item.UnapprovedLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@OvertimeHours", item.OvertimeHours, 7);
        SqlParameterHelper.AddDecimal(command, "@PayrollWorkDays", item.PayrollWorkDays, 5);
    }
}
