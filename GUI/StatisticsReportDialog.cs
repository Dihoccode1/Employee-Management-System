using BUS;
using DAO;

namespace GUI;

// Xem đúng bảng đã nạp và xuất PDF với nhãn/đơn vị tương ứng.
internal sealed class StatisticsReportDialog : Form
{
    public StatisticsReportDialog(StatisticsDashboard dashboard, ProjectPdfReportService pdf_service)
    {
        Text = dashboard.Title;
        Size = new Size(1000, 620);
        MinimumSize = new Size(720, 420);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(10) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 85));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.Controls.Add(new Label { Dock = DockStyle.Fill, Text = $"{dashboard.Title}\nTừ {dashboard.FromDate:dd/MM/yyyy} đến {dashboard.ToDate:dd/MM/yyyy} · Đơn vị: {dashboard.Unit}\n{dashboard.DateBasis}" }, 0, 0);
        var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoGenerateColumns = false, BackgroundColor = Color.White };
        grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Label", HeaderText = dashboard.GroupHeader });
        string[] properties = ["First", "Second", "Third"];
        for (int index = 0; index < 3; index++)
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = properties[index], HeaderText = dashboard.Columns[index],
                DefaultCellStyle = new DataGridViewCellStyle { Format = dashboard.NumberFormat, Alignment = DataGridViewContentAlignment.MiddleRight } });
        grid.DataSource = dashboard.Rows;
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(new Label { Dock = DockStyle.Fill, Text = string.Join("\n", dashboard.Columns.Select((column, index) => $"Tổng {column.ToLower()}: {dashboard.RangeTotals[index].ToString(dashboard.NumberFormat)} {dashboard.Unit}")) }, 0, 2);
        var save_button = new Button { Text = "Lưu PDF…", AutoSize = true, Anchor = AnchorStyles.Right };
        save_button.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = $"ThongKe_{dashboard.ReportType}_{dashboard.FromDate:yyyyMMdd}_{dashboard.ToDate:yyyyMMdd}.pdf" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                pdf_service.ExportDashboardToPdf(dialog.FileName, dashboard);
                MessageBox.Show(this, "Đã xuất PDF.", "Báo cáo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Không thể xuất PDF", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        root.Controls.Add(save_button, 0, 3);
        Controls.Add(root);
        TableColumnLayout.Apply(this);
    }
}
