using BUS;
using DAO;
using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;

namespace HumanResourceManagement.Tests;

internal static class HalfDayAttendanceCases
{
    public static async Task RunSqlAsync(string connection_string, string origin)
    {
        var employee = (await ServiceFactory.CreateEmployeeService(connection_string).GetAllAsync()).First();
        var status_service = ServiceFactory.CreateAttendanceStatusService(connection_string);
        var statuses = await status_service.GetAllAsync();
        async Task<AttendanceStatusInfo> Status(string name) => statuses.FirstOrDefault(status => status.AttendanceStatus == name)
            ?? new AttendanceStatusInfo { Id = await status_service.SaveAsync(new AttendanceStatusInfo { AttendanceStatus = name }), AttendanceStatus = name };
        var unpaid = await Status("Nghỉ không lương");
        var paid = await Status("Nghỉ hưởng lương");
        var attendance = ServiceFactory.CreateAttendanceService(connection_string);
        var monthly = ServiceFactory.CreateMonthlyAttendanceService(connection_string);
        string id = await attendance.SaveAsync(new Attendance { EmployeeId = employee.Id, AttendanceStatusId = unpaid.Id,
            WorkDate = new(2001, 2, 1), CheckIn = TimeSpan.Zero, CheckOut = TimeSpan.Zero });
        string paid_id = await attendance.SaveAsync(new Attendance { EmployeeId = employee.Id, AttendanceStatusId = paid.Id,
            WorkDate = new(2001, 2, 2), CheckIn = TimeSpan.Zero, CheckOut = TimeSpan.Zero });
        var before = await monthly.CalculateAsync(employee.Id, 2, 2001, 24);
        Program.Assert(before.ActualWorkDays == 0 && before.UnpaidLeaveDays == 1 && before.PaidLeaveDays == 1,
            "Zero times continue to mean full-day leave.");
        string script = (await File.ReadAllTextAsync(Path.Combine(origin, "database", "20_HalfDayUnpaidAttendance.sql")))
            .Replace("HumanResourceManagement", new SqlConnectionStringBuilder(connection_string).InitialCatalog);
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        for (int run = 0; run < 2; run++)
        {
            foreach (string batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(batch)) await new SqlCommand(batch, connection).ExecuteNonQueryAsync();
            var records = await attendance.GetAllAsync();
            var changed = records.Single(record => record.Id == id);
            var unchanged = records.Single(record => record.Id == paid_id);
            Program.Assert(changed.CheckIn == TimeSpan.FromHours(8) && changed.CheckOut == TimeSpan.FromHours(12)
                && changed.AttendanceStatusId == unpaid.Id, "Migration preserves leave status and records half-day hours.");
            Program.Assert(unchanged.CheckIn == TimeSpan.Zero && unchanged.CheckOut == TimeSpan.Zero,
                "Other leave statuses remain unchanged.");
            var result = await monthly.CalculateAsync(employee.Id, 2, 2001, 24);
            Program.Assert(result.ActualWorkDays == .5m && result.UnpaidLeaveDays == .5m && result.PaidLeaveDays == 1
                && result.PayrollWorkDays == 1.5m && result.OvertimeHours == 0, "Half-day leave counts work/leave fractions once.");
        }
        Console.WriteLine("PASS SQL: half-day unpaid attendance 08:00–12:00, correct fractions, other leave preserved, repeatable migration.");
    }
}
