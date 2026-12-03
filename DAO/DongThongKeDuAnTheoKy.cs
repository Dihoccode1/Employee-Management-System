namespace DAO;

// Một kỳ của bảng tổng hợp. Ngày phân kỳ là ngày bắt đầu dự án.
public sealed class DongThongKeDuAnTheoKy
{
    [System.Text.Json.Serialization.JsonPropertyName("periodStart")]
    public DateTime KyBatDau { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("periodName")]
    public string KyTen { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectCount")]
    public int DuAnSoLuong { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("budget")]
    public decimal NganSach { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("allowance")]
    public decimal PhuCap { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonus")]
    public decimal Thuong { get; set; }
}
