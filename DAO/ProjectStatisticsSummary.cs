using System;
using System.Collections.Generic;

namespace DAO;

/// <summary>Tổng hợp dùng chung giữa màn hình thống kê và báo cáo PDF.</summary>
// Gom ba bảng và các khoản tổng được ProjectStatisticsService.cs trả về cho form và báo cáo PDF.
public sealed class ProjectStatisticsSummary
{
    public string PeriodTitle { get; set; } = string.Empty;
    public string BudgetCriterionTitle { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.Now;

    public List<ProjectStatisticsRow> BudgetRows { get; } = [];
    public decimal TotalBudget { get; set; }

    public List<ProjectStatisticsRow> AllowanceRows { get; } = [];
    public decimal TotalAllowance { get; set; }

    public List<ProjectStatisticsRow> BonusRows { get; } = [];
    public decimal TotalBonus { get; set; }
}
