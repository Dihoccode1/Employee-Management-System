using System.Collections;
using BUS;
using DAO;

namespace GUI;

/// <summary>Dự án ở bảng chính; chi tiết của dự án đang chọn ở bảng con.</summary>
public sealed class ProjectDetailForm : Form
{
    private readonly ProjectDetailBUS _service;
    private readonly ProjectBUS _projects;
    private readonly ProjectTaskBUS _tasks;
    private readonly AssignmentBUS _assignments;
    private ArrayList _project_source = new(), _detail_source = new();
    private Dictionary<string, string> _task_codes_by_detail = new(StringComparer.OrdinalIgnoreCase);
    private string _selected_project_id = "", _selected_detail_id = "", _next_detail_id = "";
    private DetailAction _current_action = DetailAction.Add;
    private bool _busy, _rendering;
    private ProjectDetailSearchFilter? _applied_filter;
    private readonly TableLayoutPanel _origin = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8) };
    private readonly TableLayoutPanel _editor_layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
    private readonly AdvancedSearchPanel _advanced_search = new() { Visible = false };
    private readonly TextBox _filter_code = new() {PlaceholderText="VD: CTDA001"};
    private readonly ComboBox _filter_status=SearchLayoutHelper.CreateList();
    private readonly TextBox _filter_progress_from = new(), _filter_progress_to = new();
    private readonly TextBox _filter_allowance_from = new(), _filter_allowance_to = new();
    private readonly TextBox _filter_bonus_from = new(), _filter_bonus_to = new();

    private readonly Button _btn_add = CreateButton("Thêm");
    private readonly Button _btn_edit = CreateButton("Sửa");
    private readonly Button _btn_delete = CreateButton("Xóa");
    private readonly Button _btn_details = CreateButton("Xem chi tiết dự án");
    private readonly Button _btn_search = CreateButton("Tìm kiếm nâng cao");
    private readonly Button _btn_commit = CreateButton("Lưu chi tiết mới");
    private readonly Button _btn_new = CreateButton("Làm mới");
    private readonly Button _reload_button = CreateButton("Tải lại");
    private readonly Button _btn_add_task = CreateButton("Thêm công việc");
    private readonly TextBox _project_search_box = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, tên hoặc trạng thái dự án..." };
    private readonly TextBox _detail_search_box = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã hoặc trạng thái chi tiết..." };
    private readonly TextBox _detail_code_box = new() { ReadOnly = true, TabStop = false };
    private readonly Label _project_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Label _mode_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _status_strip_label = new() { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 0, 0) };
    private readonly NumericUpDown _completion_box = NumberBox(100);
    private readonly TextBox _status_box = new() { MaxLength = 50 };
    private readonly NumericUpDown _allowance_box = NumberBox(9999999999999999.99m);
    private readonly NumericUpDown _bonus_box = NumberBox(9999999999999999.99m);
    private readonly TableLayoutPanel _editor_fields = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3 };
    private readonly ListView _project_list = CreateList();
    private readonly ListView _detail_list = CreateList();

    public ProjectDetailForm(ProjectDetailBUS service, ProjectBUS projects,
        ProjectTaskBUS tasks, AssignmentBUS assignments)
    {
        _service = service;
        _projects = projects;
        _tasks = tasks;
        _assignments = assignments;
        _project_list.Name = "ProjectsMainList";
        _detail_list.Name = "ProjectDetailsSubList";
        _btn_add_task.Name = "AddTaskToProjectDetail";
        Text = "Quản lý chi tiết dự án (Main–Sub)";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        ConfigureListViews();
        BuildLayout();
        HookEvents();
        ResetDetailInputs();
        Shown += async (_, _) => await RunAsync(ReloadCoreAsync);
        TableColumnLayout.Apply(this);
    }

    private static Button CreateButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        MinimumSize = new Size(80, 30),
        Margin = new Padding(3)
    };

    private static NumericUpDown NumberBox(decimal maximum) => new()
    {
        Minimum = 0,
        Maximum = maximum,
        DecimalPlaces = 2,
        ThousandsSeparator = true
    };

    private static ListView CreateList() => new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };

    private void ConfigureListViews()
    {
        foreach (var column in new[] { ("Mã DA", 85), ("Tên dự án", 230), ("Phòng ban", 160),
            ("Người quản lý", 160), ("Ngân sách", 135), ("Ngày bắt đầu", 110),
            ("Hạn hoàn thành", 120), ("Trạng thái", 130) })
            _project_list.Columns.Add(column.Item1, column.Item2);
        foreach (var column in new[] { ("Mã chi tiết", 100), ("Mã công việc", 230), ("Dự án", 230), ("Tiến độ (%)", 110),
            ("Phụ cấp", 140), ("Thưởng", 140), ("Trạng thái", 150) })
            _detail_list.Columns.Add(column.Item1, column.Item2);
        _project_list.Columns[4].TextAlign = HorizontalAlignment.Right;
        for (int column = 3; column <= 5; column++)
            _detail_list.Columns[column].TextAlign = HorizontalAlignment.Right;
    }

    private void BuildLayout()
    {
        var origin = _origin;
        origin.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        origin.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        origin.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        origin.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        origin.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        origin.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Visible = false };
        toolbar.Controls.AddRange([_btn_add, _btn_edit, _btn_delete, _btn_details, _btn_search]);
        _btn_search.Visible = false;
        origin.Controls.Add(toolbar, 0, 0);

        var search = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        AddField(search, "Tìm DA:", _project_search_box, 0, 0);
        AddField(search, "Tìm CT:", _detail_search_box, 2, 0);
        search.Controls.Add(_reload_button, 4, 0);
        origin.Controls.Add(search, 0, 1);

        var main_group = new GroupBox { Text = "1. Dự án — nhấp đúp để xem tổng quan dự án", Dock = DockStyle.Fill };
        main_group.Controls.Add(_project_list);
        origin.Controls.Add(main_group, 0, 2);

        var editor = _editor_layout;
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        editor.Controls.Add(_mode_label, 0, 0);
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int row = 0; row < 3; row++) _editor_fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
        AddField(_editor_fields, "Mã chi tiết:", _detail_code_box, 0, 0);
        AddField(_editor_fields, "Dự án:", _project_label, 2, 0);
        AddField(_editor_fields, "Tiến độ (%):", _completion_box, 0, 1);
        AddField(_editor_fields, "Trạng thái:", _status_box, 2, 1);
        AddField(_editor_fields, "Phụ cấp (đ):", _allowance_box, 0, 2);
        AddField(_editor_fields, "Thưởng (đ):", _bonus_box, 2, 2);
        _advanced_search.AddField("Mã chi tiết:", _filter_code);
        _advanced_search.AddField("Trạng thái:", _filter_status);
        _advanced_search.AddField("Tiến độ từ/đến (%):", AdvancedSearchPanel.AddField(_filter_progress_from,_filter_progress_to));
        _advanced_search.AddField("Phụ cấp từ/đến:", AdvancedSearchPanel.AddField(_filter_allowance_from,_filter_allowance_to));
        _advanced_search.AddField("Thưởng từ/đến:", AdvancedSearchPanel.AddField(_filter_bonus_from,_filter_bonus_to));
        var content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        content.Controls.Add(_editor_fields);
        content.Controls.Add(_advanced_search);
        editor.Controls.Add(content, 0, 1);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        actions.Controls.AddRange([_btn_commit, _btn_new]);
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_detail_list, () => "Chi tiết dự án " + _selected_project_id,
            value_properties: new Dictionary<int, string> { [3] = nameof(ProjectDetail.CompletionPercentage), [4] = nameof(ProjectDetail.Allowance), [5] = nameof(ProjectDetail.Bonus) }));
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_project_list, () => "Danh sách dự án", "Xuất Excel dự án",
            new Dictionary<int, string> { [4] = nameof(Project.Budget) }));
        editor.Controls.Add(actions, 0, 2);
        origin.Controls.Add(editor, 0, 3);

        var group_child = new GroupBox { Text = "2. Chi tiết thuộc dự án đang chọn — nhấp đúp để xem thông tin chi tiết", Dock = DockStyle.Fill };
        var child_layout = new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty };
        child_layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        child_layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
        child_layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var child_actions = new FlowLayoutPanel { Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty };
        child_actions.Controls.Add(_btn_add_task);
        child_actions.Controls.Add(new Label { Text="Tự tạo mã chi tiết mới khi lưu; không dùng lại mã chi tiết đang chọn.",AutoSize=true,Margin=new Padding(8,9,0,0),ForeColor=Color.DimGray });
        child_layout.Controls.Add(child_actions,0,0);child_layout.Controls.Add(_detail_list,0,1);
        group_child.Controls.Add(child_layout);
        origin.Controls.Add(group_child, 0, 4);
        origin.Controls.Add(_status_strip_label, 0, 5);
        Controls.Add(origin);
    }

    private static void AddField(TableLayoutPanel panel, string label, Control input, int column, int row)
    {
        panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, row);
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(3, 4, 8, 3);
        panel.Controls.Add(input, column + 1, row);
    }

    private void HookEvents()
    {
        _btn_add.Click += async (_, _) =>
        {
            if (_busy) return;
            SwitchMode(DetailAction.Add);
            await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_edit.Click += (_, _) => SwitchMode(DetailAction.Edit);
        _btn_delete.Click += (_, _) => SwitchMode(DetailAction.Delete);
        _btn_search.Click += (_, _) => SwitchMode(DetailAction.Search);
        _advanced_search.SearchRequested += (_, _) => ApplyAdvancedFilter();
        _advanced_search.ClearRequested += (_, _) =>
        {
            if (_busy) return;
            _applied_filter = null;
            _advanced_search.ClearInputs();
            _detail_search_box.Clear();
            RenderDetails();
        };
        _btn_commit.Click += async (_, _) => await SaveAsync();
        _reload_button.Click += async (_, _) => await RunAsync(ReloadCoreAsync);
        _btn_new.Click += async (_, _) =>
        {
            if (_busy) return;
            ResetDetailInputs();
            if (_current_action == DetailAction.Add) await RunAsync(RefreshNextIdCoreAsync);
        };
        _project_search_box.TextChanged += (_, _) =>
        {
            if (!_busy) RenderProjects(_selected_project_id, _selected_detail_id);
        };
        _detail_search_box.TextChanged += (_, _) =>
        {
            if (!_busy) RenderDetails(_selected_detail_id);
        };
        _project_list.SelectedIndexChanged += (_, _) =>
        {
            if (_rendering || _busy) return;
            SetSelectedProject();
            ResetDetailInputs();
            RenderDetails();
        };
        _btn_details.Click += async (_, _) =>
        {
            if (_project_list.SelectedItems.Count == 1)
                await ShowProjectInformationAsync(_project_list.SelectedItems[0]);
        };
        _project_list.MouseDoubleClick += async (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                await ShowProjectInformationAsync(_project_list.GetItemAt(args.X, args.Y));
        };
        _detail_list.SelectedIndexChanged += (_, _) =>
        {
            if (!_rendering && !_busy) SelectDetail();
            UpdateAddTaskButton();
        };
        _btn_add_task.Click += async (_,_) => await AddTaskToDetailAsync();
        _detail_list.MouseDoubleClick += async (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                await ShowDetailInformationAsync(_detail_list.GetItemAt(args.X, args.Y));
        };
        _detail_list.KeyDown += async (_, args) =>
        {
            if (args.KeyCode != Keys.Enter || _detail_list.SelectedItems.Count != 1) return;
            args.Handled = args.SuppressKeyPress = true;
            await ShowDetailInformationAsync(_detail_list.SelectedItems[0]);
        };
    }

    private void UpdateAddTaskButton()
    {
        _btn_add_task.Enabled=!_busy && _selected_project_id.Length>0;
        _btn_add_task.Text="Thêm chi tiết & công việc";
    }

    private async Task AddTaskToDetailAsync()
    {
        if(_busy)return;
        var project=_project_source.OfType<Project>().FirstOrDefault(item=>item.Id==_selected_project_id);
        if(project is null)return;
        await RunAsync(async ()=>
        {
            using var form=new NewProjectDetailTaskDialog(project,_service,_tasks);
            form.ShowDialog(TopLevelControl??this);
            if(!IsDisposed)
            {
                await ReloadCoreAsync();
                if(form.CreatedDetailId is not null)
                    foreach(ListViewItem row in _detail_list.Items)
                        if(row.Tag is ProjectDetail saved && saved.Id==form.CreatedDetailId) { row.Selected=true;row.EnsureVisible();break; }
            }
        });
    }

    private Task ShowDetailInformationAsync(ListViewItem? row)
    {
        if (row?.Tag is not ProjectDetail detail || !string.Equals(detail.ProjectId, _selected_project_id, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;
        return RunAsync(async () =>
        {
            var project = _project_source.Cast<Project>().FirstOrDefault(item =>
                string.Equals(item.Id, detail.ProjectId, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Không tìm thấy dự án của chi tiết đang chọn. Vui lòng tải lại danh sách.");
            var tasks = (await _tasks.GetAllAsync()).Where(item =>
                string.Equals(item.ProjectDetailId, detail.Id, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.ProjectId, detail.ProjectId, StringComparison.OrdinalIgnoreCase)).ToList();
            var assignments = tasks.Count == 0 ? [] : await _assignments.GetAllAsync();
            if (IsDisposed) return;
            using var dialog = ProjectRecordDetailsDialog.ForProjectDetail(detail, project, tasks, assignments);
            dialog.ShowDialog(TopLevelControl ?? this);
        });
    }

    private async Task ShowProjectInformationAsync(ListViewItem? row)
    {
        if (_busy || row?.Tag is not Project project) return;
        await RunAsync(async () => {
            var members=await _projects.GetMembersAsync(project.Id);
            if (IsDisposed) return;
            using var dialog = ProjectRecordDetailsDialog.ForProject(project,members);
            dialog.ShowDialog(this);
        });
    }

    private void SwitchMode(DetailAction action)
    {
        if (_busy) return;
        _current_action = action;
        ResetDetailInputs(clear_selection: action is DetailAction.Add or DetailAction.Search);
        if (action is DetailAction.Edit or DetailAction.Delete) SelectDetail();
        UpdateModePresentation();
    }

    private void UpdateModePresentation()
    {
        UpdateAddTaskButton();
        bool has_project = _selected_project_id.Length > 0;
        bool has_detail = _selected_detail_id.Length > 0;
        bool delete_mode = _current_action == DetailAction.Delete;
        bool search_mode = _current_action == DetailAction.Search;
        _editor_fields.Visible = !search_mode;
        _advanced_search.Visible = search_mode;
        _advanced_search.Enabled = !_busy && has_project;
        if (search_mode) _advanced_search.BringToFront(); else _editor_fields.BringToFront();
        _origin.RowStyles[3].Height = search_mode ? _advanced_search.PanelHeight + 68 : 190;
        _editor_layout.RowStyles[2].Height = 40;
        _btn_new.Visible = _btn_commit.Visible = !search_mode;
        _editor_fields.Enabled = !_busy && has_project && (_current_action == DetailAction.Add || has_detail);
        _status_box.ReadOnly = delete_mode;
        foreach (var input in new[] { _completion_box, _allowance_box, _bonus_box })
        {
            input.ReadOnly = delete_mode;
            input.Enabled = !delete_mode;
        }
        _btn_commit.Enabled = !_busy && has_project && (_current_action == DetailAction.Add || has_detail);
        _btn_commit.Text = _current_action switch
        {
            DetailAction.Edit => "Lưu thay đổi",
            DetailAction.Delete => "Xác nhận xóa",
            _ => "Lưu chi tiết mới"
        };
        _reload_button.Enabled = _btn_new.Enabled = _project_list.Enabled = _detail_list.Enabled = !_busy;
        _btn_details.Enabled = !_busy && has_project;
        _project_search_box.Enabled = _detail_search_box.Enabled = !_busy;
        _mode_label.Text = !has_project ? "Chọn dự án ở bảng trên trước khi thao tác chi tiết."
            : _current_action switch
            {
                DetailAction.Edit => has_detail ? $"Sửa chi tiết [{_selected_detail_id}]" : "Sửa: chọn chi tiết trong bảng dưới",
                DetailAction.Delete => has_detail ? $"Xóa chi tiết [{_selected_detail_id}]" : "Xóa: chọn chi tiết trong bảng dưới",
                DetailAction.Search => $"Tìm kiếm chi tiết thuộc dự án {_selected_project_id}",
                _ => "Thêm chi tiết mới cho dự án đang chọn"
            };
        Button active = _current_action switch { DetailAction.Edit => _btn_edit, DetailAction.Delete => _btn_delete, DetailAction.Search => _btn_search, _ => _btn_add };
        foreach (Button button in new[] { _btn_add, _btn_edit, _btn_delete, _btn_details, _btn_search })
        {
            Color color = ReferenceEquals(button, active) ? Color.FromArgb(22, 128, 96) : Color.FromArgb(44, 85, 119);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.UseVisualStyleBackColor = false;
            button.BackColor = color;
            button.ForeColor = Color.White;
            button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(color, .12f);
            button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(color, .12f);
        }
    }

    private void ResetDetailInputs(bool clear_selection = true)
    {
        _selected_detail_id = "";
        _detail_code_box.Text = _current_action == DetailAction.Add ? _next_detail_id : "";
        _completion_box.Value = _allowance_box.Value = _bonus_box.Value = 0;
        _status_box.Text = "Chưa bắt đầu";
        if (clear_selection)
        {
            _rendering = true;
            try { _detail_list.SelectedItems.Clear(); }
            finally { _rendering = false; }
        }
        UpdateModePresentation();
    }

    private void SetSelectedProject()
    {
        var project = _project_list.SelectedItems.Count == 1 ? _project_list.SelectedItems[0].Tag as Project : null;
        _selected_project_id = project?.Id ?? "";
        _project_label.Text = project is null ? "Chưa chọn dự án" : $"{project.Id} - {project.Name}";
    }

    private void SelectDetail()
    {
        if (_current_action is DetailAction.Add or DetailAction.Search) return;
        if (_detail_list.SelectedItems.Count != 1 || _detail_list.SelectedItems[0].Tag is not ProjectDetail detail)
        {
            ResetDetailInputs(clear_selection: false);
            return;
        }
        _selected_detail_id = detail.Id;
        _detail_code_box.Text = detail.Id;
        _completion_box.Value = detail.CompletionPercentage;
        _status_box.Text = detail.Status;
        _allowance_box.Value = detail.Allowance;
        _bonus_box.Value = detail.Bonus;
        UpdateModePresentation();
    }

    private async Task ReloadCoreAsync()
    {
        var projects = await _projects.GetAllAsync();
        var details = await _service.GetAllAsync();
        var tasks = await _tasks.GetAllAsync();
        string next_id = _current_action == DetailAction.Add ? await _service.GetNextIdPreviewAsync() : _next_detail_id;
        if (IsDisposed) return;
        _project_source = new ArrayList(projects);
        _detail_source = new ArrayList(details);
        _task_codes_by_detail = tasks.GroupBy(task => task.ProjectDetailId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key,
                group => string.Join(", ", group.Select(task => task.Id).Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)), StringComparer.OrdinalIgnoreCase);
        SearchLayoutHelper.Load(_filter_status,details.Select(m=>m.Status));
        _next_detail_id = next_id;
        RenderProjects(_selected_project_id, _selected_detail_id);
    }

    private async Task RefreshNextIdCoreAsync()
    {
        string next_id = await _service.GetNextIdPreviewAsync();
        if (IsDisposed) return;
        _next_detail_id = next_id;
        if (_current_action == DetailAction.Add) _detail_code_box.Text = next_id;
    }

    private void RenderProjects(string project_id, string detail_id)
    {
        _rendering = true;
        _project_list.BeginUpdate();
        try
        {
            _project_list.Items.Clear();
            foreach (Project project in _projects.Search(_project_source, _project_search_box.Text))
            {
                var row = new ListViewItem([project.Id, project.Name, project.DepartmentName, project.ManagerName,
                    project.Budget.ToString("N2"), project.StartDate.ToString("dd/MM/yyyy"),
                    project.Deadline.ToString("dd/MM/yyyy"), project.Status])
                { Tag = project };
                _project_list.Items.Add(row);
                row.Selected = project.Id == project_id;
            }
        }
        finally { _project_list.EndUpdate(); _rendering = false; }
        SetSelectedProject();
        RenderDetails(_selected_project_id == project_id ? detail_id : "");
    }

    private void RenderDetails(string detail_id = "")
    {
        _rendering = true;
        _detail_list.BeginUpdate();
        try
        {
            _detail_list.Items.Clear();
            var source = _applied_filter is null ? _detail_source : new ArrayList(_service.SearchFiltered(_detail_source, _selected_project_id, _applied_filter));
            foreach (ProjectDetail detail in _service.SearchByProject(source, _selected_project_id, _detail_search_box.Text))
            {
                string task_codes = _task_codes_by_detail.GetValueOrDefault(detail.Id, "Chưa có công việc");
                var row = new ListViewItem([detail.Id, task_codes, detail.ProjectName, detail.CompletionPercentage.ToString("N2"),
                    detail.Allowance.ToString("N2"), detail.Bonus.ToString("N2"), detail.Status])
                { Tag = detail };
                _detail_list.Items.Add(row);
                row.Selected = _current_action is DetailAction.Edit or DetailAction.Delete && detail.Id == detail_id;
            }
        }
        finally { _detail_list.EndUpdate(); _rendering = false; }
        ResetDetailInputs(clear_selection: false);
        SelectDetail();
        _status_strip_label.Text = _selected_project_id.Length == 0 ? "Chọn dự án ở bảng trên để xem chi tiết."
            : $"Dự án {_selected_project_id}: {_detail_list.Items.Count} chi tiết.";
    }

    private async Task SaveAsync()
    {
        if (_current_action == DetailAction.Search) return;
        if (_busy || _selected_project_id.Length == 0) return;
        if (_current_action != DetailAction.Add && _selected_detail_id.Length == 0) return;
        if (_current_action == DetailAction.Delete && MessageBox.Show(this,
            $"Xóa chi tiết {_selected_detail_id} của dự án {_selected_project_id}?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunAsync(async () =>
        {
            bool adding = _current_action == DetailAction.Add;
            bool deleting = _current_action == DetailAction.Delete;
            string saved_id = _selected_detail_id;
            if (deleting) await _service.DeleteAsync(saved_id);
            else saved_id = await _service.SaveAsync(new ProjectDetail
            {
                Id = adding ? "" : _selected_detail_id,
                ProjectId = _selected_project_id,
                CompletionPercentage = _completion_box.Value,
                Status = _status_box.Text,
                Allowance = _allowance_box.Value,
                Bonus = _bonus_box.Value
            });
            _selected_detail_id = deleting ? "" : saved_id;
            try { await ReloadCoreAsync(); }
            catch
            {
                // Nếu INSERT đã thành công mà tải lại lỗi, không tạo trùng khi bấm Lưu lần nữa.
                if (adding)
                {
                    _current_action = DetailAction.Edit;
                    _selected_detail_id = saved_id;
                    _detail_code_box.Text = saved_id;
                }
                throw;
            }
            _status_strip_label.Text = deleting ? $"Đã xóa chi tiết {saved_id}."
                : $"Đã lưu chi tiết {saved_id} cho dự án {_selected_project_id}.";
        });
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || IsDisposed) return;
        _busy = true;
        UseWaitCursor = true;
        UpdateModePresentation();
        try { await action(); }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Chi tiết dự án", MessageBoxButtons.OK,
                ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            if (!IsDisposed) { UseWaitCursor = false; UpdateModePresentation(); }
        }
    }

    private void ApplyAdvancedFilter()
    {
        if (_busy || _selected_project_id.Length == 0) return;
        try
        {
            var filter = new ProjectDetailSearchFilter
            {
                Id = _filter_code.Text,
                Status = SearchLayoutHelper.Value(_filter_status),ExactMatch=true,
                ProgressFrom = AdvancedSearchPanel.ReadNumber(_filter_progress_from, "Tiến độ từ"),
                ProgressTo = AdvancedSearchPanel.ReadNumber(_filter_progress_to, "Tiến độ đến"),
                AllowanceFrom = AdvancedSearchPanel.ReadNumber(_filter_allowance_from, "Phụ cấp từ"),
                AllowanceTo = AdvancedSearchPanel.ReadNumber(_filter_allowance_to, "Phụ cấp đến"),
                BonusFrom = AdvancedSearchPanel.ReadNumber(_filter_bonus_from, "Thưởng từ"),
                BonusTo = AdvancedSearchPanel.ReadNumber(_filter_bonus_to, "Thưởng đến"),
                MatchAny = _advanced_search.MatchAny,
                ExcludeMatches = _advanced_search.ExcludeMatches
            };
            _ = _service.SearchFiltered(_detail_source, _selected_project_id, filter);
            _applied_filter = filter;
            _detail_search_box.Clear();
            RenderDetails();
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private enum DetailAction { Add, Edit, Delete, Search }
}
