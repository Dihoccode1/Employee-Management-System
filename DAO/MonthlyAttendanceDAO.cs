using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class MonthlyAttendanceDAO(MyConnection connection_factory)
{
    public Task<string> GetNextIdPreviewAsync() => _sql.GetNextIdPreviewAsync("dbo.MonthlyAttendance_KeySequence", "CCT");

    private readonly SalarySql _sql = new(connection_factory);

    private const string SelectSql = """
        SELECT s.MonthlyAttendance_ID, s.Employee_ID, s.[Month], s.[Year],
               s.StandardWorkDays, s.ActualWorkDays, s.PaidLeaveDays, s.UnpaidLeaveDays,
               s.ApprovedLeaveDays, s.UnapprovedLeaveDays, s.OvertimeHours, s.PayrollWorkDays,
               e.Employee_ID + N' - ' + e.FullName AS EmployeeName
        FROM dbo.ChamCongThang AS s
        JOIN dbo.NhanVien AS e ON e.Employee_ID = s.Employee_ID
        """;

    public Task<List<MonthlyAttendance>> GetAllAsync() =>
        _sql.ReadAsync(SelectSql + " ORDER BY s.MonthlyAttendance_ID DESC;", ReadItem);

    public async Task<bool> PeriodExistsAsync(string employee_id, int month, int year, string excluded_id)
    {
        var codes = await _sql.ReadAsync("""
            SELECT MonthlyAttendance_ID FROM dbo.ChamCongThang
            WHERE Employee_ID=@Employee AND [Month]=@Month AND [Year]=@Year AND MonthlyAttendance_ID<>@TruMa;
            """, doc => doc.GetString(0), command =>
        {
            command.Parameters.Add("@Employee",SqlDbType.VarChar,25).Value=employee_id;
            command.Parameters.Add("@Month",SqlDbType.Int).Value=month;
            command.Parameters.Add("@Year",SqlDbType.Int).Value=year;
            command.Parameters.Add("@TruMa",SqlDbType.VarChar,25).Value=excluded_id;
        });
        return codes.Count > 0;
    }

    public async Task<MonthlyAttendance?> GetByCodeAsync(string id)
    {
        var items = await _sql.ReadAsync(SelectSql + " WHERE s.MonthlyAttendance_ID = @Id;", ReadItem,
            command => command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id);
        return items.SingleOrDefault();
    }

    public Task<string> SaveAsync(MonthlyAttendance item) => _sql.SaveAsync(
        string.IsNullOrEmpty(item.Id)
            ? """
            INSERT dbo.ChamCongThang (Employee_ID, [Month], [Year], StandardWorkDays,
                ActualWorkDays, PaidLeaveDays, UnpaidLeaveDays, ApprovedLeaveDays,
                UnapprovedLeaveDays, OvertimeHours, PayrollWorkDays)
            OUTPUT INSERTED.MonthlyAttendance_ID
            VALUES (@EmployeeId, @Month, @Year, @StandardWorkDays,
                @ActualWorkDays, @PaidLeaveDays, @UnpaidLeaveDays, @ApprovedLeaveDays,
                @UnapprovedLeaveDays, @OvertimeHours, @PayrollWorkDays);
            """
            : """
            UPDATE dbo.ChamCongThang
            SET Employee_ID = @EmployeeId, [Month] = @Month, [Year] = @Year,
                StandardWorkDays = @StandardWorkDays, ActualWorkDays = @ActualWorkDays, PaidLeaveDays = @PaidLeaveDays,
                UnpaidLeaveDays = @UnpaidLeaveDays, ApprovedLeaveDays = @ApprovedLeaveDays, UnapprovedLeaveDays = @UnapprovedLeaveDays,
                OvertimeHours = @OvertimeHours, PayrollWorkDays = @PayrollWorkDays
            OUTPUT INSERTED.MonthlyAttendance_ID
            WHERE MonthlyAttendance_ID = @Id;
            """,
        command => AddParameters(command, item));

    public Task DeleteAsync(string id) => _sql.DeleteAsync("DELETE dbo.ChamCongThang WHERE MonthlyAttendance_ID = @Id;", id);

    internal static async Task UpdateInTransactionAsync(MonthlyAttendance original,MonthlyAttendance item,SqlConnection connection,SqlTransaction transaction)
    {
        using var command=new SqlCommand("""
            UPDATE dbo.ChamCongThang SET StandardWorkDays=@StandardWorkDays,ActualWorkDays=@ActualWorkDays,
                PaidLeaveDays=@PaidLeaveDays,UnpaidLeaveDays=@UnpaidLeaveDays,ApprovedLeaveDays=@ApprovedLeaveDays,
                UnapprovedLeaveDays=@UnapprovedLeaveDays,OvertimeHours=@OvertimeHours,PayrollWorkDays=@PayrollWorkDays
            WHERE MonthlyAttendance_ID=@Id AND Employee_ID=@EmployeeId AND [Month]=@Month AND [Year]=@Year
                AND ActualWorkDays=@OldActual AND PaidLeaveDays=@OldPaid AND UnpaidLeaveDays=@OldUnpaid
                AND ApprovedLeaveDays=@OldApproved AND UnapprovedLeaveDays=@OldUnapproved AND OvertimeHours=@OldOvertime
                AND StandardWorkDays=@OldStandard AND PayrollWorkDays=@OldPayroll;
            """,connection,transaction);
        AddParameters(command,item);
        foreach(var (name,value) in new (string,decimal)[]{("OldActual",original.ActualWorkDays),("OldPaid",original.PaidLeaveDays),
            ("OldUnpaid",original.UnpaidLeaveDays),("OldApproved",original.ApprovedLeaveDays),("OldUnapproved",original.UnapprovedLeaveDays),
            ("OldOvertime",original.OvertimeHours),("OldStandard",original.StandardWorkDays),("OldPayroll",original.PayrollWorkDays)})
            command.Parameters.AddWithValue("@"+name,value);
        if(await command.ExecuteNonQueryAsync()!=1)throw new InvalidOperationException("Công tháng đã thay đổi. Hãy mở lại chi tiết bảng lương.");
    }

    private static MonthlyAttendance ReadItem(SqlDataReader reader) => new()
    {
        Id = reader.GetString(0),
        EmployeeId = reader.GetString(1),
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

    private static void AddParameters(SqlCommand command, MonthlyAttendance item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = item.EmployeeId;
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
