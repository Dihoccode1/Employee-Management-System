using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.EmployeeRewards;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.EmployeeRewards;

public sealed class EmployeeRewardDao(MyConnection connection_factory)
{
    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<EmployeeRewardDto>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.Id, s.EmployeeId, s.RewardRuleId, s.ProjectId,
               s.RewardDate, s.Reason, s.RewardAmount, s.PaymentStatus,
               e.EmployeeCode + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.EmployeeRewards AS s
        JOIN dbo.Employees AS e ON e.Id = s.EmployeeId
        JOIN dbo.RewardRules AS r ON r.Id = s.RewardRuleId
        LEFT JOIN dbo.Projects AS p ON p.Id = s.ProjectId
        ORDER BY s.Id DESC;
        """, ReadItem);

    public Task<int> SaveAsync(EmployeeRewardDto item) => _sql.SaveAsync(
        item.Id == 0
            ? """
            INSERT dbo.EmployeeRewards (EmployeeId, RewardRuleId, ProjectId, RewardDate,
                Reason, RewardAmount, PaymentStatus)
            OUTPUT INSERTED.Id
            VALUES (@EmployeeId, @RewardRuleId, @ProjectId, @RewardDate,
                @Reason, @RewardAmount, @PaymentStatus);
            """
            : """
            UPDATE dbo.EmployeeRewards
            SET EmployeeId = @EmployeeId, RewardRuleId = @RewardRuleId, ProjectId = @ProjectId,
                RewardDate = @RewardDate, Reason = @Reason, RewardAmount = @RewardAmount,
                PaymentStatus = @PaymentStatus
            OUTPUT INSERTED.Id
            WHERE Id = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(int id) => _sql.DeleteAsync("DELETE dbo.EmployeeRewards WHERE Id = @Id;", id);

    private static EmployeeRewardDto ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        EmployeeId = reader.GetInt32(1),
        RewardRuleId = reader.GetInt32(2),
        ProjectId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
        RewardDate = reader.GetDateTime(4),
        Reason = reader.GetString(5),
        RewardAmount = reader.GetDecimal(6),
        PaymentStatus = reader.GetString(7),
        EmployeeName = reader.GetString(8),
        RuleName = reader.GetString(9),
        ProjectName = reader.GetString(10)
    };

    private static void AddParameters(SqlCommand command, EmployeeRewardDto item)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@RewardRuleId", SqlDbType.Int).Value = item.RewardRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.Int).Value = (object?)item.ProjectId ?? DBNull.Value;
        command.Parameters.Add("@RewardDate", SqlDbType.Date).Value = item.RewardDate.Date;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = item.Reason;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", item.RewardAmount, 18);
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = item.PaymentStatus;
    }
}
