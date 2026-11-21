using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.EmployeeSeniorityAllowances;

public sealed class EmployeeSeniorityAllowanceDao(MyConnection connection_factory)
{
    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<EmployeeSeniorityAllowanceDto>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.Id, s.EmployeeId, s.AllowanceRuleId, s.ProjectId,
               s.AllowanceAmount, s.StartDate, s.EndDate, s.Reason,
               s.PaymentStatus, e.EmployeeCode + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.EmployeeSeniorityAllowances AS s
        JOIN dbo.Employees AS e ON e.Id = s.EmployeeId
        JOIN dbo.SeniorityAllowanceRules AS r ON r.Id = s.AllowanceRuleId
        LEFT JOIN dbo.Projects AS p ON p.Id = s.ProjectId
        ORDER BY s.Id DESC;
        """, ReadItem);

    public Task<int> SaveAsync(EmployeeSeniorityAllowanceDto item) => _sql.SaveAsync(
        item.Id == 0
            ? """
            INSERT dbo.EmployeeSeniorityAllowances (EmployeeId, AllowanceRuleId, ProjectId, AllowanceAmount,
                StartDate, EndDate, Reason, PaymentStatus)
            OUTPUT INSERTED.Id
            VALUES (@EmployeeId, @AllowanceRuleId, @ProjectId, @AllowanceAmount,
                @StartDate, @EndDate, @Reason, @PaymentStatus);
            """
            : """
            UPDATE dbo.EmployeeSeniorityAllowances
            SET EmployeeId = @EmployeeId, AllowanceRuleId = @AllowanceRuleId, ProjectId = @ProjectId,
                AllowanceAmount = @AllowanceAmount, StartDate = @StartDate, EndDate = @EndDate,
                Reason = @Reason, PaymentStatus = @PaymentStatus
            OUTPUT INSERTED.Id
            WHERE Id = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(int id) => _sql.DeleteAsync("DELETE dbo.EmployeeSeniorityAllowances WHERE Id = @Id;", id);

    private static EmployeeSeniorityAllowanceDto ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        EmployeeId = reader.GetInt32(1),
        AllowanceRuleId = reader.GetInt32(2),
        ProjectId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
        AllowanceAmount = reader.GetDecimal(4),
        StartDate = reader.GetDateTime(5),
        EndDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
        Reason = reader.GetString(7),
        PaymentStatus = reader.GetString(8),
        EmployeeName = reader.GetString(9),
        RuleName = reader.GetString(10),
        ProjectName = reader.GetString(11)
    };

    private static void AddParameters(SqlCommand command, EmployeeSeniorityAllowanceDto item)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@AllowanceRuleId", SqlDbType.Int).Value = item.AllowanceRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.Int).Value = (object?)item.ProjectId ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount, 18);
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)item.EndDate?.Date ?? DBNull.Value;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = item.Reason;
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = item.PaymentStatus;
    }
}
