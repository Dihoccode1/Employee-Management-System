namespace DAO;

// Chỉ nạp các nguồn cần cho loại báo cáo được chọn.
public sealed class NguonDuLieuThongKe
{
    [System.Text.Json.Serialization.JsonPropertyName("payroll")]
    public IReadOnlyList<BangLuong> BangLuong { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("employees")]
    public IReadOnlyList<NhanVien> DanhSachNhanVien { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("attendance")]
    public IReadOnlyList<ChamCongThang> ChamCong { get; init; } = [];
}
