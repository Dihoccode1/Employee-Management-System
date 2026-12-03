using System;
using System.Collections.Generic;

namespace DAO;

/// <summary>Tổng hợp dùng chung giữa màn hình thống kê và báo cáo PDF.</summary>
// Gom ba bảng và các khoản tổng được ThongKeDuAnBUS.cs trả về cho màn hình và báo cáo PDF.
public sealed class ProjectStatisticsSummary
{
    [System.Text.Json.Serialization.JsonPropertyName("periodTitle")]
    public string PeriodTitle { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("budgetCriterionTitle")]
    public string BudgetCriterionTitle { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("generatedAt")]
    public DateTime GeneratedAt { get; set; } = DateTime.Now;
    [System.Text.Json.Serialization.JsonPropertyName("budgetRows")]

    public List<ProjectStatisticsRow> BudgetRows { get; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("totalBudget")]
    public decimal TotalBudget { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceRows")]

    public List<ProjectStatisticsRow> AllowanceRows { get; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("totalAllowance")]
    public decimal TotalAllowance { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonusRows")]

    public List<ProjectStatisticsRow> BonusRows { get; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("totalBonus")]
    public decimal TotalBonus { get; set; }
}
