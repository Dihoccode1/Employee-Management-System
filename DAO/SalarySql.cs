using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// Chỉ nhận câu SQL cố định từ DAO. Mọi giá trị người dùng đều truyền bằng tham số.
internal sealed class SalarySql(MyConnection connection_factory)
{
    // Chỉ xem số kế tiếp, không tiêu thụ sequence và không nhận câu SQL từ GUI.
    public async Task<string> GetNextIdPreviewAsync(string sequence_name, string prefix)
    {
        var codes = await ReadAsync("""
            SELECT @Prefix + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(@SequenceName);
            """, reader => reader.GetString(0), command =>
        {
            command.Parameters.Add("@Prefix", SqlDbType.NVarChar, 25).Value = prefix;
            command.Parameters.Add("@SequenceName", SqlDbType.NVarChar, 128).Value = sequence_name;
        });
        return codes.FirstOrDefault() ?? throw new InvalidOperationException($"Không tìm thấy bộ sinh mã {prefix} trong database.");
    }

    public async Task<List<T>> ReadAsync<T>(string sql, Func<SqlDataReader, T> read_item,
        Action<SqlCommand>? bind = null)
    {
        var items = new List<T>();
        await using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add(read_item(reader));

        return items;
    }

    public async Task<string> SaveAsync(string sql, Action<SqlCommand> bind)
    {
        await using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        bind(command);

        try
        {
            if (await command.ExecuteScalarAsync() is string saved_id)
                return saved_id;

            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    public async Task DeleteAsync(string sql, string id)
    {
        await using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;

        try
        {
            if (await command.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", exception);
        }
    }
}
