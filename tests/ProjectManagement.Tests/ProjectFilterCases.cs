using System.Collections;
using BUS;
using DAO;

namespace ProjectManagement.Tests;

internal static class ProjectFilterCases
{
    public static async Task RunAsync()
    {
        var service = new ProjectService(new FakeProjectDao());
        var source = new ArrayList
        {
            new Project { Id = "DA001", Name = "Nhân sự", DepartmentId = "PB001", ManagerId = "NV001", Status = "Mới", Budget = 100, StartDate = new DateTime(2026, 1, 1) },
            new Project { Id = "DA002", Name = "Website", DepartmentId = "PB002", ManagerId = "NV002", Status = "Đang làm", Description = "Cổng nhân sự", Budget = 200.25m, StartDate = new DateTime(2026, 2, 1) },
            new Project { Id = "DA003", Name = "Website bán hàng", DepartmentId = "PB002", ManagerId = "NV003", Status = "Đã xong", Budget = 500, StartDate = new DateTime(2026, 3, 1) },
            "ignore"
        };
        string[] Ids(ProjectSearchFilter filter) => service.SearchFiltered(source, filter).Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).Length == 3, "Blank criteria return all projects.");
        Program.Assert(Ids(new() { Name = " WEBSITE ", DepartmentId = "PB002", ManagerId = "NV002" }).SequenceEqual(new[] { "DA002" }), "Text and exact lookup IDs combine with AND.");
        var either = new ProjectSearchFilter { Code = "DA001", BudgetFrom = 200, BudgetTo = 300, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "DA001", "DA002" }), "OR keeps both budget bounds together.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "DA003" }), "NOT excludes the matching set.");
        var dates = new ProjectSearchFilter { Code = "DA003", StartFrom = new DateTime(2026, 1, 15), StartTo = new DateTime(2026, 2, 1), MatchAny = true };
        Program.Assert(Ids(dates).SequenceEqual(new[] { "DA002", "DA003" }), "OR keeps inclusive date bounds together.");
        Program.Assert(Ids(new() { BudgetFrom = 200.25m, BudgetTo = 200.25m, StartFrom = new DateTime(2026, 2, 1, 15, 0, 0) }).SequenceEqual(new[] { "DA002" }), "Decimal money and calendar-day boundaries remain exact.");
        Program.Assert(Ids(new() { Description = "nhân sự", Status = "đang" }).SequenceEqual(new[] { "DA002" }), "Description and status filters work.");
        foreach (var filter in new ProjectSearchFilter[]
        {
            new() { BudgetFrom = -1 }, new() { BudgetFrom = 20, BudgetTo = 10 },
            new() { StartFrom = new DateTime(2026, 2, 1), StartTo = new DateTime(2026, 1, 1) },
            new() { ExcludeMatches = true }
        })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), filter)));
        Program.Assert(source.Count == 4 && ((Project)source[1]!).Budget == 200.25m, "Filtering does not mutate source data.");
    }
}
