using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.Attendance;
using DTO.SalaryInformation.AttendanceStatuses;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.Attendance;

// Đọc hoặc ghi dữ liệu chấm công cho AttendanceService.cs. MyConnection.cs cung cấp kết nối.
public sealed class AttendanceDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo lớp truy cập dữ liệu.
    public AttendanceDao(MyConnection connection_factory)
    {
        // Bước 1: Lưu nguồn tạo kết nối để dùng cho từng truy vấn.
        _connectionFactory = connection_factory;
    }

    // TƯ DUY: Trả về các dòng chấm công hoặc trạng thái đã lưu.
    public async Task<List<AttendanceStatusDto>> GetStatusesAsync()
    {
        // Bước 1: Mở kết nối và lấy các cột theo thứ tự dùng trên màn hình.
        using var connection = _connectionFactory.CreateConnection();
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

    // TƯ DUY: Trả về các dòng chấm công hoặc trạng thái đã lưu.
    public async Task<List<AttendanceDto>> GetRecordsAsync()
    {
        // Bước 1: Mở kết nối và lấy các cột theo thứ tự dùng trên màn hình.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = GetRecordsSql;

        var records = new List<AttendanceDto>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            records.Add(new AttendanceDto
            {
                Id = reader.GetInt32(0),
                EmployeeId = reader.GetInt32(1),
                AttendanceStatusId = reader.GetInt32(2),
                WorkDate = reader.GetDateTime(3),
                CheckIn = reader.GetTimeSpan(4),
                CheckOut = reader.GetTimeSpan(5),
                AttendanceStatus = reader.GetString(6),
                EmployeeCode = reader.GetString(7),
                EmployeeName = reader.GetString(8)
            });
        }

        return records;
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    public async Task<int> SaveStatusAsync(int status_id, string status_name, string description)
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        using var connection = _connectionFactory.CreateConnection();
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

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    public async Task<int> SaveRecordAsync(AttendanceDto record)
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();

        // Lấy tên trạng thái từ bảng cha ngay khi lưu để mã và tên khớp nhau.
        command.CommandText = record.Id == 0
            ? SaveRecordStatement1Sql
            : SaveRecordStatement2Sql;

        command.Parameters.Add("@Id", SqlDbType.Int).Value = record.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = record.EmployeeId;
        command.Parameters.Add("@StatusId", SqlDbType.Int).Value = record.AttendanceStatusId;
        command.Parameters.Add("@WorkDate", SqlDbType.Date).Value = record.WorkDate.Date;
        command.Parameters.Add("@CheckIn", SqlDbType.Time).Value = record.CheckIn;
        command.Parameters.Add("@CheckOut", SqlDbType.Time).Value = record.CheckOut;
        return await SaveAsync(command);
    }

    // TƯ DUY: Nhận hoặc lấy mã trạng thái và thực hiện xóa.
    public Task DeleteStatusAsync(int status_id)
    {
        // Bước 1: Xác định trạng thái đang chọn trước khi gửi lệnh xóa.
        return DeleteAsync("DELETE FROM dbo.AttendanceStatuses WHERE Id = @Id;", status_id);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chấm công.
    public Task DeleteRecordAsync(int record_id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return DeleteAsync("DELETE FROM dbo.Attendance WHERE Id = @Id;", record_id);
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
        using var connection = _connectionFactory.CreateConnection();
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

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string GetRecordsSql = """
            SELECT a.Id, a.EmployeeId, a.AttendanceStatusId, a.WorkDate,
                   a.CheckIn, a.CheckOut, a.AttendanceStatus, e.EmployeeCode, e.FullName
            FROM dbo.Attendance AS a
            JOIN dbo.Employees AS e ON e.Id = a.EmployeeId
            ORDER BY a.WorkDate DESC, a.Id DESC;
            """;

    private const string SaveRecordStatement1Sql = """
                INSERT dbo.Attendance
                    (EmployeeId, AttendanceStatusId, WorkDate, CheckIn, CheckOut, AttendanceStatus)
                OUTPUT INSERTED.Id
                SELECT @EmployeeId, s.Id, @WorkDate, @CheckIn, @CheckOut, s.AttendanceStatus
                FROM dbo.AttendanceStatuses AS s
                WHERE s.Id = @StatusId;
                """;

    private const string SaveRecordStatement2Sql = """
                UPDATE a
                SET EmployeeId = @EmployeeId, AttendanceStatusId = s.Id, WorkDate = @WorkDate,
                    CheckIn = @CheckIn, CheckOut = @CheckOut, AttendanceStatus = s.AttendanceStatus
                OUTPUT INSERTED.Id
                FROM dbo.Attendance AS a
                JOIN dbo.AttendanceStatuses AS s ON s.Id = @StatusId
                WHERE a.Id = @Id;
                """;
}
