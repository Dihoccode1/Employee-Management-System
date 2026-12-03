using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO phụ cấp nhân viên: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/bo_doc/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class EmployeeAllowanceDAO
{
    private readonly MyConnection connection;
    private readonly SalarySql shared_sql;

    public EmployeeAllowanceDAO(MyConnection connection)
    {
        this.connection = connection;
        shared_sql = new SalarySql(connection);
    }

    private const string SelectSql = """
        SELECT s.EmployeeAllowance_ID, s.Employee_ID, s.AllowanceRule_ID, s.Project_ID,
               s.AllowanceAmount, s.StartDate, s.EndDate, s.Reason,
               s.PaymentStatus, e.Employee_ID + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.EmployeeSeniorityAllowances AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        JOIN dbo.SeniorityAllowanceRules AS r ON r.AllowanceRule_ID = s.AllowanceRule_ID
        LEFT JOIN dbo.Projects AS p ON p.Project_ID = s.Project_ID
        ORDER BY s.EmployeeAllowance_ID DESC;
        """;

    private const string InsertSql = """
        INSERT dbo.EmployeeSeniorityAllowances (Employee_ID, AllowanceRule_ID, Project_ID, AllowanceAmount,
            StartDate, EndDate, Reason, PaymentStatus)
        OUTPUT INSERTED.EmployeeAllowance_ID
        VALUES (@EmployeeId, @AllowanceRuleId, @ProjectId, @AllowanceAmount,
            @StartDate, @EndDate, @Reason, @PaymentStatus);
        """;

    private const string UpdateSql = """
        UPDATE dbo.EmployeeSeniorityAllowances
        SET Employee_ID = @EmployeeId, AllowanceRule_ID = @AllowanceRuleId, Project_ID = @ProjectId,
            AllowanceAmount = @AllowanceAmount, StartDate = @StartDate, EndDate = @EndDate,
            Reason = @Reason, PaymentStatus = @PaymentStatus
        OUTPUT INSERTED.EmployeeAllowance_ID
        WHERE EmployeeAllowance_ID = @Id;
        """;

    // Bản đọc đơn giản cho DocDanhSach() của BUS, giống doc_dssv() trong mẫu.
    public List<EmployeeAllowance> LoadItems()
    {
        List<EmployeeAllowance> list = new List<EmployeeAllowance>();
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(SelectSql, connection);
        using SqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
            list.Add(ReadItem(reader));
        return list;
    }

    // Đọc danh sách: mở kết nối, chạy SELECT, duyệt từng dòng rồi trả danh sách về BUS.
    public async Task<List<EmployeeAllowance>> LoadItemsAsync()
    {
        List<EmployeeAllowance> list = new List<EmployeeAllowance>();
        using SqlConnection connection = this.connection.CreateConnection();
        await connection.OpenAsync();
        using SqlCommand command = new SqlCommand(SelectSql, connection);
        using SqlDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            EmployeeAllowance allowance_item = ReadItem(reader);
            list.Add(allowance_item);
        }
        return list;
    }

    // Xem mã PCNV kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> GetNextIdPreviewAsync()
    {
        return shared_sql.GetNextIdPreviewAsync("dbo.EmployeeSeniorityAllowances_KeySequence", "PCNV");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public string Add(EmployeeAllowance allowance_item)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(InsertSql, connection);
        AddParameters(command, allowance_item);
        return ExecuteSaveCommand(command);
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public string Edit(EmployeeAllowance allowance_item)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(UpdateSql, connection);
        AddParameters(command, allowance_item);
        return ExecuteSaveCommand(command);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public void Delete(string id)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand("DELETE FROM dbo.EmployeeSeniorityAllowances WHERE EmployeeAllowance_ID = @Id;", connection);
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        ExecuteDeleteCommand(command);
    }

    // OUTPUT INSERTED trả về mã của bản ghi vừa thêm/sửa; không có mã nghĩa là không cập nhật được.
    private static string ExecuteSaveCommand(SqlCommand command)
    {
        try
        {
            object? result = command.ExecuteScalar();
            if (result is string)
                return (string)result;
            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException error)
        {
            throw SqlParameterHelper.CreateWriteException(error);
        }
    }

    // ExecuteNonQuery trả số dòng bị xóa; lỗi 547 là còn dữ liệu liên quan qua khóa ngoại.
    private static void ExecuteDeleteCommand(SqlCommand command)
    {
        try
        {
            int row_count = command.ExecuteNonQuery();
            if (row_count == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException error)
        {
            if (error.Number == 547)
                throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", error);
            throw;
        }
    }

    // Gán các cột của một dòng SELECT vào model, đúng thứ tự cột trong CauLenhDoc.
    private static EmployeeAllowance ReadItem(SqlDataReader reader)
    {
        return new EmployeeAllowance
        {
            Id = reader.GetString(0),
            EmployeeId = reader.GetString(1),
            AllowanceRuleId = reader.GetString(2),
            ProjectId = reader.IsDBNull(3) ? null : reader.GetString(3),
            AllowanceAmount = reader.GetDecimal(4),
            StartDate = reader.GetDateTime(5),
            EndDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            Reason = reader.GetString(7),
            PaymentStatus = reader.GetString(8),
            EmployeeName = reader.GetString(9),
            RuleName = reader.GetString(10),
            ProjectName = reader.GetString(11)
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.GiaTri biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
    private static void AddParameters(SqlCommand command, EmployeeAllowance allowance_item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = allowance_item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = allowance_item.EmployeeId;
        command.Parameters.Add("@AllowanceRuleId", SqlDbType.VarChar, 25).Value = allowance_item.AllowanceRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = (object?)allowance_item.ProjectId ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(command, "@AllowanceAmount", allowance_item.AllowanceAmount, 18);
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = allowance_item.StartDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)allowance_item.EndDate?.Date ?? DBNull.Value;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = allowance_item.Reason;
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = allowance_item.PaymentStatus;
    }
}
