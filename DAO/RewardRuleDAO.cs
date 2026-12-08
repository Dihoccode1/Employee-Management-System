using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class RewardRuleDAO(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => _sql.GetNextIdPreviewAsync("dbo.RewardRules_KeySequence", "QDT");

    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<RewardRule>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.RewardRule_ID, s.Name, s.Description, s.MinimumWorkDays,
               s.RewardConditions, s.RewardAmount, s.EffectiveDate, s.RewardKind,s.RewardMonth,s.RewardDay,s.RepeatAnnually
        FROM dbo.QuyDinhKhenThuong AS s
        ORDER BY s.RewardRule_ID DESC;
        """, ReadItem);

    public Task<string> SaveAsync(RewardRule item) => _sql.SaveAsync(
        string.IsNullOrEmpty(item.Id)
            ? """
            INSERT dbo.QuyDinhKhenThuong (Name, Description, MinimumWorkDays, RewardConditions,
                RewardAmount, EffectiveDate, RewardKind, RewardMonth, RewardDay, RepeatAnnually)
            OUTPUT INSERTED.RewardRule_ID
            VALUES (@Name, @Description, @MinimumWorkDays, @RewardConditions,
                @RewardAmount, @EffectiveDate, @RewardKind, @RewardMonth, @RewardDay, @RepeatAnnually);
            """
            : """
            UPDATE dbo.QuyDinhKhenThuong
            SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                RewardConditions = @RewardConditions, RewardAmount = @RewardAmount, EffectiveDate = @EffectiveDate,
                RewardKind=@RewardKind,RewardMonth=@RewardMonth,RewardDay=@RewardDay,RepeatAnnually=@RepeatAnnually
            OUTPUT INSERTED.RewardRule_ID
            WHERE RewardRule_ID = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(string id) => _sql.DeleteAsync("DELETE dbo.QuyDinhKhenThuong WHERE RewardRule_ID = @Id;", id);

    private static RewardRule ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetString(0),
        Name = reader.GetString(1),
        Description = reader.GetString(2),
        MinimumWorkDays = reader.GetDecimal(3),
        RewardCondition = reader.GetString(4),
        RewardAmount = reader.GetDecimal(5),
        EffectiveDate = reader.GetDateTime(6), RewardKind=reader.GetString(7),
        RewardMonth=reader.IsDBNull(8)?null:reader.GetByte(8), RewardDay=reader.IsDBNull(9)?null:reader.GetByte(9),
        RepeatAnnually=reader.GetBoolean(10)
    };

    private static void AddParameters(SqlCommand command, RewardRule item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        command.Parameters.Add("@RewardKind", SqlDbType.VarChar, 20).Value = item.RewardKind;
        command.Parameters.Add("@RewardMonth", SqlDbType.TinyInt).Value = (object?)item.RewardMonth ?? DBNull.Value;
        command.Parameters.Add("@RewardDay", SqlDbType.TinyInt).Value = (object?)item.RewardDay ?? DBNull.Value;
        command.Parameters.Add("@RepeatAnnually", SqlDbType.Bit).Value = item.RepeatAnnually;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@MinimumWorkDays", item.MinimumWorkDays, 5);
        command.Parameters.Add("@RewardConditions", SqlDbType.NVarChar, 500).Value = item.RewardCondition;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", item.RewardAmount, 18);
        command.Parameters.Add("@EffectiveDate", SqlDbType.Date).Value = item.EffectiveDate.Date;
    }
}
