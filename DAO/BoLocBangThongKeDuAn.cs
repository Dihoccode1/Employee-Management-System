namespace DAO;

// Bộ lọc của màn hình báo cáo tổng hợp; không phải thuộc tính thêm vào bảng SQL.
public sealed class BoLocBangThongKeDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("interval")]
    public string Khoang { get; set; } = "QUARTER";
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Nam { get; set; } = DateTime.Today.Year;
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime TuNgay { get; set; } = new(DateTime.Today.Year, 1, 1);
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime DenNgay { get; set; } = DateTime.Today;
    [System.Text.Json.Serialization.JsonPropertyName("budgetGroupBy")]
    public string NganSachNhomTheo { get; set; } = "DEPARTMENT";
}
