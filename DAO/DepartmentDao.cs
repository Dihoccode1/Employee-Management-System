using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class DepartmentDao(MyConnection connection_factory)
{
    // Xem mã sẽ sinh, không tiêu thụ sequence khi người dùng chuyển chế độ hoặc làm mới.
    public async Task<string> GetNextIdPreviewAsync(CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 'PB' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences
            WHERE object_id = OBJECT_ID(N'dbo.Departments_KeySequence');
            """;
        var next_id = await command.ExecuteScalarAsync(cancellation_token) as string;
        if (string.IsNullOrWhiteSpace(next_id))
            throw new InvalidOperationException("Không đọc được bộ sinh mã phòng ban. Hãy kiểm tra cấu trúc database hiện tại.");
        return next_id;
    }

    public async Task<List<Department>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT t.* FROM dbo.Departments t  ORDER BY t.Department_ID;";
        var items = new List<Department>();
        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        while (await reader.ReadAsync(cancellation_token))
            items.Add(new Department
            {
                Id = reader.GetString(reader.GetOrdinal("Department_ID")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Description = reader.GetString(reader.GetOrdinal("Description"))
            });
        return items;
    }

    public async Task<bool> ExistsAsync(string id, CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM dbo.Departments WHERE Department_ID=@Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token)) > 0;
    }

    public Task<string> InsertAsync(Department item, CancellationToken cancellation_token = default) => SaveAsync(item, true, cancellation_token);
    public async Task UpdateAsync(Department item, CancellationToken cancellation_token = default) => await SaveAsync(item, false, cancellation_token);

    private async Task<string> SaveAsync(Department item, bool is_new, CancellationToken cancellation_token)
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
              INSERT dbo.Departments(Name, Description) OUTPUT INSERTED.Department_ID VALUES(@Name, @Description);

              """
            : """
              UPDATE dbo.Departments SET Name=@Name, Description=@Description WHERE Department_ID=@Id;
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
        command.CommandText = "DELETE dbo.Departments WHERE Department_ID=@Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException exception) { throw HrSqlParameterHelper.CreateWriteException(exception); }
    }

    private static void AddParameters(SqlCommand command, Department item)
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
    }
}
