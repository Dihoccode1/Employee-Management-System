namespace DAO;

// Dữ liệu dùng chung cho bảng, biểu đồ và xuất Excel trên màn hình thống kê.
public sealed class ProjectStatisticsDashboard
{
    public string IntervalTitle { get; init; } = string.Empty;
    public int Year { get; init; }
    public DateTime FromDate { get; init; }
    public DateTime ToDate { get; init; }
    public ProjectStatisticsSummary YearSummary { get; init; } = new();
    public ProjectStatisticsSummary RangeSummary { get; init; } = new();
    public List<ProjectPeriodStatisticsRow> Rows { get; init; } = [];
}
