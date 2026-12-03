namespace DAO;

// Một kỳ của bảng tổng hợp. Ngày phân kỳ là ngày bắt đầu dự án.
public sealed class ProjectPeriodStatisticsRow
{
    [System.Text.Json.Serialization.JsonPropertyName("periodStart")]
    public DateTime PeriodStart { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("periodName")]
    public string PeriodName { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("projectCount")]
    public int ProjectCount { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("budget")]
    public decimal Budget { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("allowance")]
    public decimal Allowance { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonus")]
    public decimal Bonus { get; set; }
}
