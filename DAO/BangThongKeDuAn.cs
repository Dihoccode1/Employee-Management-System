namespace DAO;

// Dữ liệu dùng chung cho bảng, biểu đồ và xuất Excel trên màn hình thống kê.
public sealed class BangThongKeDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("intervalTitle")]
    public string KhoangTieuDe { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Nam { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime TuNgay { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime DenNgay { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("yearSummary")]
    public TongHopThongKeDuAn NamTongHop { get; init; } = new();
    [System.Text.Json.Serialization.JsonPropertyName("rangeSummary")]
    public TongHopThongKeDuAn KhoangTongHop { get; init; } = new();
    [System.Text.Json.Serialization.JsonPropertyName("rows")]
    public List<DongThongKeDuAnTheoKy> CacDong { get; init; } = [];
}
