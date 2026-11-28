using System.Globalization;
using System.Text;
using BUS.Reporting;
using DTO.Statistics;

namespace GUI.Reports;

/// <summary>Hộp thoại xem trước tóm tắt báo cáo thống kê dự án và xuất ra tệp PDF [D7].</summary>
// Hiển thị nội dung xem trước và dùng ProjectPdfReportService.cs để lưu báo cáo.
public sealed class ProjectReportPreviewDialog : Form
{
    private readonly ProjectStatisticsSummaryDto _summary;
    private readonly ProjectPdfReportService _pdf_service;

    // TƯ DUY: Nhận bản thống kê và service xuất PDF để dựng cửa sổ xem trước.
    public ProjectReportPreviewDialog(ProjectStatisticsSummaryDto summary, ProjectPdfReportService pdf_service)
    {
        // Bước 1: Giữ bản thống kê để nội dung xem trước và tệp xuất dùng cùng dữ liệu.
        _summary = summary;
        _pdf_service = pdf_service;

        Text = "Xem trước và xuất báo cáo dự án ra PDF";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(780, 560);
        MinimumSize = new Size(640, 440);
        Font = new Font("Segoe UI", 9.5f);

        var preview_box = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10f),
            Text = BuildPreviewText(_summary)
        };

        FlowLayoutPanel bottom_panel = BuildButtons();

        Controls.Add(preview_box);
        Controls.Add(bottom_panel);
    }

    // TƯ DUY: Cho người dùng xem trước hoặc chọn nơi lưu báo cáo PDF.
    private void ExportPdf()
    {
        // Bước 1: Chỉ dùng dữ liệu thống kê hiện có và đường dẫn người dùng xác nhận.
        using var dialog = new SaveFileDialog
        {
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"BaoCaoThongKeDuAn_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _pdf_service.ExportSummaryToPdf(dialog.FileName, _summary);
            MessageBox.Show(this, $"Đã xuất báo cáo PDF thành công:\n{dialog.FileName}", "Xuất PDF",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi xuất báo cáo PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // TƯ DUY: Tạo phần nội dung văn bản cho cửa sổ xem trước.
    private static string BuildPreviewText(ProjectStatisticsSummaryDto summary)
    {
        // Bước 1: Hiển thị số liệu theo từng phần và giữ định dạng tiền.
        var sb = new StringBuilder();
        sb.AppendLine("BÁO CÁO THỐNG KÊ DỰ ÁN THEO KỲ");
        sb.AppendLine($"Kỳ lọc: {summary.PeriodTitle}");
        sb.AppendLine($"Tiêu chí nhóm ngân sách: {summary.BudgetCriterionTitle}");
        sb.AppendLine($"Thời điểm lập: {summary.GeneratedAt:dd/MM/yyyy HH:mm}");
        sb.AppendLine(new string('=', 68));
        sb.AppendLine();

        AppendSection(sb, $"1. NGÂN SÁCH DỰ ÁN (theo {summary.BudgetCriterionTitle})", summary.BudgetRows, summary.TotalBudget);
        AppendSection(sb, "2. PHỤ CẤP DỰ ÁN (từ Chi tiết dự án)", summary.AllowanceRows, summary.TotalAllowance);
        AppendSection(sb, "3. THƯỞNG DỰ ÁN (từ Chi tiết dự án)", summary.BonusRows, summary.TotalBonus);
        return sb.ToString();
    }

    // TƯ DUY: Tạo phần nội dung văn bản cho cửa sổ xem trước.
    private static void AppendSection(StringBuilder sb, string title, IReadOnlyList<ProjectStatisticsRowDto> rows, decimal total)
    {
        // Bước 1: Hiển thị số liệu theo từng phần và giữ định dạng tiền.
        sb.AppendLine(title);
        sb.AppendLine(new string('-', 68));
        if (rows.Count == 0)
        {
            sb.AppendLine("  (Không có dữ liệu)");
        }
        else
        {
            foreach (ProjectStatisticsRowDto row in rows)
                sb.AppendLine($"  - {row.GroupName,-36} | SL: {row.ItemCount,3} | {row.Amount.ToString("N0", CultureInfo.InvariantCulture),15} VNĐ");
        }
        sb.AppendLine($"  => TỔNG CỘNG: {total.ToString("N0", CultureInfo.InvariantCulture)} VNĐ");
        sb.AppendLine();
    }

    // TƯ DUY: Trả về hàng nút xem trước và lưu PDF.
    private FlowLayoutPanel BuildButtons()
    {
        // Bước 1: Gắn nút đóng và nút chọn đường dẫn lưu báo cáo.
        var bottom_panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8)
        };

        var close_button = new Button { Text = "Đóng", AutoSize = true };
        close_button.Click += (_, _) => Close();

        var export_button = new Button { Text = "Lưu tệp PDF...", AutoSize = true };
        export_button.Click += (_, _) => ExportPdf();

        bottom_panel.Controls.Add(close_button);
        bottom_panel.Controls.Add(export_button);
        return bottom_panel;
    }
}
