using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using DAO.Infrastructure;
using DTO.HumanResources.Departments;
using Microsoft.Data.SqlClient;

namespace DAO.HumanResources.Departments;

// Đọc hoặc ghi dữ liệu phòng ban cho DepartmentService.cs. MyConnection.cs cung cấp kết nối.
public sealed class DepartmentDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo lớp truy cập dữ liệu.
    public DepartmentDao(MyConnection connection_factory)
    {
        // Bước 1: Lưu nguồn tạo kết nối để dùng cho từng truy vấn.
        _connectionFactory = connection_factory;
    }

    // TƯ DUY: Trả về danh sách phòng ban đã lưu.
    public async Task<List<DepartmentDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        var items = new List<DepartmentDto>();
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = GetAllSql;

        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        int id_ordinal = reader.GetOrdinal("Id");
        int code_ordinal = reader.GetOrdinal("Code");
        int name_ordinal = reader.GetOrdinal("Name");
        int description_ordinal = reader.GetOrdinal("Description");

        while (await reader.ReadAsync(cancellation_token))
        {
            items.Add(new DepartmentDto
            {
                Id = reader.GetInt32(id_ordinal),
                Code = reader.GetString(code_ordinal),
                Name = reader.GetString(name_ordinal),
                Description = reader.IsDBNull(description_ordinal) ? string.Empty : reader.GetString(description_ordinal)
            });
        }

        return items;
    }

    // TƯ DUY: Nhận mã và trả về true nếu phòng ban có mã này.
    public async Task<bool> ExistsAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Đối chiếu mã với dữ liệu đã lưu.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.Departments WHERE Code = @Code;";
        command.Parameters.Add("@Code", SqlDbType.VarChar, 20).Value = code;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token)) > 0;
    }

    // TƯ DUY: Nhận hồ sơ để thêm phòng ban và trả về kết quả ghi.
    public async Task<int> InsertAsync(DepartmentDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.Departments (Code, Name, Description)
            OUTPUT INSERTED.Id
            VALUES (@Code, @Name, @Description);
            """;
        AddParameters(command, item);

        try
        {
            int inserted_id = Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token));
            item.Id = inserted_id;
            return inserted_id;
        }
        catch (SqlException exception)
        {
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật phòng ban.
    public async Task UpdateAsync(DepartmentDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.Departments
            SET Name = @Name, Description = @Description
            WHERE Code = @Code OR (@Id > 0 AND Id = @Id);
            """;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        AddParameters(command, item);

        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Mã phòng ban không tồn tại.");
        }
        catch (SqlException exception)
        {
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa phòng ban.
    public async Task DeleteAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.Departments WHERE Code = @Code;";
        command.Parameters.Add("@Code", SqlDbType.VarChar, 20).Value = code;

        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Mã phòng ban không tồn tại.");
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa vì phòng ban đang được sử dụng bởi nhân viên hoặc dự án.", exception);
        }
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, DepartmentDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Code", SqlDbType.VarChar, 20).Value = item.Code;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
    }

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string GetAllSql = """
            SELECT Id, Code, Name, Description
            FROM dbo.Departments
            ORDER BY Code ASC;
            """;
}
