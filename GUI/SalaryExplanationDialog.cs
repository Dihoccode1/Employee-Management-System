using System.Data;
using System.Globalization;
using DAO;

namespace GUI;

internal sealed class SalaryExplanationDialog : Form
{
    public SalaryExplanationDialog(Payroll payroll_record, SalaryComponentExplanation detail)
    {
        Text = $"{detail.Title} - {payroll_record.Id}";
        Name = "SalaryComponentExplanation";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1120, 610);
        MinimumSize = new Size(780, 480);
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(16)
        };
        foreach (float height in new[] { 38f, 30f, 66f })
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.Controls.Add(new Label
        {
            Text = detail.Title, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(44, 68, 92),
            Font = new Font(Font.FontFamily, 15f, FontStyle.Bold)
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = $"{payroll_record.EmployeeName}   |   Mã lương: {payroll_record.Id}   |   Kỳ: {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear}",
            Name = "RecordInformation", Dock = DockStyle.Fill
        }, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = detail.Explanation, Name = "Explanation", Dock = DockStyle.Fill,
            Padding = new Padding(8), BackColor = Color.FromArgb(240, 245, 249)
        }, 0, 2);

        layout.Controls.Add(CreateVoucherContent(detail), 0, 3);

        bool other = detail.SourceTotal is decimal total && total != detail.SavedAmount;
        layout.Controls.Add(new TextBox
        {
            Text = Compare(detail),
            Name = "DoiChieuNguon", Dock = DockStyle.Fill, Margin = new Padding(8),
            ReadOnly = true, Multiline = true, BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical, TabStop = false,
            ForeColor = other || !detail.HasSavedSource ? Color.FromArgb(139, 83, 0) : Color.FromArgb(17, 112, 81),
            BackColor = other || !detail.HasSavedSource ? Color.FromArgb(255, 248, 229) : Color.FromArgb(232, 246, 237)
        }, 0, 4);
        var close_button = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var reopen = new Button { Text = "Đóng", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(95, 32) };
        close_button.Controls.Add(reopen);
        layout.Controls.Add(close_button, 0, 5);
        AcceptButton = CancelButton = reopen;
        Controls.Add(layout);
    }

    // Thông báo ngay trong vùng nội dung, thay vì để bảng trống khiến người dùng tưởng chưa tải.
    internal static Control CreateVoucherContent(SalaryComponentExplanation detail)
    {
        if (detail.Rows.Count == 0)
            return new Label
            {
                Name = "SalaryComponentPeriodNotice", Text = detail.PeriodNotice.Length > 0
                    ? detail.PeriodNotice : "Chưa có chi tiết nguồn của khoản này trong kỳ lương đang xem.",
                Dock = DockStyle.Fill, Padding = new Padding(24), TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(44, 68, 92), BackColor = Color.FromArgb(246, 249, 252), UseMnemonic = false
            };
        if (detail.PeriodNotice.Length == 0) return CreateVoucherTable(detail);
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(new Label
        {
            Name = "SalaryComponentPeriodNotice", Text = detail.PeriodNotice, Dock = DockStyle.Fill,
            Padding = new Padding(8), ForeColor = Color.FromArgb(44, 68, 92),
            BackColor = Color.FromArgb(240, 245, 249), UseMnemonic = false
        }, 0, 0);
        content.Controls.Add(CreateVoucherTable(detail), 0, 1);
        return content;
    }

    // Dùng cùng bảng chứng từ trong pop-up từng ô và cửa sổ Xem chi tiết.
    internal static DataGridView CreateVoucherTable(SalaryComponentExplanation detail)
    {
        var data = new DataTable();
        foreach (string column in detail.Columns) data.Columns.Add(column, typeof(object));
        foreach (var row in detail.Rows)
            data.Rows.Add(row.Select(value => value ?? DBNull.Value).ToArray());
        var grid = new DataGridView
        {
            Name = "SourceDocumentsGrid", Dock = DockStyle.Fill, ReadOnly = true,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
            AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True, Padding = new Padding(4) },
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells, BackgroundColor = Color.White,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, DataSource = data,
            DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True, Padding = new Padding(4) },
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(246, 249, 251) }
        };
        grid.CellFormatting += (_, e) =>
        {
            if (e.Value is decimal number)
            {
                e.Value = number.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"));
                e.CellStyle!.Alignment = DataGridViewContentAlignment.MiddleRight;
                e.FormattingApplied = true;
            }
            else if (e.Value is DateTime date)
            {
                e.Value = date.ToString("dd/MM/yyyy");
                e.FormattingApplied = true;
            }
        };
        void AlignColumns()
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.MinimumWidth = column.HeaderText.Contains("(đ)") ? 140
                    : column.HeaderText.Contains("Lý do") || column.HeaderText.Contains("Chi tiết") || column.HeaderText.Contains("Cách tính") ? 180
                    : column.HeaderText == "Dự án" ? 140 : column.HeaderText.Contains("ngày", StringComparison.OrdinalIgnoreCase) ? 95 : 75;
                column.FillWeight = column.HeaderText.Contains("Lý do") || column.HeaderText.Contains("Chi tiết")
                    || column.HeaderText.Contains("Cách tính") ? 240 : column.HeaderText == "Dự án" ? 180 : 100;
            }
        }
        grid.DataBindingComplete += (_, _) => AlignColumns();
        AlignColumns();
        return grid;
    }

    internal static string Compare(SalaryComponentExplanation detail)
    {
        string saved_count = detail.SavedAmount.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"));
        string source_total = detail.SourceTotal is decimal t
            ? $"   Tổng chi tiết: {t.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"))} {detail.Unit}" : "";
        return $"Đã lưu trên bảng lương: {saved_count} {detail.Unit}{source_total}{Environment.NewLine}{detail.SourceNote}"
            + (detail.PeriodNotice.Length > 0 ? Environment.NewLine + detail.PeriodNotice
                : detail.Rows.Count == 0 ? $"{Environment.NewLine}Chưa có chi tiết nguồn trong kỳ lương đang xem." : "");
    }
}
