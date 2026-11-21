using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.RewardRules;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.RewardRules;

public sealed class RewardRuleDao(MyConnection connection_factory)
{
    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<RewardRuleDto>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.Id, s.Name, s.Description, s.MinimumWorkDays,
               s.RewardConditions, s.RewardAmount, s.EffectiveDate
        FROM dbo.RewardRules AS s
        ORDER BY s.Id DESC;
        """, ReadItem);

    public Task<int> SaveAsync(RewardRuleDto item) => _sql.SaveAsync(
        item.Id == 0
            ? """
            INSERT dbo.RewardRules (Name, Description, MinimumWorkDays, RewardConditions,
                RewardAmount, EffectiveDate)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Description, @MinimumWorkDays, @RewardConditions,
                @RewardAmount, @EffectiveDate);
            """
            : """
            UPDATE dbo.RewardRules
            SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                RewardConditions = @RewardConditions, RewardAmount = @RewardAmount, EffectiveDate = @EffectiveDate
            OUTPUT INSERTED.Id
            WHERE Id = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(int id) => _sql.DeleteAsync("DELETE dbo.RewardRules WHERE Id = @Id;", id);

    private static RewardRuleDto ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Description = reader.GetString(2),
        MinimumWorkDays = reader.GetDecimal(3),
        RewardConditions = reader.GetString(4),
        RewardAmount = reader.GetDecimal(5),
        EffectiveDate = reader.GetDateTime(6)
    };

    private static void AddParameters(SqlCommand command, RewardRuleDto item)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@MinimumWorkDays", item.MinimumWorkDays, 5);
        command.Parameters.Add("@RewardConditions", SqlDbType.NVarChar, 500).Value = item.RewardConditions;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", item.RewardAmount, 18);
        command.Parameters.Add("@EffectiveDate", SqlDbType.Date).Value = item.EffectiveDate.Date;
    }
}
