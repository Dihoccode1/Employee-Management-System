namespace DAO;

// Model báo cáo, không thêm cột hay bảng vào SQL Server.
public sealed class BangThongKe
{
    [System.Text.Json.Serialization.JsonPropertyName("reportType")]
    public string BaoCaoLoai { get; init; } = "PROJECT";
    [System.Text.Json.Serialization.JsonPropertyName("title")]
    public string TieuDe { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("unit")]
    public string DonVi { get; init; } = "đ";
    [System.Text.Json.Serialization.JsonPropertyName("numberFormat")]
    public string SoDinhDang { get; init; } = "N0";
    [System.Text.Json.Serialization.JsonPropertyName("groupHeader")]
    public string NhomTieuDe { get; init; } = "Kỳ";
    [System.Text.Json.Serialization.JsonPropertyName("dateBasis")]
    public string NgayCoSo { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("columns")]
    public string[] CacCot { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("intervalTitle")]
    public string KhoangTieuDe { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Nam { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("fromDate")]
    public DateTime TuNgay { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("toDate")]
    public DateTime DenNgay { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("yearTotals")]
    public decimal[] NamCacTong { get; init; } = new decimal[3];
    [System.Text.Json.Serialization.JsonPropertyName("rangeTotals")]
    public decimal[] KhoangCacTong { get; init; } = new decimal[3];
    [System.Text.Json.Serialization.JsonPropertyName("rows")]
    public List<DongBangThongKe> CacDong { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("sourceCount")]
    public int NguonSoLuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("projectSummary")]
    public TongHopThongKeDuAn? DuAnTongHop { get; init; }
}

public sealed class DongBangThongKe
{
    [System.Text.Json.Serialization.JsonPropertyName("label")]
    public string Nhan { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("first")]
    public decimal Dau { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("second")]
    public decimal ThuHai { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("third")]
    public decimal ThuBa { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("values")]
    public decimal[] CacGiaTri => [Dau, ThuHai, ThuBa];
}

public sealed record DinhNghiaBaoCaoThongKe(string Khoa, string TieuDe, string DonVi,
    string[] CacCot, bool HangThang = false, bool TheoPhongBan = false);
