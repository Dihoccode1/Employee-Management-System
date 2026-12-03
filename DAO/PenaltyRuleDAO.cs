using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class PenaltyRuleDAO(MyConnection connection)
{
    private readonly SalarySql sql = new(connection);
    private const string SelectSql = "SELECT PenaltyRule_ID,Name,Description,PenaltyAmount,EffectiveDate FROM dbo.PenaltyRules";
    public Task<string> GetNextIdPreviewAsync() => sql.GetNextIdPreviewAsync("dbo.PenaltyRules_KeySequence", "QDP");
    public Task<List<PenaltyRule>> GetAllAsync() => sql.ReadAsync(SelectSql + " ORDER BY PenaltyRule_ID;", ReadRow);
    public async Task<PenaltyRule?> GetByCodeAsync(string id)
    {
        var rows = await sql.ReadAsync(SelectSql + " WHERE PenaltyRule_ID=@Id;", ReadRow,
            command => command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id);
        return rows.SingleOrDefault();
    }
    public Task<string> SaveAsync(PenaltyRule item) => sql.SaveAsync(string.IsNullOrEmpty(item.Id)
        ? """
          INSERT dbo.PenaltyRules (Name,Description,PenaltyAmount,EffectiveDate)
          OUTPUT INSERTED.PenaltyRule_ID VALUES (@Name,@Description,@Amount,@EffectiveDate);
          """
        : """
          UPDATE dbo.PenaltyRules SET Name=@Name,Description=@Description,PenaltyAmount=@Amount,EffectiveDate=@EffectiveDate
          OUTPUT INSERTED.PenaltyRule_ID WHERE PenaltyRule_ID=@Id;
          """, command =>
        {
            command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
            command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
            command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
            SqlParameterHelper.AddDecimal(command, "@Amount", item.PenaltyAmount, 18);
            command.Parameters.Add("@EffectiveDate", SqlDbType.Date).Value = item.EffectiveDate.Date;
        });
    public Task DeleteAsync(string id) => sql.DeleteAsync("DELETE dbo.PenaltyRules WHERE PenaltyRule_ID=@Id;", id);
    private static PenaltyRule ReadRow(SqlDataReader doc) => new()
    {
        Id = doc.GetString(0), Name = doc.GetString(1), Description = doc.GetString(2),
        PenaltyAmount = doc.GetDecimal(3), EffectiveDate = doc.GetDateTime(4)
    };
}
