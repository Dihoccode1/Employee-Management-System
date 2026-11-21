using System.Data;
using DAO.Infrastructure;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation;

// Chỉ nhận câu SQL cố định từ DAO. Mọi giá trị người dùng đều truyền bằng tham số.
internal sealed class SalarySql(MyConnection connection_factory)
{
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

    public async Task<int> SaveAsync(string sql, Action<SqlCommand> bind)
    {
        await using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        bind(command);

        try
        {
            if (await command.ExecuteScalarAsync() is int saved_id)
                return saved_id;

            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    public async Task DeleteAsync(string sql, int id)
    {
        await using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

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
