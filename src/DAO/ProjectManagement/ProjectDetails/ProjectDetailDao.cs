using System.Data;
using Microsoft.Data.SqlClient;
using DAO.Infrastructure;
using DTO.ProjectManagement.ProjectDetails;

namespace DAO.ProjectManagement.ProjectDetails;

// Đọc, thêm, sửa và xóa chi tiết dự án cho ProjectDetailService.cs.
public sealed class ProjectDetailDao : IProjectDetailDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để truy cập dữ liệu chi tiết dự án.
    public ProjectDetailDao(MyConnection connectionFactory)
    {
        // Bước 1: Giữ nguồn kết nối để mở riêng cho mỗi lệnh SQL.
        _connectionFactory = connectionFactory;
    }

    // TƯ DUY: Trả về danh sách chi tiết dự án đã lưu.
    public async Task<List<ProjectDetailDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        var items = new List<ProjectDetailDto>();
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = GetAllSql;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ProjectDetailDto
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                ProjectId = reader.GetInt32(reader.GetOrdinal("ProjectId")),
                CompletionPercentage = reader.GetDecimal(reader.GetOrdinal("CompletionPercentage")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Allowance = reader.GetDecimal(reader.GetOrdinal("Allowance")),
                Bonus = reader.GetDecimal(reader.GetOrdinal("Bonus")),
                ProjectName = reader.GetString(reader.GetOrdinal("ProjectName")),
            });
        }
        return items;
    }

    // TƯ DUY: Nhận hồ sơ để thêm chi tiết dự án và trả về kết quả ghi.
    public async Task<int> InsertAsync(ProjectDetailDto item)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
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

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật chi tiết dự án.
    public async Task UpdateAsync(ProjectDetailDto item)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.ProjectDetails
            SET ProjectId = @ProjectId,
                CompletionPercentage = @CompletionPercentage,
                Status = @Status,
                Allowance = @Allowance,
                Bonus = @Bonus
            WHERE Id = @Id;
            """;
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

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chi tiết dự án.
    public async Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.ProjectDetails WHERE Id = @Id;";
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
    private static void AddParameters(SqlCommand command, ProjectDetailDto item)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@ProjectId", SqlDbType.Int).Value = item.ProjectId;
        SqlParameterHelper.AddDecimal(command, "@CompletionPercentage", item.CompletionPercentage, 5);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
        SqlParameterHelper.AddDecimal(command, "@Allowance", item.Allowance, 18);
        SqlParameterHelper.AddDecimal(command, "@Bonus", item.Bonus, 18);
    }

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string GetAllSql = """
            SELECT d.Id,
                   d.ProjectId,
                   d.CompletionPercentage,
                   d.Status,
                   d.Allowance,
                   d.Bonus,
                   p.Name AS ProjectName
            FROM dbo.ProjectDetails d
            JOIN dbo.Projects p ON p.Id = d.ProjectId
            ORDER BY d.Id DESC;
            """;

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string InsertSql = """
            INSERT INTO dbo.ProjectDetails
                (ProjectId,
                 CompletionPercentage,
                 Status,
                 Allowance,
                 Bonus)
            OUTPUT INSERTED.Id
            VALUES
                (@ProjectId,
                 @CompletionPercentage,
                 @Status,
                 @Allowance,
                 @Bonus);
            """;
}
