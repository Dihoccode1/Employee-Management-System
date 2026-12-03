using System;

namespace DAO;

/// <summary>Dòng dữ liệu Chi tiết dự án gắn với MaDuAn và NgayBatDau của dự án để tổng hợp phụ cấp/thưởng không bị trùng lặp.</summary>
public sealed class ProjectDetailStatSource
{
    [System.Text.Json.Serialization.JsonPropertyName("detailId")]
    public string DetailId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectId")]
    public string ProjectId { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectName")]
    public string ProjectName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectStartDate")]
    public DateTime ProjectStartDate { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentName")]
    public string DepartmentName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("managerName")]
    public string ManagerName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowance")]
    public decimal Allowance { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonus")]
    public decimal Bonus { get; set; }
}
