using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

/// <summary>
/// Nghiệp vụ thống kê ngân sách, phụ cấp và thưởng dự án theo kỳ [D5, D6].
/// </summary>
// Xử lý nghiệp vụ thống kê dự án cho ManHinhThongKeDuAn.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class ProjectStatisticsBUS
{
    private readonly ProjectStatisticsDAO _data_access;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo dịch vụ.
    public ProjectStatisticsBUS(ProjectStatisticsDAO dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _data_access = dao;
    }

    public async Task<StatisticsFilterOptions> GetFilterOptionsAsync(CancellationToken cancellation_token = default) =>
        StatisticsFilterBUS.Options(await _data_access.GetProjectsAsync(cancellation_token));

    // Chỉ đọc Projects và ProjectDetails một lần cho cả số tổng và các biểu đồ.
    public async Task<ProjectStatisticsDashboard> GetDashboardAsync(
        ProjectStatisticsDashboardFilter filter, CancellationToken cancellation_token = default)
    {
        ValidateDashboardFilter(filter);
        var projects = await _data_access.GetProjectsAsync(cancellation_token);
        var details = await _data_access.GetProjectDetailsForStatsAsync(cancellation_token);
        return BuildDashboard(filter, projects, details);
    }

    public ProjectStatisticsDashboard BuildDashboard(ProjectStatisticsDashboardFilter filter,
        IReadOnlyList<Project> projects, IReadOnlyList<ProjectDetailStatSource> details)
    {
        ValidateDashboardFilter(filter);
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(details);
        projects = StatisticsFilterBUS.Projects(projects, filter);
        var project_ids = projects.Select(project => project.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        details = details.Where(detail => project_ids.Contains(detail.ProjectId)).ToList();
        string interval = filter.Interval.Trim().ToUpperInvariant();
        DateTime from_date = filter.FromDate.Date;
        DateTime to_date = filter.ToDate.Date;
        var report_filter = new ProjectStatisticsFilter
        {
            PeriodType = "DATE_RANGE",
            FromDate = from_date,
            ToDate = to_date,
            Year = filter.Year,
            BudgetGroupBy = filter.BudgetGroupBy
        };
        var range_summary = BuildSummary(report_filter, projects, details);
        var year_summary = BuildSummary(new ProjectStatisticsFilter
        {
            PeriodType = "YEAR",
            Year = filter.Year,
            BudgetGroupBy = filter.BudgetGroupBy
        }, projects, details);

        // Có cả kỳ bằng 0 để bảng thể hiện đúng các khoảng không phát sinh dự án.
        var periods = new SortedDictionary<DateTime, ProjectPeriodStatisticsRow>();
        for (DateTime period = PeriodStart(from_date, interval); period <= to_date;
             period = NextPeriod(period, interval))
        {
            periods.Add(period, new ProjectPeriodStatisticsRow
            {
                PeriodStart = period,
                PeriodName = PeriodName(period, interval, from_date.Year != to_date.Year)
            });
        }
        foreach (Project project in projects)
        {
            if (!IsInPeriod(project.StartDate, from_date, to_date))
                continue;
            var row = periods[PeriodStart(project.StartDate, interval)];
            row.Budget += project.Budget;
            row.ProjectCount++;
        }
        // Tổng hợp chi tiết riêng, tránh cộng ngân sách nhiều lần khi dự án có nhiều chi tiết.
        foreach (ProjectDetailStatSource detail in details)
        {
            if (!IsInPeriod(detail.ProjectStartDate, from_date, to_date))
                continue;
            var row = periods[PeriodStart(detail.ProjectStartDate, interval)];
            row.Allowance += detail.Allowance;
            row.Bonus += detail.Bonus;
        }
        return new ProjectStatisticsDashboard
        {
            Year = filter.Year,
            FromDate = from_date,
            ToDate = to_date,
            IntervalTitle = interval switch { "DAY" => "ngày", "MONTH" => "tháng", "QUARTER" => "quý", _ => "năm" },
            YearSummary = year_summary,
            RangeSummary = range_summary,
            Rows = periods.Values.ToList()
        };
    }

    private static void ValidateDashboardFilter(ProjectStatisticsDashboardFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ValidateYear(filter.Year);
        ValidateYear(filter.FromDate.Year);
        ValidateYear(filter.ToDate.Year);
        if (filter.ToDate.Date < filter.FromDate.Date)
            throw new ArgumentException("Đến ngày phải lớn hơn hoặc bằng Từ ngày.");
        if (filter.Interval?.Trim().ToUpperInvariant() is not ("DAY" or "MONTH" or "QUARTER" or "YEAR"))
            throw new ArgumentException("Chọn thống kê theo ngày, tháng, quý hoặc năm.");
    }

    private static DateTime PeriodStart(DateTime date, string interval) => interval switch
    {
        "DAY" => date.Date,
        "MONTH" => new DateTime(date.Year, date.Month, 1),
        "QUARTER" => new DateTime(date.Year, ((date.Month - 1) / 3) * 3 + 1, 1),
        _ => new DateTime(date.Year, 1, 1)
    };

    private static DateTime NextPeriod(DateTime date, string interval) => interval switch
    {
        "DAY" => date.AddDays(1),
        "MONTH" => date.AddMonths(1),
        "QUARTER" => date.AddMonths(3),
        _ => date.AddYears(1)
    };

    private static string PeriodName(DateTime date, string interval, bool multiple_years) => interval switch
    {
        "DAY" => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        "MONTH" => multiple_years ? $"Tháng {date.Month:00}/{date.Year}" : $"Tháng {date.Month:00}",
        "QUARTER" => multiple_years ? $"Quý {(date.Month - 1) / 3 + 1}/{date.Year}" : $"Quý {(date.Month - 1) / 3 + 1}",
        _ => date.Year.ToString(CultureInfo.InvariantCulture)
    };

    // TƯ DUY: Nhận kỳ thống kê và yêu cầu hủy, trả về báo cáo từ dữ liệu SQL.
    public async Task<ProjectStatisticsSummary> GetSummaryAsync(
        ProjectStatisticsFilter filter,
        CancellationToken cancellation_token = default)
    {
        // Bước 1: Kiểm tra bộ lọc trước khi xác định ngày tính thống kê.
        ArgumentNullException.ThrowIfNull(filter);

        (DateTime? start_inclusive, DateTime? end_inclusive, string period_title) = ResolvePeriodRange(filter);

        // Bước 2: Lấy dự án và chi tiết riêng để tránh cộng trùng khi nối dữ liệu.
        List<Project> all_projects = await _data_access.GetProjectsAsync(cancellation_token);
        List<ProjectDetailStatSource> all_details = await _data_access.GetProjectDetailsForStatsAsync(cancellation_token);

        return BuildSummary(filter, all_projects, all_details, start_inclusive, end_inclusive, period_title);
    }

    // TƯ DUY: Nhận bộ lọc, dự án và chi tiết đã tải, trả về ba bảng thống kê.
    public ProjectStatisticsSummary BuildSummary(
        ProjectStatisticsFilter filter,
        IReadOnlyList<Project> projects,
        IReadOnlyList<ProjectDetailStatSource> details)
    {
        // Bước 1: Kiểm tra bộ lọc trước khi xác định ngày tính thống kê.
        ArgumentNullException.ThrowIfNull(filter);
        (DateTime? start_inclusive, DateTime? end_inclusive, string period_title) = ResolvePeriodRange(filter);
        return BuildSummary(filter, projects, details, start_inclusive, end_inclusive, period_title);
    }

    // TƯ DUY: Nhận dữ liệu và kỳ đã kiểm tra, trả về ba bảng thống kê cùng các tổng.
    private static ProjectStatisticsSummary BuildSummary(
        ProjectStatisticsFilter filter, IReadOnlyList<Project> projects,
        IReadOnlyList<ProjectDetailStatSource> details, DateTime? start, DateTime? end, string period_title)
    {
        // Bước 1: Xác định cột dùng để nhóm ngân sách.
        string group_by = (filter.BudgetGroupBy ?? "DEPARTMENT").Trim().ToUpperInvariant();
        if (group_by != "DEPARTMENT" && group_by != "MANAGER")
        {
            throw new ArgumentException("Tiêu chí nhóm ngân sách phải là Phòng ban (DEPARTMENT) hoặc Người quản lý (MANAGER).");
        }

        bool group_by_department = group_by == "DEPARTMENT";
        ProjectStatisticsSummary summary = new ProjectStatisticsSummary
        {
            PeriodTitle = period_title,
            BudgetCriterionTitle = group_by_department ? "Phòng ban" : "Người quản lý",
            GeneratedAt = DateTime.Now
        };

        // Bước 2: Cộng ngân sách riêng với hai khoản lấy từ chi tiết dự án.
        AddBudgetRows(summary, projects, start, end, group_by_department);
        AddProjectDetailRows(summary, details, start, end);
        return summary;
    }

    // TƯ DUY: Nhận dự án trong kỳ và tiêu chí nhóm, điền bảng ngân sách cùng tổng tiền.
    private static void AddBudgetRows(ProjectStatisticsSummary summary, IReadOnlyList<Project> projects,
        DateTime? start, DateTime? end, bool group_by_department)
    {
        // Bước 1: Gom theo cả mã và tên như dữ liệu gốc, giữ thứ tự xuất hiện của nhóm.
        Dictionary<(string Key, string Name), ProjectStatisticsRow> groups = new();
        List<ProjectStatisticsRow> budget_rows = new List<ProjectStatisticsRow>();
        foreach (Project project in projects)
        {
            if (IsInPeriod(project.StartDate, start, end))
            {
                AddProjectBudget(project, summary, group_by_department, groups, budget_rows);
            }
        }

        // Bước 2: Xếp tiền từ cao xuống thấp, cùng số tiền thì xếp theo tên.
        foreach (ProjectStatisticsRow row in budget_rows.OrderByDescending(row => row.Amount)
                     .ThenBy(row => row.GroupName, StringComparer.OrdinalIgnoreCase))
        {
            summary.BudgetRows.Add(row);
            summary.TotalBudget += row.Amount;
        }
    }

    // TƯ DUY: Nhận một dự án và cộng ngân sách vào nhóm phòng ban hoặc người quản lý.
    private static void AddProjectBudget(Project project, ProjectStatisticsSummary summary,
        bool group_by_department, Dictionary<(string Key, string Name), ProjectStatisticsRow> groups,
        List<ProjectStatisticsRow> budget_rows)
    {
        // Bước 1: Tạo mã và tên nhóm phù hợp với tiêu chí đã chọn.
        string group_key = $"DEPT:{project.DepartmentId}";
        string group_name = string.IsNullOrWhiteSpace(project.DepartmentName) ? $"Phòng #{project.DepartmentId}" : project.DepartmentName;
        if (!group_by_department)
        {
            group_key = $"MGR:{project.ManagerId}";
            group_name = string.IsNullOrWhiteSpace(project.ManagerName) ? $"NV #{project.ManagerId}" : project.ManagerName;
        }

        // Bước 2: Tạo dòng khi gặp nhóm lần đầu, rồi cộng số dự án và tiền.
        if (!groups.TryGetValue((group_key, group_name), out ProjectStatisticsRow? row))
        {
            row = new ProjectStatisticsRow
            {
                PeriodName = summary.PeriodTitle,
                CriterionLabel = summary.BudgetCriterionTitle,
                GroupKey = group_key,
                GroupName = group_name
            };
            groups.Add((group_key, group_name), row);
            budget_rows.Add(row);
        }

        row.ItemCount++;
        row.Amount += project.Budget;
    }

    // TƯ DUY: Nhận chi tiết dự án và kỳ, điền bảng phụ cấp và thưởng.
    private static void AddProjectDetailRows(ProjectStatisticsSummary summary,
        IReadOnlyList<ProjectDetailStatSource> details, DateTime? start, DateTime? end)
    {
        // Bước 1: Lọc theo ngày bắt đầu và gom chi tiết theo cả Ma và tên dự án.
        Dictionary<(string Id, string Name), ProjectDetailTotals> groups = new();
        List<ProjectDetailTotals> detail_totals = new List<ProjectDetailTotals>();
        foreach (ProjectDetailStatSource detail in details)
        {
            if (IsInPeriod(detail.ProjectStartDate, start, end))
            {
                AddDetailAmount(detail, groups, detail_totals);
            }
        }

        // Bước 2: Hiển thị theo Ma và giữ thứ tự xuất hiện khi các Ma bằng nhau.
        foreach (ProjectDetailTotals group in detail_totals.OrderBy(group => group.ProjectId))
        {
            summary.AllowanceRows.Add(CreateProjectDetailRow(summary.PeriodTitle, group, group.TotalAllowance));
            summary.TotalAllowance += group.TotalAllowance;
            summary.BonusRows.Add(CreateProjectDetailRow(summary.PeriodTitle, group, group.TotalBonus));
            summary.TotalBonus += group.TotalBonus;
        }
    }

    // TƯ DUY: Nhận một chi tiết và cộng số tiền vào nhóm dự án của chi tiết đó.
    private static void AddDetailAmount(ProjectDetailStatSource detail,
        Dictionary<(string Id, string Name), ProjectDetailTotals> groups, List<ProjectDetailTotals> detail_totals)
    {
        // Bước 1: Dùng tên thay thế khi dữ liệu cũ thiếu tên dự án.
        string project_name = string.IsNullOrWhiteSpace(detail.ProjectName) ? $"Dự án #{detail.ProjectId}" : detail.ProjectName;
        if (!groups.TryGetValue((detail.ProjectId, project_name), out ProjectDetailTotals? group))
        {
            group = new ProjectDetailTotals { ProjectId = detail.ProjectId, ProjectName = project_name };
            groups.Add((detail.ProjectId, project_name), group);
            detail_totals.Add(group);
        }

        // Bước 2: Cộng từng chi tiết đúng một lần vào hai khoản độc lập.
        group.ItemCount++;
        group.TotalAllowance += detail.Allowance;
        group.TotalBonus += detail.Bonus;
    }

    // TƯ DUY: Nhận kỳ, nhóm dự án và số tiền, trả về một dòng thống kê.
    private static ProjectStatisticsRow CreateProjectDetailRow(string period_title,
        ProjectDetailTotals group, decimal amount)
    {
        // Bước 1: Định dạng mã và tên dự án theo cách bảng thống kê đang hiển thị.
        return new ProjectStatisticsRow
        {
            PeriodName = period_title,
            CriterionLabel = "Dự án",
            GroupKey = group.ProjectId,
            GroupName = $"#{group.ProjectId} - {group.ProjectName}",
            ItemCount = group.ItemCount,
            Amount = amount
        };
    }

    // Giữ các tổng chi tiết dùng chung cho hai bảng trong ThemDuAnChiTietCacDong.
    private sealed class ProjectDetailTotals
    {
        public string ProjectId { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public decimal TotalAllowance { get; set; }
        public decimal TotalBonus { get; set; }
    }

    // TƯ DUY: Nhận ngày cần xét và các mốc tùy chọn, trả về true nếu ngày thuộc kỳ.
    private static bool IsInPeriod(DateTime target_date, DateTime? start_inclusive, DateTime? end_inclusive)
    {
        // Bước 1: So sánh phần ngày với hai mốc đã cung cấp.
        DateTime date = target_date.Date;
        if (start_inclusive.HasValue && date < start_inclusive.Value)
            return false;
        if (end_inclusive.HasValue && date > end_inclusive.Value)
            return false;
        return true;
    }

    // TƯ DUY: Nhận bộ lọc, trả về ngày đầu, ngày cuối và tên kỳ thống kê.
    private static (DateTime? Start, DateTime? End, string Title) ResolvePeriodRange(ProjectStatisticsFilter filter)
    {
        // Bước 1: Chọn cách tính mốc ngày theo loại kỳ người dùng yêu cầu.
        string period_type = (filter.PeriodType ?? "ALL").Trim().ToUpperInvariant();
        switch (period_type)
        {
            case "ALL": return (null, null, "Tất cả thời gian");
            case "DATE_RANGE": return ReadCustomPeriod(filter);
            case "MONTH": return ReadMonthlyPeriod(filter);
            case "QUARTER": return ReadQuarterlyPeriod(filter);
            case "YEAR": return ReadYearlyPeriod(filter);
            default: throw new ArgumentException($"Loại kỳ lọc '{filter.PeriodType}' không hợp lệ.");
        }
    }

    // TƯ DUY: Nhận ngày người dùng chọn, trả về khoảng ngày đã kiểm tra.
    private static (DateTime, DateTime, string) ReadCustomPeriod(ProjectStatisticsFilter filter)
    {
        // Bước 1: Chỉ dùng phần ngày, ngày kết thúc phải từ ngày bắt đầu trở đi.
        DateTime start = filter.FromDate.Date;
        DateTime end = filter.ToDate.Date;
        if (end < start)
        {
            throw new ArgumentException("Ngày kết thúc kỳ lọc phải lớn hơn hoặc bằng ngày bắt đầu.");
        }

        return (start, end, $"Từ {start:dd/MM/yyyy} đến {end:dd/MM/yyyy}");
    }

    // TƯ DUY: Nhận tháng và năm trong bộ lọc, trả về khoảng ngày của tháng.
    private static (DateTime, DateTime, string) ReadMonthlyPeriod(ProjectStatisticsFilter filter)
    {
        // Bước 1: Kiểm tra năm trước rồi mới kiểm tra tháng.
        ValidateYear(filter.Year);
        if (filter.Month < 1 || filter.Month > 12)
        {
            throw new ArgumentException("Tháng thống kê phải nằm trong khoảng từ 1 đến 12.");
        }

        // Bước 2: Ngày cuối tháng đứng trước ngày đầu của tháng tiếp theo.
        DateTime start = new DateTime(filter.Year, filter.Month, 1);
        return (start, start.AddMonths(1).AddDays(-1), $"Tháng {filter.Month:00}/{filter.Year}");
    }

    // TƯ DUY: Nhận quý và năm, trả về khoảng ngày của ba tháng thuộc quý.
    private static (DateTime, DateTime, string) ReadQuarterlyPeriod(ProjectStatisticsFilter filter)
    {
        // Bước 1: Kiểm tra năm và quý trước khi tạo ngày.
        ValidateYear(filter.Year);
        if (filter.Quarter < 1 || filter.Quarter > 4)
        {
            throw new ArgumentException("Quý thống kê phải nằm trong khoảng từ 1 đến 4.");
        }

        // Bước 2: Mỗi quý dài ba tháng tính từ tháng đầu của quý.
        int first_month = (filter.Quarter - 1) * 3 + 1;
        DateTime start = new DateTime(filter.Year, first_month, 1);
        return (start, start.AddMonths(3).AddDays(-1), $"Quý {filter.Quarter}/{filter.Year}");
    }

    // TƯ DUY: Nhận năm trong bộ lọc, trả về khoảng ngày của năm đó.
    private static (DateTime, DateTime, string) ReadYearlyPeriod(ProjectStatisticsFilter filter)
    {
        // Bước 1: Kiểm tra năm rồi dùng mốc 1/1 và 31/12.
        ValidateYear(filter.Year);
        return (new DateTime(filter.Year, 1, 1), new DateTime(filter.Year, 12, 31), $"Năm {filter.Year}");
    }

    // TƯ DUY: Nhận năm và báo lỗi nếu vượt khoảng hỗ trợ thống kê.
    private static void ValidateYear(int year)
    {
        // Bước 1: Giới hạn năm theo khoảng trên màn hình thống kê.
        if (year < 1900 || year > 2200)
            throw new ArgumentException("Năm thống kê phải nằm trong khoảng 1900 - 2200.");
    }
}
