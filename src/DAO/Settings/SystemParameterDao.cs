using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using DAO.HumanResources;
using DAO.Infrastructure;
using DTO.Settings;
using Microsoft.Data.SqlClient;

namespace DAO.Settings;

/// <summary>Truy xuất bảng tham số nghiệp vụ dbo.SystemParameters qua MyConnection và SqlParameter.</summary>
// Đọc hoặc ghi dữ liệu tham số cho SystemParameterService.cs và các service nghiệp vụ. MyConnection.cs cung cấp kết nối.
public sealed class SystemParameterDao : ISystemParameterDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo lớp truy cập dữ liệu.
    public SystemParameterDao(MyConnection connection_factory)
    {
        // Bước 1: Lưu nguồn tạo kết nối để dùng cho từng truy vấn.
        _connectionFactory = connection_factory;
    }

    private static readonly ConcurrentDictionary<string, bool> _initialized_connections = new(StringComparer.Ordinal);

    // TƯ DUY: Trả về danh sách tham số hệ thống đã lưu.
    public async Task<List<SystemParameterDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        var items = new List<SystemParameterDto>();
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await EnsureTableAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Code, Name, Value, ValueType, MinValue, MaxValue, Description, UpdatedAt
            FROM dbo.SystemParameters
            ORDER BY Code ASC;
            """;

        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        while (await reader.ReadAsync(cancellation_token))
            items.Add(MapReader(reader));

        return items;
    }

    // TƯ DUY: Nhận mã và trả về tham số hệ thống tương ứng hoặc giá trị rỗng.
    public async Task<SystemParameterDto?> GetByCodeAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã đã truyền để xác định bản ghi cần lấy.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await EnsureTableAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Code, Name, Value, ValueType, MinValue, MaxValue, Description, UpdatedAt
            FROM dbo.SystemParameters
            WHERE Code = @Code;
            """;
        command.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = code;

        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        if (await reader.ReadAsync(cancellation_token))
            return MapReader(reader);

        return null;
    }

    // TƯ DUY: Nhận mã và trả về true nếu tham số hệ thống có mã này.
    public async Task<bool> ExistsAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Đối chiếu mã với dữ liệu đã lưu.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await EnsureTableAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.SystemParameters WHERE Code = @Code;";
        command.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = code;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token)) > 0;
    }

    // TƯ DUY: Nhận hồ sơ để thêm tham số hệ thống và trả về kết quả ghi.
    public async Task InsertAsync(SystemParameterDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await EnsureTableAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.SystemParameters (Code, Name, Value, ValueType, MinValue, MaxValue, Description, UpdatedAt)
            VALUES (@Code, @Name, @Value, @ValueType, @MinValue, @MaxValue, @Description, SYSUTCDATETIME());
            """;
        AddParameters(command, item);

        try
        {
            await command.ExecuteNonQueryAsync(cancellation_token);
        }
        catch (SqlException exception)
        {
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật tham số hệ thống.
    public async Task UpdateAsync(SystemParameterDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await EnsureTableAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = UpdateSql;
        AddParameters(command, item);

        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Mã tham số nghiệp vụ không tồn tại.");
        }
        catch (SqlException exception)
        {
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa tham số hệ thống.
    public async Task DeleteAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await EnsureTableAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.SystemParameters WHERE Code = @Code;";
        command.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = code;

        if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
            throw new InvalidOperationException("Mã tham số nghiệp vụ không tồn tại.");
    }

    // TƯ DUY: Nhận dòng truy vấn hiện tại và trả về một hồ sơ tham số hệ thống.
    private static SystemParameterDto MapReader(SqlDataReader reader)
    {
        // Bước 1: Đọc từng cột với kiểu và giá trị mặc định phù hợp.
        return new()
        {
            Code = reader.GetString(reader.GetOrdinal("Code")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Value = reader.GetString(reader.GetOrdinal("Value")),
            ValueType = reader.GetString(reader.GetOrdinal("ValueType")),
            MinValue = reader.IsDBNull(reader.GetOrdinal("MinValue")) ? null : reader.GetDecimal(reader.GetOrdinal("MinValue")),
            MaxValue = reader.IsDBNull(reader.GetOrdinal("MaxValue")) ? null : reader.GetDecimal(reader.GetOrdinal("MaxValue")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? string.Empty : reader.GetString(reader.GetOrdinal("Description")),
            UpdatedAt = reader.GetDateTime(reader.GetOrdinal("UpdatedAt"))
        };
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, SystemParameterDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = item.Code;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = item.Name;
        command.Parameters.Add("@Value", SqlDbType.NVarChar, 200).Value = item.Value;
        command.Parameters.Add("@ValueType", SqlDbType.VarChar, 20).Value = item.ValueType;
        HrSqlParameterHelper.AddNullableDecimal(command, "@MinValue", item.MinValue);
        HrSqlParameterHelper.AddNullableDecimal(command, "@MaxValue", item.MaxValue);
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
    }

    // TƯ DUY: Nhận kết nối và bảo đảm có bảng hoặc cột mà thao tác cần dùng.
    private static async Task EnsureTableAsync(SqlConnection connection, CancellationToken cancellation_token)
    {
        // Bước 1: Kiểm tra cấu trúc đang có trước khi áp dụng quy tắc tương thích.
        string key = connection.ConnectionString;
        if (_initialized_connections.ContainsKey(key))
            return;

        using var command = connection.CreateCommand();
        command.CommandText = EnsureTableSql;
        await command.ExecuteNonQueryAsync(cancellation_token);
        _initialized_connections[key] = true;
    }

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string EnsureTableSql = """
            IF OBJECT_ID(N'dbo.SystemParameters', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SystemParameters (
                    Code VARCHAR(50) NOT NULL PRIMARY KEY,
                    Name NVARCHAR(150) NOT NULL,
                    Value NVARCHAR(200) NOT NULL,
                    ValueType VARCHAR(20) NOT NULL CONSTRAINT DF_SystemParameters_ValueType DEFAULT ('DECIMAL'),
                    MinValue DECIMAL(18,2) NULL,
                    MaxValue DECIMAL(18,2) NULL,
                    Description NVARCHAR(500) NOT NULL CONSTRAINT DF_SystemParameters_Description DEFAULT (N''),
                    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_SystemParameters_UpdatedAt DEFAULT (SYSUTCDATETIME())
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Code = 'STANDARD_WORK_DAYS')
                INSERT INTO dbo.SystemParameters (Code, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('STANDARD_WORK_DAYS', N'Số ngày công chuẩn trong tháng', '26', 'INT', 1, 31, N'Số ngày công chuẩn dùng tính chấm công và lương tháng');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Code = 'STANDARD_WORK_HOURS')
                INSERT INTO dbo.SystemParameters (Code, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('STANDARD_WORK_HOURS', N'Số giờ làm việc chuẩn mỗi ngày', '8', 'DECIMAL', 1, 24, N'Số giờ làm việc tiêu chuẩn trong một ngày');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Code = 'MIN_BASE_SALARY')
                INSERT INTO dbo.SystemParameters (Code, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('MIN_BASE_SALARY', N'Lương cơ bản tối thiểu', '4960000', 'DECIMAL', 0, 1000000000, N'Mức lương cơ bản tối thiểu áp dụng khi lập hồ sơ nhân viên và hợp đồng');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Code = 'MAX_OVERTIME_HOURS_MONTH')
                INSERT INTO dbo.SystemParameters (Code, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('MAX_OVERTIME_HOURS_MONTH', N'Số giờ tăng ca tối đa/tháng', '40', 'DECIMAL', 0, 200, N'Giới hạn giờ làm thêm hợp lệ trong một tháng');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Code = 'LATE_THRESHOLD_MINUTES')
                INSERT INTO dbo.SystemParameters (Code, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('LATE_THRESHOLD_MINUTES', N'Số phút trễ cho phép', '15', 'INT', 0, 120, N'Số phút đi trễ tối đa trước khi ghi nhận đi muộn');
            """;

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string UpdateSql = """
            UPDATE dbo.SystemParameters
            SET Name = @Name,
                Value = @Value,
                ValueType = @ValueType,
                MinValue = @MinValue,
                MaxValue = @MaxValue,
                Description = @Description,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Code = @Code;
            """;
}
