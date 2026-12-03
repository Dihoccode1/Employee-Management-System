namespace DAO;

/// <summary>Một dòng kết quả thống kê (ngân sách, phụ cấp hoặc thưởng dự án theo kỳ).</summary>
// Mang số lượng và số tiền của một nhóm từ ThongKeDuAnBUS.cs đến giao diện và báo cáo PDF.
public sealed class ProjectStatisticsRow
{
    [System.Text.Json.Serialization.JsonPropertyName("periodName")]
    public string PeriodName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("criterionLabel")]
    public string CriterionLabel { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("groupKey")]
    public string GroupKey { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("groupName")]
    public string GroupName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("itemCount")]
    public int ItemCount { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("amount")]
    public decimal Amount { get; set; }
}
