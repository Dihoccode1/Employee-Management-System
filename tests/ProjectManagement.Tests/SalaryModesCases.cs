using System.Collections;
using BUS;
using DAO;

namespace ProjectManagement.Tests;

internal static class SalaryModesCases
{
    public static async Task SalarySearchAsync()
    {
        var source = new ArrayList { new Payroll { Id = "BL001", EmployeeName = "An", NetSalary = 100 }, new Payroll { Id = "BL002", EmployeeName = "Bình", NetSalary = 200.25m }, new Payroll { Id = "BL003", EmployeeName = "An", NetSalary = 300 }, "ignore" };
        List<Payroll> Search(SalarySearchFilter filter) => SalarySearch.Search<Payroll>(source, filter, item => $"{item.Id} {item.EmployeeName}", item => item.NetSalary);
        var all = new SalarySearchFilter("", SalarySearchJoin.All, false, SalarySearchOperator.Equal, null);
        Program.Assert(Search(all).Count == 3 && Search(all with { Keyword = " bl002 " }).Single().Id == "BL002", "Salary search includes codes, trimming and case-insensitive text.");
        Program.Assert(Search(all with { Keyword = "An", Value = 200, Comparison = SalarySearchOperator.Greater }).Single().Id == "BL003", "Salary AND combines text and number.");
        var either = all with { Keyword = "An", Value = 200.25m, Join = SalarySearchJoin.Any };
        Program.Assert(Search(either).Count == 3 && Search(either with { Negate = true }).Count == 0, "Salary OR/NOT apply to the combined matching set.");
        int[] expected = [1, 2, 1, 2, 1, 2];
        var operators = Enum.GetValues<SalarySearchOperator>();
        for (int index = 0; index < operators.Length; index++)
            Program.Assert(Search(all with { Value = 200.25m, Comparison = operators[index] }).Count == expected[index], "All six salary comparison operators work.");
        Program.Assert(Search(all with { Value = 200.25m, Join = SalarySearchJoin.Any }).Count == 1, "An empty keyword is ignored when only a numeric condition is supplied.");
        foreach (var filter in new[] { all with { Negate = true }, all with { Value = -1 }, all with { Value = 1.001m }, all with { Comparison = (SalarySearchOperator)99 }, all with { Join = (SalarySearchJoin)99 } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(SalarySearch.Search<Payroll>(new ArrayList(), filter, item => item.Id, item => item.NetSalary)));
        Program.Assert(source.Count == 4 && ((Payroll)source[1]!).NetSalary == 200.25m, "Salary search never changes source values.");
    }

    public static async Task AttendanceSearchAsync()
    {
        var service = new AttendanceService(new AttendanceDao(new MyConnection("")));
        var source = new ArrayList
        {
            new Attendance { Id = "CC001", EmployeeId = "NV001", EmployeeName = "An", AttendanceStatusId = "TTCC001", WorkDate = new DateTime(2026, 1, 1) },
            new Attendance { Id = "CC002", EmployeeId = "NV002", EmployeeName = "Bình", AttendanceStatusId = "TTCC001", WorkDate = new DateTime(2026, 2, 1) },
            new Attendance { Id = "CC003", EmployeeId = "NV003", EmployeeName = "Châu", AttendanceStatusId = "TTCC001", WorkDate = new DateTime(2026, 3, 1) },
            new Attendance { Id = "CC004", EmployeeId = "NV002", EmployeeName = "Bình", AttendanceStatusId = "TTCC002", WorkDate = new DateTime(2026, 2, 1) }
        };
        string[] Ids(AttendanceSearchFilter filter) => service.SearchFiltered(source, "TTCC001", filter).Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).Length == 3, "Attendance filters remain inside the selected status.");
        Program.Assert(Ids(new() { Employee = " bình ", WorkFrom = new DateTime(2026, 2, 1, 20, 0, 0), WorkTo = new DateTime(2026, 2, 1) }).SequenceEqual(new[] { "CC002" }), "Attendance AND handles text and inclusive calendar dates.");
        var either = new AttendanceSearchFilter { Code = "CC001", WorkFrom = new DateTime(2026, 1, 15), WorkTo = new DateTime(2026, 2, 15), MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "CC001", "CC002" }), "Attendance OR keeps the date range together and never includes another status.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "CC003" }), "Attendance NOT stays inside the parent status.");
        Program.Assert(service.Search(source, "TTCC001", "cc002").Single().Id == "CC002", "Quick attendance search includes the record code.");
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), "", new() { ExcludeMatches = true })));
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), "", new() { WorkFrom = new DateTime(2026, 3, 1), WorkTo = new DateTime(2026, 2, 1) })));
        Program.Assert(source.Count == 4, "Attendance search does not modify the source.");
    }

    public static async Task StatusSearchAsync()
    {
        var service = new AttendanceStatusService(new AttendanceStatusDao(new MyConnection("")));
        var source = new ArrayList
        {
            new AttendanceStatusInfo { Id = "TTCC001", AttendanceStatus = "Có mặt", Description = "Đi làm" },
            new AttendanceStatusInfo { Id = "TTCC002", AttendanceStatus = "Nghỉ phép", Description = "Được duyệt" },
            new AttendanceStatusInfo { Id = "TTCC003", AttendanceStatus = "Nghỉ không phép", Description = "Chưa duyệt" }
        };
        Program.Assert(service.SearchFiltered(source, new() { Name = " NGHỈ ", Description = "Được" }).Single().Id == "TTCC002", "Status search combines name/description with AND.");
        var either = new AttendanceStatusSearchFilter { Code = "TTCC001", Name = "Nghỉ phép", MatchAny = true };
        Program.Assert(service.SearchFiltered(source, either).Count == 2 && service.SearchFiltered(source, either with { ExcludeMatches = true }).Single().Id == "TTCC003", "Status OR/NOT combine independent fields.");
        Program.Assert(service.Search(source, "ttcc002").Single().Id == "TTCC002", "Quick status search includes the code.");
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), new() { ExcludeMatches = true })));
    }
}
