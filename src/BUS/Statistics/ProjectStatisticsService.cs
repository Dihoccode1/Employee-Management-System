using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DAO.Statistics;
using DTO.ProjectManagement.Projects;
using DTO.Statistics;

namespace BUS.Statistics;

/// <summary>
/// Nghiệp vụ thống kê ngân sách, phụ cấp và thưởng dự án theo kỳ [D5, D6].
/// </summary>
// Xử lý nghiệp vụ thống kê dự án cho ProjectStatisticsForm.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class ProjectStatisticsService
{
    private readonly ProjectStatisticsDao _dataAccess;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo service.
    public ProjectStatisticsService(ProjectStatisticsDao dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _dataAccess = dao;
    }

    // TƯ DUY: Nhận kỳ thống kê và yêu cầu hủy, trả về báo cáo từ dữ liệu SQL.
    public async Task<ProjectStatisticsSummaryDto> GetSummaryAsync(
        ProjectStatisticsFilterDto filter,
        CancellationToken cancellation_token = default)
    {
        // Bước 1: Kiểm tra bộ lọc trước khi xác định ngày tính thống kê.
        ArgumentNullException.ThrowIfNull(filter);

        (DateTime? start_inclusive, DateTime? end_inclusive, string period_title) = ResolvePeriodRange(filter);

        // Bước 2: Lấy dự án và chi tiết riêng để tránh cộng trùng khi nối dữ liệu.
        List<ProjectDto> all_projects = await _dataAccess.GetProjectsAsync(cancellation_token);
        List<ProjectDetailStatSourceDto> all_details = await _dataAccess.GetProjectDetailsForStatsAsync(cancellation_token);

        return BuildSummary(filter, all_projects, all_details, start_inclusive, end_inclusive, period_title);
    }

    // TƯ DUY: Nhận bộ lọc, dự án và chi tiết đã tải, trả về ba bảng thống kê.
    public ProjectStatisticsSummaryDto BuildSummary(
        ProjectStatisticsFilterDto filter,
        IReadOnlyList<ProjectDto> projects,
        IReadOnlyList<ProjectDetailStatSourceDto> details)
    {
        // Bước 1: Kiểm tra bộ lọc trước khi xác định ngày tính thống kê.
        ArgumentNullException.ThrowIfNull(filter);
        (DateTime? start_inclusive, DateTime? end_inclusive, string period_title) = ResolvePeriodRange(filter);
        return BuildSummary(filter, projects, details, start_inclusive, end_inclusive, period_title);
    }

    // TƯ DUY: Nhận dữ liệu và kỳ đã kiểm tra, trả về ba bảng thống kê cùng các tổng.
    private static ProjectStatisticsSummaryDto BuildSummary(
        ProjectStatisticsFilterDto filter, IReadOnlyList<ProjectDto> projects,
        IReadOnlyList<ProjectDetailStatSourceDto> details, DateTime? start, DateTime? end, string periodTitle)
    {
        // Bước 1: Xác định cột dùng để nhóm ngân sách.
        string groupBy = (filter.BudgetGroupBy ?? "DEPARTMENT").Trim().ToUpperInvariant();
        if (groupBy != "DEPARTMENT" && groupBy != "MANAGER")
        {
            throw new ArgumentException("Tiêu chí nhóm ngân sách phải là Phòng ban (DEPARTMENT) hoặc Người quản lý (MANAGER).");
        }

        bool groupByDepartment = groupBy == "DEPARTMENT";
        ProjectStatisticsSummaryDto summary = new ProjectStatisticsSummaryDto
        {
            PeriodTitle = periodTitle,
            BudgetCriterionTitle = groupByDepartment ? "Phòng ban" : "Người quản lý",
            GeneratedAt = DateTime.Now
        };

        // Bước 2: Cộng ngân sách riêng với hai khoản lấy từ chi tiết dự án.
        AddBudgetRows(summary, projects, start, end, groupByDepartment);
        AddProjectDetailRows(summary, details, start, end);
        return summary;
    }

    // TƯ DUY: Nhận dự án trong kỳ và tiêu chí nhóm, điền bảng ngân sách cùng tổng tiền.
    private static void AddBudgetRows(ProjectStatisticsSummaryDto summary, IReadOnlyList<ProjectDto> projects,
        DateTime? start, DateTime? end, bool groupByDepartment)
    {
        // Bước 1: Gom theo cả mã và tên như dữ liệu gốc, giữ thứ tự xuất hiện của nhóm.
        Dictionary<(string Key, string Name), ProjectStatisticsRowDto> groups = new();
        List<ProjectStatisticsRowDto> budgetRows = new List<ProjectStatisticsRowDto>();
        foreach (ProjectDto project in projects)
        {
            if (IsInPeriod(project.StartDate, start, end))
            {
                AddProjectBudget(project, summary, groupByDepartment, groups, budgetRows);
            }
        }

        // Bước 2: Xếp tiền từ cao xuống thấp, cùng số tiền thì xếp theo tên.
        foreach (ProjectStatisticsRowDto row in budgetRows.OrderByDescending(row => row.Amount)
                     .ThenBy(row => row.GroupName, StringComparer.OrdinalIgnoreCase))
        {
            summary.BudgetRows.Add(row);
            summary.TotalBudget += row.Amount;
        }
    }

    // TƯ DUY: Nhận một dự án và cộng ngân sách vào nhóm phòng ban hoặc người quản lý.
    private static void AddProjectBudget(ProjectDto project, ProjectStatisticsSummaryDto summary,
        bool groupByDepartment, Dictionary<(string Key, string Name), ProjectStatisticsRowDto> groups,
        List<ProjectStatisticsRowDto> budgetRows)
    {
        // Bước 1: Tạo mã và tên nhóm phù hợp với tiêu chí đã chọn.
        string groupKey = $"DEPT:{project.DepartmentId}";
        string groupName = string.IsNullOrWhiteSpace(project.DepartmentName) ? $"Phòng #{project.DepartmentId}" : project.DepartmentName;
        if (!groupByDepartment)
        {
            groupKey = $"MGR:{project.ManagerId}";
            groupName = string.IsNullOrWhiteSpace(project.ManagerName) ? $"NV #{project.ManagerId}" : project.ManagerName;
        }

        // Bước 2: Tạo dòng khi gặp nhóm lần đầu, rồi cộng số dự án và tiền.
        if (!groups.TryGetValue((groupKey, groupName), out ProjectStatisticsRowDto? row))
        {
            row = new ProjectStatisticsRowDto
            {
                PeriodName = summary.PeriodTitle, CriterionLabel = summary.BudgetCriterionTitle,
                GroupKey = groupKey, GroupName = groupName
            };
            groups.Add((groupKey, groupName), row);
            budgetRows.Add(row);
        }

        row.ItemCount++;
        row.Amount += project.Budget;
    }

    // TƯ DUY: Nhận chi tiết dự án và kỳ, điền bảng phụ cấp và thưởng.
    private static void AddProjectDetailRows(ProjectStatisticsSummaryDto summary,
        IReadOnlyList<ProjectDetailStatSourceDto> details, DateTime? start, DateTime? end)
    {
        // Bước 1: Lọc theo ngày bắt đầu và gom chi tiết theo cả Id và tên dự án.
        Dictionary<(int Id, string Name), ProjectDetailTotals> groups = new();
        List<ProjectDetailTotals> detailTotals = new List<ProjectDetailTotals>();
        foreach (ProjectDetailStatSourceDto detail in details)
        {
            if (IsInPeriod(detail.ProjectStartDate, start, end))
            {
                AddDetailAmount(detail, groups, detailTotals);
            }
        }

        // Bước 2: Hiển thị theo Id và giữ thứ tự xuất hiện khi các Id bằng nhau.
        foreach (ProjectDetailTotals group in detailTotals.OrderBy(group => group.ProjectId))
        {
            summary.AllowanceRows.Add(CreateProjectDetailRow(summary.PeriodTitle, group, group.TotalAllowance));
            summary.TotalAllowance += group.TotalAllowance;
            summary.BonusRows.Add(CreateProjectDetailRow(summary.PeriodTitle, group, group.TotalBonus));
            summary.TotalBonus += group.TotalBonus;
        }
    }

    // TƯ DUY: Nhận một chi tiết và cộng số tiền vào nhóm dự án của chi tiết đó.
    private static void AddDetailAmount(ProjectDetailStatSourceDto detail,
        Dictionary<(int Id, string Name), ProjectDetailTotals> groups, List<ProjectDetailTotals> detailTotals)
    {
        // Bước 1: Dùng tên thay thế khi dữ liệu cũ thiếu tên dự án.
        string projectName = string.IsNullOrWhiteSpace(detail.ProjectName) ? $"Dự án #{detail.ProjectId}" : detail.ProjectName;
        if (!groups.TryGetValue((detail.ProjectId, projectName), out ProjectDetailTotals? group))
        {
            group = new ProjectDetailTotals { ProjectId = detail.ProjectId, ProjectName = projectName };
            groups.Add((detail.ProjectId, projectName), group);
            detailTotals.Add(group);
        }

        // Bước 2: Cộng từng chi tiết đúng một lần vào hai khoản độc lập.
        group.ItemCount++;
        group.TotalAllowance += detail.Allowance;
        group.TotalBonus += detail.Bonus;
    }

    // TƯ DUY: Nhận kỳ, nhóm dự án và số tiền, trả về một dòng thống kê.
    private static ProjectStatisticsRowDto CreateProjectDetailRow(string periodTitle,
        ProjectDetailTotals group, decimal amount)
    {
        // Bước 1: Định dạng mã và tên dự án theo cách bảng thống kê đang hiển thị.
        return new ProjectStatisticsRowDto
        {
            PeriodName = periodTitle, CriterionLabel = "Dự án",
            GroupKey = group.ProjectId.ToString(CultureInfo.InvariantCulture),
            GroupName = $"#{group.ProjectId} - {group.ProjectName}",
            ItemCount = group.ItemCount, Amount = amount
        };
    }

    // Giữ các tổng chi tiết dùng chung cho hai bảng trong AddProjectDetailRows.
    private sealed class ProjectDetailTotals
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public decimal TotalAllowance { get; set; }
        public decimal TotalBonus { get; set; }
    }

    // TƯ DUY: Nhận ngày cần xét và các mốc tùy chọn, trả về true nếu ngày thuộc kỳ.
    private static bool IsInPeriod(DateTime target_date, DateTime? start_inclusive, DateTime? end_inclusive)
    {
        // Bước 1: So sánh phần ngày với hai mốc đã cung cấp.
        DateTime day = target_date.Date;
        if (start_inclusive.HasValue && day < start_inclusive.Value)
            return false;
        if (end_inclusive.HasValue && day > end_inclusive.Value)
            return false;
        return true;
    }

    // TƯ DUY: Nhận bộ lọc, trả về ngày đầu, ngày cuối và tên kỳ thống kê.
    private static (DateTime? Start, DateTime? End, string Title) ResolvePeriodRange(ProjectStatisticsFilterDto filter)
    {
        // Bước 1: Chọn cách tính mốc ngày theo loại kỳ người dùng yêu cầu.
        string periodType = (filter.PeriodType ?? "ALL").Trim().ToUpperInvariant();
        switch (periodType)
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
    private static (DateTime, DateTime, string) ReadCustomPeriod(ProjectStatisticsFilterDto filter)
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
    private static (DateTime, DateTime, string) ReadMonthlyPeriod(ProjectStatisticsFilterDto filter)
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
    private static (DateTime, DateTime, string) ReadQuarterlyPeriod(ProjectStatisticsFilterDto filter)
    {
        // Bước 1: Kiểm tra năm và quý trước khi tạo ngày.
        ValidateYear(filter.Year);
        if (filter.Quarter < 1 || filter.Quarter > 4)
        {
            throw new ArgumentException("Quý thống kê phải nằm trong khoảng từ 1 đến 4.");
        }

        // Bước 2: Mỗi quý dài ba tháng tính từ tháng đầu của quý.
        int firstMonth = (filter.Quarter - 1) * 3 + 1;
        DateTime start = new DateTime(filter.Year, firstMonth, 1);
        return (start, start.AddMonths(3).AddDays(-1), $"Quý {filter.Quarter}/{filter.Year}");
    }

    // TƯ DUY: Nhận năm trong bộ lọc, trả về khoảng ngày của năm đó.
    private static (DateTime, DateTime, string) ReadYearlyPeriod(ProjectStatisticsFilterDto filter)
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
