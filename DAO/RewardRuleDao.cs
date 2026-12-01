using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class RewardRuleDao(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => _sql.GetNextIdPreviewAsync("dbo.RewardRules_KeySequence", "QDT");

    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<RewardRule>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.RewardRule_ID, s.Name, s.Description, s.MinimumWorkDays,
               s.RewardConditions, s.RewardAmount, s.EffectiveDate
        FROM dbo.RewardRules AS s
        ORDER BY s.RewardRule_ID DESC;
        """, ReadItem);

    public Task<string> SaveAsync(RewardRule item) => _sql.SaveAsync(
        string.IsNullOrEmpty(item.Id)
            ? """
            INSERT dbo.RewardRules (Name, Description, MinimumWorkDays, RewardConditions,
                RewardAmount, EffectiveDate)
            OUTPUT INSERTED.RewardRule_ID
            VALUES (@Name, @Description, @MinimumWorkDays, @RewardConditions,
                @RewardAmount, @EffectiveDate);
            """
            : """
            UPDATE dbo.RewardRules
            SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                RewardConditions = @RewardConditions, RewardAmount = @RewardAmount, EffectiveDate = @EffectiveDate
            OUTPUT INSERTED.RewardRule_ID
            WHERE RewardRule_ID = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(string id) => _sql.DeleteAsync("DELETE dbo.RewardRules WHERE RewardRule_ID = @Id;", id);

    private static RewardRule ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetString(0),
        Name = reader.GetString(1),
        Description = reader.GetString(2),
        MinimumWorkDays = reader.GetDecimal(3),
        RewardConditions = reader.GetString(4),
        RewardAmount = reader.GetDecimal(5),
        EffectiveDate = reader.GetDateTime(6)
    };

    private static void AddParameters(SqlCommand command, RewardRule item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@MinimumWorkDays", item.MinimumWorkDays, 5);
        command.Parameters.Add("@RewardConditions", SqlDbType.NVarChar, 500).Value = item.RewardConditions;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", item.RewardAmount, 18);
        command.Parameters.Add("@EffectiveDate", SqlDbType.Date).Value = item.EffectiveDate.Date;
    }
}
