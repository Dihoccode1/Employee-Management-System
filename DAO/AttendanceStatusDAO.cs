using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO riêng cho bảng trạng thái; mọi kết nối đều được tạo bởi MyConnection.
public sealed class AttendanceStatusDAO(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => new SalarySql(connection_factory).GetNextIdPreviewAsync("dbo.AttendanceStatuses_KeySequence", "TTCC");

    public async Task<List<AttendanceStatusInfo>> GetAllAsync()
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT AttendanceStatus_ID, AttendanceStatus, Description
            FROM dbo.AttendanceStatuses
            ORDER BY AttendanceStatus, AttendanceStatus_ID;
            """;

        var statuses = new List<AttendanceStatusInfo>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            statuses.Add(new AttendanceStatusInfo
            {
                Id = reader.GetString(0),
                AttendanceStatus = reader.GetString(1),
                Description = reader.GetString(2)
            });
        }

        return statuses;
    }

    public async Task<string> SaveAsync(string status_id, string status_name, string description)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = string.IsNullOrEmpty(status_id)
            ? """
                INSERT dbo.AttendanceStatuses (AttendanceStatus, Description)
                OUTPUT INSERTED.AttendanceStatus_ID
                VALUES (@Name, @Description);
                """
            : """
                UPDATE dbo.AttendanceStatuses
                SET AttendanceStatus = @Name, Description = @Description
                OUTPUT INSERTED.AttendanceStatus_ID
                WHERE AttendanceStatus_ID = @Id;
                """;

        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = status_id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 50).Value = status_name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = description;
        return await SaveAsync(command);
    }

    public Task DeleteAsync(string status_id) =>
        DeleteAsync("DELETE FROM dbo.AttendanceStatuses WHERE AttendanceStatus_ID = @Id;", status_id);

    private static async Task<string> SaveAsync(SqlCommand command)
    {
        try
        {
            if (await command.ExecuteScalarAsync() is string saved_id)
                return saved_id;

            throw new InvalidOperationException("Bản ghi hoặc trạng thái đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    private async Task DeleteAsync(string sql, string id)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;

        try
        {
            if (await command.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Bản ghi đã bị xóa. Hãy tải lại danh sách.");
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            // SQL Server bảo vệ các bản ghi đang được bảng khác tham chiếu.
            throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", exception);
        }
    }
}
