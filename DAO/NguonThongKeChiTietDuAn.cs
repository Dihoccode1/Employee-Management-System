using System;

namespace DAO;

/// <summary>Dòng dữ liệu Chi tiết dự án gắn với MaDuAn và NgayBatDau của dự án để tổng hợp phụ cấp/thưởng không bị trùng lặp.</summary>
public sealed class NguonThongKeChiTietDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("detailId")]
    public string ChiTietMa { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string MaDuAn { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string TenDuAn { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectStartDate")]
    public DateTime DuAnBatDauNgay { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentName")]
    public string TenPhongBan { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("managerName")]
    public string TenQuanLy { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowance")]
    public decimal PhuCap { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonus")]
    public decimal Thuong { get; set; }
}
