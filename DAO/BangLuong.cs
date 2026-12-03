namespace DAO;

public sealed record BangLuong
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string MaNhanVien { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceId")]
    public string? PhuCapMa { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("monthlyAttendanceId")]
    public string MaChamCongThang { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("salaryMonth")]
    public int ThangLuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("salaryYear")]
    public int NamLuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("salaryQuarter")]
    public int QuyLuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("workDays")]
    public decimal NgayCong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("holidayBonus")]
    public decimal ThuongLeTet { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("projectBonus")]
    public decimal ThuongDuAn { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("positionAllowance")]
    public decimal PhuCapChucVu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("seniorityAllowance")]
    public decimal PhuCapThamNien { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("projectAllowance")]
    public decimal PhuCapDuAn { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("penalty")]
    public decimal TienPhat { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("penaltyRuleId")]
    public string? MaQuyDinhPhat { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public QuyDinhPhat? QuyDinhPhat { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("penaltyReason")]
    public string LyDoPhat { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("positionAllowanceReason")]
    public string LyDoPhuCapChucVu { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonIgnore]
    public NguonChiTietBangLuong? NguonChiTiet { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("baseSalary")]
    public decimal LuongCoBan { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("netSalary")]
    public decimal LuongThucNhan { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]
    public string TenNhanVien { get; init; } = string.Empty;
}
