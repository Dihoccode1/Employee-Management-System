using System.Collections;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class WorkSearchCases
{
    public static async Task TasksAsync()
    {
        var service = new ProjectTaskBUS(new FakeProjectTaskDAO());
        var source = new ArrayList
        {
            new ProjectTask { Id = "CVIEC001", Name = "Thiết kế", ProjectId = "DA001", ProjectDetailId = "CTDA001", CompletionPercentage = 0, StartDate = new DateTime(2026, 1, 1) },
            new ProjectTask { Id = "CVIEC002", Name = "Thiết kế API", ProjectId = "DA001", Type = "Lập trình", Priority = "Cao", Status = "Đang làm", ProjectDetailId = "CTDA002", CompletionPercentage = 50.25m, StartDate = new DateTime(2026, 2, 1) },
            new ProjectTask { Id = "CVIEC003", Name = "Bàn giao", ProjectId = "DA002", ProjectDetailId = "CTDA0020", CompletionPercentage = 100, StartDate = new DateTime(2026, 3, 1) },
            "ignore"
        };
        string[] Ids(ProjectTaskSearchFilter filter) => service.SearchFiltered(source, filter).Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).Length == 3, "Empty task filters include all typed records.");
        Program.Assert(Ids(new() { ProjectId = " da001 " }).Length == 2, "Ô mã dự án lấy đủ công việc, bỏ qua khoảng trắng và hoa/thường.");
        Program.Assert(Ids(new() { ProjectDetailId = "ctda002" }).Single() == "CVIEC002", "Mã chi tiết khớp đúng khóa, không lấy CTDA0020.");
        Program.Assert(Ids(new() { ProjectId = "DA001", ProjectDetailId = "CTDA002" }).Single() == "CVIEC002", "Hai ô mã công việc ghép bằng AND.");
        Program.Assert(Ids(new() { ProjectId = "DA002", ProjectDetailId = "CTDA002" }).Length == 0, "Mã dự án và chi tiết khác dự án không trả công việc khi ghép AND.");
        var project_or_detail = new ProjectTaskSearchFilter { ProjectId = "DA002", ProjectDetailId = "CTDA002", MatchAny = true };
        Program.Assert(Ids(project_or_detail).SequenceEqual(new[] { "CVIEC002", "CVIEC003" }), "Hai mã tham gia điều kiện OR của tìm kiếm nâng cao.");
        Program.Assert(Ids(project_or_detail with { ExcludeMatches = true }).Single() == "CVIEC001", "NOT áp dụng đúng với điều kiện hai mã.");
        Program.Assert(Ids(new() { Name = " API ", Type = "LẬP", Priority = "cao", Status = "đang", ProjectDetailId = "CTDA002" }).SequenceEqual(new[] { "CVIEC002" }), "Combine text and exact detail lookup with AND.");
        var either = new ProjectTaskSearchFilter { Id = "CVIEC001", ProgressFrom = 30, ProgressTo = 70, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "CVIEC001", "CVIEC002" }), "OR retains both progress bounds together.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "CVIEC003" }), "NOT excludes the combined matching set.");
        Program.Assert(Ids(new() { StartFrom = new DateTime(2026, 2, 1, 15, 0, 0), StartTo = new DateTime(2026, 2, 1), ProgressFrom = 50.25m, ProgressTo = 50.25m }).SequenceEqual(new[] { "CVIEC002" }), "Task date bounds use calendar dates and preserve exact decimal progress.");
        foreach (var filter in new ProjectTaskSearchFilter[] { new() { ProgressFrom = -1 }, new() { ProgressTo = 101 }, new() { ProgressFrom = 80, ProgressTo = 10 }, new() { StartFrom = new DateTime(2026, 3, 1), StartTo = new DateTime(2026, 2, 1) }, new() { ExcludeMatches = true } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), filter)));
        Program.Assert(source.Count == 4 && ((ProjectTask)source[1]!).CompletionPercentage == 50.25m, "Task search leaves its source unchanged.");
    }

    public static async Task AssignmentsAsync()
    {
        var service = new AssignmentBUS(new FakeAssignmentDAO());
        var source = new ArrayList
        {
            new Assignment { Id = "PC001", ProjectId = "DA001", ProjectDetailId = "CTDA001", EmployeeId = "NV001", TaskId = "CVIEC001", CompletionPercentage = 10, ContributionScore = 10, AssignedDate = new DateTime(2026, 1, 1) },
            new Assignment { Id = "PC002", ProjectId = "DA001", ProjectDetailId = "CTDA002", EmployeeId = "NV002", TaskId = "CVIEC002", Status = "Đang làm", CompletionPercentage = 50, ContributionScore = 50.25m, AssignedDate = new DateTime(2026, 2, 1) },
            new Assignment { Id = "PC003", ProjectId = "DA002", ProjectDetailId = "CTDA0020", EmployeeId = "NV0010", TaskId = "CVIEC0010", CompletionPercentage = 90, ContributionScore = 90, AssignedDate = new DateTime(2026, 3, 1) }
        };
        string[] Ids(AssignmentSearchFilter filter) => service.SearchFiltered(source, filter).Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).Length == 3, "Empty assignment filters return all records.");
        Program.Assert(Ids(new() { ProjectId = " da001 " }).Length == 2, "Ô mã dự án lấy đúng phân công thuộc dự án.");
        Program.Assert(Ids(new() { ProjectDetailId = "ctda002" }).Single() == "PC002", "Ô mã chi tiết phân công khớp đúng khóa liên kết.");
        Program.Assert(Ids(new() { ProjectId = "DA001", ProjectDetailId = "CTDA002" }).Single() == "PC002", "Hai ô mã phân công ghép bằng AND.");
        Program.Assert(Ids(new() { ProjectId = "DA002", ProjectDetailId = "CTDA002" }).Length == 0, "Không lẫn phân công của dự án khác khi ghép AND.");
        var project_or_detail = new AssignmentSearchFilter { ProjectId = "DA002", ProjectDetailId = "CTDA002", MatchAny = true };
        Program.Assert(Ids(project_or_detail).SequenceEqual(new[] { "PC002", "PC003" }), "Hai mã phân công hoạt động với OR.");
        Program.Assert(Ids(project_or_detail with { ExcludeMatches = true }).Single() == "PC001", "Hai mã phân công hoạt động với NOT.");
        Program.Assert(Ids(new() { EmployeeId = "NV001", TaskId = "CVIEC001" }).SequenceEqual(new[] { "PC001" }), "Employee/task lookups match whole foreign keys.");
        Program.Assert(Ids(new() { TaskId = " cviec001 " }).Single() == "PC001", "Ô mã công việc nhận mã nhập trực tiếp, bỏ qua hoa/thường và khoảng trắng, không lấy CVIEC0010.");
        Program.Assert(Ids(new() { ProjectId = "da001", ProjectDetailId = "ctda001", TaskId = "cviec001" }).Single() == "PC001",
            "Kết hợp đủ mã dự án, mã chi tiết và mã công việc theo AND.");
        Program.Assert(Ids(new() { ProjectId = "DA001", ProjectDetailId = "CTDA001", TaskId = "CVIEC0010" }).Length == 0,
            "Ba mã không cùng quan hệ không trả phân công của dự án khác.");
        var either = new AssignmentSearchFilter { Id = "PC001", ScoreFrom = 40, ScoreTo = 60, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "PC001", "PC002" }), "OR keeps score bounds together.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "PC003" }), "Assignment NOT excludes the complete matching set.");
        Program.Assert(Ids(new() { Status = " ĐANG ", ProgressFrom = 50, ProgressTo = 50, ScoreFrom = 50.25m, ScoreTo = 50.25m, AssignedFrom = new DateTime(2026, 2, 1, 20, 0, 0), AssignedTo = new DateTime(2026, 2, 1) }).SequenceEqual(new[] { "PC002" }), "Assignment text, percentages, score and calendar date combine with AND.");
        Program.Assert(Ids(new() { Id = "PC003", AssignedFrom = new DateTime(2026, 1, 15), AssignedTo = new DateTime(2026, 2, 15), MatchAny = true }).SequenceEqual(new[] { "PC002", "PC003" }), "OR keeps assignment date bounds together.");
        foreach (var filter in new AssignmentSearchFilter[] { new() { ScoreFrom = -1 }, new() { ScoreTo = 101 }, new() { ProgressFrom = 101 }, new() { ProgressFrom = 90, ProgressTo = 20 }, new() { ScoreFrom = 80, ScoreTo = 10 }, new() { AssignedFrom = new DateTime(2026, 3, 1), AssignedTo = new DateTime(2026, 2, 1) }, new() { ExcludeMatches = true } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), filter)));
        Program.Assert(source.Count == 3 && ((Assignment)source[1]!).ContributionScore == 50.25m, "Assignment search leaves its source unchanged.");
    }

    public static async Task DetailsAsync()
    {
        var service = new ProjectDetailBUS(new FakeProjectDetailDAO());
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
        var either = new ProjectDetailSearchFilter { Id = "CTDA001", AllowanceFrom = 150, AllowanceTo = 300, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "CTDA001", "CTDA002" }), "OR ranges never include details belonging to another project.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "CTDA003" }), "NOT remains within the selected project.");
        Program.Assert(Ids(new() { Status = " ĐANG ", ProgressFrom = 50.25m, ProgressTo = 50.25m, BonusFrom = 1000.25m, BonusTo = 1000.25m }).SequenceEqual(new[] { "CTDA002" }), "Detail text and exact decimal bounds combine with AND.");
        Program.Assert(Ids(new() { Id = "CTDA001", BonusFrom = 1000, BonusTo = 2000, MatchAny = true }).SequenceEqual(new[] { "CTDA001", "CTDA002" }), "OR keeps bonus bounds together.");
        foreach (var filter in new ProjectDetailSearchFilter[] { new() { ProgressFrom = -1 }, new() { ProgressTo = 101 }, new() { ProgressFrom = 90, ProgressTo = 10 }, new() { AllowanceFrom = -1 }, new() { AllowanceFrom = 2, AllowanceTo = 1 }, new() { BonusFrom = 2, BonusTo = 1 }, new() { ExcludeMatches = true } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), "DA001", filter)));
        Program.Assert(source.Count == 5 && ((ProjectDetail)source[1]!).Bonus == 1000.25m, "Detail search leaves its source unchanged.");
    }
}
