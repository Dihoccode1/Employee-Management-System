using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class ProjectDetailDAO : IProjectDetailDAO
{
    private readonly MyConnection _connection_factory;

    public ProjectDetailDAO(MyConnection connection_factory)
    {
        _connection_factory = connection_factory;
    }

    // Chỉ đọc mã kế tiếp; SQL Server vẫn sinh mã chính thức lúc INSERT.
    public async Task<string> GetNextIdPreviewAsync()
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 'CTDA' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.ProjectDetails_KeySequence');
            """;
        return await command.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã chi tiết dự án trong database.");
    }

    public async Task<List<ProjectDetail>> GetAllAsync()
    {
        var items = new List<ProjectDetail>();
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT d.ProjectDetail_ID,
                   d.Project_ID,
                   d.CompletionPercentage,
                   d.Status,
                   d.Allowance,
                   d.Bonus,
                   p.Name AS ProjectName
            FROM dbo.ProjectDetails d
            JOIN dbo.Projects p ON p.Project_ID = d.Project_ID
            ORDER BY d.ProjectDetail_ID DESC;
            """;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ProjectDetail
            {
                Id = reader.GetString(reader.GetOrdinal("ProjectDetail_ID")),
                ProjectId = reader.GetString(reader.GetOrdinal("Project_ID")),
                CompletionPercentage = reader.GetDecimal(reader.GetOrdinal("CompletionPercentage")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Allowance = reader.GetDecimal(reader.GetOrdinal("Allowance")),
                Bonus = reader.GetDecimal(reader.GetOrdinal("Bonus")),
                ProjectName = reader.GetString(reader.GetOrdinal("ProjectName")),
            });
        }
        return items;
    }

    public async Task<string> AddAsync(ProjectDetail item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.ProjectDetails
                (Project_ID,
                 CompletionPercentage,
                 Status,
                 Allowance,
                 Bonus)
            OUTPUT INSERTED.ProjectDetail_ID
            VALUES
                (@ProjectId,
                 @CompletionPercentage,
                 @Status,
                 @Allowance,
                 @Bonus);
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

    public async Task UpdateAsync(ProjectDetail item)
    {
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.ProjectDetails
            SET Project_ID = @ProjectId,
                CompletionPercentage = @CompletionPercentage,
                Status = @Status,
                Allowance = @Allowance,
                Bonus = @Bonus
            WHERE ProjectDetail_ID = @Id;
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
        command.CommandText = "DELETE FROM dbo.ProjectDetails WHERE ProjectDetail_ID = @Id;";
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

    private static void AddParameters(SqlCommand command, ProjectDetail item)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        command.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = item.ProjectId;
        SqlParameterHelper.AddDecimal(command, "@CompletionPercentage", item.CompletionPercentage, 5);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
        SqlParameterHelper.AddDecimal(command, "@Allowance", item.Allowance, 18);
        SqlParameterHelper.AddDecimal(command, "@Bonus", item.Bonus, 18);
    }
}
