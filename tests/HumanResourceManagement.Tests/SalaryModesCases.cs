using System.Collections;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class SalaryModesCases
{
    public static Task SearchNamesInSalaryServicesAsync()
    {
        void Check(ArrayList list, Func<string, ArrayList> search)
        {
            ArrayList result = search("  hẢi  ");
            Program.Assert(result.Count == 2 && ReferenceEquals(result[0], list[0])
                && ReferenceEquals(result[1], list[2]), "Tìm tên trả đủ các bản ghi khớp, bỏ khoảng trắng và không phân biệt hoa thường.");
            Program.Assert(search("Nguyễn").Count == 1, "Tìm được theo một phần họ tên tiếng Việt.");
            Program.Assert(search("Không tồn tại").Count == 0, "Không khớp trả ArrayList rỗng.");
            Program.Assert(search("   ").Count == 3, "Để trống tên trả toàn bộ danh sách đã đọc.");
            result.Clear();
            Program.Assert(list.Count == 3 && search("Hải").Count == 2,
                "Sửa danh sách kết quả không làm mất bản ghi trong danh sách gốc.");
        }

        BangLuongBUS payroll = ServiceFactory.CreatePayrollService("");
        payroll.DanhSach.AddRange(new[]
        {
            new Payroll { Id = "BL001", EmployeeName = "Nguyễn Văn Hải" },
            new Payroll { Id = "BL002", EmployeeName = "Trần Mai" },
            new Payroll { Id = "BL003", EmployeeName = "Lê Quốc Hải" }
        });
        Check(payroll.DanhSach, payroll.TimKiem);

        PhuCapNhanVienBUS allowance_item = ServiceFactory.CreateEmployeeSeniorityAllowanceService("");
        allowance_item.DanhSach.AddRange(new[]
        {
            new EmployeeAllowance { Id = "PCNV001", EmployeeName = "Nguyễn Văn Hải" },
            new EmployeeAllowance { Id = "PCNV002", EmployeeName = "Trần Mai" },
            new EmployeeAllowance { Id = "PCNV003", EmployeeName = "Lê Quốc Hải" }
        });
        Check(allowance_item.DanhSach, allowance_item.TimKiem);

        KhenThuongNhanVienBUS reward = ServiceFactory.CreateEmployeeRewardService("");
        reward.DanhSach.AddRange(new[]
        {
            new EmployeeReward { Id = "KT001", EmployeeName = "Nguyễn Văn Hải" },
            new EmployeeReward { Id = "KT002", EmployeeName = "Trần Mai" },
            new EmployeeReward { Id = "KT003", EmployeeName = "Lê Quốc Hải" }
        });
        Check(reward.DanhSach, reward.TimKiem);
        return Task.CompletedTask;
    }

    public static async Task SalarySearchAsync()
    {
        var source = new ArrayList { new Payroll { Id = "BL001", EmployeeName = "An", NetSalary = 100 }, new Payroll { Id = "BL002", EmployeeName = "Bình", NetSalary = 200.25m }, new Payroll { Id = "BL003", EmployeeName = "An", NetSalary = 300 }, "ignore" };
        List<Payroll> Search(SalarySearchFilter filter) => SalarySearch.Search<Payroll>(source, filter, item => $"{item.Id} {item.EmployeeName}", item => item.NetSalary);
        var all_items = new SalarySearchFilter("", SalarySearchJoin.All, false, SalarySearchOperator.Grid, null);
        Program.Assert(Search(all_items).Count == 3 && Search(all_items with { Keyword = " bl002 " }).Single().Id == "BL002", "Salary search includes codes, trimming and case-insensitive text.");
        Program.Assert(Search(all_items with { Keyword = "An", Value = 200, Comparison = SalarySearchOperator.GreaterThan }).Single().Id == "BL003", "Salary AND combines text and number.");
        var either = all_items with { Keyword = "An", Value = 200.25m, Join = SalarySearchJoin.Any };
        Program.Assert(Search(either).Count == 3 && Search(either with { Negate = true }).Count == 0, "Salary OR/NOT apply to the combined matching set.");
        int[] expected = [1, 2, 1, 2, 1, 2];
        var operators = Enum.GetValues<SalarySearchOperator>();
        for (int index = 0; index < operators.Length; index++)
            Program.Assert(Search(all_items with { Value = 200.25m, Comparison = operators[index] }).Count == expected[index], "All six salary comparison operators work.");
        Program.Assert(Search(all_items with { Value = 200.25m, Join = SalarySearchJoin.Any }).Count == 1, "An empty keyword is ignored when only a numeric condition is supplied.");
        foreach (var filter in new[] { all_items with { Negate = true }, all_items with { Value = -1 }, all_items with { Value = 1.001m }, all_items with { Comparison = (SalarySearchOperator)99 }, all_items with { Join = (SalarySearchJoin)99 } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(SalarySearch.Search<Payroll>(new ArrayList(), filter, item => item.Id, item => item.NetSalary)));
        Program.Assert(source.Count == 4 && ((Payroll)source[1]!).NetSalary == 200.25m, "Salary search never changes source values.");
    }

    public static async Task AttendanceSearchAsync()
    {
        var service = new AttendanceBUS(new AttendanceDAO(new MyConnection("")));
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
        var either = new AttendanceSearchFilter { Id = "CC001", WorkFrom = new DateTime(2026, 1, 15), WorkTo = new DateTime(2026, 2, 15), MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "CC001", "CC002" }), "Attendance OR keeps the date range together and never includes another status.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "CC003" }), "Attendance NOT stays inside the parent status.");
        Program.Assert(service.Search(source, "TTCC001", "cc002").Single().Id == "CC002", "Quick attendance search includes the record code.");
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), "", new() { ExcludeMatches = true })));
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), "", new() { WorkFrom = new DateTime(2026, 3, 1), WorkTo = new DateTime(2026, 2, 1) })));
        Program.Assert(source.Count == 4, "Attendance search does not modify the source.");
    }

    public static async Task StatusSearchAsync()
    {
        var service = new AttendanceStatusBUS(new AttendanceStatusDAO(new MyConnection("")));
        var source = new ArrayList
        {
            new AttendanceStatusInfo { Id = "TTCC001", AttendanceStatus = "Có mặt", Description = "Đi làm" },
            new AttendanceStatusInfo { Id = "TTCC002", AttendanceStatus = "Nghỉ phép", Description = "Được duyệt" },
            new AttendanceStatusInfo { Id = "TTCC003", AttendanceStatus = "Nghỉ không phép", Description = "Chưa duyệt" }
        };
        Program.Assert(service.SearchFiltered(source, new() { Name = " NGHỈ ", Description = "Được" }).Single().Id == "TTCC002", "Status search combines name/description with AND.");
        var either = new AttendanceStatusSearchFilter { Id = "TTCC001", Name = "Nghỉ phép", MatchAny = true };
        Program.Assert(service.SearchFiltered(source, either).Count == 2 && service.SearchFiltered(source, either with { ExcludeMatches = true }).Single().Id == "TTCC003", "Status OR/NOT combine independent fields.");
        Program.Assert(service.Search(source, "ttcc002").Single().Id == "TTCC002", "Quick status search includes the code.");
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), new() { ExcludeMatches = true })));
    }
}
