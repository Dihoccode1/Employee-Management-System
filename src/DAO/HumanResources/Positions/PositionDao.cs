using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using DAO.Infrastructure;
using DTO.HumanResources.Positions;
using Microsoft.Data.SqlClient;

namespace DAO.HumanResources.Positions;

// Đọc hoặc ghi dữ liệu chức vụ cho PositionService.cs. MyConnection.cs cung cấp kết nối.
public sealed class PositionDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo lớp truy cập dữ liệu.
    public PositionDao(MyConnection connection_factory)
    {
        // Bước 1: Lưu nguồn tạo kết nối để dùng cho từng truy vấn.
        _connectionFactory = connection_factory;
    }

    // TƯ DUY: Trả về danh sách chức vụ đã lưu.
    public async Task<List<PositionDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = GetAllSql;

        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        // Bước 2: Chuyển các dòng trả về thành từng hồ sơ.
        return await ReadRowsAsync(reader, cancellation_token);
    }

    // TƯ DUY: Nhận kết quả truy vấn và yêu cầu hủy, trả về danh sách chức vụ.
    private static async Task<List<PositionDto>> ReadRowsAsync(SqlDataReader reader, CancellationToken cancellation_token)
    {
        // Bước 1: Xác định vị trí cột trước rồi duyệt các dòng theo thứ tự.
        List<PositionDto> items = new List<PositionDto>();
        int id_ordinal = reader.GetOrdinal("Id");
        int code_ordinal = reader.GetOrdinal("Code");
        int name_ordinal = reader.GetOrdinal("Name");
        int description_ordinal = reader.GetOrdinal("Description");
        int allowance_ordinal = reader.GetOrdinal("AllowanceAmount");

        while (await reader.ReadAsync(cancellation_token))
        {
            items.Add(new PositionDto
            {
                Id = reader.GetInt32(id_ordinal),
                Code = reader.GetString(code_ordinal),
                Name = reader.GetString(name_ordinal),
                Description = reader.IsDBNull(description_ordinal) ? string.Empty : reader.GetString(description_ordinal),
                AllowanceAmount = reader.IsDBNull(allowance_ordinal) ? 0m : reader.GetDecimal(allowance_ordinal)
            });
        }

        return items;
    }

    // TƯ DUY: Nhận mã và trả về true nếu chức vụ có mã này.
    public async Task<bool> ExistsAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Đối chiếu mã với dữ liệu đã lưu.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.Positions WHERE Code = @Code;";
        command.Parameters.Add("@Code", SqlDbType.VarChar, 20).Value = code;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token)) > 0;
    }

    // TƯ DUY: Nhận hồ sơ để thêm chức vụ và trả về kết quả ghi.
    public async Task<int> InsertAsync(PositionDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.Positions (Code, Name, Description, AllowanceAmount)
            OUTPUT INSERTED.Id
            VALUES (@Code, @Name, @Description, @AllowanceAmount);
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

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật chức vụ.
    public async Task UpdateAsync(PositionDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.Positions
            SET Name = @Name, Description = @Description, AllowanceAmount = @AllowanceAmount
            WHERE Code = @Code OR (@Id > 0 AND Id = @Id);
            """;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        AddParameters(command, item);

        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Mã chức vụ không tồn tại.");
        }
        catch (SqlException exception)
        {
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chức vụ.
    public async Task DeleteAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.Positions WHERE Code = @Code;";
        command.Parameters.Add("@Code", SqlDbType.VarChar, 20).Value = code;

        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Mã chức vụ không tồn tại.");
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa vì chức vụ đang được gán cho nhân viên.", exception);
        }
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, PositionDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Code", SqlDbType.VarChar, 20).Value = item.Code;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        HrSqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount);
    }

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string GetAllSql = """
            SELECT Id, Code, Name, Description, AllowanceAmount
            FROM dbo.Positions
            ORDER BY Code ASC;
            """;
}
