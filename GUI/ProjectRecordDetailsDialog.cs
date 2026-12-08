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
    private readonly RecordDetailsReport? _pdf_report;
    private readonly string? _pdf_file_name;
    private Button? _excel_export_button;
    private ColumnStyle? _excel_export_column;
    private readonly FlowLayoutPanel _task_actions=new() {Dock=DockStyle.Fill,WrapContents=false,Visible=false};
    private ColumnStyle? _task_actions_column;
    private List<ProjectTask>? _project_tasks;
    private sealed record Metric(string Label, string Value, decimal? Percentage = null);
    private sealed record Section(string Title, (string Label, string? Value)[] Fields, bool FullWidth = false);
    private sealed record DetailsPage(string Name, Control Content, Action? ExportExcel = null)
    {
        public Button? NavigationButton { get; set; }
    }

    private ProjectRecordDetailsDialog(string title, string record, string status, Metric[] metrics, Section[] sections,
        string? export_id = null, string? pdf_file_name = null)
    {
        if (export_id is not null)
        {
            _pdf_file_name = pdf_file_name ?? $"Project_{export_id}.pdf";
            _pdf_report = new RecordDetailsReport { RecordId = export_id, Title = title.ToUpper(Vietnamese), Subtitle = record };
            var summary = new RecordDetailsSection { Title = "TỔNG QUAN" };
            summary.Fields.Add(new RecordDetailsField("Trạng thái", Fallback(status)));
            summary.Fields.AddRange(metrics.Select(metric => new RecordDetailsField(metric.Label, metric.Value)));
            _pdf_report.Sections.Add(summary);
            foreach (var section in sections)
            {
                var information = new RecordDetailsSection { Title = section.Title };
                information.Fields.AddRange(section.Fields.Select(field => new RecordDetailsField(field.Label, Fallback(field.Value))));
                _pdf_report.Sections.Add(information);
            }
        }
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
            Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, BackColor = Color.White,
            Padding = new Padding(24, 10, 24, 10), Margin = Padding.Empty
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, _pdf_report is null ? 0 : 124));
        _excel_export_column = new ColumnStyle(SizeType.Absolute, 0);
        footer.ColumnStyles.Add(_excel_export_column);
        _task_actions_column=new ColumnStyle(SizeType.Absolute,0);
        footer.ColumnStyles.Add(_task_actions_column);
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
        if (_pdf_report is not null)
        {
            var export_button = new Button
            {
                Name = "ExportProjectDetailsPdf", Text = "Xuất PDF", Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 12, 0), FlatStyle = FlatStyle.Flat, BackColor = Accent,
                ForeColor = Color.White, Cursor = Cursors.Hand, UseVisualStyleBackColor = false
            };
            export_button.FlatAppearance.BorderSize = 0;
            export_button.Click += (_, _) => RecordDetailsPdfExport.Save(this, _pdf_report, _pdf_file_name!);
            footer.Controls.Add(export_button, 1, 0);
        }
        _excel_export_button = new Button
        {
            Name = "ExportTaskAssignmentsExcel", Text = "Xuất Excel", Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 12, 0), FlatStyle = FlatStyle.Flat, BackColor = Accent,
            ForeColor = Color.White, Cursor = Cursors.Hand, UseVisualStyleBackColor = false,
            Visible = false, AccessibleDescription = "Xuất danh sách phân công của công việc này ra Excel"
        };
        _excel_export_button.FlatAppearance.BorderSize = 0;
        _excel_export_button.Click += (_, _) => _pages.FirstOrDefault(page => page.ExportExcel is not null)?.ExportExcel?.Invoke();
        footer.Controls.Add(_excel_export_button, 2, 0);
        footer.Controls.Add(_task_actions,3,0);
        footer.Controls.Add(close_button, 4, 0);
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

    private void AddPage(string name, Control content, Action? export_excel = null)
    {
        content.Dock = DockStyle.Fill;
        content.Visible = false;
        _page_host.Controls.Add(content);
        _pages.Add(new DetailsPage(name, content, export_excel));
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
        bool task_actions=index==1 && _task_actions.Controls.Count>0;
        _task_actions.Visible=task_actions;
        if(_task_actions_column is not null)_task_actions_column.Width=task_actions?292:0;
        if (_excel_export_button is not null && _excel_export_column is not null)
        {
            bool has_excel_export = _pages.Any(page => page.ExportExcel is not null);
            _excel_export_button.Visible = has_excel_export;
            _excel_export_column.Width = has_excel_export ? 124 : 0;
        }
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

    public static ProjectRecordDetailsDialog ForProject(Project item, IReadOnlyList<ProjectMember>? members = null) => new(
        "Chi tiết dự án", RecordName(item.Id, item.Name), item.Status,
        [new("Ngân sách dự án", Money(item.Budget)), new("Ngày bắt đầu", Date(item.StartDate)), new("Hạn hoàn thành", Date(item.Deadline))],
        [
            new("Thông tin dự án", [("Mã dự án", item.Id), ("Tên dự án", item.Name),
                ("Phòng ban", RecordName(item.DepartmentId, item.DepartmentName)), ("Người quản lý", RecordName(item.ManagerId, item.ManagerName))]),
            new("Thời gian thực hiện", [("Ngày bắt đầu", Date(item.StartDate)), ("Hạn hoàn thành", Date(item.Deadline)), ("Ngày kết thúc", Date(item.EndDate))]),
            new("Mô tả dự án", [("Nội dung", item.Description)], true),
            new("Thành viên tham gia dự án", [("Nhân viên", members is null ? "Chưa tải danh sách thành viên" : members.Count==0
                ? "Chưa có thành viên đăng ký" : string.Join(Environment.NewLine,members.Select(member=>$"{member.EmployeeId} — {member.EmployeeName} · từ {Date(member.JoinedDate)}")))], true)
        ], export_id: item.Id);

    public static ProjectRecordDetailsDialog ForProjectTasks(Project project,IReadOnlyList<ProjectMember> members,IEnumerable<ProjectTask> tasks)
    {
        var dialog=ForProject(project,members);
        dialog._project_tasks=tasks.Where(task=>string.Equals(task.ProjectId,project.Id,StringComparison.OrdinalIgnoreCase)).ToList();
        dialog.AddTable("Công việc","Dự án này chưa có công việc.",
            [("Mã công việc",100),("Mã chi tiết",100),("Tên công việc",260),("Tiến độ",85),("Ưu tiên",100),
                ("Trạng thái",140),("Ngày bắt đầu",110),("Hạn hoàn thành",110)],
            dialog._project_tasks
                .Select(task=>new[] {task.Id,task.ProjectDetailId,task.Name,Progress(task.CompletionPercentage),task.Priority,
                    task.Status,Date(task.StartDate),Date(task.Deadline)}));
        return dialog;
    }

    public void OpenTasksPage()=>ShowPage(1);

    public void ConfigureTaskActions(Func<ProjectTask?,bool> edit)
    {
        if(_project_tasks is null)return;
        var grid=_pages[1].Content.Controls.OfType<Control>()
            .SelectMany(control=>control.Controls.OfType<DataGridView>()).FirstOrDefault();
        var add=new Button {Text="Thêm công việc",Name="AddProjectTask",Width=138,Height=36,
            BackColor=Accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Margin=new Padding(0,0,8,0)};
        var modify=new Button {Text="Sửa công việc",Name="EditProjectTask",Width=138,Height=36,
            BackColor=Navy,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Margin=Padding.Empty};
        ProjectTask? Selected()=>grid?.CurrentRow is DataGridViewRow row
            ?_project_tasks.FirstOrDefault(task=>task.Id==Convert.ToString(row.Cells[0].Value)):null;
        void Open(ProjectTask? task)
        {
            if(edit(task)){DialogResult=DialogResult.Retry;Close();}
        }
        add.Click+=(_,_)=>Open(null);
        modify.Click+=(_,_)=>{if(Selected() is ProjectTask task)Open(task);};
        modify.Enabled=Selected() is not null;
        if(grid is not null)grid.SelectionChanged+=(_,_)=>modify.Enabled=Selected() is not null;
        _task_actions.Controls.Add(add);_task_actions.Controls.Add(modify);
        ShowPage(_active_page);
    }

    public static ProjectRecordDetailsDialog ForAttendance(Attendance item, Employee? employee, AttendanceStatusInfo? status)
    {
        bool has_times = item.CheckIn != TimeSpan.Zero || item.CheckOut != TimeSpan.Zero;
        bool overnight = item.CheckOut < item.CheckIn;
        TimeSpan duration = item.CheckOut - item.CheckIn;
        if (overnight) duration += TimeSpan.FromDays(1);
        string check_in = has_times ? item.CheckIn.ToString(@"hh\:mm\:ss") : "Không ghi nhận giờ";
        string check_out = has_times ? item.CheckOut.ToString(@"hh\:mm\:ss") : "Không ghi nhận giờ";
        string elapsed = has_times ? duration.TotalHours.ToString("0.##", Vietnamese) + " giờ" : "Không ghi nhận giờ";
        return new ProjectRecordDetailsDialog("Chi tiết chấm công", RecordName(item.Id, RecordName(item.EmployeeId,
            employee?.FullName ?? item.EmployeeName)), item.AttendanceStatus,
            [new("Giờ vào", check_in), new("Giờ ra", check_out), new("Thời lượng ghi nhận", elapsed)],
            [
                new("Chấm công trong ngày", [("Mã chấm công", item.Id), ("Ngày chấm công", Date(item.WorkDate)),
                    ("Giờ vào", check_in), ("Giờ ra", check_out),
                    ("Ngày ra", has_times ? Date(item.WorkDate.AddDays(overnight ? 1 : 0)) : "Không ghi nhận giờ")]),
                new("Thông tin nhân viên", [("Mã nhân viên", item.EmployeeId),
                    ("Họ và tên", employee?.FullName ?? item.EmployeeName),
                    ("Phòng ban", employee is null ? null : RecordName(employee.DepartmentId ?? "", employee.DepartmentName)),
                    ("Chức vụ", employee is null ? null : RecordName(employee.PositionId ?? "", employee.PositionName))]),
                new("Trạng thái chấm công", [("Mã trạng thái", item.AttendanceStatusId),
                    ("Trạng thái khi lưu", item.AttendanceStatus), ("Tên trạng thái hiện tại", status?.AttendanceStatus),
                    ("Mô tả trạng thái", status?.Description)], true)
            ]);
    }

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
        var selected_assignments = assignments.Where(assignment =>
            string.Equals(assignment.TaskId, item.Id, StringComparison.OrdinalIgnoreCase)).ToList();
        var dialog = new ProjectRecordDetailsDialog("Chi tiết công việc", RecordName(item.Id, item.Name), item.Status,
            [new("Tiến độ công việc", Progress(item.CompletionPercentage), item.CompletionPercentage),
                new("Mức độ ưu tiên", Fallback(item.Priority)), new("Thời lượng dự kiến", item.EstimatedHours.ToString("0.##", Vietnamese) + " giờ")],
            [
                new("Thông tin công việc", [("Mã công việc", item.Id), ("Tên công việc", item.Name),
                    ("Dự án", RecordName(item.ProjectId, item.ProjectName)), ("Mã chi tiết dự án", item.ProjectDetailId)]),
                new("Kế hoạch thực hiện", [("Loại công việc", item.Type), ("Ngày bắt đầu", Date(item.StartDate)),
                    ("Hạn hoàn thành", Date(item.Deadline)), ("Ngày hoàn thành", Date(item.CompletedDate))]),
                new("Phân công & ghi chú", [("Người thực hiện", selected_assignments.Count == 0 ? "Chưa phân công" :
                        string.Join("   •   ", selected_assignments.Select(a => RecordName(a.EmployeeId, a.EmployeeName)).Distinct())),
                    ("Mô tả", item.Description), ("Ghi chú", item.Notes)], true)
            ], export_id: item.Id, pdf_file_name: $"CongViec_{item.Id}.pdf");
        dialog.AddTable("Phân công", "Công việc này chưa có phân công.",
            [("Mã phân công", 100), ("Nhân viên", 240), ("Tiến độ", 80), ("Trạng thái", 150), ("Hạn hoàn thành", 110)],
            selected_assignments.Select(a => new[]
            { a.Id, RecordName(a.EmployeeId, a.EmployeeName), Progress(a.CompletionPercentage), a.Status, Date(a.Deadline) }),
            include_in_pdf: false,
            export_excel: () => RecordListExcelExport.Save(dialog, "PHÂN CÔNG CÔNG VIỆC", RecordName(item.Id, item.Name),
                $"PhanCong_{item.Id}.xls", ["Mã phân công", "Nhân viên", "Tiến độ (%)", "Trạng thái", "Hạn hoàn thành"],
                selected_assignments.Select(a => new object?[]
                { a.Id, RecordName(a.EmployeeId, a.EmployeeName), a.CompletionPercentage, a.Status, Date(a.Deadline) }).ToList()));
        return dialog;
    }

    public static ProjectRecordDetailsDialog ForProjectDetail(ProjectDetail item, Project project,
        IEnumerable<ProjectTask> tasks, IEnumerable<Assignment> assignments)
    {
        if (!string.Equals(project.Id, item.ProjectId, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Dự án không khớp với chi tiết đang xem.", nameof(project));
        var selected_tasks = tasks.Where(task => string.Equals(task.ProjectDetailId, item.Id, StringComparison.OrdinalIgnoreCase)
            && string.Equals(task.ProjectId, item.ProjectId, StringComparison.OrdinalIgnoreCase)).ToList();
        var task_ids = selected_tasks.Select(task => task.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selected_assignments = assignments.Where(assignment => task_ids.Contains(assignment.TaskId)).ToList();
        var assigned_task_ids = selected_assignments.Select(assignment => assignment.TaskId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int employee_count = selected_assignments.Select(assignment => assignment.EmployeeId)
            .Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        DateTime? task_start = selected_tasks.Select(task => (DateTime?)task.StartDate).Min();
        DateTime? task_deadline = selected_tasks.Select(task => (DateTime?)task.Deadline).Max();
        DateTime? last_completion = selected_tasks.Select(task => task.CompletedDate).Max();
        var dialog = new ProjectRecordDetailsDialog("Chi tiết dự án", RecordName(item.Id, project.Name), item.Status,
            [new("Tiến độ", Progress(item.CompletionPercentage), item.CompletionPercentage),
                new("Phụ cấp", Money(item.Allowance)), new("Thưởng", Money(item.Bonus))],
            [
                new("Thông tin chi tiết", [("Mã chi tiết dự án", item.Id),
                    ("Mã công việc", selected_tasks.Count == 0 ? "Chưa có công việc" :
                        string.Join(", ", selected_tasks.Select(task => task.Id).Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase))), ("Mã dự án", project.Id),
                    ("Tên dự án", project.Name), ("Phòng ban", RecordName(project.DepartmentId, project.DepartmentName)),
                    ("Người quản lý", RecordName(project.ManagerId, project.ManagerName))]),
                new("Kế hoạch dự án", [("Trạng thái dự án", project.Status), ("Ngày bắt đầu", Date(project.StartDate)),
                    ("Hạn hoàn thành", Date(project.Deadline)), ("Ngày kết thúc", Date(project.EndDate)),
                    ("Ngân sách dự án", Money(project.Budget))]),
                new("Công việc & nhân sự", [("Tổng công việc", selected_tasks.Count.ToString(Vietnamese)),
                    ("Công việc đạt 100%", selected_tasks.Count(task => task.CompletionPercentage >= 100).ToString(Vietnamese)),
                    ("Chưa có phân công", selected_tasks.Count(task => !assigned_task_ids.Contains(task.Id)).ToString(Vietnamese) + " công việc"),
                    ("Số lượt phân công", selected_assignments.Count.ToString(Vietnamese)),
                    ("Nhân viên tham gia", employee_count.ToString(Vietnamese) + " người")]),
                new("Thời gian công việc", [("Bắt đầu sớm nhất", task_start is null ? "Chưa có công việc" : Date(task_start)),
                    ("Hạn cuối cùng", task_deadline is null ? "Chưa có công việc" : Date(task_deadline)),
                    ("Hoàn thành gần nhất", Date(last_completion)),
                    ("Thời lượng dự kiến", selected_tasks.Sum(task => task.EstimatedHours).ToString("0.##", Vietnamese) + " giờ")]),
                new("Mô tả dự án", [("Nội dung", project.Description)], true)
            ],
            export_id: item.Id, pdf_file_name: $"ProjectDetail_{item.Id}.pdf");
        dialog.AddWorkTable(selected_tasks, selected_assignments);
        return dialog;
    }

    private void AddWorkTable(IEnumerable<ProjectTask> tasks, IEnumerable<Assignment> assignments)
    {
        var assignees = assignments.ToLookup(a => a.TaskId, a => RecordName(a.EmployeeId, a.EmployeeName), StringComparer.OrdinalIgnoreCase);
        AddTable("Công việc & phân công", "Chưa có công việc thuộc mục đang xem.",
            [("Mã CV", 100), ("Công việc", 235), ("Người được phân công", 260), ("Tiến độ", 85), ("Trạng thái", 140), ("Mã chi tiết", 110)],
            tasks.Select(task => new[]
            {
                task.Id, task.Name, assignees[task.Id].Any() ? string.Join(Environment.NewLine, assignees[task.Id].Distinct()) : "Chưa phân công",
                Progress(task.CompletionPercentage), task.Status, task.ProjectDetailId
            }));
    }

    private void AddTable(string name, string empty_message, (string Name, int Weight)[] columns, IEnumerable<string[]> rows,
        bool include_in_pdf = true, Action? export_excel = null)
    {
        var data = rows.ToList();
        // Xuất cả những dòng ở tab khác hoặc ngoài vùng cuộn, không chụp màn hình.
        if (_pdf_report is not null && include_in_pdf)
        {
            if (data.Count == 0)
            {
                var empty = new RecordDetailsSection { Title = name };
                empty.Fields.Add(new RecordDetailsField("Thông tin", empty_message));
                _pdf_report.Sections.Add(empty);
            }
            for (int index = 0; index < data.Count; index++)
            {
                var detail = new RecordDetailsSection { Title = $"{name} - {index + 1} ({data[index].FirstOrDefault()})" };
                for (int column = 0; column < columns.Length; column++)
                    detail.Fields.Add(new RecordDetailsField(columns[column].Name, Fallback(data[index].ElementAtOrDefault(column))));
                _pdf_report.Sections.Add(detail);
            }
        }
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
        AddPage(name, page, export_excel);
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
