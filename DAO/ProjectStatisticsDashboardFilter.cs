namespace DAO;

// Bộ lọc của màn hình báo cáo tổng hợp; không phải thuộc tính thêm vào bảng SQL.
public sealed class ProjectStatisticsDashboardFilter
{
    [System.Text.Json.Serialization.JsonPropertyName("interval")]
    public string Interval { get; set; } = "QUARTER";
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Year { get; set; } = DateTime.Today.Year;
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime FromDate { get; set; } = new(DateTime.Today.Year, 1, 1);
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime ToDate { get; set; } = DateTime.Today;
    [System.Text.Json.Serialization.JsonPropertyName("budgetGroupBy")]
    public string BudgetGroupBy { get; set; } = "DEPARTMENT";
}
