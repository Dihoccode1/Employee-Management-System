using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class SeniorityAllowanceRuleDAO(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => _sql.GetNextIdPreviewAsync("dbo.SeniorityAllowanceRules_KeySequence", "QDPC");

    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<SeniorityAllowanceRule>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.AllowanceRule_ID, s.Name, s.Description, s.MinimumWorkDays,
               s.EligibilityConditions, s.AllowanceAmount, s.MinimumTenureMonths, s.IsProjectAllowance
        FROM dbo.QuyDinhPhuCap AS s
        ORDER BY s.AllowanceRule_ID DESC;
        """, ReadItem);

    public Task<string> SaveAsync(SeniorityAllowanceRule item) => _sql.SaveAsync(
        string.IsNullOrEmpty(item.Id)
            ? """
            INSERT dbo.QuyDinhPhuCap (Name, Description, MinimumWorkDays, EligibilityConditions,
                AllowanceAmount, MinimumTenureMonths, IsProjectAllowance)
            OUTPUT INSERTED.AllowanceRule_ID
            VALUES (@Name, @Description, @MinimumWorkDays, @EligibilityConditions,
                @AllowanceAmount, @MinimumTenureMonths, @IsProjectAllowance);
            """
            : """
            UPDATE dbo.QuyDinhPhuCap
            SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                EligibilityConditions = @EligibilityConditions, AllowanceAmount = @AllowanceAmount,
                MinimumTenureMonths=@MinimumTenureMonths, IsProjectAllowance=@IsProjectAllowance
            OUTPUT INSERTED.AllowanceRule_ID
            WHERE AllowanceRule_ID = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(string id) => _sql.DeleteAsync("DELETE dbo.QuyDinhPhuCap WHERE AllowanceRule_ID = @Id;", id);

    private static SeniorityAllowanceRule ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetString(0),
        Name = reader.GetString(1),
        Description = reader.GetString(2),
        MinimumWorkDays = reader.GetDecimal(3),
        EligibilityCondition = reader.GetString(4),
        AllowanceAmount = reader.GetDecimal(5), MinimumTenureMonths = reader.IsDBNull(6) ? null : reader.GetInt32(6),
        IsProjectAllowance = reader.GetBoolean(7)
    };

    private static void AddParameters(SqlCommand command, SeniorityAllowanceRule item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        command.Parameters.Add("@MinimumTenureMonths", SqlDbType.Int).Value = (object?)item.MinimumTenureMonths ?? DBNull.Value;
        command.Parameters.Add("@IsProjectAllowance", SqlDbType.Bit).Value = item.IsProjectAllowance;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@MinimumWorkDays", item.MinimumWorkDays, 5);
        command.Parameters.Add("@EligibilityConditions", SqlDbType.NVarChar, 500).Value = item.EligibilityCondition;
        SqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount, 18);
    }
}
