namespace DAO;

// Dữ liệu dùng chung cho bảng, biểu đồ và xuất Excel trên màn hình thống kê.
public sealed class ProjectStatisticsDashboard
{
    [System.Text.Json.Serialization.JsonPropertyName("intervalTitle")]
    public string IntervalTitle { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Year { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime FromDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime ToDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("yearSummary")]
    public ProjectStatisticsSummary YearSummary { get; init; } = new();
    [System.Text.Json.Serialization.JsonPropertyName("rangeSummary")]
    public ProjectStatisticsSummary RangeSummary { get; init; } = new();
    [System.Text.Json.Serialization.JsonPropertyName("rows")]
    public List<ProjectPeriodStatisticsRow> Rows { get; init; } = [];
}
