using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class AssignmentDAO : IAssignmentDAO
{
    private readonly MyConnection _connection_factory;

    public AssignmentDAO(MyConnection connection_factory)
    {
        _connection_factory = connection_factory;
    }

    // Xem trước mã không làm tăng sequence; INSERT vẫn sinh mã chính thức.
    public async Task<string> GetNextIdPreviewAsync()
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 'PC' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.Assignments_KeySequence');
            """;
        return await command.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã phân công trong database.");
    }

    public async Task<List<Assignment>> GetAllAsync()
    {
        var items = new List<Assignment>();
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        await EnsureContributionScoreColumnAsync(connection);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.Assignment_ID,
                   a.Task_ID,
                   a.Employee_ID,
                   a.AssignedDate,
                   a.StartDate,
                   a.Deadline,
                   a.CompletedDate,
                   a.CompletionPercentage,
                   a.ContributionScore,
                   a.Status,
                   a.Notes,
                   t.Name AS TaskName,
                   e.FullName AS EmployeeName,
                   t.ProjectDetail_ID,
                   p.Project_ID,
                   p.Name AS ProjectName
            FROM dbo.PhanCong a
            JOIN dbo.CongViec t ON t.Task_ID = a.Task_ID
            JOIN dbo.ChiTietDuAn d ON d.ProjectDetail_ID = t.ProjectDetail_ID
            JOIN dbo.DuAn p ON p.Project_ID = d.Project_ID
            JOIN dbo.NhanVien e ON e.Employee_ID = a.Employee_ID
            ORDER BY a.Assignment_ID DESC;
            """;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new Assignment
            {
                Id = reader.GetString(reader.GetOrdinal("Assignment_ID")),
                TaskId = reader.GetString(reader.GetOrdinal("Task_ID")),
                EmployeeId = reader.GetString(reader.GetOrdinal("Employee_ID")),
                AssignedDate = reader.GetDateTime(reader.GetOrdinal("AssignedDate")),
                StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                Deadline = reader.GetDateTime(reader.GetOrdinal("Deadline")),
                CompletedDate = reader.IsDBNull(reader.GetOrdinal("CompletedDate")) ? null : reader.GetDateTime(reader.GetOrdinal("CompletedDate")),
                CompletionPercentage = reader.GetDecimal(reader.GetOrdinal("CompletionPercentage")),
                ContributionScore = reader.GetDecimal(reader.GetOrdinal("ContributionScore")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Notes = reader.GetString(reader.GetOrdinal("Notes")),
                TaskName = reader.GetString(reader.GetOrdinal("TaskName")),
                EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
                ProjectDetailId = reader.GetString(reader.GetOrdinal("ProjectDetail_ID")),
                ProjectId = reader.GetString(reader.GetOrdinal("Project_ID")),
                ProjectName = reader.GetString(reader.GetOrdinal("ProjectName")),
            });
        }
        return items;
    }

    public async Task<string> AddAsync(Assignment item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        await EnsureContributionScoreColumnAsync(connection);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.PhanCong
                (Task_ID,
                 Employee_ID,
                 AssignedDate,
                 StartDate,
                 Deadline,
                 CompletedDate,
                 CompletionPercentage,
                 ContributionScore,
                 Status,
                 Notes)
            OUTPUT INSERTED.Assignment_ID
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
        AddParameters(command, item);
        try
        {
            return Convert.ToString(await command.ExecuteScalarAsync())!;
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    public async Task UpdateAsync(Assignment item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        await EnsureContributionScoreColumnAsync(connection);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.PhanCong
            SET Task_ID = @TaskId,
                Employee_ID = @EmployeeId,
                AssignedDate = @AssignedDate,
                StartDate = @StartDate,
                Deadline = @Deadline,
                CompletedDate = @CompletedDate,
                CompletionPercentage = @CompletionPercentage,
                ContributionScore = @ContributionScore,
                Status = @Status,
                Notes = @Notes
            WHERE Assignment_ID = @Id;
            """;
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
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

    public async Task DeleteAsync(string id)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.PhanCong WHERE Assignment_ID = @Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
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

    private static void AddParameters(SqlCommand command, Assignment item)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        command.Parameters.Add("@TaskId", SqlDbType.VarChar, 25).Value = item.TaskId;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = item.EmployeeId;
        command.Parameters.Add("@AssignedDate", SqlDbType.Date).Value = item.AssignedDate.Date;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@Deadline", SqlDbType.Date).Value = item.Deadline.Date;
        command.Parameters.Add("@CompletedDate", SqlDbType.Date).Value = (object?)item.CompletedDate?.Date ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(command, "@CompletionPercentage", item.CompletionPercentage, 5);
        SqlParameterHelper.AddDecimal(command, "@ContributionScore", item.ContributionScore, 5);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
        command.Parameters.Add("@Notes", SqlDbType.NVarChar, 2000).Value = item.Notes;
    }

    private static async Task EnsureContributionScoreColumnAsync(SqlConnection connection)
    {
        // Tự động bổ sung cột DiemDongGop nếu CSDL cũ chưa chạy migration mới.
        using var command = connection.CreateCommand();
        command.CommandText = """
            IF OBJECT_ID(N'dbo.PhanCong', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.PhanCong', N'ContributionScore') IS NULL
                ALTER TABLE dbo.PhanCong ADD ContributionScore DECIMAL(5,2) NOT NULL
                    CONSTRAINT DF_Assignments_ContributionScore DEFAULT (0)
                    CONSTRAINT CK_Assignments_ContributionScore CHECK (ContributionScore BETWEEN 0 AND 100);
            """;
        await command.ExecuteNonQueryAsync();
    }
}
