namespace DAO;

// Model báo cáo, không thêm cột hay bảng vào SQL Server.
public sealed class StatisticsDashboard
{
    [System.Text.Json.Serialization.JsonPropertyName("reportType")]
    public string ReportType { get; init; } = "PROJECT";
    [System.Text.Json.Serialization.JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("unit")]
    public string Unit { get; init; } = "đ";
    [System.Text.Json.Serialization.JsonPropertyName("numberFormat")]
    public string NumberFormat { get; init; } = "N0";
    [System.Text.Json.Serialization.JsonPropertyName("groupHeader")]
    public string GroupHeader { get; init; } = "Kỳ";
    [System.Text.Json.Serialization.JsonPropertyName("dateBasis")]
    public string DateBasis { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("columns")]
    public string[] Columns { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("intervalTitle")]
    public string IntervalTitle { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Year { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime FromDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime ToDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("yearTotals")]
    public decimal[] YearTotals { get; init; } = new decimal[3];
    [System.Text.Json.Serialization.JsonPropertyName("rangeTotals")]
    public decimal[] RangeTotals { get; init; } = new decimal[3];
    [System.Text.Json.Serialization.JsonPropertyName("rows")]
    public List<StatisticsDashboardRow> Rows { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("sourceCount")]
    public int SourceCount { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("projectSummary")]
    public ProjectStatisticsSummary? ProjectSummary { get; init; }
}

public sealed class StatisticsDashboardRow
{
    [System.Text.Json.Serialization.JsonPropertyName("label")]
    public string Label { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("first")]
    public decimal First { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("second")]
    public decimal Second { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("third")]
    public decimal Third { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("values")]
    public decimal[] Values => [First, Second, Third];
}

public sealed record StatisticsReportDefinition(string Key, string Title, string Unit,
    string[] Columns, bool Monthly = false, bool ByDepartment = false);
