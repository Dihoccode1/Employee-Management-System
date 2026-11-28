using System.Data;
using DAO.Common;
using DTO.SalaryInformation.AttendanceStatuses;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO riêng cho trạng thái chấm công, kết nối SQL Server qua MyConnection.
public sealed class AttendanceStatusDao(MyConnection _connection_factory)
{
    // TƯ DUY: Trả về các dòng chấm công hoặc trạng thái đã lưu.
    public async Task<List<AttendanceStatusDto>> GetAllAsync()
    {
        // Bước 1: Mở kết nối và lấy các cột theo thứ tự dùng trên màn hình.
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, AttendanceStatus, Description
            FROM dbo.AttendanceStatuses
            ORDER BY AttendanceStatus, Id;
            """;

        var statuses = new List<AttendanceStatusDto>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            statuses.Add(new AttendanceStatusDto
            {
                Id = reader.GetInt32(0),
                AttendanceStatus = reader.GetString(1),
                Description = reader.GetString(2)
            });
        }

        return statuses;
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    public async Task<int> SaveAsync(int status_id, string status_name, string description)
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = status_id == 0
            ? """
                INSERT dbo.AttendanceStatuses (AttendanceStatus, Description)
                OUTPUT INSERTED.Id
                VALUES (@Name, @Description);
                """
            : """
                UPDATE dbo.AttendanceStatuses
                SET AttendanceStatus = @Name, Description = @Description
                OUTPUT INSERTED.Id
                WHERE Id = @Id;
                """;

        command.Parameters.Add("@Id", SqlDbType.Int).Value = status_id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 50).Value = status_name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = description;
        return await SaveAsync(command);
    }

    // TƯ DUY: Nhận hoặc lấy mã trạng thái và thực hiện xóa.
    public Task DeleteAsync(int status_id)
    {
        // Bước 1: Xác định trạng thái đang chọn trước khi gửi lệnh xóa.
        return DeleteAsync("DELETE FROM dbo.AttendanceStatuses WHERE Id = @Id;", status_id);
    }

    // TƯ DUY: Nhận dữ liệu chấm công, trả về kết quả lưu hoặc báo lỗi.
    private static async Task<int> SaveAsync(SqlCommand command)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        try
        {
            if (await command.ExecuteScalarAsync() is int saved_id)
                return saved_id;

            throw new InvalidOperationException("Bản ghi hoặc trạng thái đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chấm công.
    private async Task DeleteAsync(string sql, int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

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
