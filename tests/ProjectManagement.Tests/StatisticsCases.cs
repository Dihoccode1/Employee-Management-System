using BUS;
using DAO;

namespace ProjectManagement.Tests;

internal static class StatisticsCases
{
    public static async Task RunAsync()
    {
        // Hai chi tiết của một dự án phải cộng phụ cấp/thưởng, không nhân đôi ngân sách.
        var service = new ProjectStatisticsService(new ProjectStatisticsDao(new MyConnection("")));
        Project[] projects =
        [
            new() { Id = "DA001", Name = "A", StartDate = new(2026, 1, 1), Budget = 100, DepartmentId = "PB001" },
            new() { Id = "DA002", Name = "B", StartDate = new(2026, 4, 1), Budget = 200, DepartmentId = "PB002" },
            new() { Id = "DA003", Name = "C", StartDate = new(2025, 12, 31), Budget = 500, DepartmentId = "PB001" }
        ];
        ProjectDetailStatSource[] details =
        [
            new() { ProjectId = "DA001", ProjectName = "A", ProjectStartDate = new(2026, 1, 1), Allowance = 10, Bonus = 3 },
            new() { ProjectId = "DA001", ProjectName = "A", ProjectStartDate = new(2026, 1, 1), Allowance = 20, Bonus = 7 },
            new() { ProjectId = "DA002", ProjectName = "B", ProjectStartDate = new(2026, 4, 1), Allowance = 40, Bonus = 11 }
        ];
        var filter = new ProjectStatisticsDashboardFilter { Year = 2026, FromDate = new(2026, 1, 1), ToDate = new(2026, 12, 31) };
        var quarter = service.BuildDashboard(filter, projects, details);
        Program.Assert(quarter.Rows.Count == 4 && quarter.Rows[2].Budget == 0 && quarter.Rows[3].ProjectCount == 0,
            "Keep empty quarters and exclude projects from the previous year.");
        Program.Assert(quarter.Rows[0].Budget == 100 && quarter.Rows[0].Allowance == 30 && quarter.Rows[0].Bonus == 10,
            "Aggregate detail amounts without duplicating project budget.");
        Program.Assert(quarter.RangeSummary.TotalBudget == 300 && quarter.RangeSummary.TotalAllowance == 70 && quarter.RangeSummary.TotalBonus == 21,
            "Summary/PDF totals must match source values.");
        Program.Assert(quarter.Rows.Sum(row => row.Budget) == quarter.RangeSummary.TotalBudget &&
            quarter.Rows.Sum(row => row.Allowance) == quarter.RangeSummary.TotalAllowance &&
            quarter.Rows.Sum(row => row.Bonus) == quarter.RangeSummary.TotalBonus, "Charts, grid and report must agree.");

        filter.Interval = "MONTH";
        Program.Assert(service.BuildDashboard(filter, projects, details).Rows.Count == 12, "Include all months.");
        filter.Interval = "DAY";
        filter.FromDate = new(2026, 3, 31);
        filter.ToDate = new(2026, 4, 1);
        var day = service.BuildDashboard(filter, projects, details);
        Program.Assert(day.Rows.Count == 2 && day.Rows[0].Budget == 0 && day.Rows[1].Budget == 200 && day.YearSummary.TotalBudget == 300,
            "Date range is inclusive, while year totals remain independent.");
        filter.FromDate = new(2025, 12, 31);
        filter.ToDate = new(2026, 1, 1);
        filter.Interval = "QUARTER";
        var boundary = service.BuildDashboard(filter, projects, details);
        Program.Assert(boundary.Rows.Count == 2 && boundary.Rows[0].PeriodName == "Quý 4/2025" && boundary.Rows[1].PeriodName == "Quý 1/2026" &&
            boundary.RangeSummary.TotalBudget == 600, "Distinguish years and include exact boundary days.");
        filter.Interval = "DAY";
        filter.FromDate = new(2024, 2, 28);
        filter.ToDate = new(2024, 3, 1);
        Program.Assert(service.BuildDashboard(filter, projects, details).Rows.Count == 3, "Include leap day.");
        filter.ToDate = filter.FromDate.AddDays(-1);
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.BuildDashboard(filter, projects, details)));
        filter.ToDate = filter.FromDate;
        filter.Interval = "INVALID";
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.BuildDashboard(filter, projects, details)));

        // XLS giữ số tiền dạng số: đối chiếu qua bộ đọc BIFF8 có sẵn, không chỉ kiểm tra tồn tại tệp.
        string file_path = Path.Combine(Path.GetTempPath(), $"ProjectStatistics_{Guid.NewGuid():N}.xls");
        try
        {
            new ProjectStatisticsExcelService().ExportToXls(file_path, quarter);
            var codec = typeof(ProjectStatisticsExcelService).Assembly.GetType("BUS.XlsWorkbookCodec")!;
            var read = codec.GetMethod("ReadXlsRows", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
            var rows = (List<List<string>>)read.Invoke(null, [file_path])!;
            Program.Assert(rows[3][0] == "Quý 1" && decimal.Parse(rows[3][1]) == 100 &&
                rows[^1][0] == "TỔNG CỘNG" && decimal.Parse(rows[^1][1]) == 300, "Excel round trip must preserve period values and totals.");
        }
        finally { if (File.Exists(file_path)) File.Delete(file_path); }
    }
}
