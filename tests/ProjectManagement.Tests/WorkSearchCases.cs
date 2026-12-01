using System.Collections;
using BUS;
using DAO;

namespace ProjectManagement.Tests;

internal static class WorkSearchCases
{
    public static async Task TasksAsync()
    {
        var service = new ProjectTaskService(new FakeProjectTaskDao());
        var source = new ArrayList
        {
            new ProjectTask { Id = "CVIEC001", Name = "Thiết kế", ProjectDetailId = "CTDA001", CompletionPercentage = 0, StartDate = new DateTime(2026, 1, 1) },
            new ProjectTask { Id = "CVIEC002", Name = "Thiết kế API", Type = "Lập trình", Priority = "Cao", Status = "Đang làm", ProjectDetailId = "CTDA002", CompletionPercentage = 50.25m, StartDate = new DateTime(2026, 2, 1) },
            new ProjectTask { Id = "CVIEC003", Name = "Bàn giao", ProjectDetailId = "CTDA0020", CompletionPercentage = 100, StartDate = new DateTime(2026, 3, 1) },
            "ignore"
        };
        string[] Ids(ProjectTaskSearchFilter filter) => service.SearchFiltered(source, filter).Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).Length == 3, "Empty task filters include all typed records.");
        Program.Assert(Ids(new() { Name = " API ", Type = "LẬP", Priority = "cao", Status = "đang", ProjectDetailId = "CTDA002" }).SequenceEqual(new[] { "CVIEC002" }), "Combine text and exact detail lookup with AND.");
        var either = new ProjectTaskSearchFilter { Code = "CVIEC001", ProgressFrom = 30, ProgressTo = 70, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "CVIEC001", "CVIEC002" }), "OR retains both progress bounds together.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "CVIEC003" }), "NOT excludes the combined matching set.");
        Program.Assert(Ids(new() { StartFrom = new DateTime(2026, 2, 1, 15, 0, 0), StartTo = new DateTime(2026, 2, 1), ProgressFrom = 50.25m, ProgressTo = 50.25m }).SequenceEqual(new[] { "CVIEC002" }), "Task date bounds use calendar dates and preserve exact decimal progress.");
        foreach (var filter in new ProjectTaskSearchFilter[] { new() { ProgressFrom = -1 }, new() { ProgressTo = 101 }, new() { ProgressFrom = 80, ProgressTo = 10 }, new() { StartFrom = new DateTime(2026, 3, 1), StartTo = new DateTime(2026, 2, 1) }, new() { ExcludeMatches = true } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), filter)));
        Program.Assert(source.Count == 4 && ((ProjectTask)source[1]!).CompletionPercentage == 50.25m, "Task search leaves its source unchanged.");
    }

    public static async Task AssignmentsAsync()
    {
        var service = new AssignmentService(new FakeAssignmentDao());
        var source = new ArrayList
        {
            new Assignment { Id = "PC001", EmployeeId = "NV001", TaskId = "CVIEC001", CompletionPercentage = 10, ContributionScore = 10, AssignedDate = new DateTime(2026, 1, 1) },
            new Assignment { Id = "PC002", EmployeeId = "NV002", TaskId = "CVIEC002", Status = "Đang làm", CompletionPercentage = 50, ContributionScore = 50.25m, AssignedDate = new DateTime(2026, 2, 1) },
            new Assignment { Id = "PC003", EmployeeId = "NV0010", TaskId = "CVIEC0010", CompletionPercentage = 90, ContributionScore = 90, AssignedDate = new DateTime(2026, 3, 1) }
        };
        string[] Ids(AssignmentSearchFilter filter) => service.SearchFiltered(source, filter).Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).Length == 3, "Empty assignment filters return all records.");
        Program.Assert(Ids(new() { EmployeeId = "NV001", TaskId = "CVIEC001" }).SequenceEqual(new[] { "PC001" }), "Employee/task lookups match whole foreign keys.");
        var either = new AssignmentSearchFilter { Code = "PC001", ScoreFrom = 40, ScoreTo = 60, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "PC001", "PC002" }), "OR keeps score bounds together.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "PC003" }), "Assignment NOT excludes the complete matching set.");
        Program.Assert(Ids(new() { Status = " ĐANG ", ProgressFrom = 50, ProgressTo = 50, ScoreFrom = 50.25m, ScoreTo = 50.25m, AssignedFrom = new DateTime(2026, 2, 1, 20, 0, 0), AssignedTo = new DateTime(2026, 2, 1) }).SequenceEqual(new[] { "PC002" }), "Assignment text, percentages, score and calendar date combine with AND.");
        Program.Assert(Ids(new() { Code = "PC003", AssignedFrom = new DateTime(2026, 1, 15), AssignedTo = new DateTime(2026, 2, 15), MatchAny = true }).SequenceEqual(new[] { "PC002", "PC003" }), "OR keeps assignment date bounds together.");
        foreach (var filter in new AssignmentSearchFilter[] { new() { ScoreFrom = -1 }, new() { ScoreTo = 101 }, new() { ProgressFrom = 101 }, new() { ProgressFrom = 90, ProgressTo = 20 }, new() { ScoreFrom = 80, ScoreTo = 10 }, new() { AssignedFrom = new DateTime(2026, 3, 1), AssignedTo = new DateTime(2026, 2, 1) }, new() { ExcludeMatches = true } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), filter)));
        Program.Assert(source.Count == 3 && ((Assignment)source[1]!).ContributionScore == 50.25m, "Assignment search leaves its source unchanged.");
    }

    public static async Task DetailsAsync()
    {
        var service = new ProjectDetailService(new FakeProjectDetailDao());
        var source = new ArrayList
        {
            new ProjectDetail { Id = "CTDA001", ProjectId = "DA001", Allowance = 100, CompletionPercentage = 0, Bonus = 0 },
            new ProjectDetail { Id = "CTDA002", ProjectId = "DA001", Allowance = 200.25m, CompletionPercentage = 50.25m, Bonus = 1000.25m, Status = "Đang làm" },
            new ProjectDetail { Id = "CTDA003", ProjectId = "DA001", Allowance = 500, CompletionPercentage = 100, Bonus = 3000 },
            new ProjectDetail { Id = "CTDA004", ProjectId = "DA002", Allowance = 200, CompletionPercentage = 50, Bonus = 1000 },
            "ignore"
        };
        string[] Ids(ProjectDetailSearchFilter filter) => service.SearchFiltered(source, "DA001", filter).Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).Length == 3 && service.SearchFiltered(source, "", new()).Count == 0, "Main–Sub search requires a selected project.");
        var either = new ProjectDetailSearchFilter { Code = "CTDA001", AllowanceFrom = 150, AllowanceTo = 300, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "CTDA001", "CTDA002" }), "OR ranges never include details belonging to another project.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "CTDA003" }), "NOT remains within the selected project.");
        Program.Assert(Ids(new() { Status = " ĐANG ", ProgressFrom = 50.25m, ProgressTo = 50.25m, BonusFrom = 1000.25m, BonusTo = 1000.25m }).SequenceEqual(new[] { "CTDA002" }), "Detail text and exact decimal bounds combine with AND.");
        Program.Assert(Ids(new() { Code = "CTDA001", BonusFrom = 1000, BonusTo = 2000, MatchAny = true }).SequenceEqual(new[] { "CTDA001", "CTDA002" }), "OR keeps bonus bounds together.");
        foreach (var filter in new ProjectDetailSearchFilter[] { new() { ProgressFrom = -1 }, new() { ProgressTo = 101 }, new() { ProgressFrom = 90, ProgressTo = 10 }, new() { AllowanceFrom = -1 }, new() { AllowanceFrom = 2, AllowanceTo = 1 }, new() { BonusFrom = 2, BonusTo = 1 }, new() { ExcludeMatches = true } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), "DA001", filter)));
        Program.Assert(source.Count == 5 && ((ProjectDetail)source[1]!).Bonus == 1000.25m, "Detail search leaves its source unchanged.");
    }
}
