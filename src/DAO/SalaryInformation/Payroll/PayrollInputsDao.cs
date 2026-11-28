using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.Attendance;
using DTO.SalaryInformation.EmployeeRewards;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;

namespace DAO.SalaryInformation.Payroll;

// Xử lý dữ liệu dữ liệu đầu vào để tính lương cho SalaryInformationService.cs, dùng SalarySql.cs để chạy truy vấn.
public sealed class PayrollInputsDao
{
    private readonly SalarySql _sql;

    // TƯ DUY: Nhận đối tượng tạo kết nối và khởi tạo DAO cho nhóm lương.
    public PayrollInputsDao(MyConnection connection_factory)
    {
        // Bước 1: Tạo đối tượng chạy lệnh SQL từ cấu hình được truyền vào.
        _sql = new SalarySql(connection_factory);
    }

    // TƯ DUY: Nhận nhân viên và kỳ, trả về các ngày chấm công thuộc kỳ.
    public Task<List<AttendanceDto>> GetDailyAttendanceAsync(int employee_id, DateTime start_date, DateTime end_date)
    {
        // Bước 1: Giới hạn câu truy vấn theo mã và khoảng ngày.
        return _sql.ReadAsync("""
                SELECT WorkDate, CheckIn, CheckOut, AttendanceStatus
                FROM dbo.Attendance
                WHERE EmployeeId = @EmployeeId AND WorkDate >= @StartDate AND WorkDate <= @EndDate
                ORDER BY WorkDate;
                """, reader => new AttendanceDto
            {
                WorkDate = reader.GetDateTime(0),
                CheckIn = reader.GetTimeSpan(1),
                CheckOut = reader.GetTimeSpan(2),
                AttendanceStatus = reader.GetString(3)
            }, command =>
            {
                command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
                command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
                command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
            });
    }

    // TƯ DUY: Nhận nhân viên và kỳ, trả về lương hợp đồng hoặc giá trị rỗng.
    public async Task<decimal?> GetBaseSalaryAsync(int employee_id, DateTime start_date, DateTime end_date)
    {
        // Bước 1: Đọc hợp đồng có hiệu lực theo thứ tự chọn của kỳ lương.
        var salaries = await _sql.ReadAsync("""
            SELECT TOP (1) BaseSalary
            FROM dbo.Contracts
            WHERE EmployeeId = @EmployeeId AND StartDate <= @EndDate
                AND (EndDate IS NULL OR EndDate >= @StartDate)
            ORDER BY StartDate DESC, Id DESC;
            """, reader => reader.GetDecimal(0), command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

        return salaries.Count == 0 ? null : salaries[0];
    }

    // TƯ DUY: Nhận nhân viên và kỳ lương, trả về các khoản phát sinh áp dụng cho kỳ.
    public Task<List<EmployeeSeniorityAllowanceDto>> GetAllowancesAsync(int employee_id, DateTime start_date, DateTime end_date)
    {
        // Bước 1: Giới hạn theo mã nhân viên và khoảng ngày truyền vào.
        return _sql.ReadAsync("""
                SELECT Id, ProjectId, AllowanceAmount
                FROM dbo.EmployeeSeniorityAllowances
                WHERE EmployeeId = @EmployeeId AND StartDate <= @EndDate
                    AND (EndDate IS NULL OR EndDate >= @StartDate)
                ORDER BY Id;
                """, reader => new EmployeeSeniorityAllowanceDto
            {
                Id = reader.GetInt32(0),
                ProjectId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                AllowanceAmount = reader.GetDecimal(2)
            }, command =>
            {
                command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
                command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
                command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
            });
    }

    // TƯ DUY: Nhận nhân viên và kỳ lương, trả về các khoản phát sinh áp dụng cho kỳ.
    public Task<List<EmployeeRewardDto>> GetRewardsAsync(int employee_id, DateTime start_date, DateTime end_date)
    {
        // Bước 1: Giới hạn theo mã nhân viên và khoảng ngày truyền vào.
        return _sql.ReadAsync("""
                SELECT ProjectId, RewardAmount
                FROM dbo.EmployeeRewards
                WHERE EmployeeId = @EmployeeId AND RewardDate >= @StartDate AND RewardDate <= @EndDate;
                """, reader => new EmployeeRewardDto
            {
                ProjectId = reader.IsDBNull(0) ? null : reader.GetInt32(0),
                RewardAmount = reader.GetDecimal(1)
            }, command =>
            {
                command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employee_id;
                command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
                command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
            });
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<DTO.ProjectManagement.LookupDto>> GetProjectsAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return _sql.ReadAsync("SELECT Id, Name FROM dbo.Projects ORDER BY Name;",
                reader => new DTO.ProjectManagement.LookupDto { Id = reader.GetInt32(0), Name = reader.GetString(1) });
    }
}
