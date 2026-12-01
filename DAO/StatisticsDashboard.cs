namespace DAO;

// Model báo cáo, không thêm cột hay bảng vào SQL Server.
public sealed class StatisticsDashboard
{
    public string ReportType { get; init; } = "PROJECT";
    public string Title { get; init; } = string.Empty;
    public string Unit { get; init; } = "đ";
    public string NumberFormat { get; init; } = "N0";
    public string GroupHeader { get; init; } = "Kỳ";
    public string DateBasis { get; init; } = string.Empty;
    public string[] Columns { get; init; } = [];
    public string IntervalTitle { get; init; } = string.Empty;
    public int Year { get; init; }
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }
    public decimal[] YearTotals { get; init; } = new decimal[3];
    public decimal[] RangeTotals { get; init; } = new decimal[3];
    public List<StatisticsDashboardRow> Rows { get; init; } = [];
    public int SourceCount { get; init; }
    public ProjectStatisticsSummary? ProjectSummary { get; init; }
}

public sealed class StatisticsDashboardRow
{
    public string Label { get; init; } = string.Empty;
    public decimal First { get; set; }
    public decimal Second { get; set; }
    public decimal Third { get; set; }
    public decimal[] Values => [First, Second, Third];
}

public sealed record StatisticsReportDefinition(string Key, string Title, string Unit,
    string[] Columns, bool Monthly = false, bool ByDepartment = false);
