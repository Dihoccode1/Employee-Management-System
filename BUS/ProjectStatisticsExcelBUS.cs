using DAO;

namespace BUS;

// Xuất đúng dữ liệu đang hiển thị, dùng bộ ghi XLS hiện có của dự án.
public sealed class ProjectStatisticsExcelBUS
{
    public void ExportToXls(string file_path, StatisticsDashboard dashboard)
    {
        ArgumentNullException.ThrowIfNull(dashboard);
        if (string.IsNullOrWhiteSpace(file_path)) throw new ArgumentException("Chọn đường dẫn xuất Excel.");
        if (dashboard.Rows.Count > 65530) throw new ArgumentException("Quá giới hạn dòng XLS. Hãy rút ngắn khoảng ngày.");
        var rows = new List<IReadOnlyList<object?>>
        {
            new object?[] { dashboard.Title },
            new object?[] { "Từ ngày", dashboard.FromDate, "Đến ngày", dashboard.ToDate },
            new object?[] { dashboard.DateBasis },
            new object?[] { "Đơn vị", dashboard.Unit },
            new object?[] { dashboard.GroupHeader, dashboard.Columns[0], dashboard.Columns[1], dashboard.Columns[2] }
        };
        foreach (var row in dashboard.Rows)
            rows.Add(new object?[] { row.Label, row.First, row.Second, row.Third });
        rows.Add(new object?[] { "TỔNG CỘNG", dashboard.RangeTotals[0], dashboard.RangeTotals[1], dashboard.RangeTotals[2] });
        XlsWorkbookCodec.WriteXls(file_path, "Statistics", rows);
    }

    public void ExportToXls(string file_path, ProjectStatisticsDashboard dashboard)
    {
        ArgumentNullException.ThrowIfNull(dashboard);
        if (string.IsNullOrWhiteSpace(file_path))
            throw new ArgumentException("Chọn đường dẫn xuất Excel.");
        if (dashboard.Rows.Count > 65532)
            throw new ArgumentException("Tệp XLS hỗ trợ tối đa 65.536 dòng. Hãy rút ngắn khoảng ngày hoặc chọn thống kê theo tháng/quý.");

        var rows = new List<IReadOnlyList<object?>>
        {
            new object?[] { "BÁO CÁO THỐNG KÊ DỰ ÁN" },
            new object?[] { "Từ ngày", dashboard.FromDate, "Đến ngày", dashboard.ToDate },
            new object?[] { "Kỳ", "Ngân sách (VNĐ)", "Phụ cấp (VNĐ)", "Thưởng (VNĐ)" }
        };
        foreach (var row in dashboard.Rows)
            rows.Add(new object?[] { row.PeriodName, row.Budget, row.Allowance, row.Bonus });
        rows.Add(new object?[] { "TỔNG CỘNG", dashboard.RangeSummary.TotalBudget,
            dashboard.RangeSummary.TotalAllowance, dashboard.RangeSummary.TotalBonus });
        XlsWorkbookCodec.WriteXls(file_path, "ProjectStatistics", rows);
    }
}
