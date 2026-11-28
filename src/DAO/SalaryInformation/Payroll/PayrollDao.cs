using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.Payroll;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.Payroll;

// Xử lý dữ liệu bảng lương cho SalaryInformationService.cs, dùng SalarySql.cs để chạy truy vấn.
public sealed class PayrollDao
{
    private readonly SalarySql _sql;

    // TƯ DUY: Nhận đối tượng tạo kết nối và khởi tạo DAO cho nhóm lương.
    public PayrollDao(MyConnection connection_factory)
    {
        // Bước 1: Tạo đối tượng chạy lệnh SQL từ cấu hình được truyền vào.
        _sql = new SalarySql(connection_factory);
    }

    // TƯ DUY: Trả về danh sách bảng lương đã lưu.
    public Task<List<PayrollDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _sql.ReadAsync(
            """
            SELECT s.Id, s.EmployeeId, s.AllowanceId, s.MonthlyAttendanceId,
                   s.SalaryMonth, s.SalaryYear, s.SalaryQuarter, s.WorkDays,
                   s.HolidayBonus, s.ProjectBonus, s.PositionAllowance, s.SeniorityAllowance,
                   s.ProjectAllowance, s.Penalty, s.BaseSalary, s.NetSalary,
                   s.Status, e.EmployeeCode + N' - ' + e.FullName AS EmployeeName
            FROM dbo.Payroll AS s
            JOIN dbo.Employees AS e ON e.Id = s.EmployeeId
            ORDER BY s.Id DESC;
            """, ReadItem);
    }

    // TƯ DUY: Nhận dữ liệu bảng lương, trả về kết quả lưu hoặc báo lỗi.
    public Task<int> SaveAsync(PayrollDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return _sql.SaveAsync(
            item.Id == 0
                ? """
                INSERT dbo.Payroll (EmployeeId, AllowanceId, MonthlyAttendanceId, SalaryMonth,
                    SalaryYear, SalaryQuarter, WorkDays, HolidayBonus,
                    ProjectBonus, PositionAllowance, SeniorityAllowance, ProjectAllowance,
                    Penalty, BaseSalary, NetSalary, Status)
                OUTPUT INSERTED.Id
                VALUES (@EmployeeId, @AllowanceId, @MonthlyAttendanceId, @SalaryMonth,
                    @SalaryYear, @SalaryQuarter, @WorkDays, @HolidayBonus,
                    @ProjectBonus, @PositionAllowance, @SeniorityAllowance, @ProjectAllowance,
                    @Penalty, @BaseSalary, @NetSalary, @Status);
                """
                : """
                UPDATE dbo.Payroll
                SET EmployeeId = @EmployeeId, AllowanceId = @AllowanceId, MonthlyAttendanceId = @MonthlyAttendanceId,
                    SalaryMonth = @SalaryMonth, SalaryYear = @SalaryYear, SalaryQuarter = @SalaryQuarter,
                    WorkDays = @WorkDays, HolidayBonus = @HolidayBonus, ProjectBonus = @ProjectBonus,
                    PositionAllowance = @PositionAllowance, SeniorityAllowance = @SeniorityAllowance, ProjectAllowance = @ProjectAllowance,
                    Penalty = @Penalty, BaseSalary = @BaseSalary, NetSalary = @NetSalary,
                    Status = @Status
                OUTPUT INSERTED.Id
                WHERE Id = @Id;
                """,
            command => AddParameters(command, item));
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bảng lương.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _sql.DeleteAsync("DELETE dbo.Payroll WHERE Id = @Id;", id);
    }

    // TƯ DUY: Nhận dòng truy vấn hiện tại và trả về một hồ sơ bảng lương.
    private static PayrollDto ReadItem(SqlDataReader reader)
    {
        // Bước 1: Đọc từng cột với kiểu và giá trị mặc định phù hợp.
        return new()
        {
            Id = reader.GetInt32(0),
            EmployeeId = reader.GetInt32(1),
            AllowanceId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
            MonthlyAttendanceId = reader.GetInt32(3),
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
            EmployeeName = reader.GetString(17)
        };
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, PayrollDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@AllowanceId", SqlDbType.Int).Value = (object?)item.AllowanceId ?? DBNull.Value;
        command.Parameters.Add("@MonthlyAttendanceId", SqlDbType.Int).Value = item.MonthlyAttendanceId;
        command.Parameters.Add("@SalaryMonth", SqlDbType.Int).Value = item.SalaryMonth;
        command.Parameters.Add("@SalaryYear", SqlDbType.Int).Value = item.SalaryYear;
        command.Parameters.Add("@SalaryQuarter", SqlDbType.Int).Value = item.SalaryQuarter;
        SqlParameterHelper.AddDecimal(command, "@WorkDays", item.WorkDays, 5);
        SqlParameterHelper.AddDecimal(command, "@HolidayBonus", item.HolidayBonus, 18);
        SqlParameterHelper.AddDecimal(command, "@ProjectBonus", item.ProjectBonus, 18);
        SqlParameterHelper.AddDecimal(command, "@PositionAllowance", item.PositionAllowance, 18);
        SqlParameterHelper.AddDecimal(command, "@SeniorityAllowance", item.SeniorityAllowance, 18);
        SqlParameterHelper.AddDecimal(command, "@ProjectAllowance", item.ProjectAllowance, 18);
        SqlParameterHelper.AddDecimal(command, "@Penalty", item.Penalty, 18);
        SqlParameterHelper.AddDecimal(command, "@BaseSalary", item.BaseSalary, 18);
        SqlParameterHelper.AddDecimal(command, "@NetSalary", item.NetSalary, 18);
        command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = item.Status;
    }
}
