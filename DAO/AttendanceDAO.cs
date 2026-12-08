using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class AttendanceDAO(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => new SalarySql(connection_factory).GetNextIdPreviewAsync("dbo.Attendance_KeySequence", "CC");

    public async Task<List<Attendance>> GetAllAsync()
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.Attendance_ID, a.Employee_ID, a.AttendanceStatus_ID, a.WorkDate,
                   a.CheckIn, a.CheckOut, a.AttendanceStatus, e.FullName
            FROM dbo.ChamCongNgay AS a
            JOIN dbo.NhanVien AS e ON e.Employee_ID = a.Employee_ID
            ORDER BY a.WorkDate DESC, a.Attendance_ID DESC;
            """;

        var records = new List<Attendance>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            records.Add(new Attendance
            {
                Id = reader.GetString(0),
                EmployeeId = reader.GetString(1),
                AttendanceStatusId = reader.GetString(2),
                WorkDate = reader.GetDateTime(3),
                CheckIn = reader.GetTimeSpan(4),
                CheckOut = reader.GetTimeSpan(5),
                AttendanceStatus = reader.GetString(6),
                EmployeeName = reader.GetString(7)
            });
        }

        return records;
    }

    public async Task<string> SaveAsync(Attendance record)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();

        // Lấy tên trạng thái từ bảng cha ngay khi lưu để mã và tên khớp nhau.
        command.CommandText = string.IsNullOrEmpty(record.Id)
            ? """
                INSERT dbo.ChamCongNgay
                    (Employee_ID, AttendanceStatus_ID, WorkDate, CheckIn, CheckOut, AttendanceStatus)
                OUTPUT INSERTED.Attendance_ID
                SELECT @EmployeeId, s.AttendanceStatus_ID, @WorkDate, @CheckIn, @CheckOut, s.AttendanceStatus
                FROM dbo.TrangThaiChamCong AS s
                WHERE s.AttendanceStatus_ID = @StatusId;
                """
            : """
                UPDATE a
                SET Employee_ID = @EmployeeId, AttendanceStatus_ID = s.AttendanceStatus_ID, WorkDate = @WorkDate,
                    CheckIn = @CheckIn, CheckOut = @CheckOut, AttendanceStatus = s.AttendanceStatus
                OUTPUT INSERTED.Attendance_ID
                FROM dbo.ChamCongNgay AS a
                JOIN dbo.TrangThaiChamCong AS s ON s.AttendanceStatus_ID = @StatusId
                WHERE a.Attendance_ID = @Id;
                """;

        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = record.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = record.EmployeeId;
        command.Parameters.Add("@StatusId", SqlDbType.VarChar, 25).Value = record.AttendanceStatusId;
        command.Parameters.Add("@WorkDate", SqlDbType.Date).Value = record.WorkDate.Date;
        command.Parameters.Add("@CheckIn", SqlDbType.Time).Value = record.CheckIn;
        command.Parameters.Add("@CheckOut", SqlDbType.Time).Value = record.CheckOut;
        return await SaveAsync(command);
    }

    public Task DeleteAsync(string record_id) =>
        DeleteAsync("DELETE FROM dbo.ChamCongNgay WHERE Attendance_ID = @Id;", record_id);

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
