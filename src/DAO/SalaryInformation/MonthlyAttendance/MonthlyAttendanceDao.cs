using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.MonthlyAttendance;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.MonthlyAttendance;

// Xử lý dữ liệu tổng hợp chấm công theo tháng cho SalaryInformationService.cs, dùng SalarySql.cs để chạy truy vấn.
public sealed class MonthlyAttendanceDao
{
    private readonly SalarySql _sql;

    // TƯ DUY: Nhận đối tượng tạo kết nối và khởi tạo DAO cho nhóm lương.
    public MonthlyAttendanceDao(MyConnection connection_factory)
    {
        // Bước 1: Tạo đối tượng chạy lệnh SQL từ cấu hình được truyền vào.
        _sql = new SalarySql(connection_factory);
    }

    private const string SelectSql = """
        SELECT s.Id, s.EmployeeId, s.[Month], s.[Year],
               s.StandardWorkDays, s.ActualWorkDays, s.PaidLeaveDays, s.UnpaidLeaveDays,
               s.ApprovedLeaveDays, s.UnapprovedLeaveDays, s.OvertimeHours, s.PayrollWorkDays,
               e.EmployeeCode + N' - ' + e.FullName AS EmployeeName
        FROM dbo.MonthlyAttendance AS s
        JOIN dbo.Employees AS e ON e.Id = s.EmployeeId
        """;

    // TƯ DUY: Trả về danh sách chấm công theo tháng đã lưu.
    public Task<List<MonthlyAttendanceDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _sql.ReadAsync(SelectSql + " ORDER BY s.Id DESC;", ReadItem);
    }

    // TƯ DUY: Nhận mã và trả về chấm công theo tháng tương ứng hoặc giá trị rỗng.
    public async Task<MonthlyAttendanceDto?> GetByIdAsync(int id)
    {
        // Bước 1: Dùng mã đã truyền để xác định bản ghi cần lấy.
        var items = await _sql.ReadAsync(SelectSql + " WHERE s.Id = @Id;", ReadItem,
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);
        return items.SingleOrDefault();
    }

    // TƯ DUY: Nhận dữ liệu chấm công theo tháng, trả về kết quả lưu hoặc báo lỗi.
    public Task<int> SaveAsync(MonthlyAttendanceDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return _sql.SaveAsync(
            item.Id == 0
                ? """
                INSERT dbo.MonthlyAttendance (EmployeeId, [Month], [Year], StandardWorkDays,
                    ActualWorkDays, PaidLeaveDays, UnpaidLeaveDays, ApprovedLeaveDays,
                    UnapprovedLeaveDays, OvertimeHours, PayrollWorkDays)
                OUTPUT INSERTED.Id
                VALUES (@EmployeeId, @Month, @Year, @StandardWorkDays,
                    @ActualWorkDays, @PaidLeaveDays, @UnpaidLeaveDays, @ApprovedLeaveDays,
                    @UnapprovedLeaveDays, @OvertimeHours, @PayrollWorkDays);
                """
                : """
                UPDATE dbo.MonthlyAttendance
                SET EmployeeId = @EmployeeId, [Month] = @Month, [Year] = @Year,
                    StandardWorkDays = @StandardWorkDays, ActualWorkDays = @ActualWorkDays, PaidLeaveDays = @PaidLeaveDays,
                    UnpaidLeaveDays = @UnpaidLeaveDays, ApprovedLeaveDays = @ApprovedLeaveDays, UnapprovedLeaveDays = @UnapprovedLeaveDays,
                    OvertimeHours = @OvertimeHours, PayrollWorkDays = @PayrollWorkDays
                OUTPUT INSERTED.Id
                WHERE Id = @Id;
                """,
            command => AddParameters(command, item));
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chấm công theo tháng.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _sql.DeleteAsync("DELETE dbo.MonthlyAttendance WHERE Id = @Id;", id);
    }

    // TƯ DUY: Nhận dòng truy vấn hiện tại và trả về một hồ sơ chấm công theo tháng.
    private static MonthlyAttendanceDto ReadItem(SqlDataReader reader)
    {
        // Bước 1: Đọc từng cột với kiểu và giá trị mặc định phù hợp.
        return new()
        {
            Id = reader.GetInt32(0),
            EmployeeId = reader.GetInt32(1),
            Month = reader.GetInt32(2),
            Year = reader.GetInt32(3),
            StandardWorkDays = reader.GetDecimal(4),
            ActualWorkDays = reader.GetDecimal(5),
            PaidLeaveDays = reader.GetDecimal(6),
            UnpaidLeaveDays = reader.GetDecimal(7),
            ApprovedLeaveDays = reader.GetDecimal(8),
            UnapprovedLeaveDays = reader.GetDecimal(9),
            OvertimeHours = reader.GetDecimal(10),
            PayrollWorkDays = reader.GetDecimal(11),
            EmployeeName = reader.GetString(12)
        };
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, MonthlyAttendanceDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@Month", SqlDbType.Int).Value = item.Month;
        command.Parameters.Add("@Year", SqlDbType.Int).Value = item.Year;
        SqlParameterHelper.AddDecimal(command, "@StandardWorkDays", item.StandardWorkDays, 5);
        SqlParameterHelper.AddDecimal(command, "@ActualWorkDays", item.ActualWorkDays, 5);
        SqlParameterHelper.AddDecimal(command, "@PaidLeaveDays", item.PaidLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@UnpaidLeaveDays", item.UnpaidLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@ApprovedLeaveDays", item.ApprovedLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@UnapprovedLeaveDays", item.UnapprovedLeaveDays, 5);
        SqlParameterHelper.AddDecimal(command, "@OvertimeHours", item.OvertimeHours, 7);
        SqlParameterHelper.AddDecimal(command, "@PayrollWorkDays", item.PayrollWorkDays, 5);
    }
}
