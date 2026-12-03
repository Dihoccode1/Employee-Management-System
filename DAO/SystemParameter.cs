using System;

namespace DAO;

/// <summary>Tham số nghiệp vụ dùng chung toàn hệ thống (số ngày công chuẩn, lương cơ bản tối thiểu, ...).</summary>
// Mang dữ liệu tham số hệ thống giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed class SystemParameter
{
    [System.Text.Json.Serialization.JsonPropertyName("code")]
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("valueType")]
    public string ValueType { get; set; } = "DECIMAL";
    [System.Text.Json.Serialization.JsonPropertyName("minValue")]
    public decimal? MinValue { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("maxValue")]
    public decimal? MaxValue { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
