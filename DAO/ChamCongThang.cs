namespace DAO;

public sealed record ChamCongThang
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("month")]
    public int Thang { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("year")]
    public int Nam { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("standardWorkDays")]
    public decimal NgayCongChuan { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("actualWorkDays")]
    public decimal NgayDiLam { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("paidLeaveDays")]
    public decimal NgayNghiHuongLuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("unpaidLeaveDays")]
    public decimal NgayNghiKhongLuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("approvedLeaveDays")]
    public decimal NgayNghiCoPhep { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("unapprovedLeaveDays")]
    public decimal NgayNghiKhongPhep { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("overtimeHours")]
    public decimal GioTangCa { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("payrollWorkDays")]
    public decimal NgayCongTinhLuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string TenNhanVien { get; init; } = string.Empty;
}
