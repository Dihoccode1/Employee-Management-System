using System.Data;
using Microsoft.Data.SqlClient;
using DAO.Infrastructure;
using DTO.ProjectManagement.Assignments;

namespace DAO.ProjectManagement.Assignments;

// Đọc, thêm, sửa và xóa phân công cho AssignmentService.cs.
public sealed class AssignmentDao : IAssignmentDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để truy cập dữ liệu phân công.
    public AssignmentDao(MyConnection connectionFactory)
    {
        // Bước 1: Giữ nguồn kết nối để mở riêng cho mỗi lệnh SQL.
        _connectionFactory = connectionFactory;
    }

    // TƯ DUY: Trả về danh sách phân công đã lưu.
    public async Task<List<AssignmentDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        var items = new List<AssignmentDto>();
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await EnsureContributionScoreColumnAsync(connection);
        using var command = connection.CreateCommand();
        command.CommandText = GetAllSql;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(ReadAssignmentRow(reader));
        }
        return items;
    }

    // TƯ DUY: Nhận dòng truy vấn và trả về hồ sơ phân công.
    private static AssignmentDto ReadAssignmentRow(SqlDataReader reader)
    {
        // Bước 1: Đọc tất cả cột theo kiểu dữ liệu và quy tắc NULL ban đầu.
        return new AssignmentDto
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            TaskId = reader.GetInt32(reader.GetOrdinal("TaskId")),
            EmployeeId = reader.GetInt32(reader.GetOrdinal("EmployeeId")),
            AssignedDate = reader.GetDateTime(reader.GetOrdinal("AssignedDate")),
            StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
            Deadline = reader.GetDateTime(reader.GetOrdinal("Deadline")),
            CompletedDate = reader.IsDBNull(reader.GetOrdinal("CompletedDate")) ? null : reader.GetDateTime(reader.GetOrdinal("CompletedDate")),
            CompletionPercentage = reader.GetDecimal(reader.GetOrdinal("CompletionPercentage")),
            ContributionScore = reader.GetDecimal(reader.GetOrdinal("ContributionScore")),
            Status = reader.GetString(reader.GetOrdinal("Status")),
            Notes = reader.GetString(reader.GetOrdinal("Notes")),
            TaskName = reader.GetString(reader.GetOrdinal("TaskName")),
            EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
            EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
            ProjectName = reader.GetString(reader.GetOrdinal("ProjectName")),
        };
    }

    // TƯ DUY: Nhận hồ sơ để thêm phân công và trả về kết quả ghi.
    public async Task<int> InsertAsync(AssignmentDto item)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await EnsureContributionScoreColumnAsync(connection);
        using var command = connection.CreateCommand();
        command.CommandText = InsertSql;
        AddParameters(command, item);
        try
        {
            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật phân công.
    public async Task UpdateAsync(AssignmentDto item)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await EnsureContributionScoreColumnAsync(connection);
        using var command = connection.CreateCommand();
        command.CommandText = UpdateSql;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        AddParameters(command, item);
        try
        {
            if (await command.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Bản ghi không còn tồn tại. Vui lòng tải lại.");
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa phân công.
    public async Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.Assignments WHERE Id = @Id;";
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        try
        {
            // Khóa ngoại trong SQL Server chặn xóa khi còn dữ liệu con.
            if (await command.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Bản ghi không còn tồn tại. Vui lòng tải lại.");
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa vì còn dữ liệu liên quan. Hãy xóa dữ liệu con trước.", exception);
        }
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, AssignmentDto item)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@TaskId", SqlDbType.Int).Value = item.TaskId;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@AssignedDate", SqlDbType.Date).Value = item.AssignedDate.Date;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@Deadline", SqlDbType.Date).Value = item.Deadline.Date;
        command.Parameters.Add("@CompletedDate", SqlDbType.Date).Value = (object?)item.CompletedDate?.Date ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(command, "@CompletionPercentage", item.CompletionPercentage, 5);
        SqlParameterHelper.AddDecimal(command, "@ContributionScore", item.ContributionScore, 5);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
        command.Parameters.Add("@Notes", SqlDbType.NVarChar, 2000).Value = item.Notes;
    }

    // TƯ DUY: Nhận kết nối và bảo đảm có bảng hoặc cột mà thao tác cần dùng.
    private static async Task EnsureContributionScoreColumnAsync(SqlConnection connection)
    {
        // Tự động bổ sung cột ContributionScore nếu CSDL cũ chưa chạy migration mới.
        // Bước 1: Kiểm tra cấu trúc đang có trước khi áp dụng quy tắc tương thích.
        using var command = connection.CreateCommand();
        command.CommandText = """
            IF OBJECT_ID(N'dbo.Assignments', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.Assignments', N'ContributionScore') IS NULL
                ALTER TABLE dbo.Assignments ADD ContributionScore DECIMAL(5,2) NOT NULL
                    CONSTRAINT DF_Assignments_ContributionScore DEFAULT (0)
                    CONSTRAINT CK_Assignments_ContributionScore CHECK (ContributionScore BETWEEN 0 AND 100);
            """;
        await command.ExecuteNonQueryAsync();
    }

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string GetAllSql = """
            SELECT a.Id,
                   a.TaskId,
                   a.EmployeeId,
                   a.AssignedDate,
                   a.StartDate,
                   a.Deadline,
                   a.CompletedDate,
                   a.CompletionPercentage,
                   a.ContributionScore,
                   a.Status,
                   a.Notes,
                   t.Name AS TaskName,
                   e.EmployeeCode AS EmployeeCode,
                   e.FullName AS EmployeeName,
                   p.Name AS ProjectName
            FROM dbo.Assignments a
            JOIN dbo.ProjectTasks t ON t.Id = a.TaskId
            JOIN dbo.ProjectDetails d ON d.Id = t.ProjectDetailId
            JOIN dbo.Projects p ON p.Id = d.ProjectId
            JOIN dbo.Employees e ON e.Id = a.EmployeeId
            ORDER BY a.Id DESC;
            """;

    private const string InsertSql = """
            INSERT INTO dbo.Assignments
                (TaskId,
                 EmployeeId,
                 AssignedDate,
                 StartDate,
                 Deadline,
                 CompletedDate,
                 CompletionPercentage,
                 ContributionScore,
                 Status,
                 Notes)
            OUTPUT INSERTED.Id
            VALUES
                (@TaskId,
                 @EmployeeId,
                 @AssignedDate,
                 @StartDate,
                 @Deadline,
                 @CompletedDate,
                 @CompletionPercentage,
                 @ContributionScore,
                 @Status,
                 @Notes);
            """;

    private const string UpdateSql = """
            UPDATE dbo.Assignments
            SET TaskId = @TaskId,
                EmployeeId = @EmployeeId,
                AssignedDate = @AssignedDate,
                StartDate = @StartDate,
                Deadline = @Deadline,
                CompletedDate = @CompletedDate,
                CompletionPercentage = @CompletionPercentage,
                ContributionScore = @ContributionScore,
                Status = @Status,
                Notes = @Notes
            WHERE Id = @Id;
            """;
}
