using System.Globalization;
using DAO;

namespace GUI;

internal sealed class ProjectRecordDetailsDialog : Form
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly string _title;
    private readonly string _record;

    private ProjectRecordDetailsDialog(string title, string record, (string Label, string? Value)[] fields)
    {
        _title = title;
        _record = record;
        Text = $"{title} — {record}";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(960, 620);
        MinimumSize = new Size(580, 430);
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleMode = AutoScaleMode.Font;
        ShowInTaskbar = false;
        MinimizeBox = false;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _tabs.Margin = new Padding(10, 6, 10, 0);
        layout.Controls.Add(_tabs, 0, 0);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, RowCount = fields.Length, Padding = new Padding(8, 0, 8, 8)
        };
        int labelWidth = fields.Max(field => TextRenderer.MeasureText(field.Label, Font).Width) + 20;
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, labelWidth));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var values = new List<Label>();
        for (int row = 0; row < fields.Length; row++)
        {
            var (label, value) = fields[row];
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(new Label
            {
                Text = label, AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 4, 6, 4)
            }, 0, row);
            var display = new Label
            {
                Text = string.IsNullOrWhiteSpace(value) ? "—" : value, AutoSize = true,
                UseMnemonic = false, Margin = new Padding(3, 4, 6, 4)
            };
            values.Add(display);
            table.Controls.Add(display, 1, row);
        }
        void WrapValues()
        {
            int width = Math.Max(80, scroll.Width - labelWidth - table.Padding.Horizontal -
                SystemInformation.VerticalScrollBarWidth - 12);
            foreach (Label value in values) value.MaximumSize = new Size(width, 0);
        }
        scroll.SizeChanged += (_, _) => WrapValues();
        scroll.Controls.Add(table);
        AddPage("Tổng quan", scroll);

        var close = new Button { Text = "Đóng", DialogResult = DialogResult.Cancel, Size = new Size(100, 32) };
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10, 6, 10, 6)
        };
        footer.Controls.Add(close);
        layout.Controls.Add(footer, 0, 1);
        Controls.Add(layout);
        CancelButton = close;
        ActiveControl = close;
    }

    private void AddPage(string tabName, Control content)
    {
        var page = new TabPage(tabName) { BackColor = Color.White, Padding = new Padding(12) };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label
        {
            Text = _title.ToUpper(Vietnamese), AutoSize = true, UseMnemonic = false,
            Margin = new Padding(8, 5, 8, 3),
            Font = new Font(Font.FontFamily, 12f, FontStyle.Bold), ForeColor = Color.FromArgb(35, 61, 82)
        }, 0, 0);
        var record = new Label
        {
            Text = _record, AutoSize = true, UseMnemonic = false,
            Margin = new Padding(8, 0, 8, 12), ForeColor = Color.FromArgb(55, 79, 99)
        };
        layout.Controls.Add(record, 0, 1);
        layout.SizeChanged += (_, _) => record.MaximumSize = new Size(Math.Max(80, layout.ClientSize.Width - 16), 0);
        layout.Controls.Add(content, 0, 2);
        page.Controls.Add(layout);
        _tabs.TabPages.Add(page);
    }

    public static ProjectRecordDetailsDialog ForAssignment(Assignment item) =>
        new("Chi tiết phân công", item.Id,
        [
            ("Mã phân công", item.Id),
            ("Dự án", RecordName(item.ProjectId, item.ProjectName)),
            ("Công việc", RecordName(item.TaskId, item.TaskName)),
            ("Nhân viên", RecordName(item.EmployeeId, item.EmployeeName)),
            ("Tiến độ", Progress(item.CompletionPercentage)),
            ("Trạng thái", item.Status),
            ("Điểm đóng góp", item.ContributionScore.ToString("0.##", Vietnamese)),
            ("Ngày phân công", Date(item.AssignedDate)),
            ("Ngày bắt đầu", Date(item.StartDate)),
            ("Hạn hoàn thành", Date(item.Deadline)),
            ("Ngày hoàn thành", Date(item.CompletedDate)),
            ("Ghi chú", item.Notes)
        ]);

    public static ProjectRecordDetailsDialog ForTask(ProjectTask item, IReadOnlyList<Assignment> assignments)
    {
        var dialog = new ProjectRecordDetailsDialog("Chi tiết công việc", RecordName(item.Id, item.Name),
        [
            ("Mã công việc", item.Id),
            ("Tên công việc", item.Name),
            ("Dự án", RecordName(item.ProjectId, item.ProjectName)),
            ("Mã chi tiết dự án", item.ProjectDetailId),
            ("Tiến độ công việc", Progress(item.CompletionPercentage)),
            ("Trạng thái", item.Status),
            ("Người được phân công", assignments.Count == 0 ? "Chưa phân công" :
                string.Join(Environment.NewLine, assignments.Select(a => RecordName(a.EmployeeId, a.EmployeeName)).Distinct())),
            ("Loại công việc", item.Type),
            ("Mức độ ưu tiên", item.Priority),
            ("Ngày bắt đầu", Date(item.StartDate)),
            ("Hạn hoàn thành", Date(item.Deadline)),
            ("Ngày hoàn thành", Date(item.CompletedDate)),
            ("Số giờ dự kiến", item.EstimatedHours.ToString("0.##", Vietnamese)),
            ("Mô tả", item.Description),
            ("Ghi chú", item.Notes)
        ]);
        dialog.AddTable("Phân công", "Công việc này chưa có phân công.",
            [("Mã phân công", 100), ("Nhân viên", 240), ("Tiến độ", 80), ("Trạng thái", 150), ("Hạn hoàn thành", 110)],
            assignments.Select(a => new[]
            {
                a.Id, RecordName(a.EmployeeId, a.EmployeeName), Progress(a.CompletionPercentage), a.Status, Date(a.Deadline)
            }));
        return dialog;
    }

    public static ProjectRecordDetailsDialog ForProject(Project item) =>
        new("Chi tiết dự án", RecordName(item.Id, item.Name),
        [
            ("Mã dự án", item.Id),
            ("Tên dự án", item.Name),
            ("Phòng ban", RecordName(item.DepartmentId, item.DepartmentName)),
            ("Người quản lý", RecordName(item.ManagerId, item.ManagerName)),
            ("Trạng thái", item.Status),
            ("Ngân sách", item.Budget.ToString("#,0.##", Vietnamese) + " đ"),
            ("Ngày bắt đầu", Date(item.StartDate)),
            ("Hạn hoàn thành", Date(item.Deadline)),
            ("Ngày kết thúc", Date(item.EndDate)),
            ("Mô tả", item.Description)
        ]);

    public static ProjectRecordDetailsDialog ForProjectWork(Project item, IEnumerable<ProjectTask> tasks,
        IEnumerable<Assignment> assignments)
    {
        var assignees = assignments.ToLookup(a => a.TaskId, a => RecordName(a.EmployeeId, a.EmployeeName),
            StringComparer.OrdinalIgnoreCase);
        var dialog = ForProject(item);
        dialog.AddTable("Công việc và phân công", "Dự án này chưa có công việc.",
            [("Mã CV", 100), ("Công việc", 235), ("Người được phân công", 260),
                ("Tiến độ", 85), ("Trạng thái", 140), ("Mã chi tiết", 110)],
            tasks.Select(task =>
            {
                var names = assignees[task.Id];
                return new[]
                {
                    task.Id, task.Name,
                    names.Any() ? string.Join(Environment.NewLine, names.Distinct()) : "Chưa phân công",
                    Progress(task.CompletionPercentage), task.Status, task.ProjectDetailId
                };
            }));
        dialog._tabs.SelectedIndex = 1;
        return dialog;
    }

    private void AddTable(string tabName, string emptyMessage, (string Name, int Weight)[] columns,
        IEnumerable<string[]> rows)
    {
        var data = rows.ToList();
        if (data.Count == 0)
        {
            AddPage(tabName, new Label
            {
                Text = emptyMessage, Dock = DockStyle.Fill, Padding = new Padding(8, 6, 0, 0)
            });
            return;
        }

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, RowHeadersVisible = false, MultiSelect = false,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, BackgroundColor = Color.White,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, EnableHeadersVisualStyles = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 237, 246);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5, 4, 5, 4);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(243, 247, 251);
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle.Padding = new Padding(5, 3, 5, 3);
        foreach (var (name, weight) in columns)
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = name, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable,
                MinimumWidth = Math.Max(96, TextRenderer.MeasureText(name, Font).Width + 20)
            });
        foreach (var row in data) grid.Rows.Add(row);
        grid.VisibleChanged += (_, _) =>
        {
            if (grid.Visible) grid.BeginInvoke(grid.ClearSelection);
        };
        AddPage(tabName, grid);
    }

    private static string Date(DateTime? value) => value?.ToString("dd/MM/yyyy", Vietnamese) ?? "—";
    private static string Progress(decimal value) => value.ToString("0.##", Vietnamese) + "%";
    private static string RecordName(string id, string name) =>
        string.IsNullOrWhiteSpace(id) ? name : string.IsNullOrWhiteSpace(name) ? id : $"{id} — {name}";
}
