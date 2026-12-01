using BUS;
using DAO;

namespace ProjectManagement.Tests;

internal static class HrStatisticsCases
{
    public static async Task RunAsync()
    {
        var connection = new MyConnection("");
        var service = new StatisticsService(new StatisticsDao(connection), new ProjectStatisticsService(new ProjectStatisticsDao(connection)));
        var filter = new ProjectStatisticsDashboardFilter { Year = 2026, Interval = "MONTH", FromDate = new(2026, 10, 15), ToDate = new(2026, 11, 5) };
        var source = new StatisticsSourceData
        {
            Payroll =
            [
                new() { Id = "BL001", EmployeeId = "NV001", SalaryYear = 2026, SalaryMonth = 10, NetSalary = 100, Status = " Đã chi trả ", HolidayBonus = 3, ProjectBonus = 7, PositionAllowance = 1, SeniorityAllowance = 2, ProjectAllowance = 3 },
                new() { Id = "BL002", EmployeeId = "NV002", SalaryYear = 2026, SalaryMonth = 11, NetSalary = 200, Status = "Chờ chi trả", HolidayBonus = 10, ProjectBonus = 20, PositionAllowance = 4, SeniorityAllowance = 5, ProjectAllowance = 6 },
                new() { Id = "BL003", EmployeeId = "NV001", SalaryYear = 2026, SalaryMonth = 12, NetSalary = 300, Status = "Đã chi trả" },
                new() { Id = "BL004", EmployeeId = "NV001", SalaryYear = 2025, SalaryMonth = 12, NetSalary = 500 }
            ],
            Employees =
            [
                new() { Id = "NV001", HireDate = new(2026, 10, 15), DepartmentId = "PB001", DepartmentName = "Cùng tên", IsActive = true },
                new() { Id = "NV002", HireDate = new(2024, 1, 1), DepartmentId = "PB002", DepartmentName = "Cùng tên", IsActive = true },
                new() { Id = "NV003", HireDate = new(2026, 10, 31), IsActive = false }
            ],
            Attendance =
            [
                new() { Id = "CCT001", Year = 2026, Month = 10, ActualWorkDays = 20.5m, PaidLeaveDays = 1.5m, UnpaidLeaveDays = 2.25m, ApprovedLeaveDays = 2, UnapprovedLeaveDays = .25m },
                new() { Id = "CCT002", Year = 2026, Month = 11, ActualWorkDays = 21, PaidLeaveDays = 2 }
            ]
        };
        var payroll = service.BuildDashboard("PAYROLL", filter, source);
        Program.Assert(payroll.Rows.Count == 2 && payroll.RangeTotals.SequenceEqual(new decimal[] { 300, 100, 200 }),
            "Payroll includes the whole intersecting months and partitions paid/unpaid values.");
        Program.Assert(payroll.YearTotals.SequenceEqual(new decimal[] { 600, 400, 200 }), "Year totals are independent of selected dates.");
        var departments = service.BuildDashboard("PAYROLL_DEPARTMENT", filter, source);
        Program.Assert(departments.Rows.Count == 2 && departments.RangeTotals.SequenceEqual(new decimal[] { 300, 40, 21 }),
            "Do not merge departments with identical names; sum both bonus types and all three allowances.");
        var employees = service.BuildDashboard("EMPLOYEES", filter, source);
        Program.Assert(employees.RangeTotals.SequenceEqual(new decimal[] { 2, 1, 1 }) && employees.Rows.Any(row => row.Label == "Chưa phân phòng"),
            "New hires use hire date, include unassigned employees and current activity flags.");
        var attendance = service.BuildDashboard("ATTENDANCE", filter, source);
        Program.Assert(attendance.RangeTotals.SequenceEqual(new decimal[] { 41.5m, 3.5m, 2.25m }) && attendance.NumberFormat == "N2",
            "Preserve fractional days; approved/unapproved leave must not duplicate unpaid leave.");
        foreach (string kind in StatisticsService.Reports.Skip(1).Select(item => item.Key))
        {
            var result = service.BuildDashboard(kind, filter, source);
            Program.Assert(result.RangeTotals[0] == result.Rows.Sum(row => row.First) && result.RangeTotals[1] == result.Rows.Sum(row => row.Second) &&
                result.RangeTotals[2] == result.Rows.Sum(row => row.Third), $"Grid/chart/export totals agree for {kind}.");
        }
        filter.Interval = "DAY";
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.BuildDashboard("PAYROLL", filter, source)));
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.BuildDashboard("ATTENDANCE", filter, source)));
        filter.Interval = "MONTH";
        var empty = service.BuildDashboard("PAYROLL", filter, new StatisticsSourceData());
        Program.Assert(empty.Rows.Count == 2 && empty.RangeTotals.All(value => value == 0), "Keep empty month rows without fake data.");
        var file_path = Path.Combine(Path.GetTempPath(), $"HrStatistics_{Guid.NewGuid():N}.xls");
        try
        {
            new ProjectStatisticsExcelService().ExportToXls(file_path, attendance);
            var codec = typeof(ProjectStatisticsExcelService).Assembly.GetType("BUS.XlsWorkbookCodec")!;
            var rows = (List<List<string>>)codec.GetMethod("ReadXlsRows")!.Invoke(null, [file_path])!;
            Program.Assert(rows[0][0] == "Chấm công tháng" && rows[3][1] == "ngày công" &&
                decimal.Parse(rows[^1][1], System.Globalization.CultureInfo.InvariantCulture) == 41.5m, "Excel exports correct type, unit and decimals.");
        }
        finally { if (File.Exists(file_path)) File.Delete(file_path); }
    }
}
