using System;

namespace DAO;

/// <summary>Tham số nghiệp vụ dùng chung toàn hệ thống (số ngày công chuẩn, lương cơ bản tối thiểu, ...).</summary>
// Mang dữ liệu tham số hệ thống giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed class ThamSoHeThong
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public string GiaTri { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("valueType")]
    public string GiaTriLoai { get; set; } = "DECIMAL";
    [System.Text.Json.Serialization.JsonPropertyName("minValue")]
    public decimal? ToiThieuGiaTri { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("maxValue")]
    public decimal? ToiDaGiaTri { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("updatedAt")]
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
}
