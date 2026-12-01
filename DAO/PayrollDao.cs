using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class PayrollDao(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => _sql.GetNextIdPreviewAsync("dbo.Payroll_KeySequence", "BL");

    private readonly SalarySql _sql = new(connection_factory);

    public Task<List<Payroll>> GetAllAsync() => _sql.ReadAsync(
        """
        SELECT s.Payroll_ID, s.Employee_ID, s.EmployeeAllowance_ID, s.MonthlyAttendance_ID,
               s.SalaryMonth, s.SalaryYear, s.SalaryQuarter, s.WorkDays,
               s.HolidayBonus, s.ProjectBonus, s.PositionAllowance, s.SeniorityAllowance,
               s.ProjectAllowance, s.Penalty, s.BaseSalary, s.NetSalary,
               s.Status, e.Employee_ID + N' - ' + e.FullName AS EmployeeName
        FROM dbo.Payroll AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        ORDER BY s.Payroll_ID DESC;
        """, ReadItem);

    public Task<string> SaveAsync(Payroll item) => _sql.SaveAsync(
        string.IsNullOrEmpty(item.Id)
            ? """
            INSERT dbo.Payroll (Employee_ID, EmployeeAllowance_ID, MonthlyAttendance_ID, SalaryMonth,
                SalaryYear, SalaryQuarter, WorkDays, HolidayBonus,
                ProjectBonus, PositionAllowance, SeniorityAllowance, ProjectAllowance,
                Penalty, BaseSalary, NetSalary, Status)
            OUTPUT INSERTED.Payroll_ID
            VALUES (@EmployeeId, @AllowanceId, @MonthlyAttendanceId, @SalaryMonth,
                @SalaryYear, @SalaryQuarter, @WorkDays, @HolidayBonus,
                @ProjectBonus, @PositionAllowance, @SeniorityAllowance, @ProjectAllowance,
                @Penalty, @BaseSalary, @NetSalary, @Status);
            """
            : """
            UPDATE dbo.Payroll
            SET Employee_ID = @EmployeeId, EmployeeAllowance_ID = @AllowanceId, MonthlyAttendance_ID = @MonthlyAttendanceId,
                SalaryMonth = @SalaryMonth, SalaryYear = @SalaryYear, SalaryQuarter = @SalaryQuarter,
                WorkDays = @WorkDays, HolidayBonus = @HolidayBonus, ProjectBonus = @ProjectBonus,
                PositionAllowance = @PositionAllowance, SeniorityAllowance = @SeniorityAllowance, ProjectAllowance = @ProjectAllowance,
                Penalty = @Penalty, BaseSalary = @BaseSalary, NetSalary = @NetSalary,
                Status = @Status
            OUTPUT INSERTED.Payroll_ID
            WHERE Payroll_ID = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(string id) => _sql.DeleteAsync("DELETE dbo.Payroll WHERE Payroll_ID = @Id;", id);

    private static Payroll ReadItem(SqlDataReader reader) => new()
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
        EmployeeName = reader.GetString(17)
    };

    private static void AddParameters(SqlCommand command, Payroll item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = item.EmployeeId;
        command.Parameters.Add("@AllowanceId", SqlDbType.VarChar, 25).Value = (object?)item.AllowanceId ?? DBNull.Value;
        command.Parameters.Add("@MonthlyAttendanceId", SqlDbType.VarChar, 25).Value = item.MonthlyAttendanceId;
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
