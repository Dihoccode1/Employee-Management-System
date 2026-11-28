using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using DAO.Infrastructure;
using DTO.HumanResources.Employees;
using Microsoft.Data.SqlClient;

namespace DAO.HumanResources.Employees;

// Đọc và ghi hồ sơ cho EmployeeService.cs.
// MyConnection.cs tạo kết nối, còn HrSqlParameterHelper.cs hỗ trợ tham số và lỗi SQL.
public sealed class EmployeeDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo DAO nhân viên.
    public EmployeeDao(MyConnection connection_factory)
    {
        // Bước 1: Lưu đối tượng tạo kết nối để dùng khi DAO cần truy vấn.
        _connectionFactory = connection_factory;
    }

    // TƯ DUY: Nhận yêu cầu hủy, trả về danh sách hồ sơ theo thứ tự mã nhân viên.
    public async Task<List<EmployeeDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Mở kết nối và kiểm tra tương thích với cơ sở dữ liệu cũ.
        using SqlConnection connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        // Bước 2: Chạy truy vấn nhân viên cùng thông tin phòng ban, chức vụ.
        using SqlCommand command = connection.CreateCommand();
        command.CommandText = SelectEmployeesSql;

        using SqlDataReader reader = await command.ExecuteReaderAsync(cancellation_token);
        // Bước 3: Đọc từng dòng để trả về danh sách hồ sơ.
        return await ReadEmployeeListAsync(reader, cancellation_token);
    }

    // TƯ DUY: Nhận mã nhân viên và yêu cầu hủy, trả về true nếu mã đã tồn tại.
    public async Task<bool> ExistsAsync(string employee_code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Mở kết nối để kiểm tra mã.
        using SqlConnection connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        // Bước 2: Truyền mã vào tham số để đếm số hồ sơ trùng mã.
        using SqlCommand command = connection.CreateCommand();
        command.CommandText = CountEmployeesByCodeSql;
        command.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 20).Value = employee_code;
        // Bước 3: Ít nhất một dòng khớp nghĩa là mã đã tồn tại.
        int matchingEmployeeCount = Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token));
        return matchingEmployeeCount > 0;
    }

    // TƯ DUY: Nhận hồ sơ và yêu cầu hủy, trả về Id do SQL Server sinh và cập nhật Id vào hồ sơ.
    public async Task<int> InsertAsync(EmployeeDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Mở kết nối và kiểm tra tương thích trước khi thêm.
        using SqlConnection connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        // Bước 2: Gán câu SQL và tham số từ hồ sơ cần thêm.
        using SqlCommand command = connection.CreateCommand();
        command.CommandText = InsertEmployeeSql;
        AddEmployeeParameters(command, item);

        // Bước 3: Chạy lệnh thêm và ghi Id mới vào hồ sơ.
        try
        {
            int insertedEmployeeId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token));
            item.Id = insertedEmployeeId;
            return insertedEmployeeId;
        }
        catch (SqlException exception)
        {
            // Bước 4: Chuyển lỗi khi chạy lệnh sang thông báo cho nơi gọi.
            throw CreateEmployeeWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hồ sơ và yêu cầu hủy, hoàn tất khi có hồ sơ được cập nhật.
    public async Task UpdateAsync(EmployeeDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Mở kết nối và kiểm tra tương thích trước khi sửa.
        using SqlConnection connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        await HrSqlParameterHelper.EnsureSchemaAsync(connection, cancellation_token);

        // Bước 2: Gán Id và các tham số của hồ sơ cần cập nhật.
        using SqlCommand command = connection.CreateCommand();
        command.CommandText = UpdateEmployeeSql;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        AddEmployeeParameters(command, item);

        // Bước 3: Chạy lệnh sửa và báo lỗi khi không có dòng nào được cập nhật.
        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
            {
                throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên cần cập nhật.");
            }
        }
        catch (SqlException exception)
        {
            // Bước 4: Chuyển lỗi khi chạy lệnh sang thông báo cho nơi gọi.
            throw CreateEmployeeWriteException(exception);
        }
    }

    // TƯ DUY: Nhận mã nhân viên và yêu cầu hủy, hoàn tất khi xóa được hồ sơ theo mã.
    public async Task DeleteAsync(string employee_code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Mở kết nối để thực hiện lệnh xóa.
        using SqlConnection connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        // Bước 2: Gán mã nhân viên vào tham số của câu lệnh.
        using SqlCommand command = connection.CreateCommand();
        command.CommandText = DeleteEmployeeSql;
        command.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 20).Value = employee_code;

        // Bước 3: Chạy lệnh xóa và báo lỗi khi không có dòng nào được xóa.
        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
            {
                throw new InvalidOperationException("Mã nhân viên không tồn tại.");
            }
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            // Bước 4: Giải thích ràng buộc ngăn xóa hồ sơ còn dữ liệu liên quan.
            throw new InvalidOperationException(
                "Không thể xóa nhân viên vì đang có dữ liệu Hợp đồng, Dự án, Phân công hoặc Chấm công liên quan.",
                exception);
        }
    }

    // TƯ DUY: Nhận kết quả truy vấn và yêu cầu hủy, trả về danh sách hồ sơ đã đọc.
    private static async Task<List<EmployeeDto>> ReadEmployeeListAsync(
        SqlDataReader reader, CancellationToken cancellationToken)
    {
        // Bước 1: Tìm vị trí cột một lần, kể cả khi truy vấn không trả về dòng nào.
        EmployeeColumnOrdinals columns = new EmployeeColumnOrdinals(reader);
        List<EmployeeDto> employees = new List<EmployeeDto>();

        // Bước 2: Đọc từng hồ sơ và đồng bộ họ tên cho dữ liệu cũ.
        while (await reader.ReadAsync(cancellationToken))
        {
            EmployeeDto employee = new EmployeeDto();
            ReadPersonalDetails(reader, columns, employee);
            ReadEmploymentDetails(reader, columns, employee);
            employee.SynchronizeNameFields();
            employees.Add(employee);
        }

        return employees;
    }

    // TƯ DUY: Nhận dòng SQL, vị trí cột và hồ sơ cần điền thông tin cá nhân.
    private static void ReadPersonalDetails(SqlDataReader reader, EmployeeColumnOrdinals columns, EmployeeDto employee)
    {
        // Bước 1: Đọc mã và họ tên để nhận diện hồ sơ.
        employee.Id = reader.GetInt32(columns.Id);
        employee.EmployeeCode = reader.GetString(columns.EmployeeCode);
        employee.LastName = reader.IsDBNull(columns.LastName) ? string.Empty : reader.GetString(columns.LastName);
        employee.FirstName = reader.IsDBNull(columns.FirstName) ? string.Empty : reader.GetString(columns.FirstName);
        employee.FullName = reader.GetString(columns.FullName);

        // Bước 2: Đọc ngày sinh, giới tính và liên hệ, dùng giá trị mặc định khi SQL trả NULL.
        employee.DateOfBirth = reader.IsDBNull(columns.DateOfBirth) ? new DateTime(2000, 1, 1) : reader.GetDateTime(columns.DateOfBirth);
        employee.Gender = reader.IsDBNull(columns.Gender) ? "Nam" : reader.GetString(columns.Gender);
        employee.PhoneNumber = reader.IsDBNull(columns.PhoneNumber) ? string.Empty : reader.GetString(columns.PhoneNumber);
        employee.Email = reader.IsDBNull(columns.Email) ? null : reader.GetString(columns.Email);
    }

    // TƯ DUY: Nhận dòng SQL, vị trí cột và hồ sơ cần điền thông tin công việc.
    private static void ReadEmploymentDetails(SqlDataReader reader, EmployeeColumnOrdinals columns, EmployeeDto employee)
    {
        // Bước 1: Đọc phòng ban và chức vụ, cho phép hồ sơ chưa có liên kết.
        employee.DepartmentId = reader.IsDBNull(columns.DepartmentId) ? null : reader.GetInt32(columns.DepartmentId);
        employee.DepartmentCode = reader.GetString(columns.DepartmentCode);
        employee.DepartmentName = reader.GetString(columns.DepartmentName);
        employee.PositionId = reader.IsDBNull(columns.PositionId) ? null : reader.GetInt32(columns.PositionId);
        employee.PositionCode = reader.GetString(columns.PositionCode);
        employee.PositionName = reader.GetString(columns.PositionName);

        // Bước 2: Đọc ngày vào làm, trạng thái, lương và bằng cấp.
        employee.HireDate = reader.GetDateTime(columns.HireDate);
        employee.Status = reader.IsDBNull(columns.Status) ? "Đang làm việc" : reader.GetString(columns.Status);
        employee.IsActive = reader.GetBoolean(columns.IsActive);
        employee.CurrentBaseSalary = reader.IsDBNull(columns.CurrentBaseSalary) ? 0m : reader.GetDecimal(columns.CurrentBaseSalary);
        employee.Degree = reader.IsDBNull(columns.Degree) ? null : reader.GetString(columns.Degree);
    }

    // TƯ DUY: Nhận lệnh SQL và hồ sơ, rồi gán tham số dùng chung cho lệnh thêm và sửa.
    private static void AddEmployeeParameters(SqlCommand command, EmployeeDto employee)
    {
        // Bước 1: Gán thông tin cá nhân theo kiểu và độ dài của từng tham số SQL.
        command.Parameters.Add("@EmployeeCode", SqlDbType.VarChar, 20).Value = employee.EmployeeCode;
        command.Parameters.Add("@LastName", SqlDbType.NVarChar, 100).Value = employee.LastName;
        command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 50).Value = employee.FirstName;
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = employee.FullName;
        command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = employee.DateOfBirth.Date;
        command.Parameters.Add("@Gender", SqlDbType.NVarChar, 20).Value = employee.Gender;
        command.Parameters.Add("@PhoneNumber", SqlDbType.VarChar, 20).Value = employee.PhoneNumber;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = (object?)employee.Email ?? DBNull.Value;

        // Bước 2: Truyền cả Id và mã để SQL xác định phòng ban và chức vụ.
        command.Parameters.Add("@DepartmentId", SqlDbType.Int).Value = (object?)employee.DepartmentId ?? DBNull.Value;
        command.Parameters.Add("@DepartmentCode", SqlDbType.VarChar, 20).Value = employee.DepartmentCode ?? string.Empty;
        command.Parameters.Add("@PositionId", SqlDbType.Int).Value = (object?)employee.PositionId ?? DBNull.Value;
        command.Parameters.Add("@PositionCode", SqlDbType.VarChar, 20).Value = employee.PositionCode ?? string.Empty;

        // Bước 3: Gán thông tin làm việc, lương và bằng cấp.
        command.Parameters.Add("@HireDate", SqlDbType.Date).Value = employee.HireDate.Date;
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = employee.Status;
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = employee.IsActive;
        HrSqlParameterHelper.AddDecimal(command, "@CurrentBaseSalary", employee.CurrentBaseSalary);
        command.Parameters.Add("@Degree", SqlDbType.NVarChar, 100).Value = (object?)employee.Degree ?? DBNull.Value;
    }

    // TƯ DUY: Nhận lỗi SQL khi thêm hoặc sửa, trả về ngoại lệ để báo cho nơi gọi.
    private static Exception CreateEmployeeWriteException(SqlException exception)
    {
        // Bước 1: Giữ thông báo SQL khi phòng ban hoặc chức vụ không tồn tại.
        if (exception.Number == 50011 || exception.Number == 50012)
        {
            return new InvalidOperationException(exception.Message, exception);
        }

        // Bước 2: Dùng quy tắc chung của nhóm nhân sự cho các lỗi ghi còn lại.
        return HrSqlParameterHelper.CreateWriteException(exception);
    }

    // Các câu SQL dùng trong các thao tác phía trên.
    private const string SelectEmployeesSql = """
            SELECT e.Id,
                   e.EmployeeCode,
                   e.LastName,
                   e.FirstName,
                   e.FullName,
                   e.DateOfBirth,
                   e.Gender,
                   e.PhoneNumber,
                   e.Email,
                   e.DepartmentId,
                   ISNULL(d.Code, '') AS DepartmentCode,
                   ISNULL(d.Name, N'') AS DepartmentName,
                   e.PositionId,
                   ISNULL(p.Code, '') AS PositionCode,
                   ISNULL(p.Name, N'') AS PositionName,
                   e.HireDate,
                   e.Status,
                   e.IsActive,
                   e.CurrentBaseSalary,
                   e.Degree
            FROM dbo.Employees AS e
            LEFT JOIN dbo.Departments AS d ON d.Id = e.DepartmentId
            LEFT JOIN dbo.Positions AS p ON p.Id = e.PositionId
            ORDER BY e.EmployeeCode ASC;
            """;

    private const string CountEmployeesByCodeSql = "SELECT COUNT(1) FROM dbo.Employees WHERE EmployeeCode = @EmployeeCode;";

    private const string InsertEmployeeSql = """
            -- Quy đổi từ mã nghiệp vụ sang khóa Id để giữ liên kết khóa ngoại ổn định.
            DECLARE @DeptId INT = NULL;
            IF @DepartmentId IS NOT NULL AND @DepartmentId > 0
                SELECT TOP (1) @DeptId = Id FROM dbo.Departments WHERE Id = @DepartmentId;
            ELSE IF LTRIM(RTRIM(@DepartmentCode)) <> ''
                SELECT TOP (1) @DeptId = Id FROM dbo.Departments WHERE Code = @DepartmentCode;

            IF (@DepartmentId IS NOT NULL AND @DepartmentId > 0 AND @DeptId IS NULL)
               OR (LTRIM(RTRIM(@DepartmentCode)) <> '' AND @DeptId IS NULL)
                THROW 50011, N'Mã phòng ban không tồn tại trong hệ thống.', 1;

            DECLARE @PosId INT = NULL;
            IF @PositionId IS NOT NULL AND @PositionId > 0
                SELECT TOP (1) @PosId = Id FROM dbo.Positions WHERE Id = @PositionId;
            ELSE IF LTRIM(RTRIM(@PositionCode)) <> ''
                SELECT TOP (1) @PosId = Id FROM dbo.Positions WHERE Code = @PositionCode;

            IF (@PositionId IS NOT NULL AND @PositionId > 0 AND @PosId IS NULL)
               OR (LTRIM(RTRIM(@PositionCode)) <> '' AND @PosId IS NULL)
                THROW 50012, N'Mã chức vụ không tồn tại trong hệ thống.', 1;

            INSERT INTO dbo.Employees
                (EmployeeCode, LastName, FirstName, FullName, DateOfBirth, Gender, PhoneNumber, Email,
                 DepartmentId, PositionId, HireDate, Status, IsActive, CurrentBaseSalary, Degree)
            OUTPUT INSERTED.Id
            VALUES
                (@EmployeeCode, @LastName, @FirstName, @FullName, @DateOfBirth, @Gender, @PhoneNumber, @Email,
                 @DeptId, @PosId, @HireDate, @Status, @IsActive, @CurrentBaseSalary, @Degree);
            """;

    private const string UpdateEmployeeSql = """
            DECLARE @DeptId INT = NULL;
            IF @DepartmentId IS NOT NULL AND @DepartmentId > 0
                SELECT TOP (1) @DeptId = Id FROM dbo.Departments WHERE Id = @DepartmentId;
            ELSE IF LTRIM(RTRIM(@DepartmentCode)) <> ''
                SELECT TOP (1) @DeptId = Id FROM dbo.Departments WHERE Code = @DepartmentCode;

            IF (@DepartmentId IS NOT NULL AND @DepartmentId > 0 AND @DeptId IS NULL)
               OR (LTRIM(RTRIM(@DepartmentCode)) <> '' AND @DeptId IS NULL)
                THROW 50011, N'Mã phòng ban không tồn tại trong hệ thống.', 1;

            DECLARE @PosId INT = NULL;
            IF @PositionId IS NOT NULL AND @PositionId > 0
                SELECT TOP (1) @PosId = Id FROM dbo.Positions WHERE Id = @PositionId;
            ELSE IF LTRIM(RTRIM(@PositionCode)) <> ''
                SELECT TOP (1) @PosId = Id FROM dbo.Positions WHERE Code = @PositionCode;

            IF (@PositionId IS NOT NULL AND @PositionId > 0 AND @PosId IS NULL)
               OR (LTRIM(RTRIM(@PositionCode)) <> '' AND @PosId IS NULL)
                THROW 50012, N'Mã chức vụ không tồn tại trong hệ thống.', 1;

            UPDATE dbo.Employees
            SET LastName = @LastName,
                FirstName = @FirstName,
                FullName = @FullName,
                DateOfBirth = @DateOfBirth,
                Gender = @Gender,
                PhoneNumber = @PhoneNumber,
                Email = @Email,
                DepartmentId = @DeptId,
                PositionId = @PosId,
                HireDate = @HireDate,
                Status = @Status,
                IsActive = @IsActive,
                CurrentBaseSalary = @CurrentBaseSalary,
                Degree = @Degree
            WHERE (@Id > 0 AND Id = @Id) OR EmployeeCode = @EmployeeCode;
            """;

    private const string DeleteEmployeeSql = "DELETE FROM dbo.Employees WHERE EmployeeCode = @EmployeeCode;";

    // Lưu vị trí cột theo tên để các hàm đọc hồ sơ dùng lại cho từng dòng.
    private sealed class EmployeeColumnOrdinals
    {
        public readonly int Id;
        public readonly int EmployeeCode;
        public readonly int LastName;
        public readonly int FirstName;
        public readonly int FullName;
        public readonly int DateOfBirth;
        public readonly int Gender;
        public readonly int PhoneNumber;
        public readonly int Email;
        public readonly int DepartmentId;
        public readonly int DepartmentCode;
        public readonly int DepartmentName;
        public readonly int PositionId;
        public readonly int PositionCode;
        public readonly int PositionName;
        public readonly int HireDate;
        public readonly int Status;
        public readonly int IsActive;
        public readonly int CurrentBaseSalary;
        public readonly int Degree;

        // TƯ DUY: Nhận kết quả truy vấn và khởi tạo bảng vị trí cột theo tên SQL.
        public EmployeeColumnOrdinals(SqlDataReader reader)
        {
            // Bước 1: Tìm vị trí các cột nhận diện và thông tin cá nhân.
            Id = reader.GetOrdinal("Id");
            EmployeeCode = reader.GetOrdinal("EmployeeCode");
            LastName = reader.GetOrdinal("LastName");
            FirstName = reader.GetOrdinal("FirstName");
            FullName = reader.GetOrdinal("FullName");
            DateOfBirth = reader.GetOrdinal("DateOfBirth");
            Gender = reader.GetOrdinal("Gender");
            PhoneNumber = reader.GetOrdinal("PhoneNumber");
            Email = reader.GetOrdinal("Email");

            // Bước 2: Tìm vị trí phòng ban, chức vụ và thông tin công việc.
            DepartmentId = reader.GetOrdinal("DepartmentId");
            DepartmentCode = reader.GetOrdinal("DepartmentCode");
            DepartmentName = reader.GetOrdinal("DepartmentName");
            PositionId = reader.GetOrdinal("PositionId");
            PositionCode = reader.GetOrdinal("PositionCode");
            PositionName = reader.GetOrdinal("PositionName");
            HireDate = reader.GetOrdinal("HireDate");
            Status = reader.GetOrdinal("Status");
            IsActive = reader.GetOrdinal("IsActive");
            CurrentBaseSalary = reader.GetOrdinal("CurrentBaseSalary");
            Degree = reader.GetOrdinal("Degree");
        }
    }
}
