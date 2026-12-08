using DAO;
using System.Globalization;

namespace BUS;

// Một quy tắc tổng hợp cho bảng, số tổng, biểu đồ và tệp xuất.
public sealed class StatisticsBUS(StatisticsDAO dao, ProjectStatisticsBUS project_service)
{
    public static IReadOnlyList<StatisticsReportDefinition> Reports { get; } =
    [
        new("PROJECT", "Ngân sách, phụ cấp, thưởng dự án", "đ", ["Ngân sách", "Phụ cấp", "Thưởng"]),
        new("PAYROLL", "Bảng lương theo kỳ", "đ", ["Lương thực nhận", "Đã chi trả", "Chưa chi trả"], Monthly: true),
        new("PAYROLL_DEPARTMENT", "Bảng lương theo phòng ban", "đ", ["Lương thực nhận", "Tiền thưởng", "Phụ cấp"], Monthly: true, ByDepartment: true),
        new("EMPLOYEES", "Nhân viên tuyển mới theo phòng ban", "người", ["Tuyển mới", "Còn hoạt động", "Ngừng hoạt động"], ByDepartment: true),
        new("ATTENDANCE", "Chấm công tháng", "ngày công", ["Đi làm", "Nghỉ hưởng lương", "Nghỉ không lương"], Monthly: true)
    ];

    public static StatisticsReportDefinition GetDefinition(string report_type) => Reports.FirstOrDefault(item => item.Key == report_type)
        ?? throw new ArgumentException("Chọn loại thống kê hợp lệ.");

    public async Task<StatisticsDashboard> GetDashboardAsync(string report_type, ProjectStatisticsDashboardFilter filter,
        CancellationToken cancellation_token = default)
    {
        var definition = GetDefinition(report_type);
        ValidateFilter(definition, filter);
        if (report_type == "PROJECT")
            return FromProject(await project_service.GetDashboardAsync(filter, cancellation_token));
        var source = await dao.ReadAsync(report_type, cancellation_token);
        return BuildDashboard(report_type, filter, source);
    }

    public async Task<StatisticsFilterOptions> GetFilterOptionsAsync(string report_type, CancellationToken cancellation_token = default) =>
        report_type == "PROJECT" ? await project_service.GetFilterOptionsAsync(cancellation_token)
            : StatisticsFilterBUS.Options(await dao.ReadAsync(report_type, cancellation_token));

