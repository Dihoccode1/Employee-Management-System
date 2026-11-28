using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.EmployeeSeniorityAllowances;

// Xử lý dữ liệu phụ cấp của nhân viên cho SalaryInformationService.cs, dùng SalarySql.cs để chạy truy vấn.
public sealed class EmployeeSeniorityAllowanceDao
{
    private readonly SalarySql _sql;

    // TƯ DUY: Nhận đối tượng tạo kết nối và khởi tạo DAO cho nhóm lương.
    public EmployeeSeniorityAllowanceDao(MyConnection connection_factory)
    {
        // Bước 1: Tạo đối tượng chạy lệnh SQL từ cấu hình được truyền vào.
        _sql = new SalarySql(connection_factory);
    }

    // TƯ DUY: Trả về danh sách phụ cấp thâm niên của nhân viên đã lưu.
    public Task<List<EmployeeSeniorityAllowanceDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _sql.ReadAsync(
            """
            SELECT s.Id, s.EmployeeId, s.AllowanceRuleId, s.ProjectId,
                   s.AllowanceAmount, s.StartDate, s.EndDate, s.Reason,
                   s.PaymentStatus, e.EmployeeCode + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
            FROM dbo.EmployeeSeniorityAllowances AS s
            JOIN dbo.Employees AS e ON e.Id = s.EmployeeId
            JOIN dbo.SeniorityAllowanceRules AS r ON r.Id = s.AllowanceRuleId
            LEFT JOIN dbo.Projects AS p ON p.Id = s.ProjectId
            ORDER BY s.Id DESC;
            """, ReadItem);
    }

    // TƯ DUY: Nhận dữ liệu phụ cấp thâm niên của nhân viên, trả về kết quả lưu hoặc báo lỗi.
    public Task<int> SaveAsync(EmployeeSeniorityAllowanceDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return _sql.SaveAsync(
            item.Id == 0
                ? """
                INSERT dbo.EmployeeSeniorityAllowances (EmployeeId, AllowanceRuleId, ProjectId, AllowanceAmount,
                    StartDate, EndDate, Reason, PaymentStatus)
                OUTPUT INSERTED.Id
                VALUES (@EmployeeId, @AllowanceRuleId, @ProjectId, @AllowanceAmount,
                    @StartDate, @EndDate, @Reason, @PaymentStatus);
                """
                : """
                UPDATE dbo.EmployeeSeniorityAllowances
                SET EmployeeId = @EmployeeId, AllowanceRuleId = @AllowanceRuleId, ProjectId = @ProjectId,
                    AllowanceAmount = @AllowanceAmount, StartDate = @StartDate, EndDate = @EndDate,
                    Reason = @Reason, PaymentStatus = @PaymentStatus
                OUTPUT INSERTED.Id
                WHERE Id = @Id;
                """,
            command => AddParameters(command, item));
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa phụ cấp thâm niên của nhân viên.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _sql.DeleteAsync("DELETE dbo.EmployeeSeniorityAllowances WHERE Id = @Id;", id);
    }

    // TƯ DUY: Nhận dòng truy vấn hiện tại và trả về một hồ sơ phụ cấp thâm niên của nhân viên.
    private static EmployeeSeniorityAllowanceDto ReadItem(SqlDataReader reader)
    {
        // Bước 1: Đọc từng cột với kiểu và giá trị mặc định phù hợp.
        return new()
        {
            Id = reader.GetInt32(0),
            EmployeeId = reader.GetInt32(1),
            AllowanceRuleId = reader.GetInt32(2),
            ProjectId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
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

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, EmployeeSeniorityAllowanceDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@AllowanceRuleId", SqlDbType.Int).Value = item.AllowanceRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.Int).Value = (object?)item.ProjectId ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount, 18);
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = item.StartDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)item.EndDate?.Date ?? DBNull.Value;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = item.Reason;
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = item.PaymentStatus;
    }
}
