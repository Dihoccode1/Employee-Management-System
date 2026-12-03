using System;

namespace DAO;

/// <summary>Tiêu chí lọc theo kỳ và nhóm tổng hợp cho thống kê dự án.</summary>
// Mang kỳ và tiêu chí thống kê từ ManHinhThongKeDuAn.cs sang ThongKeDuAnBUS.cs.
public sealed class ProjectStatisticsFilter
{
    [System.Text.Json.Serialization.JsonPropertyName("periodType")]
    /// <summary>ALL | DATE_RANGE | MONTH | QUARTER | YEAR</summary>
    public string PeriodType { get; set; } = "ALL";
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime FromDate { get; set; } = new DateTime(DateTime.Today.Year, 1, 1);
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime ToDate { get; set; } = DateTime.Today;
    [System.Text.Json.Serialization.JsonPropertyName("month")]
    public int Month { get; set; } = DateTime.Today.Month;
    [System.Text.Json.Serialization.JsonPropertyName("quarter")]
    public int Quarter { get; set; } = ((DateTime.Today.Month - 1) / 3) + 1;
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Year { get; set; } = DateTime.Today.Year;
    [System.Text.Json.Serialization.JsonPropertyName("budgetGroupBy")]

    /// <summary>DEPARTMENT | MANAGER</summary>
    public string BudgetGroupBy { get; set; } = "DEPARTMENT";
}
