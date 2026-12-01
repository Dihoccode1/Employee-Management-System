using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class EmployeeRewardDao(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => _sql.GetNextIdPreviewAsync("dbo.EmployeeRewards_KeySequence", "KT");

    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<EmployeeReward>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.EmployeeReward_ID, s.Employee_ID, s.RewardRule_ID, s.Project_ID,
               s.RewardDate, s.Reason, s.RewardAmount, s.PaymentStatus,
               e.Employee_ID + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.EmployeeRewards AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        JOIN dbo.RewardRules AS r ON r.RewardRule_ID = s.RewardRule_ID
        LEFT JOIN dbo.Projects AS p ON p.Project_ID = s.Project_ID
        ORDER BY s.EmployeeReward_ID DESC;
        """, ReadItem);

    public Task<string> SaveAsync(EmployeeReward item) => _sql.SaveAsync(
        string.IsNullOrEmpty(item.Id)
            ? """
            INSERT dbo.EmployeeRewards (Employee_ID, RewardRule_ID, Project_ID, RewardDate,
                Reason, RewardAmount, PaymentStatus)
            OUTPUT INSERTED.EmployeeReward_ID
            VALUES (@EmployeeId, @RewardRuleId, @ProjectId, @RewardDate,
                @Reason, @RewardAmount, @PaymentStatus);
            """
            : """
            UPDATE dbo.EmployeeRewards
            SET Employee_ID = @EmployeeId, RewardRule_ID = @RewardRuleId, Project_ID = @ProjectId,
                RewardDate = @RewardDate, Reason = @Reason, RewardAmount = @RewardAmount,
                PaymentStatus = @PaymentStatus
            OUTPUT INSERTED.EmployeeReward_ID
            WHERE EmployeeReward_ID = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(string id) => _sql.DeleteAsync("DELETE dbo.EmployeeRewards WHERE EmployeeReward_ID = @Id;", id);

    private static EmployeeReward ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetString(0),
        EmployeeId = reader.GetString(1),
        RewardRuleId = reader.GetString(2),
        ProjectId = reader.IsDBNull(3) ? null : reader.GetString(3),
        RewardDate = reader.GetDateTime(4),
        Reason = reader.GetString(5),
        RewardAmount = reader.GetDecimal(6),
        PaymentStatus = reader.GetString(7),
        EmployeeName = reader.GetString(8),
        RuleName = reader.GetString(9),
        ProjectName = reader.GetString(10)
    };

    private static void AddParameters(SqlCommand command, EmployeeReward item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = item.EmployeeId;
        command.Parameters.Add("@RewardRuleId", SqlDbType.VarChar, 25).Value = item.RewardRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = (object?)item.ProjectId ?? DBNull.Value;
        command.Parameters.Add("@RewardDate", SqlDbType.Date).Value = item.RewardDate.Date;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = item.Reason;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", item.RewardAmount, 18);
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = item.PaymentStatus;
    }
}
