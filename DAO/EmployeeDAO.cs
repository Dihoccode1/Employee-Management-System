using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class EmployeeDAO(MyConnection connection_factory)
{
    public Task AssignDepartmentAsync(string employee_id, string department_id, CancellationToken cancellation_token = default)
        => AssignMembershipAsync(employee_id, department_id, true, cancellation_token);

    public Task AssignPositionAsync(string employee_id, string position_id, CancellationToken cancellation_token = default)
        => AssignMembershipAsync(employee_id, position_id, false, cancellation_token);

    // Cập nhật đúng một liên kết; không sinh nhân viên/hợp đồng hoặc ghi đè hồ sơ khác.
    private async Task AssignMembershipAsync(string employee_id, string membership_id, bool department,
        CancellationToken cancellation_token)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = department
            ? "UPDATE dbo.NhanVien SET Department_ID=@MembershipId WHERE Employee_ID=@Id; SELECT @@ROWCOUNT;"
            : "UPDATE dbo.NhanVien SET Position_ID=@MembershipId WHERE Employee_ID=@Id; SELECT @@ROWCOUNT;";
        command.Parameters.Add("@MembershipId", SqlDbType.VarChar, 25).Value = membership_id;
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = employee_id;
        try
        {
            if ((int)(await command.ExecuteScalarAsync(cancellation_token))! == 0)
                throw new InvalidOperationException("Nhân viên không còn tồn tại. Hãy tải lại danh sách.");
        }
        catch (SqlException error) { throw HrSqlParameterHelper.CreateWriteException(error); }
    }

    private const string InsertSql = """
        INSERT dbo.NhanVien(LastName, FirstName, FullName, DateOfBirth, Gender, PhoneNumber, Email,
            Department_ID, Position_ID, HireDate, Status, IsActive, CurrentBaseSalary, Degree)
        OUTPUT INSERTED.Employee_ID
        VALUES(@LastName, @FirstName, @FullName, @DateOfBirth, @Gender, @PhoneNumber, @Email,
            @DepartmentId, @PositionId, @HireDate, @Status, @IsActive, @CurrentBaseSalary, @Degree);
        """;

    // Chỉ xem số kế tiếp, không gọi NEXT VALUE FOR để tránh nhảy mã khi mở/đóng màn hình.
    public async Task<string> GetNextIdPreviewAsync(CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 'NV' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences
            WHERE object_id = OBJECT_ID(N'dbo.Employees_KeySequence');
            """;
        var next_id = await command.ExecuteScalarAsync(cancellation_token) as string;
        if (string.IsNullOrWhiteSpace(next_id))
            throw new InvalidOperationException("Không đọc được bộ sinh mã nhân viên. Hãy kiểm tra cấu trúc database hiện tại.");
        return next_id;
    }

    public async Task<List<Employee>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT t.*, ISNULL(d.Name,N'') AS DepartmentName, ISNULL(p.Name,N'') AS PositionName FROM dbo.NhanVien t LEFT JOIN dbo.PhongBan d ON d.Department_ID=t.Department_ID LEFT JOIN dbo.ChucVu p ON p.Position_ID=t.Position_ID ORDER BY t.Employee_ID;";
        var items = new List<Employee>();
        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        while (await reader.ReadAsync(cancellation_token))
            items.Add(new Employee
            {
                Id = reader.GetString(reader.GetOrdinal("Employee_ID")),
                LastName = reader.GetString(reader.GetOrdinal("LastName")),
                FirstName = reader.GetString(reader.GetOrdinal("FirstName")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                DateOfBirth = reader.GetDateTime(reader.GetOrdinal("DateOfBirth")),
                Gender = reader.GetString(reader.GetOrdinal("Gender")),
                PhoneNumber = reader.GetString(reader.GetOrdinal("PhoneNumber")),
                Email = reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
                DepartmentId = reader.IsDBNull(reader.GetOrdinal("Department_ID")) ? null : reader.GetString(reader.GetOrdinal("Department_ID")),
                PositionId = reader.IsDBNull(reader.GetOrdinal("Position_ID")) ? null : reader.GetString(reader.GetOrdinal("Position_ID")),
                HireDate = reader.GetDateTime(reader.GetOrdinal("HireDate")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                CurrentBaseSalary = reader.GetDecimal(reader.GetOrdinal("CurrentBaseSalary")),
                Degree = reader.IsDBNull(reader.GetOrdinal("Degree")) ? null : reader.GetString(reader.GetOrdinal("Degree")),
                DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                PositionName = reader.GetString(reader.GetOrdinal("PositionName"))
            });
        return items;
    }

    public async Task<bool> ExistsAsync(string id, CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM dbo.NhanVien WHERE Employee_ID=@Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellation_token)) > 0;
    }

    public Task<string> AddAsync(Employee item, CancellationToken cancellation_token = default) => SaveAsync(item, true, cancellation_token);

    // Một tep Excel là một lần nhập: lỗi SQL ở bất kỳ dòng nào sẽ rollback toàn bộ tep.
    public async Task AddBatchAsync(IReadOnlyList<Employee> items, CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var transaction = connection.BeginTransaction();
        var saved_ids = new List<string>(items.Count);
        try
        {
            foreach (Employee item in items)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = InsertSql;
                AddParameters(command, item);
                string id = (string)(await command.ExecuteScalarAsync(cancellation_token))!;
                await CreateContractAsync(connection, transaction, id, cancellation_token);
                saved_ids.Add(id);
            }
            await transaction.CommitAsync(cancellation_token);
            // Chỉ cập nhật mã trên model sau khi cả lô đã commit thành công.
            for (int index = 0; index < items.Count; index++) items[index].Id = saved_ids[index];
        }
        catch (SqlException exception)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }
    public async Task UpdateAsync(Employee item, CancellationToken cancellation_token = default) => await SaveAsync(item, false, cancellation_token);

    private async Task<string> SaveAsync(Employee item, bool is_new, CancellationToken cancellation_token)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        AddParameters(command, item);
        command.CommandText = is_new
            ? InsertSql
            : """
              UPDATE dbo.NhanVien SET LastName=@LastName, FirstName=@FirstName, FullName=@FullName, DateOfBirth=@DateOfBirth, Gender=@Gender, PhoneNumber=@PhoneNumber, Email=@Email, Department_ID=@DepartmentId, Position_ID=@PositionId, HireDate=@HireDate, Status=@Status, IsActive=@IsActive, CurrentBaseSalary=@CurrentBaseSalary, Degree=@Degree WHERE Employee_ID=@Id;
              IF @@ROWCOUNT=0 THROW 50002,N'Không tìm thấy bản ghi cần cập nhật.',1;

              SELECT @Id;
              """;
        try
        {
            string saved_id = (string)(await command.ExecuteScalarAsync(cancellation_token))!;
            if (is_new)
                await CreateContractAsync(connection, transaction, saved_id, cancellation_token);
            await transaction.CommitAsync(cancellation_token);
            item.Id = saved_id;
            return saved_id;
        }
        catch (SqlException exception)
        {
            await transaction.RollbackAsync(cancellation_token);
            throw HrSqlParameterHelper.CreateWriteException(exception);
        }
    }

    // Nhân viên và hợp đồng đầu tiên cùng thành công hoặc cùng rollback.
    // Lấy ngày vào làm/lương từ dòng vừa lưu, mã hợp đồng do SQL tự sinh.
    private static async Task CreateContractAsync(SqlConnection connection, SqlTransaction transaction,
        string employee_id_input, CancellationToken cancellation_token)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT dbo.HopDong (Employee_ID, StartDate, EndDate, BaseSalary, ContractType, Status)
            SELECT e.Employee_ID, e.HireDate, NULL, e.CurrentBaseSalary,
                N'Không xác định thời hạn',
                CASE WHEN e.IsActive=1 THEN N'Còn hiệu lực' ELSE N'Đã chấm dứt' END
            FROM dbo.NhanVien AS e
            WHERE e.Employee_ID=@Id
                AND NOT EXISTS (SELECT 1 FROM dbo.HopDong AS c WHERE c.Employee_ID=e.Employee_ID);
            """;
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = employee_id_input;
        await command.ExecuteNonQueryAsync(cancellation_token);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellation_token = default)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE dbo.NhanVien WHERE Employee_ID=@Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        try
        {
            if (await command.ExecuteNonQueryAsync(cancellation_token) == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException exception) { throw HrSqlParameterHelper.CreateWriteException(exception); }
    }

    private static void AddParameters(SqlCommand command, Employee item)
    {
        command.Parameters.Add("@LastName", SqlDbType.NVarChar, 100).Value = item.LastName;
        command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 50).Value = item.FirstName;
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = item.FullName;
        command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = item.DateOfBirth.Date;
        command.Parameters.Add("@Gender", SqlDbType.NVarChar, 20).Value = item.Gender;
        command.Parameters.Add("@PhoneNumber", SqlDbType.VarChar, 20).Value = item.PhoneNumber;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = (object?)item.Email ?? DBNull.Value;
        command.Parameters.Add("@DepartmentId", SqlDbType.VarChar, 25).Value = (object?)item.DepartmentId ?? DBNull.Value;
        command.Parameters.Add("@PositionId", SqlDbType.VarChar, 25).Value = (object?)item.PositionId ?? DBNull.Value;
        command.Parameters.Add("@HireDate", SqlDbType.Date).Value = item.HireDate.Date;
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = item.IsActive;
        HrSqlParameterHelper.AddDecimal(command, "@CurrentBaseSalary", item.CurrentBaseSalary);
        command.Parameters.Add("@Degree", SqlDbType.NVarChar, 100).Value = (object?)item.Degree ?? DBNull.Value;
    }
}
