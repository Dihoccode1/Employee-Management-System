using System.Globalization;
using BUS;
using DAO;

namespace GUI;

// Chỉ trình bày dữ liệu đã được BUS lọc đúng phòng ban; không ghi SQL hoặc sửa bản ghi.
internal sealed class DepartmentDetailsDialog : Form
{
    private static readonly Color Navy = Color.FromArgb(36, 58, 79);
    private static readonly Color Surface = Color.FromArgb(243, 246, 250);
    private static readonly Color Accent = Color.FromArgb(22, 128, 96);
    private readonly Font _title_font = new("Segoe UI", 17f, FontStyle.Bold);
    private readonly Font _section_font = new("Segoe UI", 10f, FontStyle.Bold);
    private readonly Font _metric_font = new("Segoe UI", 17f, FontStyle.Bold);
    private readonly RecordDetailsReport _pdf_report;
    private sealed record ExcelExportData(string Title, string FileName, string[] Columns, object?[][] Rows);
    private readonly Dictionary<TabPage, ExcelExportData> _excel_exports = [];
    private readonly Button _export_button = new()
    {
        Name = "ExportDepartmentDetails", Text = "Xuất PDF", Dock = DockStyle.Fill,
        Margin = new Padding(0, 0, 10, 0), Cursor = Cursors.Hand
    };
    private readonly TabControl _tabs = new()
    {
        Name = "DepartmentDetailsTabs", Dock = DockStyle.Fill, DrawMode = TabDrawMode.OwnerDrawFixed,
        Padding = new Point(14, 7), Multiline = false, Margin = new Padding(20, 4, 20, 12)
    };

