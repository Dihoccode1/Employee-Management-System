namespace DAO;

public sealed record PhuCapNhanVien
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceRuleId")]
    public string MaQuyDinhPhuCap { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string? MaDuAn { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceAmount")]
    public decimal SoTienPhuCap { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime NgayBatDau { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("endDate")]
    public DateTime? NgayKetThuc { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("reason")]
    public string LyDo { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("paymentStatus")]
    public string TrangThaiChiTra { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string TenNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("ruleName")]
    public string QuyDinhTen { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string TenDuAn { get; init; } = string.Empty;
}
