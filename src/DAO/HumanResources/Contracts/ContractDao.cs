using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using DAO.Infrastructure;
using DTO.HumanResources.Contracts;
using Microsoft.Data.SqlClient;

namespace DAO.HumanResources.Contracts;

// Đọc hoặc ghi dữ liệu hợp đồng cho ContractService.cs. MyConnection.cs cung cấp kết nối.
public sealed class ContractDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo lớp truy cập dữ liệu.
    public ContractDao(MyConnection connection_factory)
    {
        // Bước 1: Lưu nguồn tạo kết nối để dùng cho từng truy vấn.
        _connectionFactory = connection_factory;
    }

    // TƯ DUY: Trả về danh sách hợp đồng đã lưu.
    public async Task<List<ContractDto>> GetAllAsync(CancellationToken cancellation_token = default)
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

    // TƯ DUY: Nhận kết quả truy vấn và yêu cầu hủy, trả về danh sách hợp đồng.
    private static async Task<List<ContractDto>> ReadRowsAsync(SqlDataReader reader, CancellationToken cancellation_token)
    {
        // Bước 1: Xác định vị trí cột trước rồi duyệt các dòng theo thứ tự.
        List<ContractDto> items = new List<ContractDto>();
        ContractColumns columns = new ContractColumns(reader);

        while (await reader.ReadAsync(cancellation_token))
        {
            items.Add(ReadContractRow(reader, columns));
        }

        return items;
    }

    // TƯ DUY: Nhận dòng SQL và vị trí cột, trả về dữ liệu hợp đồng.
    private static ContractDto ReadContractRow(SqlDataReader reader, ContractColumns columns)
    {
        // Bước 1: Đọc hồ sơ cùng các giá trị mặc định của bản ghi cũ.
        return new ContractDto
        {
            Id = reader.GetInt32(columns.Id),
            ContractCode = reader.GetString(columns.ContractCode),
            EmployeeId = reader.GetInt32(columns.EmployeeId),
            EmployeeCode = reader.GetString(columns.EmployeeCode),
            EmployeeName = reader.GetString(columns.EmployeeName),
            ContractType = reader.IsDBNull(columns.ContractType) ? "Xác định thời hạn" : reader.GetString(columns.ContractType),
            StartDate = reader.GetDateTime(columns.StartDate),
            EndDate = reader.IsDBNull(columns.EndDate) ? null : reader.GetDateTime(columns.EndDate),
            BaseSalary = reader.GetDecimal(columns.BaseSalary),
            Status = reader.IsDBNull(columns.Status) ? "Còn hiệu lực" : reader.GetString(columns.Status)
        };
    }

    // Giữ vị trí các cột để hàm đọc hợp đồng dùng lại cho mọi dòng.
    private sealed class ContractColumns
    {
        public readonly int Id;
        public readonly int ContractCode;
        public readonly int EmployeeId;
        public readonly int EmployeeCode;
        public readonly int EmployeeName;
        public readonly int ContractType;
        public readonly int StartDate;
        public readonly int EndDate;
        public readonly int BaseSalary;
        public readonly int Status;

        // TƯ DUY: Nhận kết quả truy vấn và xác định vị trí cột theo tên SQL.
        public ContractColumns(SqlDataReader reader)
        {
            // Bước 1: Tìm trước tất cả vị trí, kể cả khi truy vấn chưa trả về dòng.
            Id = reader.GetOrdinal("Id");
            ContractCode = reader.GetOrdinal("ContractCode");
            EmployeeId = reader.GetOrdinal("EmployeeId");
            EmployeeCode = reader.GetOrdinal("EmployeeCode");
            EmployeeName = reader.GetOrdinal("EmployeeName");
            ContractType = reader.GetOrdinal("ContractType");
            StartDate = reader.GetOrdinal("StartDate");
            EndDate = reader.GetOrdinal("EndDate");
            BaseSalary = reader.GetOrdinal("BaseSalary");
            Status = reader.GetOrdinal("Status");
        }
    }

    // TƯ DUY: Nhận mã và trả về true nếu hợp đồng có mã này.
    public async Task<bool> ExistsAsync(string contract_code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Đối chiếu mã với dữ liệu đã lưu.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.Contracts WHERE ContractCode = @ContractCode;";
        command.Parameters.Add("@ContractCode", SqlDbType.VarChar, 30).Value = contract_code;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token)) > 0;
    }

    // TƯ DUY: Nhận hồ sơ để thêm hợp đồng và trả về kết quả ghi.
    public async Task<int> InsertAsync(ContractDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = InsertSql;
        AddParameters(command, item);

        try
        {
            int inserted_id = Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token));
            item.Id = inserted_id;
            return inserted_id;
        }
        catch (SqlException exception) when (exception.Number == 50001)
        {
            throw new InvalidOperationException(exception.Message, exception);
        }
        catch (SqlException exception)
        {
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật hợp đồng.
    public async Task UpdateAsync(ContractDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        using var command = connection.CreateCommand();
        command.CommandText = UpdateSql;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        AddParameters(command, item);

        try
        {
            await command.ExecuteNonQueryAsync(cancellation_token);
        }
        catch (SqlException exception) when (exception.Number is 50001 or 50002)
        {
            throw new InvalidOperationException(exception.Message, exception);
        }
        catch (SqlException exception)
        {
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa hợp đồng.
    public async Task DeleteAsync(string contract_code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.Contracts WHERE ContractCode = @ContractCode;";
        command.Parameters.Add("@ContractCode", SqlDbType.VarChar, 30).Value = contract_code;

        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Mã hợp đồng không tồn tại.");
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa hợp đồng vì còn dữ liệu liên quan.", exception);
        }
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, ContractDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@ContractCode", SqlDbType.VarChar, 30).Value = item.ContractCode;
        command.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 20).Value = item.EmployeeCode;
        command.Parameters.Add("@ContractType", SqlDbType.NVarChar, 100).Value = item.ContractType;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)item.EndDate?.Date ?? DBNull.Value;
        HrSqlParameterHelper.AddDecimal(command, "@BaseSalary", item.BaseSalary);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
    }

    // Các câu SQL được đặt riêng để dễ theo dõi các bước đọc và ghi phía trên.
    private const string GetAllSql = """
            SELECT c.Id,
                   c.ContractCode,
                   c.EmployeeId,
                   e.EmployeeCode,
                   e.FullName AS EmployeeName,
                   c.ContractType,
                   c.StartDate,
                   c.EndDate,
                   c.BaseSalary,
                   c.Status
            FROM dbo.Contracts AS c
            JOIN dbo.Employees AS e ON e.Id = c.EmployeeId
            ORDER BY c.ContractCode ASC;
            """;

    private const string InsertSql = """
            DECLARE @EmpId INT = NULL;
            IF @EmployeeId > 0
                SELECT TOP (1) @EmpId = Id FROM dbo.Employees WHERE Id = @EmployeeId;
            ELSE
                SELECT TOP (1) @EmpId = Id FROM dbo.Employees WHERE EmployeeCode = @EmployeeCode;

            IF @EmpId IS NULL
                THROW 50001, N'Nhân viên không tồn tại trong hệ thống.', 1;

            INSERT INTO dbo.Contracts (EmployeeId, ContractCode, ContractType, StartDate, EndDate, BaseSalary, Status)
            OUTPUT INSERTED.Id
            VALUES (@EmpId, @ContractCode, @ContractType, @StartDate, @EndDate, @BaseSalary, @Status);

            -- Đồng bộ lương cơ bản hiện hành trên hồ sơ nhân viên khi hợp đồng còn hiệu lực.
            IF @Status = N'Còn hiệu lực'
                UPDATE dbo.Employees SET CurrentBaseSalary = @BaseSalary WHERE Id = @EmpId;
            """;

    private const string UpdateSql = """
            DECLARE @EmpId INT = NULL;
            IF @EmployeeId > 0
                SELECT TOP (1) @EmpId = Id FROM dbo.Employees WHERE Id = @EmployeeId;
            ELSE
                SELECT TOP (1) @EmpId = Id FROM dbo.Employees WHERE EmployeeCode = @EmployeeCode;

            IF @EmpId IS NULL
                THROW 50001, N'Nhân viên không tồn tại trong hệ thống.', 1;

            UPDATE dbo.Contracts
            SET EmployeeId = @EmpId,
                ContractType = @ContractType,
                StartDate = @StartDate,
                EndDate = @EndDate,
                BaseSalary = @BaseSalary,
                Status = @Status
            WHERE (@Id > 0 AND Id = @Id) OR ContractCode = @ContractCode;

            IF @@ROWCOUNT = 0
                THROW 50002, N'Mã hợp đồng không tồn tại.', 1;

            IF @Status = N'Còn hiệu lực'
                UPDATE dbo.Employees SET CurrentBaseSalary = @BaseSalary WHERE Id = @EmpId;
            """;
}
