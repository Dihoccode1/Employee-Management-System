using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class EmployeeSeniorityAllowanceDao(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => _sql.GetNextIdPreviewAsync("dbo.EmployeeSeniorityAllowances_KeySequence", "PCNV");

    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<EmployeeSeniorityAllowance>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.EmployeeAllowance_ID, s.Employee_ID, s.AllowanceRule_ID, s.Project_ID,
               s.AllowanceAmount, s.StartDate, s.EndDate, s.Reason,
               s.PaymentStatus, e.Employee_ID + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.EmployeeSeniorityAllowances AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        JOIN dbo.SeniorityAllowanceRules AS r ON r.AllowanceRule_ID = s.AllowanceRule_ID
        LEFT JOIN dbo.Projects AS p ON p.Project_ID = s.Project_ID
        ORDER BY s.EmployeeAllowance_ID DESC;
        """, ReadItem);

    public Task<string> SaveAsync(EmployeeSeniorityAllowance item) => _sql.SaveAsync(
        string.IsNullOrEmpty(item.Id)
            ? """
            INSERT dbo.EmployeeSeniorityAllowances (Employee_ID, AllowanceRule_ID, Project_ID, AllowanceAmount,
                StartDate, EndDate, Reason, PaymentStatus)
            OUTPUT INSERTED.EmployeeAllowance_ID
            VALUES (@EmployeeId, @AllowanceRuleId, @ProjectId, @AllowanceAmount,
                @StartDate, @EndDate, @Reason, @PaymentStatus);
            """
            : """
            UPDATE dbo.EmployeeSeniorityAllowances
            SET Employee_ID = @EmployeeId, AllowanceRule_ID = @AllowanceRuleId, Project_ID = @ProjectId,
                AllowanceAmount = @AllowanceAmount, StartDate = @StartDate, EndDate = @EndDate,
                Reason = @Reason, PaymentStatus = @PaymentStatus
            OUTPUT INSERTED.EmployeeAllowance_ID
            WHERE EmployeeAllowance_ID = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(string id) => _sql.DeleteAsync("DELETE dbo.EmployeeSeniorityAllowances WHERE EmployeeAllowance_ID = @Id;", id);

    private static EmployeeSeniorityAllowance ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetString(0),
        EmployeeId = reader.GetString(1),
        AllowanceRuleId = reader.GetString(2),
        ProjectId = reader.IsDBNull(3) ? null : reader.GetString(3),
        AllowanceAmount = reader.GetDecimal(4),
        StartDate = reader.GetDateTime(5),
        EndDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
        Reason = reader.GetString(7),
        PaymentStatus = reader.GetString(8),
        EmployeeName = reader.GetString(9),
        RuleName = reader.GetString(10),
        ProjectName = reader.GetString(11)
    };

    private static void AddParameters(SqlCommand command, EmployeeSeniorityAllowance item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = item.EmployeeId;
        command.Parameters.Add("@AllowanceRuleId", SqlDbType.VarChar, 25).Value = item.AllowanceRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = (object?)item.ProjectId ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount, 18);
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)item.EndDate?.Date ?? DBNull.Value;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = item.Reason;
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = item.PaymentStatus;
    }
}
