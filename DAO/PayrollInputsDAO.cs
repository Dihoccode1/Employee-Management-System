using System.Data;

namespace DAO;

public sealed class PayrollInputsDAO(MyConnection connection_factory)
{
    public MyConnection ConnectionFactory => connection_factory;
    public Task<List<PenaltyRule>> GetPenaltyRulesAsync() => new PenaltyRuleDAO(connection_factory).GetAllAsync();
    public Task<PenaltyRule?> GetPenaltyRuleByIdAsync(string id) => new PenaltyRuleDAO(connection_factory).GetByCodeAsync(id);
    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<PayrollAttendanceDay>> GetAttendanceDetailsAsync(string employee_id,DateTime start_date,DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT a.Employee_ID,a.WorkDate,a.AttendanceStatus,COALESCE(s.Description,N''),a.CheckIn,a.CheckOut
            FROM dbo.ChamCongNgay a LEFT JOIN dbo.TrangThaiChamCong s ON s.AttendanceStatus_ID=a.AttendanceStatus_ID
            WHERE a.Employee_ID=@EmployeeId AND a.WorkDate>=@StartDate AND a.WorkDate<=@EndDate
            ORDER BY a.WorkDate;
            """, reader=>new PayrollAttendanceDay(reader.GetString(0),reader.GetDateTime(1),reader.GetString(2),
                reader.GetString(3),reader.GetTimeSpan(4),reader.GetTimeSpan(5)),command=>
        {
            command.Parameters.Add("@EmployeeId",SqlDbType.VarChar,25).Value=employee_id;
            command.Parameters.Add("@StartDate",SqlDbType.Date).Value=start_date.Date;
            command.Parameters.Add("@EndDate",SqlDbType.Date).Value=end_date.Date;
        });

    public Task<List<Attendance>> GetDailyAttendanceAsync(string employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT WorkDate, CheckIn, CheckOut, AttendanceStatus
            FROM dbo.ChamCongNgay
            WHERE Employee_ID = @EmployeeId AND WorkDate >= @StartDate AND WorkDate <= @EndDate
            ORDER BY WorkDate;
            """, reader => new Attendance
        {
            WorkDate = reader.GetDateTime(0),
            CheckIn = reader.GetTimeSpan(1),
            CheckOut = reader.GetTimeSpan(2),
            AttendanceStatus = reader.GetString(3)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    // Lương hiện hành được quản lý tại hồ sơ nhân viên; không cần lập hợp đồng.
    public async Task<decimal?> GetBaseSalaryAsync(string employee_id)
    {
        var salaries = await _sql.ReadAsync("""
            SELECT CurrentBaseSalary
            FROM dbo.NhanVien
            WHERE Employee_ID = @EmployeeId;
            """, reader => reader.GetDecimal(0), command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
        });

        return salaries.Count == 0 ? null : salaries[0];
    }

    public Task<List<EmployeeAllowance>> GetAllowancesAsync(string employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT a.EmployeeAllowance_ID, a.Project_ID, a.AllowanceAmount, a.Employee_ID,
                a.AllowanceRule_ID, a.StartDate, a.EndDate, a.Reason, a.PaymentStatus,
                COALESCE(r.Name,N''), COALESCE(p.Name,N'')
            FROM dbo.PhuCapNhanVien a
            LEFT JOIN dbo.QuyDinhPhuCap r ON r.AllowanceRule_ID=a.AllowanceRule_ID
            LEFT JOIN dbo.DuAn p ON p.Project_ID=a.Project_ID
            WHERE a.Employee_ID = @EmployeeId AND a.StartDate <= @EndDate
                AND (a.EndDate IS NULL OR a.EndDate >= @StartDate)
            ORDER BY a.EmployeeAllowance_ID;
            """, reader => new EmployeeAllowance
        {
            Id = reader.GetString(0),
            ProjectId = reader.IsDBNull(1) ? null : reader.GetString(1),
            AllowanceAmount = reader.GetDecimal(2), EmployeeId = reader.GetString(3),
            AllowanceRuleId = reader.GetString(4), StartDate = reader.GetDateTime(5),
            EndDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            Reason = reader.GetString(7), PaymentStatus = reader.GetString(8),
            RuleName = reader.GetString(9), ProjectName = reader.GetString(10)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    public Task<List<EmployeeReward>> GetRewardsAsync(string employee_id, DateTime start_date, DateTime end_date) =>
        _sql.ReadAsync("""
            SELECT t.Project_ID, t.RewardAmount, t.EmployeeReward_ID, t.Employee_ID,
                t.RewardRule_ID, t.RewardDate, t.Reason, t.PaymentStatus,
                COALESCE(r.Name,N''), COALESCE(p.Name,N'')
            FROM dbo.KhenThuongNhanVien t
            LEFT JOIN dbo.QuyDinhKhenThuong r ON r.RewardRule_ID=t.RewardRule_ID
            LEFT JOIN dbo.DuAn p ON p.Project_ID=t.Project_ID
            WHERE t.Employee_ID = @EmployeeId AND t.RewardDate >= @StartDate AND t.RewardDate <= @EndDate
            ORDER BY t.RewardDate, t.EmployeeReward_ID;
            """, reader => new EmployeeReward
        {
            ProjectId = reader.IsDBNull(0) ? null : reader.GetString(0),
            RewardAmount = reader.GetDecimal(1), Id = reader.GetString(2), EmployeeId = reader.GetString(3),
            RewardRuleId = reader.GetString(4), RewardDate = reader.GetDateTime(5),
            Reason = reader.GetString(6), PaymentStatus = reader.GetString(7),
            RuleName = reader.GetString(8), ProjectName = reader.GetString(9)
        }, command =>
        {
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = employee_id;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start_date.Date;
            command.Parameters.Add("@EndDate", SqlDbType.Date).Value = end_date.Date;
        });

    public async Task<PayrollEmployeeProfile?> GetPayrollProfileAsync(string employee_id_input)
    {
        var items = await _sql.ReadAsync("""
            SELECT e.Employee_ID, e.FullName, e.HireDate, e.CurrentBaseSalary,
                COALESCE(e.Position_ID,''), COALESCE(p.Name,N''), COALESCE(p.AllowanceAmount,0), e.IsActive
            FROM dbo.NhanVien e LEFT JOIN dbo.ChucVu p ON p.Position_ID=e.Position_ID
            WHERE e.Employee_ID=@Id;
            """, doc => new PayrollEmployeeProfile
        {
            EmployeeId = doc.GetString(0), EmployeeName = doc.GetString(1), HireDate = doc.GetDateTime(2),
            BaseSalary = doc.GetDecimal(3), PositionId = doc.GetString(4), PositionName = doc.GetString(5),
            StandardPositionAllowance = doc.GetDecimal(6), IsActive = doc.GetBoolean(7)
        }, command => command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = employee_id_input);
        return items.SingleOrDefault();
    }

    public Task<List<LookupItem>> GetProjectsAsync() =>
        _sql.ReadAsync("SELECT Project_ID, Name FROM dbo.DuAn ORDER BY Name;",
            reader => new LookupItem { Id = reader.GetString(0), Name = reader.GetString(1) });
}
