using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class PositionDao(MyConnection connection_factory)
{
    // Chỉ đọc số kế tiếp; SQL Server cấp mã chính thức khi INSERT.
    public async Task<string> GetNextIdPreviewAsync(CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 'CV' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences
            WHERE object_id = OBJECT_ID(N'dbo.Positions_KeySequence');
            """;
        var next_id = await command.ExecuteScalarAsync(cancellation_token) as string;
        if (string.IsNullOrWhiteSpace(next_id))
            throw new InvalidOperationException("Không đọc được bộ sinh mã chức vụ. Hãy kiểm tra cấu trúc database hiện tại.");
        return next_id;
    }

    public async Task<List<Position>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT t.* FROM dbo.Positions t  ORDER BY t.Position_ID;";
        var items = new List<Position>();
        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        while (await reader.ReadAsync(cancellation_token))
            items.Add(new Position
            {
                Id = reader.GetString(reader.GetOrdinal("Position_ID")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                AllowanceAmount = reader.GetDecimal(reader.GetOrdinal("AllowanceAmount"))
            });
        return items;
    }

    public async Task<bool> ExistsAsync(string id, CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM dbo.Positions WHERE Position_ID=@Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token)) > 0;
    }

    public Task<string> InsertAsync(Position item, CancellationToken cancellation_token = default) => SaveAsync(item, true, cancellation_token);
    public async Task UpdateAsync(Position item, CancellationToken cancellation_token = default) => await SaveAsync(item, false, cancellation_token);

    private async Task<string> SaveAsync(Position item, bool is_new, CancellationToken cancellation_token)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        AddParameters(command, item);
        command.CommandText = is_new
            ? """
              INSERT dbo.Positions(Name, Description, AllowanceAmount) OUTPUT INSERTED.Position_ID VALUES(@Name, @Description, @AllowanceAmount);

              """
            : """
              UPDATE dbo.Positions SET Name=@Name, Description=@Description, AllowanceAmount=@AllowanceAmount WHERE Position_ID=@Id;
              IF @@ROWCOUNT=0 THROW 50002,N'Không tìm thấy bản ghi cần cập nhật.',1;

              SELECT @Id;
              """;
        try
        {
            string saved_id = (string)(await command.ExecuteScalarAsync(cancellation_token))!;
            await transaction.CommitAsync(cancellation_token);
            item.Id = saved_id;
            return saved_id;
        }
        catch (SqlException exception)
        {
            await transaction.RollbackAsync(cancellation_token);
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    public async Task DeleteAsync(string id, CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE dbo.Positions WHERE Position_ID=@Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException exception) { throw HrSqlParameterHelper.CreateWriteException(exception); }
    }

    private static void AddParameters(SqlCommand command, Position item)
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        HrSqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount);
    }
}
