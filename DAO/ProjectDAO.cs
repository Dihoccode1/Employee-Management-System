using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class ProjectDAO : IProjectDAO
{
    public Task<List<ProjectMember>> GetMembersAsync(string project_id) => new ProjectMemberDAO(_connection_factory).GetAsync(project_id);
    public async Task<List<ProjectTask>> GetTasksAsync(string project_id) =>
        (await new ProjectTaskDAO(_connection_factory).GetAllAsync()).Where(task=>string.Equals(task.ProjectId,project_id,StringComparison.OrdinalIgnoreCase)).ToList();
    private readonly MyConnection _connection_factory;

    public ProjectDAO(MyConnection connection_factory)
    {
        _connection_factory = connection_factory;
    }

    // Chỉ xem mã kế tiếp, không gọi NEXT VALUE FOR để tránh tiêu thụ mã.
    public async Task<string> GetNextIdPreviewAsync()
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 'DA' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.Projects_KeySequence');
            """;
        return await command.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã dự án trong database.");
    }

    public async Task<List<Project>> GetAllAsync()
    {
        var items = new List<Project>();
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT p.Project_ID,
                   p.Name,
                   p.StartDate,
                   p.EndDate,
                   p.Deadline,
                   p.Description,
                   p.Budget,
                   p.Department_ID,
                   p.Manager_ID,
                   p.Status,
                   d.Name AS DepartmentName,
                   e.FullName AS ManagerName
            FROM dbo.DuAn p
            JOIN dbo.PhongBan d ON d.Department_ID = p.Department_ID
            JOIN dbo.NhanVien e ON e.Employee_ID = p.Manager_ID
            ORDER BY p.Project_ID DESC;
            """;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new Project
            {
                Id = reader.GetString(reader.GetOrdinal("Project_ID")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                EndDate = reader.IsDBNull(reader.GetOrdinal("EndDate")) ? null : reader.GetDateTime(reader.GetOrdinal("EndDate")),
                Deadline = reader.GetDateTime(reader.GetOrdinal("Deadline")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                Budget = reader.GetDecimal(reader.GetOrdinal("Budget")),
                DepartmentId = reader.GetString(reader.GetOrdinal("Department_ID")),
                ManagerId = reader.GetString(reader.GetOrdinal("Manager_ID")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                ManagerName = reader.GetString(reader.GetOrdinal("ManagerName")),
            });
        }
        return items;
    }

    public async Task<string> AddAsync(Project item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.DuAn
                (Name,
                 StartDate,
                 EndDate,
                 Deadline,
                 Description,
                 Budget,
                 Department_ID,
                 Manager_ID,
                 Status)
            OUTPUT INSERTED.Project_ID
            VALUES
                (@Name,
                 @StartDate,
                 @EndDate,
                 @Deadline,
                 @Description,
                 @Budget,
                 @DepartmentId,
                 @ManagerId,
                 @Status);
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

    public async Task UpdateAsync(Project item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.DuAn
            SET Name = @Name,
                StartDate = @StartDate,
                EndDate = @EndDate,
                Deadline = @Deadline,
                Description = @Description,
                Budget = @Budget,
                Department_ID = @DepartmentId,
                Manager_ID = @ManagerId,
                Status = @Status
            WHERE Project_ID = @Id;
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
        command.CommandText = "DELETE FROM dbo.DuAn WHERE Project_ID = @Id;";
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

    private static void AddParameters(SqlCommand command, Project item)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = item.Name;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)item.EndDate?.Date ?? DBNull.Value;
        command.Parameters.Add("@Deadline", SqlDbType.Date).Value = item.Deadline.Date;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 2000).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@Budget", item.Budget, 18);
        command.Parameters.Add("@DepartmentId", SqlDbType.VarChar, 25).Value = item.DepartmentId;
        command.Parameters.Add("@ManagerId", SqlDbType.VarChar, 25).Value = item.ManagerId;
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
    }
}
