using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class CompanyAllowanceDAO(MyConnection connection_factory)
{
    public Task<List<MonthlyAttendance>> GetPeriodsAsync()=>new MonthlyAttendanceDAO(connection_factory).GetAllAsync();
    public async Task<CompanyPayrollInputs> LoadAsync(int month,int year) => new()
    {
        Employees=await new EmployeeDAO(connection_factory).GetAllAsync(),
        Attendance=await new MonthlyAttendanceDAO(connection_factory).GetAllAsync(),
        Allowances=await new PhuCapNhanVienDAO(connection_factory).DocDanhSachAsync(),
        AllowanceRules=await new SeniorityAllowanceRuleDAO(connection_factory).GetAllAsync(),
        Projects=await new CompanyPayrollDAO(connection_factory).LoadProjectsAsync(month,year)
    };

    public async Task<int> SaveNewAsync(CompanyAllowanceReport report)
    {
        using var connection=connection_factory.CreateConnection(); await connection.OpenAsync();
        using var transaction=connection.BeginTransaction(IsolationLevel.Serializable);
        var dao=new PhuCapNhanVienDAO(connection_factory);
        int inserted=0;
        try
        {
            foreach(var row in report.Rows.Where(row=>row.Allowance is not null && !row.IsSaved))
            {
                var item=row.Allowance!;
                using var check=new SqlCommand("""
                    SELECT COUNT(*) FROM dbo.PhuCapNhanVien WITH(UPDLOCK,HOLDLOCK)
                    WHERE Employee_ID=@Employee AND AllowanceRule_ID=@Rule
                    AND ((Project_ID IS NULL AND @Project IS NULL) OR Project_ID=@Project)
                    AND StartDate<=@End AND (EndDate IS NULL OR EndDate>=@Start);
                    """,connection,transaction);
                check.Parameters.Add("@Employee",SqlDbType.VarChar,25).Value=item.EmployeeId;
                check.Parameters.Add("@Rule",SqlDbType.VarChar,25).Value=item.AllowanceRuleId;
                check.Parameters.Add("@Project",SqlDbType.VarChar,25).Value=(object?)item.ProjectId??DBNull.Value;
                check.Parameters.Add("@Start",SqlDbType.Date).Value=item.StartDate;
                check.Parameters.Add("@End",SqlDbType.Date).Value=item.EndDate??new DateTime(report.Year,report.Month,DateTime.DaysInMonth(report.Year,report.Month));
                if(Convert.ToInt32(await check.ExecuteScalarAsync())>0) continue;
                await dao.InsertInTransactionAsync(item,connection,transaction);
                inserted++;
            }
            await transaction.CommitAsync(); return inserted;
        }
        catch { await transaction.RollbackAsync(); throw; }
    }
}
