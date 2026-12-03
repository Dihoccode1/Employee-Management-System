namespace DAO;

public sealed record KhenThuongNhanVien
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("rewardRuleId")]
    public string MaQuyDinhThuong { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string? MaDuAn { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("rewardDate")]
    public DateTime NgayThuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("reason")]
    public string LyDo { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("rewardAmount")]
    public decimal SoTienThuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("paymentStatus")]
    public string TrangThaiChiTra { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string TenNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("ruleName")]
    public string QuyDinhTen { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string TenDuAn { get; init; } = string.Empty;
}
