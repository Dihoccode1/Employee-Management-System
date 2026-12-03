using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO bảng lương: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/bo_doc/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class PayrollDAO
{
    private readonly MyConnection connection;
    private readonly SalarySql shared_sql;

    public PayrollDAO(MyConnection connection)
    {
        this.connection = connection;
        shared_sql = new SalarySql(connection);
    }

    private const string SelectSql = """
        SELECT s.Payroll_ID, s.Employee_ID, s.EmployeeAllowance_ID, s.MonthlyAttendance_ID,
               s.SalaryMonth, s.SalaryYear, s.SalaryQuarter, s.WorkDays,
               s.HolidayBonus, s.ProjectBonus, s.PositionAllowance, s.SeniorityAllowance,
               s.ProjectAllowance, s.Penalty, s.BaseSalary, s.NetSalary,
               s.Status, e.Employee_ID + N' - ' + e.FullName AS EmployeeName,
               COALESCE(s.PenaltyReason,N''), COALESCE(s.PositionAllowanceReason,N''), s.SourceDetailsJson,
               s.PenaltyRule_ID, r.Name, r.Description, r.PenaltyAmount, r.EffectiveDate
        FROM dbo.Payroll AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        LEFT JOIN dbo.PenaltyRules AS r ON r.PenaltyRule_ID = s.PenaltyRule_ID
        ORDER BY s.Payroll_ID DESC;
        """;

    private const string InsertSql = """
        INSERT dbo.Payroll (Employee_ID, EmployeeAllowance_ID, MonthlyAttendance_ID, SalaryMonth,
            SalaryYear, SalaryQuarter, WorkDays, HolidayBonus,
            ProjectBonus, PositionAllowance, SeniorityAllowance, ProjectAllowance,
            Penalty, BaseSalary, NetSalary, Status, PenaltyReason, PositionAllowanceReason, SourceDetailsJson, PenaltyRule_ID)
        OUTPUT INSERTED.Payroll_ID
        VALUES (@EmployeeId, @AllowanceId, @MonthlyAttendanceId, @SalaryMonth,
            @SalaryYear, @SalaryQuarter, @WorkDays, @HolidayBonus,
            @ProjectBonus, @PositionAllowance, @SeniorityAllowance, @ProjectAllowance,
            @Penalty, @BaseSalary, @NetSalary, @Status, @PenaltyReason, @PositionAllowanceReason, @SourceDetailsJson, @PenaltyRuleId);
        """;

    private const string UpdateSql = """
        UPDATE dbo.Payroll
        SET Employee_ID = @EmployeeId, EmployeeAllowance_ID = @AllowanceId, MonthlyAttendance_ID = @MonthlyAttendanceId,
            SalaryMonth = @SalaryMonth, SalaryYear = @SalaryYear, SalaryQuarter = @SalaryQuarter,
            WorkDays = @WorkDays, HolidayBonus = @HolidayBonus, ProjectBonus = @ProjectBonus,
            PositionAllowance = @PositionAllowance, SeniorityAllowance = @SeniorityAllowance, ProjectAllowance = @ProjectAllowance,
            Penalty = @Penalty, BaseSalary = @BaseSalary, NetSalary = @NetSalary,
            Status = @Status, PenaltyReason=@PenaltyReason, PositionAllowanceReason=@PositionAllowanceReason,
            SourceDetailsJson=@SourceDetailsJson, PenaltyRule_ID=@PenaltyRuleId
        OUTPUT INSERTED.Payroll_ID
        WHERE Payroll_ID = @Id;
        """;

    // Bản đọc đơn giản cho DocDanhSach() trong BUS, giống doc_dssv() của mẫu.
    public List<Payroll> LoadItems()
    {
        List<Payroll> list = new List<Payroll>();
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(SelectSql, connection);
        using SqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
            list.Add(ReadItem(reader));
        return list;
    }

    // Đọc bất đồng bộ cho các màn hình và báo cáo hiện có.
    public async Task<List<Payroll>> LoadItemsAsync()
    {
        List<Payroll> list = new List<Payroll>();
        using SqlConnection connection = this.connection.CreateConnection();
        await connection.OpenAsync();
        using SqlCommand command = new SqlCommand(SelectSql, connection);
        using SqlDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Payroll payroll_record = ReadItem(reader);
            list.Add(payroll_record);
        }
        return list;
    }

    // Xem mã BL kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> GetNextIdPreviewAsync()
    {
        return shared_sql.GetNextIdPreviewAsync("dbo.Payroll_KeySequence", "BL");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public string Add(Payroll payroll_record)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(InsertSql, connection);
        AddParameters(command, payroll_record);
        return ExecuteSaveCommand(command);
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public string Edit(Payroll payroll_record)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(UpdateSql, connection);
        AddParameters(command, payroll_record);
        return ExecuteSaveCommand(command);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public void Delete(string id)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand("DELETE FROM dbo.Payroll WHERE Payroll_ID = @Id;", connection);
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
    private static Payroll ReadItem(SqlDataReader reader)
    {
        return new Payroll
        {
            Id = reader.GetString(0),
            EmployeeId = reader.GetString(1),
            AllowanceId = reader.IsDBNull(2) ? null : reader.GetString(2),
            MonthlyAttendanceId = reader.GetString(3),
            SalaryMonth = reader.GetInt32(4),
            SalaryYear = reader.GetInt32(5),
            SalaryQuarter = reader.GetInt32(6),
            WorkDays = reader.GetDecimal(7),
            HolidayBonus = reader.GetDecimal(8),
            ProjectBonus = reader.GetDecimal(9),
            PositionAllowance = reader.GetDecimal(10),
            SeniorityAllowance = reader.GetDecimal(11),
            ProjectAllowance = reader.GetDecimal(12),
            Penalty = reader.GetDecimal(13),
            BaseSalary = reader.GetDecimal(14),
            NetSalary = reader.GetDecimal(15),
            Status = reader.GetString(16),
            EmployeeName = reader.GetString(17), PenaltyReason = reader.GetString(18),
            PositionAllowanceReason = reader.GetString(19),
            SourceDetails = reader.IsDBNull(20) ? null : PayrollSourceSerializer.Deserialize(reader.GetString(20)),
            PenaltyRuleId = reader.IsDBNull(21) ? null : reader.GetString(21),
            PenaltyRule = reader.IsDBNull(21) ? null : new PenaltyRule
            {
                Id = reader.GetString(21), Name = reader.GetString(22), Description = reader.GetString(23),
                PenaltyAmount = reader.GetDecimal(24), EffectiveDate = reader.GetDateTime(25)
            }
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.GiaTri biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
    private static void AddParameters(SqlCommand command, Payroll payroll_record)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = payroll_record.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = payroll_record.EmployeeId;
        command.Parameters.Add("@AllowanceId", SqlDbType.VarChar, 25).Value = (object?)payroll_record.AllowanceId ?? DBNull.Value;
        command.Parameters.Add("@MonthlyAttendanceId", SqlDbType.VarChar, 25).Value = payroll_record.MonthlyAttendanceId;
        command.Parameters.Add("@SalaryMonth", SqlDbType.Int).Value = payroll_record.SalaryMonth;
        command.Parameters.Add("@SalaryYear", SqlDbType.Int).Value = payroll_record.SalaryYear;
        command.Parameters.Add("@SalaryQuarter", SqlDbType.Int).Value = payroll_record.SalaryQuarter;
        SqlParameterHelper.AddDecimal(command, "@WorkDays", payroll_record.WorkDays, 5);
        SqlParameterHelper.AddDecimal(command, "@HolidayBonus", payroll_record.HolidayBonus, 18);
        SqlParameterHelper.AddDecimal(command, "@ProjectBonus", payroll_record.ProjectBonus, 18);
        SqlParameterHelper.AddDecimal(command, "@PositionAllowance", payroll_record.PositionAllowance, 18);
        SqlParameterHelper.AddDecimal(command, "@SeniorityAllowance", payroll_record.SeniorityAllowance, 18);
        SqlParameterHelper.AddDecimal(command, "@ProjectAllowance", payroll_record.ProjectAllowance, 18);
        SqlParameterHelper.AddDecimal(command, "@Penalty", payroll_record.Penalty, 18);
        SqlParameterHelper.AddDecimal(command, "@BaseSalary", payroll_record.BaseSalary, 18);
        SqlParameterHelper.AddDecimal(command, "@NetSalary", payroll_record.NetSalary, 18);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = payroll_record.Status;
        command.Parameters.Add("@PenaltyReason", SqlDbType.NVarChar, 500).Value = payroll_record.PenaltyReason;
        command.Parameters.Add("@PenaltyRuleId", SqlDbType.VarChar, 25).Value = (object?)payroll_record.PenaltyRuleId ?? DBNull.Value;
        command.Parameters.Add("@PositionAllowanceReason", SqlDbType.NVarChar, 500).Value = payroll_record.PositionAllowanceReason;
        command.Parameters.Add("@SourceDetailsJson", SqlDbType.NVarChar, -1).Value = payroll_record.SourceDetails is null
            ? DBNull.Value : PayrollSourceSerializer.Serialize(payroll_record.SourceDetails);
    }
}
