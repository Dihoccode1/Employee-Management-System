namespace DAO;

// Bộ lọc của màn hình báo cáo tổng hợp; không phải thuộc tính thêm vào bảng SQL.
public sealed class ProjectStatisticsDashboardFilter
{
    public string DepartmentId { get; set; } = "";
    public string EmployeeId { get; set; } = "";
    public string ManagerId { get; set; } = "";
    public string PositionId { get; set; } = "";
    public string Status { get; set; } = "";
    public bool? IsActive { get; set; }
    public bool? HasPenalty { get; set; }
    public bool? HasOvertime { get; set; }
    public decimal? AmountFrom { get; set; }
    public decimal? AmountTo { get; set; }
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
