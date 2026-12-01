namespace DAO;

// Một kỳ của bảng tổng hợp. Ngày phân kỳ là ngày bắt đầu dự án.
public sealed class ProjectPeriodStatisticsRow
{
    public DateTime PeriodStart { get; init; }
    public string PeriodName { get; init; } = string.Empty;
    public int ProjectCount { get; set; }
    public decimal Budget { get; set; }
    public decimal Allowance { get; set; }
    public decimal Bonus { get; set; }
}
