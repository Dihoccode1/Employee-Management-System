using System.Collections;
using BUS;
using DAO;

namespace ProjectManagement.Tests;

internal static class EmployeeSearchCases
{
    public static async Task RunAsync()
    {
        var service = new EmployeeService(new EmployeeDao(new MyConnection("")));
        var first = new Employee { Id = "NV001", FullName = "Nguyễn Châu", DepartmentId = "PB001", PositionId = "CV001", Status = "Đang làm việc", CurrentBaseSalary = 10_000_000.25m, HireDate = new(2026, 1, 1) };
        var second = new Employee { Id = "NV002", FullName = "Trần An", DepartmentId = "PB002", PositionId = "CV002", Status = "Đang làm việc", CurrentBaseSalary = 15_000_000, HireDate = new(2026, 12, 31) };
        var third = new Employee { Id = "NV003", FullName = "Lê Châu", DepartmentId = "PB001", PositionId = "CV002", Status = "Đã nghỉ việc", CurrentBaseSalary = 22_000_000, HireDate = new(2025, 12, 31) };
        var source = new ArrayList { first, second, third, "ignore" };
        string[] Ids(EmployeeSearchFilter filter) => service.SearchFiltered(source, filter).Cast<Employee>().Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).SequenceEqual(new[] { "NV001", "NV002", "NV003" }), "Blank filters show all employee records in source order.");
        Program.Assert(Ids(new() { Name = " CHÂU ", SalaryFrom = 9_000_000, SalaryTo = 16_000_000 }).SequenceEqual(new[] { "NV001" }), "All criteria use AND, trimming and case-insensitive names.");
        var any_filter = new EmployeeSearchFilter { EmployeeId = "NV002", SalaryFrom = 9_000_000, SalaryTo = 16_000_000, MatchAny = true };
        Program.Assert(Ids(any_filter).SequenceEqual(new[] { "NV001", "NV002" }), "OR treats the entire salary range as one criterion.");
        Program.Assert(Ids(any_filter with { ExcludeMatches = true }).SequenceEqual(new[] { "NV003" }), "NOT inverts the complete set of matched criteria.");
        Program.Assert(Ids(new() { HiredFrom = new(2026, 1, 1), HiredTo = new(2026, 12, 31) }).SequenceEqual(new[] { "NV001", "NV002" }), "Date range includes both boundaries.");
        Program.Assert(Ids(new() { DepartmentId = "PB002", PositionId = "CV002", Status = "đang làm việc" }).SequenceEqual(new[] { "NV002" }), "Dropdowns match business IDs and status.");
        Program.Assert(Ids(new() { SalaryFrom = 10_000_000.25m, SalaryTo = 10_000_000.25m }).SequenceEqual(new[] { "NV001" }), "Salary boundaries preserve decimal values.");
        var similar_names = new ArrayList
        {
            new Employee { Id = "AN", FullName = "Nguyễn Văn An" },
            new Employee { Id = "ANH", FullName = "Nguyễn Minh Anh" },
            new Employee { Id = "KHANG", FullName = "Nguyễn Minh Khang" },
            new Employee { Id = "TRANG", FullName = "Nguyễn Minh Trang" },
            new Employee { Id = "THANH", FullName = "Trần Thanh Châu" },
            new Employee { Id = "AN_SPACE", FullName = "Lê  Văn   An" },
            new Employee { Id = "CHAU", FullName = "Nguyễn Châu".Normalize(System.Text.NormalizationForm.FormD) }
        };
        string[] NameIds(string name) => service.SearchFiltered(similar_names, new() { Name = name }).Cast<Employee>().Select(item => item.Id).ToArray();
        Program.Assert(NameIds("An").SequenceEqual(new[] { "AN", "AN_SPACE" }), "An must not match Anh, Khang, Trang or surname Thanh.");
        Program.Assert(NameIds(" văn  an ").SequenceEqual(new[] { "AN", "AN_SPACE" }), "Full name phrases use word boundaries and tolerate whitespace/case.");
        Program.Assert(NameIds("Châu").SequenceEqual(new[] { "THANH", "CHAU" }), "Equivalent Vietnamese Unicode sequences must match.");
        Program.Assert(NameIds("An.*").Length == 0, "Search text must be treated literally, not as a regular expression.");
        var quick_source = new ArrayList(similar_names.Cast<Employee>().Select((item, index) => new Employee { Id = $"NV{index + 1:000}", FullName = item.FullName }).ToList());
        Program.Assert(service.Search(quick_source, "An").Cast<Employee>().Select(item => item.Id).SequenceEqual(new[] { "NV001", "NV006" }),
            "Quick search must use the same name word boundaries.");
        foreach (var filter in new EmployeeSearchFilter[]
        {
            new() { SalaryFrom = -1 }, new() { SalaryFrom = 20, SalaryTo = 10 },
            new() { HiredFrom = new(2026, 12, 1), HiredTo = new(2026, 1, 1) }, new() { ExcludeMatches = true }
        })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), filter)));
        Program.Assert(source.Count == 4 && ReferenceEquals(source[0], first) && first.CurrentBaseSalary == 10_000_000.25m,
            "Search must not mutate input collections or employee records.");
    }
}