    // Hàm thuần giúp kiểm tra nghiệp vụ mà không ghi dữ liệu vào cơ sở dữ liệu.
    public StatisticsDashboard BuildDashboard(string report_type, ProjectStatisticsDashboardFilter filter, StatisticsSourceData source)
    {
        var definition = GetDefinition(report_type);
        ValidateFilter(definition, filter);
        ArgumentNullException.ThrowIfNull(source);
        if (report_type == "PROJECT") throw new ArgumentException("Thống kê dự án dùng nguồn ProjectStatisticsService.");
        var observations = CreateObservations(report_type, StatisticsFilterBUS.Apply(report_type, source, filter)).ToList();
        var in_range = observations.Where(item => InRange(item, filter.FromDate.Date, filter.ToDate.Date, definition.Monthly)).ToList();
        var in_year = observations.Where(item => InRange(item, new(filter.Year, 1, 1), new(filter.Year, 12, 31), definition.Monthly)).ToList();
        string interval = filter.Interval.Trim().ToUpperInvariant();
        var rows = new List<StatisticsDashboardRow>();
        if (definition.ByDepartment)
        {
            foreach (var group in in_range.GroupBy(item => (item.GroupKey, item.GroupName)).OrderBy(item => item.Key.GroupKey, StringComparer.Ordinal))
                rows.Add(SumRow(group.Key.GroupName, group));
        }
        else
        {
            var periods = in_range.GroupBy(item => PeriodStart(item.Day, interval)).ToDictionary(group => group.Key, group => group.ToList());
            for (DateTime period = PeriodStart(filter.FromDate, interval); period <= filter.ToDate.Date; period = NextPeriod(period, interval))
                rows.Add(SumRow(PeriodLabel(period, interval, filter.FromDate.Year != filter.ToDate.Year), periods.GetValueOrDefault(period) ?? []));
        }
        return new StatisticsDashboard
        {
            ReportType = report_type,
            Title = definition.Title,
            Unit = definition.Unit,
            NumberFormat = report_type is "ATTENDANCE" or "PAYROLL" or "PAYROLL_DEPARTMENT" ? "N2" : "N0",
            Columns = definition.Columns,
            GroupHeader = definition.ByDepartment ? "Phòng ban" : "Kỳ",
            IntervalTitle = definition.ByDepartment ? "phòng ban" : IntervalTitle(interval),
            DateBasis = report_type switch
            {
                "PAYROLL" => "Theo kỳ lương; lấy trọn tháng giao khoảng lọc. Chưa chi trả: mọi trạng thái khác Đã chi trả.",
                "PAYROLL_DEPARTMENT" => "Theo kỳ lương, lấy trọn tháng giao khoảng lọc; phòng ban hiện tại. Thưởng gồm lễ/Tết + dự án; phụ cấp gồm cả 3 khoản.",
                "EMPLOYEES" => "Theo ngày vào làm; nhóm theo phòng ban và cờ hoạt động hiện tại, không phải lịch sử biến động nhân sự.",
                "ATTENDANCE" => "Tổng từ Chấm công tháng; lấy trọn tháng giao khoảng lọc, không cộng thêm ngày nghỉ có phép/không phép lần nữa.",
                _ => throw new ArgumentException("Loại thống kê không hợp lệ.")
            },
            Year = filter.Year,
            FromDate = filter.FromDate.Date,
            ToDate = filter.ToDate.Date,
            YearTotals = Totals(in_year),
            RangeTotals = Totals(in_range),
            Rows = rows,
            SourceCount = in_range.Count
        };
    }

    private static IEnumerable<Observation> CreateObservations(string report_type, StatisticsSourceData source)
    {
        if (report_type is "PAYROLL" or "PAYROLL_DEPARTMENT")
        {
            var employees = source.Employees.ToDictionary(item => item.Id);
            foreach (var item in source.Payroll)
            {
                DateTime date = MonthDate(item.SalaryYear, item.SalaryMonth, item.Id);
                employees.TryGetValue(item.EmployeeId, out var emp);
                var (key, name) = Department(emp);
                bool paid = string.Equals(item.Status.Trim(), "Đã chi trả", StringComparison.OrdinalIgnoreCase);
                yield return report_type == "PAYROLL"
                    ? new(date, key, name, item.NetSalary, paid ? item.NetSalary : 0, paid ? 0 : item.NetSalary)
                    : new(date, key, name, item.NetSalary, item.HolidayBonus + item.ProjectBonus,
                        item.PositionAllowance + item.SeniorityAllowance + item.ProjectAllowance);
            }
        }
        else if (report_type == "EMPLOYEES")
        {
            foreach (var item in source.Employees)
            {
                var (key, name) = Department(item);
                yield return new(item.HireDate, key, name, 1, item.IsActive ? 1 : 0, item.IsActive ? 0 : 1);
            }
        }
        else if (report_type == "ATTENDANCE")
        {
            foreach (var item in source.Attendance)
                yield return new(MonthDate(item.Year, item.Month, item.Id), "", "", item.ActualWorkDays, item.PaidLeaveDays, item.UnpaidLeaveDays);
        }
    }

    private static (string Key, string Name) Department(Employee? emp) => string.IsNullOrWhiteSpace(emp?.DepartmentId)
        ? ("", "Chưa phân phòng") : (emp.DepartmentId, $"{emp.DepartmentId} - {emp.DepartmentName}");

    private static DateTime MonthDate(int year, int month, string id)
    {
        if (year is < 1900 or > 2200 || month is < 1 or > 12)
            throw new InvalidOperationException($"Bản ghi {id} có tháng/năm không hợp lệ. Hãy sửa dữ liệu trước khi thống kê.");
        return new DateTime(year, month, 1);
    }