    public DepartmentDetailsDialog(Department department, IReadOnlyList<Employee> employees, IReadOnlyList<Project> projects)
    {
        _pdf_report = new RecordDetailsReport
        {
            RecordId = department.Id, Title = "CHI TIẾT PHÒNG BAN", Subtitle = $"{department.Id} - {department.Name}"
        };
        Text = $"Chi tiết phòng ban — {department.Id} - {department.Name}";
        Name = "DepartmentDetails";
        ClientSize = new Size(1060, 720);
        MinimumSize = new Size(800, 540);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 10f);
        BackColor = Surface;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Navy,
            Padding = new Padding(24, 14, 24, 14), Margin = Padding.Empty
        };
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Controls.Add(new Label
        {
            Text = "Chi tiết phòng ban", Dock = DockStyle.Fill, Font = _title_font,
            ForeColor = Color.White, Margin = Padding.Empty, UseMnemonic = false
        }, 0, 0);
        header.Controls.Add(new Label
        {
            Text = $"{department.Id} — {department.Name}", Dock = DockStyle.Fill, AutoEllipsis = true,
            ForeColor = Color.FromArgb(206, 221, 233), Margin = Padding.Empty, UseMnemonic = false
        }, 0, 1);
        layout.Controls.Add(header, 0, 0);
        var metrics = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
            Padding = new Padding(20, 12, 20, 8), Margin = Padding.Empty
        };
        string budget = projects.Sum(item => item.Budget).ToString("#,0.##", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
        var summaries = new[] { ("Nhân viên trong phòng", employees.Count.ToString()), ("Dự án thuộc phòng", projects.Count.ToString()), ("Tổng ngân sách dự án", budget) };
        for (int index = 0; index < summaries.Length; index++)
        {
            metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / summaries.Length));
            metrics.Controls.Add(CreateMetric(summaries[index].Item1, summaries[index].Item2), index, 0);
        }
        layout.Controls.Add(metrics, 0, 1);
        AddOverview(department);
        var summary = new RecordDetailsSection { Title = "TỔNG QUAN" };
        foreach (var (caption, value) in summaries) summary.Fields.Add(new(caption, value));
        _pdf_report.Sections.Add(summary);
        AddRecords("Nhân viên", "DepartmentDetailsEmployees", "Phòng ban này chưa có nhân viên.", employees,
            [(nameof(Employee.Id), "Mã NV", null), (nameof(Employee.FullName), "Họ và tên", null),
                (nameof(Employee.PositionName), "Chức vụ", null), (nameof(Employee.HireDate), "Ngày vào làm", "dd/MM/yyyy"),
                (nameof(Employee.PhoneNumber), "Điện thoại", null), (nameof(Employee.Email), "Email", null), (nameof(Employee.Status), "Trạng thái", null)],
            item => { using var dialog = new EmployeeDetailsDialog(item); dialog.ShowDialog(this); });
        AddRecords("Dự án", "DepartmentDetailsProjects", "Phòng ban này chưa có dự án.", projects,
            [(nameof(Project.Id), "Mã dự án", null), (nameof(Project.Name), "Tên dự án", null),
                (nameof(Project.ManagerName), "Người quản lý", null), (nameof(Project.Status), "Trạng thái", null),
                (nameof(Project.Budget), "Ngân sách", "N0"), (nameof(Project.StartDate), "Ngày bắt đầu", "dd/MM/yyyy"),
                (nameof(Project.Deadline), "Hạn hoàn thành", "dd/MM/yyyy"), (nameof(Project.EndDate), "Ngày kết thúc", "dd/MM/yyyy")],
            item => { using var dialog = ProjectRecordDetailsDialog.ForProject(item); dialog.ShowDialog(this); });
        _tabs.DrawItem += DrawTab;
        _tabs.SelectedIndexChanged += (_, _) => _export_button.Text = _tabs.SelectedTab is not null
            && _excel_exports.ContainsKey(_tabs.SelectedTab) ? "Xuất Excel" : "Xuất PDF";
        layout.Controls.Add(_tabs, 0, 2);
        layout.Controls.Add(CreateFooter(), 0, 3);
        Controls.Add(layout);
    }

    private Control CreateMetric(string caption, string value)
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White,
            Padding = new Padding(14, 6, 14, 6), Margin = new Padding(4, 0, 4, 0)
        };
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.Controls.Add(new Label { Text = caption, AutoSize = true, ForeColor = Color.DimGray, Margin = Padding.Empty }, 0, 0);
        card.Controls.Add(new Label
        {
            Text = value, Dock = DockStyle.Fill, Font = _metric_font, ForeColor = Navy,
            Margin = Padding.Empty, AutoEllipsis = true
        }, 0, 1);
        return card;
    }

    private void AddOverview(Department department)
    {
        var page = new TabPage("Thông tin") { BackColor = Color.White, Padding = new Padding(20) };
        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        string[] names = ["Mã phòng ban", "Tên phòng ban", "Mô tả"];
        string[] values = [department.Id, department.Name, string.IsNullOrWhiteSpace(department.Description) ? "Chưa có mô tả." : department.Description];
        var section = new RecordDetailsSection { Title = "THÔNG TIN PHÒNG BAN" };
        for (int index = 0; index < names.Length; index++)
        {
            section.Fields.Add(new(names[index], values[index]));
            fields.Controls.Add(new Label
            {
                Text = names[index], Dock = DockStyle.Fill, ForeColor = Color.DimGray,
                Padding = new Padding(0, 4, 0, 0), UseMnemonic = false
            }, 0, index);
            fields.Controls.Add(new TextBox
            {
                Name = "DepartmentDetailField" + index, Text = values[index], Dock = DockStyle.Fill,
                ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = Navy,
                Multiline = true, ScrollBars = index == 2 ? ScrollBars.Vertical : ScrollBars.None
            }, 1, index);
        }
        _pdf_report.Sections.Add(section);
        page.Controls.Add(fields);
        _tabs.TabPages.Add(page);
    }

    private void AddRecords<T>(string title, string name, string empty_message, IReadOnlyList<T> records,
        (string Property, string Title, string? Format)[] columns, Action<T> open_details)
    {
        var page = new TabPage($"{title} ({records.Count})") { BackColor = Color.White, Padding = new Padding(12) };
        // Giữ ngân sách là số; ngày xuất theo định dạng đang xem. Xuất đủ cả những dòng đang cuộn khuất.
        var export_rows = records.Select(item => columns.Select(column =>
        {
            object? value = typeof(T).GetProperty(column.Property)!.GetValue(item);
            return value is DateTime date ? (object)date.ToString(column.Format, CultureInfo.GetCultureInfo("vi-VN")) : value;
        }).ToArray()).ToArray();
        _excel_exports.Add(page, new(title, $"{(typeof(T) == typeof(Employee) ? "NhanVien" : "DuAn")}PhongBan_{_pdf_report.RecordId}.xlsx",
            columns.Select(column => column.Property == nameof(Project.Budget) ? column.Title + " (đ)" : column.Title).ToArray(), export_rows));
        if (records.Count == 0)
            page.Controls.Add(new Label
            {
                Name = "Empty" + name, Text = empty_message, Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.DimGray
            });
        else
        {
            var grid = new DataGridView
            {
                Name = name, Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None, EnableHeadersVisualStyles = false
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(233, 239, 245);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.Font = _section_font;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 249, 252);
            grid.RowTemplate.Height = 30;
            foreach (var (property, caption, format) in columns)
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    DataPropertyName = property, HeaderText = caption,
                    DefaultCellStyle = new DataGridViewCellStyle { Format = format ?? "" }
                });
            grid.DataSource = records.ToList();
            grid.CellDoubleClick += (_, args) =>
            {
                if (args.RowIndex >= 0 && grid.Rows[args.RowIndex].DataBoundItem is T item) open_details(item);
            };
            grid.KeyDown += (_, args) =>
            {
                if (args.KeyCode != Keys.Enter || grid.CurrentRow?.DataBoundItem is not T item) return;
                args.Handled = args.SuppressKeyPress = true;
                open_details(item);
            };
            page.Controls.Add(grid);
            TableColumnLayout.Apply(grid);
        }
        _tabs.TabPages.Add(page);
    }

    private Control CreateFooter()
    {
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.White,
            Padding = new Padding(24, 9, 24, 9), Margin = Padding.Empty
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        footer.Controls.Add(new Label
        {
            Text = "Chỉ xem · Nhấp đúp nhân viên hoặc dự án để xem chi tiết", Dock = DockStyle.Fill,
            ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true
        }, 0, 0);
        _export_button.Click += (_, _) => ExportSelectedTab();
        footer.Controls.Add(_export_button, 1, 0);
        var close = new Button
        {
            Text = "Đóng", DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill,
            BackColor = Navy, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = Padding.Empty,
            UseVisualStyleBackColor = false, Cursor = Cursors.Hand
        };
        close.FlatAppearance.BorderSize = 0;
        footer.Controls.Add(close, 2, 0);
        CancelButton = close;
        return footer;
    }

    private void ExportSelectedTab()
    {
        if (_tabs.SelectedTab is null || !_excel_exports.TryGetValue(_tabs.SelectedTab, out var data))
        {
            RecordDetailsPdfExport.Save(this, _pdf_report, $"ChiTietPhongBan_{_pdf_report.RecordId}.pdf");
            return;
        }
        using var dialog = new SaveFileDialog
        {
            Title = "Xuất Excel - " + data.Title, Filter = "Excel (*.xlsx)|*.xlsx", DefaultExt = "xlsx",
            AddExtension = true, OverwritePrompt = true, CheckPathExists = true, FileName = data.FileName
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            new RecordListExcelBUS().ExportXlsx(dialog.FileName, data.Title, _pdf_report.Subtitle, data.Columns, data.Rows);
            MessageBox.Show(this, "Đã xuất Excel:\n" + dialog.FileName, "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            MessageBox.Show(this, "Không thể xuất Excel.\n" + error.Message, "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DrawTab(object? sender, DrawItemEventArgs args)
    {
        using var brush = new SolidBrush(args.Index == _tabs.SelectedIndex ? Accent : Navy);
        args.Graphics.FillRectangle(brush, args.Bounds);
        TextRenderer.DrawText(args.Graphics, _tabs.TabPages[args.Index].Text, Font, args.Bounds, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) { _title_font.Dispose(); _section_font.Dispose(); _metric_font.Dispose(); }
    }
}
