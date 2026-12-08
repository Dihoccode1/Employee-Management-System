using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class CompanyPayrollDAO(MyConnection connection_factory)
{
    public Task<List<Payroll>> ReadPeriodAsync(int month,int year)=>new BangLuongDAO(connection_factory).DocTheoKyAsync(month,year);
    public async Task<int> DeletePeriodAsync(int month,int year,IReadOnlyList<Payroll> expected)
    {
        using var connection=connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var transaction=connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            using var count=new SqlCommand("SELECT COUNT(*) FROM dbo.BangLuong WITH(UPDLOCK,HOLDLOCK) WHERE SalaryMonth=@Month AND SalaryYear=@Year;",connection,transaction);
            count.Parameters.Add("@Month",SqlDbType.Int).Value=month;
            count.Parameters.Add("@Year",SqlDbType.Int).Value=year;
            if(Convert.ToInt32(await count.ExecuteScalarAsync())!=expected.Count)
                throw new InvalidOperationException("Số bảng lương trong kỳ đã thay đổi. Hãy mở lại bảng trước khi xác nhận xóa.");
            using var check=new SqlCommand("""
                SELECT COUNT(*) FROM dbo.BangLuong p JOIN OPENJSON(@Records) WITH(
                    Id varchar(25),EmployeeId varchar(25),MonthlyAttendanceId varchar(25),
                    WorkDays decimal(5,2),BaseSalary decimal(18,2),HolidayBonus decimal(18,2),ProjectBonus decimal(18,2),
                    PositionAllowance decimal(18,2),SeniorityAllowance decimal(18,2),ProjectAllowance decimal(18,2),
                    Penalty decimal(18,2),NetSalary decimal(18,2),Status nvarchar(50)) c ON c.Id=p.Payroll_ID
                WHERE p.SalaryMonth=@Month AND p.SalaryYear=@Year AND p.Employee_ID=c.EmployeeId
                    AND p.MonthlyAttendance_ID=c.MonthlyAttendanceId AND p.WorkDays=c.WorkDays AND p.BaseSalary=c.BaseSalary
                    AND p.HolidayBonus=c.HolidayBonus AND p.ProjectBonus=c.ProjectBonus AND p.PositionAllowance=c.PositionAllowance
                    AND p.SeniorityAllowance=c.SeniorityAllowance AND p.ProjectAllowance=c.ProjectAllowance
                    AND p.Penalty=c.Penalty AND p.NetSalary=c.NetSalary AND p.Status=c.Status;
                """,connection,transaction);
            check.Parameters.Add("@Month",SqlDbType.Int).Value=month;
            check.Parameters.Add("@Year",SqlDbType.Int).Value=year;
            check.Parameters.Add("@Records",SqlDbType.NVarChar,-1).Value=System.Text.Json.JsonSerializer.Serialize(expected.Select(p=>new
            {p.Id,p.EmployeeId,p.MonthlyAttendanceId,p.WorkDays,p.BaseSalary,p.HolidayBonus,p.ProjectBonus,
                p.PositionAllowance,p.SeniorityAllowance,p.ProjectAllowance,p.Penalty,p.NetSalary,p.Status}));
            if(Convert.ToInt32(await check.ExecuteScalarAsync())!=expected.Count)
                throw new InvalidOperationException("Thông tin bảng lương đã thay đổi. Hãy mở lại bảng trước khi xác nhận xóa.");
            using var delete=new SqlCommand("DELETE FROM dbo.BangLuong WHERE SalaryMonth=@Month AND SalaryYear=@Year;",connection,transaction);
            delete.Parameters.Add("@Month",SqlDbType.Int).Value=month;
            delete.Parameters.Add("@Year",SqlDbType.Int).Value=year;
            int deleted=await delete.ExecuteNonQueryAsync();
            if(deleted!=expected.Count)throw new InvalidOperationException("Số lượng bảng lương thay đổi trong lúc xóa. Chưa xóa dữ liệu; hãy tải lại.");
            await transaction.CommitAsync();
            return deleted;
        }
        catch(SqlException error)
        {
            await transaction.RollbackAsync();
            throw SqlParameterHelper.CreateWriteException(error);
        }
        catch {await transaction.RollbackAsync();throw;}
    }

    public async Task<CompanyPayrollInputs> LoadSavedAsync(int month,int year) => new()
    {
        Employees=await new EmployeeDAO(connection_factory).GetAllAsync(),
        SavedPayrolls=await new BangLuongDAO(connection_factory).DocTheoKyAsync(month,year),
        Projects=await LoadProjectsAsync(month,year)
    };
    public async Task<CompanyPayrollInputs> LoadAnnualAsync(int year) => new()
    {
        Employees=await new EmployeeDAO(connection_factory).GetAllAsync(),
        SavedPayrolls=await new BangLuongDAO(connection_factory).DocDanhSachAsync(),
        Projects=await LoadProjectsAsync(0,year)
    };
    public async Task<CompanyPayrollInputs> LoadAsync(int month, int year)
    {
        // Mỗi nhóm dữ liệu chỉ đọc một lần, không truy vấn riêng hàng trăm nhân viên.
        return new CompanyPayrollInputs
        {
            Employees = await new EmployeeDAO(connection_factory).GetAllAsync(),
            Positions = await new PositionDAO(connection_factory).GetAllAsync(),
            Attendance = await new MonthlyAttendanceDAO(connection_factory).GetAllAsync(),
            SavedPayrolls = await new BangLuongDAO(connection_factory).DocDanhSachAsync(),
            Allowances = await new PhuCapNhanVienDAO(connection_factory).DocDanhSachAsync(),
            Rewards = await new KhenThuongNhanVienDAO(connection_factory).DocDanhSachAsync(),
            AllowanceRules = await new SeniorityAllowanceRuleDAO(connection_factory).GetAllAsync(),
            RewardRules = await new RewardRuleDAO(connection_factory).GetAllAsync(),
            Projects = await LoadProjectsAsync(month, year),
            NextPayrollId = await new BangLuongDAO(connection_factory).XemMaKeTiepAsync()
        };
    }

    internal Task<List<EmployeeProjectPeriod>> LoadProjectsAsync(int month, int year) => new SalarySql(connection_factory).ReadAsync("""
        WITH Members AS (
            SELECT Employee_ID,Project_ID,JoinedDate FROM dbo.ThanhVienDuAn WHERE JoinedDate<=@End
            UNION ALL
            SELECT a.Employee_ID,d.Project_ID,a.StartDate FROM dbo.PhanCong a
            JOIN dbo.CongViec t ON t.Task_ID=a.Task_ID
            JOIN dbo.ChiTietDuAn d ON d.ProjectDetail_ID=t.ProjectDetail_ID
            WHERE a.StartDate<=@End AND COALESCE(a.CompletedDate,a.Deadline)>=@Start
            UNION ALL
            SELECT Manager_ID,Project_ID,StartDate FROM dbo.DuAn WHERE StartDate<=@End
        )
        SELECT m.Employee_ID,p.Project_ID,p.Name,MIN(m.JoinedDate),p.StartDate,p.EndDate,p.Status
        FROM Members m JOIN dbo.DuAn p ON p.Project_ID=m.Project_ID
        WHERE p.StartDate<=@End AND (p.EndDate IS NULL OR p.EndDate>=@Start)
        GROUP BY m.Employee_ID,p.Project_ID,p.Name,p.StartDate,p.EndDate,p.Status;
        """, reader => new EmployeeProjectPeriod(reader.GetString(0),reader.GetString(1),reader.GetString(2),
            reader.GetDateTime(3),reader.GetDateTime(4),reader.IsDBNull(5)?null:reader.GetDateTime(5),reader.GetString(6)), command =>
        {
            command.Parameters.Add("@Start",SqlDbType.Date).Value=new DateTime(year,month==0?1:month,1);
            command.Parameters.Add("@End",SqlDbType.Date).Value=month==0?new DateTime(year,12,31):new DateTime(year,month,DateTime.DaysInMonth(year,month));
        });

    // Tất cả bảng lương mới và khoản tự xét cùng commit hoặc cùng rollback; không sửa kỳ đã lưu.
    public async Task<int> SaveNewAsync(CompanyPayrollReport report)
    {
        using var connection=connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var transaction=connection.BeginTransaction(IsolationLevel.Serializable);
        var payroll_dao=new BangLuongDAO(connection_factory);
        var allowance_dao=new PhuCapNhanVienDAO(connection_factory);
        var reward_dao=new KhenThuongNhanVienDAO(connection_factory);
        int inserted=0;
        try
        {
            using var check=new SqlCommand("SELECT Employee_ID FROM dbo.BangLuong WITH(UPDLOCK,HOLDLOCK) WHERE SalaryMonth=@Month AND SalaryYear=@Year;",connection,transaction);
            check.Parameters.Add("@Month",SqlDbType.Int).Value=report.Month;
            check.Parameters.Add("@Year",SqlDbType.Int).Value=report.Year;
            var existing=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using(var reader=await check.ExecuteReaderAsync())
                while(await reader.ReadAsync()) existing.Add(reader.GetString(0));
            foreach(var row in report.Rows.Where(row=>row.Payroll is not null && !row.IsSaved))
            {
                if(!existing.Add(row.EmployeeId)) continue;
                var item=row.Payroll!;
                foreach(var allowance in row.NewAllowances)
                    allowance.Id=await allowance_dao.InsertInTransactionAsync(allowance,connection,transaction);
                foreach(var reward in row.NewRewards)
                    reward.Id=await reward_dao.InsertInTransactionAsync(reward,connection,transaction);
                var allowances=item.SourceDetails!.Allowance;
                item=item with { AllowanceId=allowances.Count==1?allowances[0].Id:null };
                await payroll_dao.InsertInTransactionAsync(item,connection,transaction);
                inserted++;
            }
            await transaction.CommitAsync();
            return inserted;
        }
        catch(SqlException error)
        {
            await transaction.RollbackAsync();
            throw SqlParameterHelper.CreateWriteException(error);
        }
        catch { await transaction.RollbackAsync(); throw; }
    }
}
