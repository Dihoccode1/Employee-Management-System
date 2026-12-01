namespace DAO;

// Bộ lọc của màn hình báo cáo tổng hợp; không phải thuộc tính thêm vào bảng SQL.
public sealed class ProjectStatisticsDashboardFilter
{
    public string Interval { get; set; } = "QUARTER";
    public int Year { get; set; } = DateTime.Today.Year;
    public DateTime FromDate { get; set; } = new(DateTime.Today.Year, 1, 1);
    public DateTime ToDate { get; set; } = DateTime.Today;
    public string BudgetGroupBy { get; set; } = "DEPARTMENT";
}
