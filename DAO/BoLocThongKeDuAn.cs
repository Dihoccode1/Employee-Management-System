using System;

namespace DAO;

/// <summary>Tiêu chí lọc theo kỳ và nhóm tổng hợp cho thống kê dự án.</summary>
// Mang kỳ và tiêu chí thống kê từ ManHinhThongKeDuAn.cs sang ThongKeDuAnBUS.cs.
public sealed class BoLocThongKeDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("periodType")]
    /// <summary>ALL | DATE_RANGE | MONTH | QUARTER | YEAR</summary>
    public string KyLoai { get; set; } = "ALL";
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime TuNgay { get; set; } = new DateTime(DateTime.Today.Year, 1, 1);
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime DenNgay { get; set; } = DateTime.Today;
    [System.Text.Json.Serialization.JsonPropertyName("month")]
    public int Thang { get; set; } = DateTime.Today.Month;
    [System.Text.Json.Serialization.JsonPropertyName("quarter")]
    public int Quy { get; set; } = ((DateTime.Today.Month - 1) / 3) + 1;
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Nam { get; set; } = DateTime.Today.Year;
    [System.Text.Json.Serialization.JsonPropertyName("budgetGroupBy")]

    /// <summary>DEPARTMENT | MANAGER</summary>
    public string NganSachNhomTheo { get; set; } = "DEPARTMENT";
}
