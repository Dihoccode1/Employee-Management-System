using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class ProjectTaskDAO : IProjectTaskDAO
{
    public async Task<string> AddWithNewDetailAsync(string project_id,ProjectTask item)
    {
        using var connection=_connection_factory.CreateConnection(); await connection.OpenAsync();
        using var transaction=connection.BeginTransaction();
        try
        {
            using var detail=new SqlCommand("""
                INSERT dbo.ChiTietDuAn(Project_ID,CompletionPercentage,Status,Allowance,Bonus)
                OUTPUT INSERTED.ProjectDetail_ID VALUES(@Project,@Progress,@Status,0,0);
                """,connection,transaction);
            detail.Parameters.Add("@Project",SqlDbType.VarChar,25).Value=project_id;
            SqlParameterHelper.AddDecimal(detail,"@Progress",item.CompletionPercentage,5);
            detail.Parameters.Add("@Status",SqlDbType.NVarChar,50).Value=item.Status;
            string detail_id=(string)(await detail.ExecuteScalarAsync())!;
            using var task=new SqlCommand("""
                INSERT dbo.CongViec(ProjectDetail_ID,Name,Description,Type,Priority,StartDate,Deadline,
                    CompletedDate,EstimatedHours,CompletionPercentage,Status,Notes)
                OUTPUT INSERTED.Task_ID VALUES(@ProjectDetailId,@Name,@Description,@Type,@Priority,@StartDate,
                    @Deadline,@CompletedDate,@EstimatedHours,@CompletionPercentage,@Status,@Notes);
                """,connection,transaction);
            AddParameters(task,item);task.Parameters["@ProjectDetailId"].Value=detail_id;
            string task_id=(string)(await task.ExecuteScalarAsync())!;
            await transaction.CommitAsync();item.ProjectDetailId=detail_id;
            return task_id;
        }
        catch(SqlException error) { await transaction.RollbackAsync();throw SqlParameterHelper.CreateWriteException(error); }
        catch { await transaction.RollbackAsync();throw; }
    }
    private readonly MyConnection _connection_factory;

    public ProjectTaskDAO(MyConnection connection_factory)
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
            SELECT 'CVIEC' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.ProjectTasks_KeySequence');
            """;
        return await command.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã công việc trong database.");
    }

    public async Task<List<ProjectTask>> GetAllAsync()
    {
        var items = new List<ProjectTask>();
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.Task_ID,
                   t.ProjectDetail_ID,
                   t.Name,
                   t.Description,
                   t.Type,
                   t.Priority,
                   t.StartDate,
                   t.Deadline,
                   t.CompletedDate,
                   t.EstimatedHours,
                   t.CompletionPercentage,
                   t.Status,
                   t.Notes,
                   p.Project_ID,
                   p.Name AS ProjectName
            FROM dbo.CongViec t
            JOIN dbo.ChiTietDuAn d ON d.ProjectDetail_ID = t.ProjectDetail_ID
            JOIN dbo.DuAn p ON p.Project_ID = d.Project_ID
            ORDER BY t.Task_ID DESC;
            """;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ProjectTask
            {
                Id = reader.GetString(reader.GetOrdinal("Task_ID")),
                ProjectDetailId = reader.GetString(reader.GetOrdinal("ProjectDetail_ID")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                Type = reader.GetString(reader.GetOrdinal("Type")),
                Priority = reader.GetString(reader.GetOrdinal("Priority")),
                StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                Deadline = reader.GetDateTime(reader.GetOrdinal("Deadline")),
                CompletedDate = reader.IsDBNull(reader.GetOrdinal("CompletedDate")) ? null : reader.GetDateTime(reader.GetOrdinal("CompletedDate")),
                EstimatedHours = reader.GetDecimal(reader.GetOrdinal("EstimatedHours")),
                CompletionPercentage = reader.GetDecimal(reader.GetOrdinal("CompletionPercentage")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Notes = reader.GetString(reader.GetOrdinal("Notes")),
                ProjectId = reader.GetString(reader.GetOrdinal("Project_ID")),
                ProjectName = reader.GetString(reader.GetOrdinal("ProjectName")),
            });
        }
        return items;
    }

    public async Task<string> AddAsync(ProjectTask item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.CongViec
                (ProjectDetail_ID,
                 Name,
                 Description,
                 Type,
                 Priority,
                 StartDate,
                 Deadline,
                 CompletedDate,
                 EstimatedHours,
                 CompletionPercentage,
                 Status,
                 Notes)
            OUTPUT INSERTED.Task_ID
            VALUES
                (@ProjectDetailId,
                 @Name,
                 @Description,
                 @Type,
                 @Priority,
                 @StartDate,
                 @Deadline,
                 @CompletedDate,
                 @EstimatedHours,
                 @CompletionPercentage,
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

    public async Task UpdateAsync(ProjectTask item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.CongViec
            SET ProjectDetail_ID = @ProjectDetailId,
                Name = @Name,
                Description = @Description,
                Type = @Type,
                Priority = @Priority,
                StartDate = @StartDate,
                Deadline = @Deadline,
                CompletedDate = @CompletedDate,
                EstimatedHours = @EstimatedHours,
                CompletionPercentage = @CompletionPercentage,
                Status = @Status,
                Notes = @Notes
            WHERE Task_ID = @Id;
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
        command.CommandText = "DELETE FROM dbo.CongViec WHERE Task_ID = @Id;";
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

    private static void AddParameters(SqlCommand command, ProjectTask item)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        command.Parameters.Add("@ProjectDetailId", SqlDbType.VarChar, 25).Value = item.ProjectDetailId;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 2000).Value = item.Description;
        command.Parameters.Add("@Type", SqlDbType.NVarChar, 100).Value = item.Type;
        command.Parameters.Add("@Priority", SqlDbType.NVarChar, 50).Value = item.Priority;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@Deadline", SqlDbType.Date).Value = item.Deadline.Date;
        command.Parameters.Add("@CompletedDate", SqlDbType.Date).Value = (object?)item.CompletedDate?.Date ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(command, "@EstimatedHours", item.EstimatedHours, 10);
        SqlParameterHelper.AddDecimal(command, "@CompletionPercentage", item.CompletionPercentage, 5);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
        command.Parameters.Add("@Notes", SqlDbType.NVarChar, 2000).Value = item.Notes;
    }
}