    private static bool InRange(Observation item, DateTime from_date, DateTime to_date, bool monthly) =>
        item.Day.Date <= to_date && (monthly ? item.Day.AddMonths(1).AddDays(-1).Date : item.Day.Date) >= from_date;

    private static StatisticsDashboardRow SumRow(string label, IEnumerable<Observation> items)
    {
        var totals = Totals(items);
        return new() { Label = label, First = totals[0], Second = totals[1], Third = totals[2] };
    }
    private static decimal[] Totals(IEnumerable<Observation> items)
    {
        decimal[] totals = new decimal[3];
        foreach (var item in items) { totals[0] += item.First; totals[1] += item.Second; totals[2] += item.Third; }
        return totals;
    }

    private static void ValidateFilter(StatisticsReportDefinition definition, ProjectStatisticsDashboardFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.Year is < 1900 or > 2200 || filter.FromDate.Year is < 1900 or > 2200 || filter.ToDate.Year is < 1900 or > 2200)
            throw new ArgumentException("Năm thống kê phải từ 1900 đến 2200.");
        if (filter.ToDate.Date < filter.FromDate.Date) throw new ArgumentException("Đến ngày phải lớn hơn hoặc bằng Từ ngày.");
        string interval = filter.Interval?.Trim().ToUpperInvariant() ?? "";
        if (interval is not ("DAY" or "MONTH" or "QUARTER" or "YEAR")) throw new ArgumentException("Chọn kỳ thống kê hợp lệ.");
        if (definition.Monthly && interval == "DAY") throw new ArgumentException("Dữ liệu lưu theo tháng. Hãy chọn tháng, quý hoặc năm.");
    }

    private static StatisticsDashboard FromProject(ProjectStatisticsDashboard project) => new()
    {
        ReportType = "PROJECT",
        Title = Reports[0].Title,
        Columns = Reports[0].Columns,
        DateBasis = "Theo ngày bắt đầu dự án; phụ cấp/thưởng lấy từ chi tiết dự án.",
        IntervalTitle = project.IntervalTitle,
        Year = project.Year,
        FromDate = project.FromDate,
        ToDate = project.ToDate,
        YearTotals = [project.YearSummary.TotalBudget, project.YearSummary.TotalAllowance, project.YearSummary.TotalBonus],
        RangeTotals = [project.RangeSummary.TotalBudget, project.RangeSummary.TotalAllowance, project.RangeSummary.TotalBonus],
        SourceCount = project.Rows.Sum(row => row.ProjectCount),
        ProjectSummary = project.RangeSummary,
        Rows = project.Rows.Select(row => new StatisticsDashboardRow { Label = row.PeriodName, First = row.Budget, Second = row.Allowance, Third = row.Bonus }).ToList()
    };

    private static DateTime PeriodStart(DateTime date, string interval) => interval switch
    {
        "DAY" => date.Date,
        "MONTH" => new(date.Year, date.Month, 1),
        "QUARTER" => new(date.Year, (date.Month - 1) / 3 * 3 + 1, 1),
        _ => new(date.Year, 1, 1)
    };
    private static DateTime NextPeriod(DateTime date, string interval) => interval switch
    {
        "DAY" => date.AddDays(1),
        "MONTH" => date.AddMonths(1),
        "QUARTER" => date.AddMonths(3),
        _ => date.AddYears(1)
    };
    private static string PeriodLabel(DateTime date, string interval, bool multiple_years) => interval switch
    {
        "DAY" => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        "MONTH" => $"Tháng {date.Month:00}" + (multiple_years ? $"/{date.Year}" : ""),
        "QUARTER" => $"Quý {(date.Month - 1) / 3 + 1}" + (multiple_years ? $"/{date.Year}" : ""),
        _ => date.Year.ToString(CultureInfo.InvariantCulture)
    };
    private static string IntervalTitle(string interval) => interval switch { "DAY" => "ngày", "MONTH" => "tháng", "QUARTER" => "quý", _ => "năm" };
    private sealed record Observation(DateTime Day, string GroupKey, string GroupName, decimal First, decimal Second, decimal Third);
}
