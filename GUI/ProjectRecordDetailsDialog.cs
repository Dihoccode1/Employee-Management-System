using System.Drawing.Drawing2D;
using System.Globalization;
using DAO;

namespace GUI;

// Dùng chung giao diện chỉ đọc; dữ liệu vẫn do BUS/DAO cung cấp như trước.
internal sealed class ProjectRecordDetailsDialog : Form
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly Color Surface = Color.FromArgb(243, 246, 250);
    private static readonly Color Navy = Color.FromArgb(36, 58, 79);
    private static readonly Color Ink = Color.FromArgb(33, 51, 70);
    private static readonly Color Muted = Color.FromArgb(102, 119, 137);
    private static readonly Color Accent = Color.FromArgb(22, 128, 96);
    private readonly Font _heading_font = new("Segoe UI", 18f, FontStyle.Bold);
    private readonly Font _section_font = new("Segoe UI", 10f, FontStyle.Bold);
    private readonly Font _metric_font = new("Segoe UI", 18f, FontStyle.Bold);
    private readonly Font _caption_font = new("Segoe UI", 9f);
    private readonly FlowLayoutPanel _navigation = new()
    {
        Dock = DockStyle.Fill, Padding = new Padding(20, 5, 20, 3), WrapContents = false,
        AutoScroll = true, BackColor = Surface
    };
    private readonly Panel _page_host = new() { Dock = DockStyle.Fill, BackColor = Surface };
    private readonly List<DetailsPage> _pages = [];
    private int _active_page;
    private bool _fonts_disposed;
    private sealed record Metric(string Label, string Value, decimal? Percentage = null);
    private sealed record Section(string Title, (string Label, string? Value)[] Fields, bool FullWidth = false);
    private sealed record DetailsPage(string Name, Control Content)
    {
        public Button? NavigationButton { get; set; }
    }

    private ProjectRecordDetailsDialog(string title, string record, string status, Metric[] metrics, Section[] sections)
    {
        Text = $"{title} — {record}";
        Name = "ProjectRecordDetails";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1040, 740);
        MinimumSize = new Size(800, 580);
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Font;
        ShowInTaskbar = false;
        MinimizeBox = false;
        BackColor = Surface;
        DoubleBuffered = true;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.Controls.Add(CreateHeader(title, record, status), 0, 0);
        layout.Controls.Add(_navigation, 0, 1);
        layout.Controls.Add(_page_host, 0, 2);
        layout.Controls.Add(CreateFooter(), 0, 3);
        Controls.Add(layout);
        AddPage("Tổng quan", CreateOverview(metrics, sections));
    }

    private Control CreateHeader(string title, string record, string status)
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Padding = new Padding(24, 16, 24, 14), BackColor = Navy, Margin = Padding.Empty
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        var identity = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        identity.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        identity.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        identity.Controls.Add(new Label
        {
            Text = title, Name = "DetailsTitle", Dock = DockStyle.Fill, Font = _heading_font,
            ForeColor = Color.White, UseMnemonic = false, Margin = Padding.Empty, AutoEllipsis = true
        }, 0, 0);
        identity.Controls.Add(new Label
        {
            Text = record, Name = "DetailsRecord", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(206, 221, 233),
            UseMnemonic = false, Margin = new Padding(0, 4, 18, 0), AutoEllipsis = true
        }, 0, 1);
        var status_panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(10, 5, 0, 0), Margin = Padding.Empty
        };
        status_panel.Controls.Add(new Label
        {
            Text = "TRẠNG THÁI", AutoSize = true, Font = _caption_font,
            ForeColor = Color.FromArgb(181, 202, 218), Margin = new Padding(0, 0, 0, 7)
        });
        status_panel.Controls.Add(new Label
        {
            Text = Fallback(status), Name = "DetailsStatus", AutoSize = true, MaximumSize = new Size(180, 0),
            Padding = Padding.Empty, Margin = Padding.Empty, Font = _section_font,
            BackColor = Navy, ForeColor = StatusTextColor(status), UseMnemonic = false,
            BorderStyle = BorderStyle.None, Cursor = Cursors.Default
        });
        header.Controls.Add(identity, 0, 0);
        header.Controls.Add(status_panel, 1, 0);
        return header;
    }

    private Control CreateFooter()
    {
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White,
            Padding = new Padding(24, 10, 24, 10), Margin = Padding.Empty
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        footer.Controls.Add(new Label
        {
            Text = "Thông tin chi tiết · Chỉ xem", Dock = DockStyle.Fill,
            ForeColor = Muted, Font = _caption_font, TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        var close_button = new Button
        {
            Text = "Đóng", Name = "CloseDetails", DialogResult = DialogResult.Cancel,
            Dock = DockStyle.Fill, Margin = Padding.Empty, FlatStyle = FlatStyle.Flat,
            BackColor = Navy, ForeColor = Color.White, Cursor = Cursors.Hand, UseVisualStyleBackColor = false
        };
        close_button.FlatAppearance.BorderSize = 0;
        footer.Controls.Add(close_button, 1, 0);
        AcceptButton = CancelButton = close_button;
        return footer;
    }

    private Control CreateOverview(Metric[] metrics, Section[] sections)
    {
        var scroll = new Panel
        {
            Name = "DetailsOverview", Dock = DockStyle.Fill, AutoScroll = true,
            Padding = new Padding(16, 0, 16, 8), BackColor = Surface
        };
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, Margin = Padding.Empty, BackColor = Surface
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var summary = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = metrics.Length, RowCount = 1,
            Height = 96, Margin = Padding.Empty, BackColor = Surface
        };
        for (int column = 0; column < metrics.Length; column++)
        {
            summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / metrics.Length));
            summary.Controls.Add(CreateMetric(metrics[column]), column, 0);
        }
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        content.Controls.Add(summary, 0, 0);
        content.SetColumnSpan(summary, 2);
        int row = 1, column_index = 0;
        foreach (Section section in sections)
        {
            if (section.FullWidth && column_index == 1) { row++; column_index = 0; }
            while (content.RowStyles.Count <= row) content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var card = CreateSection(section);
            content.Controls.Add(card, column_index, row);
            if (section.FullWidth) { content.SetColumnSpan(card, 2); row++; }
            else if (++column_index == 2) { row++; column_index = 0; }
        }
        scroll.Controls.Add(content);
        return scroll;
    }

    private Control CreateMetric(Metric metric)
    {
        var card = new DetailCard { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 16, 10) };
        card.RowCount = 3;
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 6));
        card.Controls.Add(new Label
        {
            Text = metric.Label, AutoSize = true, Font = _caption_font, ForeColor = Muted,
            BackColor = Color.White, Margin = Padding.Empty
        }, 0, 0);
        card.Controls.Add(new Label
        {
            Text = metric.Value, Dock = DockStyle.Fill, Font = _metric_font,
            ForeColor = Ink, BackColor = Color.White, Margin = Padding.Empty, AutoEllipsis = true, UseMnemonic = false
        }, 0, 1);
        if (metric.Percentage is decimal percentage)
        {
            var track = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(229, 237, 243), Margin = Padding.Empty };
            var fill = new Panel { Dock = DockStyle.Left, BackColor = Accent };
            track.Controls.Add(fill);
            track.SizeChanged += (_, _) => fill.Width = (int)(track.ClientSize.Width * Math.Clamp(percentage, 0, 100) / 100);
            card.Controls.Add(track, 0, 2);
        }
        return card;
    }

    private Control CreateSection(Section section)
    {
        var card = new DetailCard
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(16, 14, 16, 12), RowCount = 2
        };
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.Controls.Add(new Label
        {
            Text = section.Title.ToUpper(Vietnamese), AutoSize = true, Font = _section_font,
            ForeColor = Ink, BackColor = Color.White, Margin = new Padding(0, 0, 0, 12), UseMnemonic = false
        }, 0, 0);
        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, Margin = Padding.Empty, BackColor = Color.White
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var values = new List<Label>();
        foreach (var (label, value) in section.Fields)
        {
            int index = fields.RowCount++;
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(new Label
            {
                Text = label, AutoSize = true, MaximumSize = new Size(130, 0), UseMnemonic = false,
                Font = _caption_font, ForeColor = Muted, BackColor = Color.White, Margin = new Padding(0, 4, 8, 6)
            }, 0, index);
            var display = new Label
            {
                Text = Fallback(value), AutoSize = true, UseMnemonic = false,
                ForeColor = Ink, BackColor = Color.White, Margin = new Padding(0, 3, 0, 6)
            };
            values.Add(display);
            fields.Controls.Add(display, 1, index);
        }
        // Chỉ đổi chiều rộng khi cần để nhãn dài xuống dòng mà không tạo vòng lặp bố cục.
        fields.SizeChanged += (_, _) =>
        {
            int width = Math.Max(80, fields.ClientSize.Width - 142);
            foreach (Label value in values)
                if (value.MaximumSize.Width != width) value.MaximumSize = new Size(width, 0);
        };
        card.Controls.Add(fields, 0, 1);
        return card;
    }

    private void AddPage(string name, Control content)
    {
        content.Dock = DockStyle.Fill;
        content.Visible = false;
        _page_host.Controls.Add(content);
        _pages.Add(new DetailsPage(name, content));
        if (_pages.Count == 1)
        {
            // Chỉ có một trang thì đây là tiêu đề thông tin, không phải nút chuyển trang.
            _navigation.Controls.Add(new Label
            {
                Name = "OverviewHeading", Text = name, AutoSize = true, Font = _section_font,
                ForeColor = Ink, BackColor = Surface, Margin = new Padding(3, 7, 0, 0),
                Cursor = Cursors.Default, UseMnemonic = false
            });
        }
        else
        {
            foreach (Label heading in _navigation.Controls.OfType<Label>().ToArray()) heading.Dispose();
            for (int index = 0; index < _pages.Count; index++)
            {
                if (_pages[index].NavigationButton is not null) continue;
                var button = CreateNavigationButton(_pages[index].Name, index);
                _pages[index].NavigationButton = button;
                _navigation.Controls.Add(button);
            }
        }
        ShowPage(_active_page);
    }

    private Button CreateNavigationButton(string name, int index)
    {
        var button = new Button
        {
            Text = name, AutoSize = true, MinimumSize = new Size(112, 33), Height = 33,
            FlatStyle = FlatStyle.Flat, Margin = new Padding(3, 0, 8, 0), Padding = new Padding(12, 0, 12, 0),
            UseVisualStyleBackColor = false, UseMnemonic = false, Cursor = Cursors.Hand
        };
        button.Click += (_, _) => ShowPage(index);
        return button;
    }

    private void ShowPage(int index)
    {
        _active_page = index;
        for (int current = 0; current < _pages.Count; current++)
        {
            var page = _pages[current];
            bool selected = current == index;
            page.Content.Visible = selected;
            if (selected) page.Content.BringToFront();
            if (page.NavigationButton is not Button button) continue;
            button.BackColor = selected ? Accent : Color.White;
            button.ForeColor = selected ? Color.White : Muted;
            button.FlatAppearance.BorderColor = selected ? Accent : Color.FromArgb(215, 225, 234);
        }
    }

    public static ProjectRecordDetailsDialog ForProject(Project item) => new(
        "Chi tiết dự án", RecordName(item.Id, item.Name), item.Status,
        [new("Ngân sách dự án", Money(item.Budget)), new("Ngày bắt đầu", Date(item.StartDate)), new("Hạn hoàn thành", Date(item.Deadline))],
        [
            new("Thông tin dự án", [("Mã dự án", item.Id), ("Tên dự án", item.Name),
                ("Phòng ban", RecordName(item.DepartmentId, item.DepartmentName)), ("Người quản lý", RecordName(item.ManagerId, item.ManagerName))]),
            new("Thời gian thực hiện", [("Ngày bắt đầu", Date(item.StartDate)), ("Hạn hoàn thành", Date(item.Deadline)), ("Ngày kết thúc", Date(item.EndDate))]),
            new("Mô tả dự án", [("Nội dung", item.Description)], true)
        ]);

    public static ProjectRecordDetailsDialog ForAssignment(Assignment item) => new(
        "Chi tiết phân công", RecordName(item.Id, item.EmployeeName), item.Status,
        [new("Tiến độ thực hiện", Progress(item.CompletionPercentage), item.CompletionPercentage),
            new("Điểm đóng góp", item.ContributionScore.ToString("0.##", Vietnamese)), new("Hạn hoàn thành", Date(item.Deadline))],
        [
            new("Thông tin phân công", [("Mã phân công", item.Id), ("Nhân viên", RecordName(item.EmployeeId, item.EmployeeName)),
                ("Dự án", RecordName(item.ProjectId, item.ProjectName)), ("Công việc", RecordName(item.TaskId, item.TaskName))]),
            new("Thời gian thực hiện", [("Ngày phân công", Date(item.AssignedDate)), ("Ngày bắt đầu", Date(item.StartDate)),
                ("Hạn hoàn thành", Date(item.Deadline)), ("Ngày hoàn thành", Date(item.CompletedDate))]),
            new("Ghi chú phân công", [("Nội dung", item.Notes)], true)
        ]);

    public static ProjectRecordDetailsDialog ForTask(ProjectTask item, IReadOnlyList<Assignment> assignments)
    {
        var dialog = new ProjectRecordDetailsDialog("Chi tiết công việc", RecordName(item.Id, item.Name), item.Status,
            [new("Tiến độ công việc", Progress(item.CompletionPercentage), item.CompletionPercentage),
                new("Mức độ ưu tiên", Fallback(item.Priority)), new("Thời lượng dự kiến", item.EstimatedHours.ToString("0.##", Vietnamese) + " giờ")],
            [
                new("Thông tin công việc", [("Mã công việc", item.Id), ("Tên công việc", item.Name),
                    ("Dự án", RecordName(item.ProjectId, item.ProjectName)), ("Mã chi tiết dự án", item.ProjectDetailId)]),
                new("Kế hoạch thực hiện", [("Loại công việc", item.Type), ("Ngày bắt đầu", Date(item.StartDate)),
                    ("Hạn hoàn thành", Date(item.Deadline)), ("Ngày hoàn thành", Date(item.CompletedDate))]),
                new("Phân công & ghi chú", [("Người thực hiện", assignments.Count == 0 ? "Chưa phân công" :
                        string.Join("   •   ", assignments.Select(a => RecordName(a.EmployeeId, a.EmployeeName)).Distinct())),
                    ("Mô tả", item.Description), ("Ghi chú", item.Notes)], true)
            ]);
        dialog.AddTable("Phân công", "Công việc này chưa có phân công.",
            [("Mã phân công", 100), ("Nhân viên", 240), ("Tiến độ", 80), ("Trạng thái", 150), ("Hạn hoàn thành", 110)],
            assignments.Select(a => new[]
            { a.Id, RecordName(a.EmployeeId, a.EmployeeName), Progress(a.CompletionPercentage), a.Status, Date(a.Deadline) }));
        return dialog;
    }

    public static ProjectRecordDetailsDialog ForProjectWork(Project item, IEnumerable<ProjectTask> tasks, IEnumerable<Assignment> assignments)
    {
        var assignees = assignments.ToLookup(a => a.TaskId, a => RecordName(a.EmployeeId, a.EmployeeName), StringComparer.OrdinalIgnoreCase);
        var dialog = ForProject(item);
        dialog.AddTable("Công việc & phân công", "Dự án này chưa có công việc.",
            [("Mã CV", 100), ("Công việc", 235), ("Người được phân công", 260), ("Tiến độ", 85), ("Trạng thái", 140), ("Mã chi tiết", 110)],
            tasks.Select(task => new[]
            {
                task.Id, task.Name, assignees[task.Id].Any() ? string.Join(Environment.NewLine, assignees[task.Id].Distinct()) : "Chưa phân công",
                Progress(task.CompletionPercentage), task.Status, task.ProjectDetailId
            }));
        dialog.ShowPage(1);
        return dialog;
    }

    private void AddTable(string name, string empty_message, (string Name, int Weight)[] columns, IEnumerable<string[]> rows)
    {
        var data = rows.ToList();
        var page = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 8, 24, 16), BackColor = Surface };
        var card = new DetailCard { Dock = DockStyle.Fill, Padding = new Padding(16), RowCount = 2, Margin = Padding.Empty };
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.Controls.Add(new Label
        {
            Text = $"{name}  ·  {data.Count} bản ghi", Dock = DockStyle.Fill, Font = _section_font,
            ForeColor = Ink, BackColor = Color.White, UseMnemonic = false
        }, 0, 0);
        if (data.Count == 0)
            card.Controls.Add(new Label
            {
                Text = empty_message, Name = "EmptyDetails", Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, BackColor = Color.White
            }, 0, 1);
        else
        {
            var grid = new DataGridView
            {
                Name = "RelatedRecords", Dock = DockStyle.Fill, ReadOnly = true, RowHeadersVisible = false, MultiSelect = false,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, BackgroundColor = Color.White,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None, GridColor = Color.FromArgb(232, 238, 243),
                ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText
            };
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(233, 239, 245), ForeColor = Navy, Font = _section_font,
                Padding = new Padding(8, 10, 8, 10), SelectionBackColor = Color.FromArgb(233, 239, 245), SelectionForeColor = Navy
            };
            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White, ForeColor = Ink, SelectionBackColor = Color.FromArgb(221, 237, 248), SelectionForeColor = Navy,
                WrapMode = DataGridViewTriState.True, Padding = new Padding(8, 8, 8, 8)
            };
            grid.RowTemplate.MinimumHeight = 44;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            foreach (var (header, weight) in columns)
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = header, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable,
                    MinimumWidth = header.Contains("Tiến độ") ? 88 : 105
                });
            foreach (var row in data) grid.Rows.Add(row);
            card.Controls.Add(grid, 0, 1);
        }
        page.Controls.Add(card);
        AddPage(name, page);
    }

    private static Color StatusTextColor(string status)
    {
        string value = status.Trim().ToUpperInvariant();
        if (value.Contains("HOÀN THÀNH")) return Color.FromArgb(148, 229, 196);
        if (value.Contains("HỦY") || value.Contains("DỪNG") || value.Contains("QUÁ HẠN"))
            return Color.FromArgb(255, 181, 171);
        if (value.Contains("CHƯA") || value.Contains("CHỜ") || value.Contains("TẠM"))
            return Color.FromArgb(255, 215, 144);
        return Color.FromArgb(176, 213, 245);
    }

    private static string Fallback(string? value) => string.IsNullOrWhiteSpace(value) ? "Chưa có thông tin" : value;
    private static string Date(DateTime? value) => value?.ToString("dd/MM/yyyy", Vietnamese) ?? "Chưa cập nhật";
    private static string Money(decimal value) => value.ToString("#,0.##", Vietnamese) + " đ";
    private static string Progress(decimal value) => value.ToString("0.##", Vietnamese) + "%";
    private static string RecordName(string id, string name) =>
        string.IsNullOrWhiteSpace(id) ? name : string.IsNullOrWhiteSpace(name) ? id : $"{id} — {name}";

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && !_fonts_disposed)
        {
            _fonts_disposed = true;
            _heading_font.Dispose(); _section_font.Dispose(); _metric_font.Dispose(); _caption_font.Dispose();
        }
    }

    private sealed class DetailCard : TableLayoutPanel
    {
        public DetailCard()
        {
            ColumnCount = 1;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            BackColor = Color.White;
            Margin = new Padding(8);
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs args)
        {
            args.Graphics.Clear(Surface);
            if (Width < 16 || Height < 16) return;
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var outline = new GraphicsPath();
            const int diameter = 14;
            outline.AddArc(0, 0, diameter, diameter, 180, 90);
            outline.AddArc(Width - diameter - 1, 0, diameter, diameter, 270, 90);
            outline.AddArc(Width - diameter - 1, Height - diameter - 1, diameter, diameter, 0, 90);
            outline.AddArc(0, Height - diameter - 1, diameter, diameter, 90, 90);
            outline.CloseFigure();
            using var fill = new SolidBrush(Color.White);
            using var border = new Pen(Color.FromArgb(218, 228, 237));
            args.Graphics.FillPath(fill, outline);
            args.Graphics.DrawPath(border, outline);
        }
    }
}
