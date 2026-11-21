using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.SeniorityAllowanceRules;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.SeniorityAllowanceRules;

public sealed class SeniorityAllowanceRuleDao(MyConnection connection_factory)
{
    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<SeniorityAllowanceRuleDto>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.Id, s.Name, s.Description, s.MinimumWorkDays,
               s.EligibilityConditions, s.AllowanceAmount
        FROM dbo.SeniorityAllowanceRules AS s
        ORDER BY s.Id DESC;
        """, ReadItem);

    public Task<int> SaveAsync(SeniorityAllowanceRuleDto item) => _sql.SaveAsync(
        item.Id == 0
            ? """
            INSERT dbo.SeniorityAllowanceRules (Name, Description, MinimumWorkDays, EligibilityConditions,
                AllowanceAmount)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Description, @MinimumWorkDays, @EligibilityConditions,
                @AllowanceAmount);
            """
            : """
            UPDATE dbo.SeniorityAllowanceRules
            SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                EligibilityConditions = @EligibilityConditions, AllowanceAmount = @AllowanceAmount
            OUTPUT INSERTED.Id
            WHERE Id = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(int id) => _sql.DeleteAsync("DELETE dbo.SeniorityAllowanceRules WHERE Id = @Id;", id);

    private static SeniorityAllowanceRuleDto ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Description = reader.GetString(2),
        MinimumWorkDays = reader.GetDecimal(3),
        EligibilityConditions = reader.GetString(4),
        AllowanceAmount = reader.GetDecimal(5)
    };

    private static void AddParameters(SqlCommand command, SeniorityAllowanceRuleDto item)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@MinimumWorkDays", item.MinimumWorkDays, 5);
        command.Parameters.Add("@EligibilityConditions", SqlDbType.NVarChar, 500).Value = item.EligibilityConditions;
        SqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount, 18);
    }
}
