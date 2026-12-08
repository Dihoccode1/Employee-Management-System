using System.Collections;
using System.Globalization;
using BUS;
using DAO;

namespace GUI;

// GUI đổi chế độ và trình bày dữ liệu; kiểm tra nghiệp vụ ở BUS, SQL nằm trong DAO.
public sealed class ProjectForm : Form
{
    private readonly ProjectBUS _service;
    private readonly ProjectTaskBUS? _task_service;
    private readonly ProjectDetailBUS? _detail_service;
    private readonly ProjectLookupBUS _lookups;
    private readonly DepartmentBUS? _department_service;
    private readonly EmployeeBUS? _employee_service;
    private readonly DateTimePicker _start_date = DateBox(false), _deadline = DateBox(false), _end_date = DateBox(true);
    private readonly ComboBox _department = ChoiceBox(), _manager = ChoiceBox();
    private readonly TextBox _status = new() { MaxLength = 50 };
    private readonly ComboBox _search_department = ChoiceBox(), _search_manager = ChoiceBox();
    private readonly ComboBox _search_status = SearchLayoutHelper.CreateList();
    private readonly DateTimePicker _search_start_from = DateBox(true), _search_start_to = DateBox(true);
    private ArrayList _cached_items = new();
    private ProjectSearchFilter? _applied_filter;
    private ProjectAction _current_action = ProjectAction.Add;
    private string _selected_id = string.Empty;
    private string _next_project_id = string.Empty;
    private bool _updating_list;
    private bool _busy;

    private readonly Button _btn_add = CreateButton("Thêm");
    private readonly Button _btn_edit = CreateButton("Sửa");
    private readonly Button _btn_delete = CreateButton("Xóa");
    private readonly Button _btn_details = CreateButton("Xem chi tiết");
    private readonly Button _btn_search = CreateButton("Tìm kiếm nâng cao");
    private readonly Button _btn_commit = CreateButton("Lưu dự án mới");
    private readonly Button _btn_new = CreateButton("Làm mới");
    private readonly Button _load_button = CreateButton("Tải lại");
    private readonly Label _mode_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _record_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _txt_code = new() { ReadOnly = true, TabStop = false, MaxLength = 25 };
    private readonly TextBox _txt_name = new() { MaxLength = 200 };
    private readonly NumericUpDown _budget = new() { DecimalPlaces = 2, ThousandsSeparator = true, Minimum = 0, Maximum = 9999999999999999.99m, Increment = 100000 };
    private readonly TextBox _txt_description = new() { MaxLength = 2000, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox _quick_search = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, tên, trạng thái, phòng ban hoặc người quản lý..." };
    private readonly TextBox _search_code = new() { MaxLength = 25, PlaceholderText = "Ví dụ: DA001" };
    private readonly TextBox _search_name = new() { MaxLength = 100, PlaceholderText = "Ví dụ: Hệ thống nhân sự" };
    private readonly TextBox _search_description = new() { MaxLength = 2000, PlaceholderText = "Nhập nội dung cần tìm" };
    private readonly TextBox _search_budget_from = new() { PlaceholderText = "Không giới hạn" };
    private readonly TextBox _search_budget_to = new() { PlaceholderText = "Không giới hạn" };
    private readonly ComboBox _search_match = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _search_exclude = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly Button _btn_apply_search = CreateButton("Tìm kiếm");
    private readonly Button _btn_clear_search = CreateButton("Xóa bộ lọc");
    private readonly Label _search_summary = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Text = "Chưa áp dụng bộ lọc." };
    private readonly Panel _content_panel = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _editor_panel = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 5 };
    private readonly TableLayoutPanel _search_panel = new() { Dock = DockStyle.Fill, Padding = new Padding(4), ColumnCount = 1, RowCount = 4 };
    private readonly TableLayoutPanel _quick_panel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 7 };
    private readonly ListView _project_list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };

    public ProjectForm(ProjectBUS service, ProjectLookupBUS lookups,
        DepartmentBUS? department_service = null, EmployeeBUS? employee_service = null,
        ProjectTaskBUS? task_service = null, ProjectDetailBUS? detail_service = null)
    {
        _service = service;
        _task_service=task_service;_detail_service=detail_service;
        _lookups = lookups;
        _department_service = department_service;
        _employee_service = employee_service;
        Text = "Quản lý dự án";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 720);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        _search_match.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _search_match.SelectedIndex = 0;
        _search_start_from.Checked = _search_start_to.Checked = false;
        foreach (var column in new[] { ("Mã dự án", 90), ("Tên dự án", 180), ("Phòng ban", 140),
            ("Người quản lý", 150), ("Trạng thái", 130), ("Ngân sách (đ)", 140),
            ("Ngày bắt đầu", 110), ("Hạn hoàn thành", 120), ("Ngày kết thúc", 110), ("Mô tả", 220) })
            _project_list.Columns.Add(column.Item1, column.Item2);
        _project_list.Columns[5].TextAlign = HorizontalAlignment.Right;
        BuildLayout();
        HookEvents();
        SwitchMode(ProjectAction.Add);
        Shown += async (_, _) => await RunAsync(ReloadCoreAsync);
        TableColumnLayout.Apply(this);
    }

    private void BuildLayout()
    {
        foreach (int height in new[] { 42, 28, 220, 40, 34 })
            _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        toolbar.Controls.AddRange([_btn_add, _btn_edit, _btn_delete, _btn_details, _btn_search]);
        _layout.Controls.Add(toolbar, 0, 0);
        _layout.Controls.Add(_mode_label, 0, 1);
        ConfigureFields(_editor_panel, 5, 40);
        AddField(_editor_panel, "Mã dự án:", _txt_code, 0, 0);
        AddField(_editor_panel, "Tên dự án:", _txt_name, 2, 0);
        AddField(_editor_panel, "Ngân sách (đ):", _budget, 0, 1);
        AddField(_editor_panel, "Trạng thái:", _status, 2, 1);
        AddField(_editor_panel, "Ngày bắt đầu:", _start_date, 0, 2);
        AddField(_editor_panel, "Hạn hoàn thành:", _deadline, 2, 2);
        AddField(_editor_panel, "Ngày kết thúc:", _end_date, 0, 3);
        AddField(_editor_panel, "Phòng ban:", WithLookup(_department, _department_service is not null,
            () => RunAsync(LookupDepartmentAsync)), 2, 3);
        AddField(_editor_panel, "Người quản lý:", WithLookup(_manager, _employee_service is not null,
            () => RunAsync(LookupManagerAsync)), 0, 4);
        AddField(_editor_panel, "Mô tả:", _txt_description, 2, 4);
        BuildSearchPanel();
        _content_panel.Controls.Add(_editor_panel);
        _content_panel.Controls.Add(_search_panel);
        _layout.Controls.Add(_content_panel, 0, 2);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        actions.Controls.AddRange([_btn_commit, _btn_new, _load_button]);
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_project_list, () => "Danh sách dự án",
            value_properties: new Dictionary<int, string> { [5] = nameof(Project.Budget) }));
        _layout.Controls.Add(actions, 0, 3);
        _quick_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _quick_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(_quick_panel, "Tìm nhanh:", _quick_search, 0, 0);
        _layout.Controls.Add(_quick_panel, 0, 4);
        _layout.Controls.Add(_project_list, 0, 5);
        _layout.Controls.Add(_record_label, 0, 6);
        Controls.Add(_layout);
    }

    private static void ConfigureFields(TableLayoutPanel panel, int rows, int height)
    {
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int row = 0; row < rows; row++) panel.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
    }

    private void BuildSearchPanel()
    {
        var panel=new AdvancedSearchPanel(matches:_search_match,negate:_search_exclude,search_button:_btn_apply_search,clear_button:_btn_clear_search);
        _search_budget_from.PlaceholderText="Từ; VD: 10.000.000";_search_budget_to.PlaceholderText="Đến; VD: 100.000.000";
        panel.AddField("Mã dự án:",_search_code);panel.AddField("Tên dự án:",_search_name);
        panel.AddField("Phòng ban:",_search_department);panel.AddField("Người quản lý:",_search_manager);
        panel.AddField("Trạng thái:",_search_status);panel.AddField("Mô tả:",_search_description);
        panel.AddField("Ngân sách từ/đến:",AdvancedSearchPanel.AddField(_search_budget_from,_search_budget_to));
        panel.AddField("Bắt đầu từ/đến:",AdvancedSearchPanel.AddField(_search_start_from,_search_start_to));
        SearchLayoutHelper.SetColumnSpan(_search_panel,panel,_search_summary);
    }

    private static Button CreateButton(string text) => new() { Text = text, AutoSize = true, MinimumSize = new Size(80, 30), Margin = new Padding(3) };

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
            SwitchMode(ProjectAction.Add);
            await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_edit.Click += (_, _) => SwitchMode(ProjectAction.Edit);
        _btn_delete.Click += (_, _) => SwitchMode(ProjectAction.Delete);
        _btn_search.Click += (_, _) => SwitchMode(ProjectAction.Search);
        _btn_commit.Click += async (_, _) => await SaveAsync();
        _load_button.Click += async (_, _) => await RunAsync(ReloadCoreAsync);
        _btn_new.Click += async (_, _) =>
        {
            if (_busy) return;
            ResetEditor();
            if (_current_action == ProjectAction.Add) await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_apply_search.Click += (_, _) => ApplySearch();
        _btn_clear_search.Click += (_, _) => ClearSearch();
        _quick_search.TextChanged += (_, _) => RenderList(FilterCachedItems());
        _project_list.SelectedIndexChanged += (_, _) =>
        {
            _btn_details.Enabled = !_busy && _project_list.SelectedItems.Count == 1;
            if (!_updating_list && !_busy) SelectFromList();
        };
        _btn_details.Click += async (_, _) =>
        {
            if (_project_list.SelectedItems.Count == 1) await ShowProjectDetailsAsync(_project_list.SelectedItems[0]);
        };
        _project_list.MouseDoubleClick += async (_, args) =>
        {
            if (args.Button == MouseButtons.Left) await ShowProjectDetailsAsync(_project_list.GetItemAt(args.X, args.Y));
        };
        foreach (TextBox input in new[] { _search_code, _search_name, _search_description, _search_budget_from, _search_budget_to })
            input.KeyDown += (_, args) =>
            {
                if (args.KeyCode != Keys.Enter || args.SuppressKeyPress) return;
                args.SuppressKeyPress = true;
                ApplySearch();
            };
    }

    private async Task ShowProjectDetailsAsync(ListViewItem? row)
    {
        if (_busy || row?.Tag is not Project project) return;
        await RunAsync(async () => {
            var members=await _service.GetMembersAsync(project.Id);
            bool refreshed=false;
            do
            {
                var tasks=await _service.GetTasksAsync(project.Id);
                if(IsDisposed)return;
                using var dialog=ProjectRecordDetailsDialog.ForProjectTasks(project,members,tasks);
                if(_task_service is not null && _detail_service is not null)
                    dialog.ConfigureTaskActions(task=>
                    {
                        using var editor=new NewProjectDetailTaskDialog(project,_detail_service,_task_service,task);
                        return editor.ShowDialog(dialog)==DialogResult.OK;
                    });
                if(refreshed)dialog.OpenTasksPage();
                refreshed=dialog.ShowDialog(this)==DialogResult.Retry;
            }while(refreshed);
        });
    }

    private void SwitchMode(ProjectAction action)
    {
        if (_busy) return;
        _current_action = action;
        ResetEditor(clear_selection: action is ProjectAction.Add or ProjectAction.Search);
        if (action is ProjectAction.Edit or ProjectAction.Delete) SelectFromList();
        UpdateModePresentation();
    }

    private void UpdateModePresentation()
    {
        bool has_selection = _selected_id.Length > 0;
        bool search_mode = _current_action == ProjectAction.Search;
        bool delete_mode = _current_action == ProjectAction.Delete;
        _editor_panel.Visible = !search_mode;
        _search_panel.Visible = search_mode;
        if (search_mode) _search_panel.BringToFront(); else _editor_panel.BringToFront();
        _editor_panel.Enabled = !_busy && (_current_action == ProjectAction.Add || has_selection);
        _search_panel.Enabled = _quick_panel.Enabled = !_busy;
        _txt_name.ReadOnly = _txt_description.ReadOnly = delete_mode;
        _budget.ReadOnly = delete_mode;
        _budget.Enabled = !delete_mode;
        _status.ReadOnly = delete_mode;
        _start_date.Enabled = _deadline.Enabled = _end_date.Enabled = !delete_mode;
        _department.Parent!.Enabled = _manager.Parent!.Enabled = !delete_mode;
        _layout.RowStyles[2].Height = search_mode ? 284 : 220;
        _layout.RowStyles[4].Height = search_mode ? 0 : 34;
        _quick_panel.Visible = !search_mode;
        _btn_new.Visible = _btn_commit.Visible = !search_mode;
        _btn_new.Enabled = _load_button.Enabled = _project_list.Enabled = !_busy;
        _btn_details.Enabled = !_busy && _project_list.SelectedItems.Count == 1;
        _btn_commit.Enabled = !_busy && (_current_action == ProjectAction.Add || has_selection);
        _btn_commit.Text = _current_action switch { ProjectAction.Edit => "Lưu thay đổi", ProjectAction.Delete => "Xác nhận xóa", _ => "Lưu dự án mới" };
        _mode_label.Text = _current_action switch
        {
            ProjectAction.Edit => has_selection ? $"Sửa dự án [{_selected_id}]" : "Sửa: chọn dự án trong bảng bên dưới",
            ProjectAction.Delete => has_selection ? $"Xóa dự án [{_selected_id}]" : "Xóa: chọn dự án trong bảng bên dưới",
            ProjectAction.Search => "Tìm kiếm dự án",
            _ => "Thêm dự án mới"
        };
        Button active_button = _current_action switch { ProjectAction.Edit => _btn_edit, ProjectAction.Delete => _btn_delete, ProjectAction.Search => _btn_search, _ => _btn_add };
        foreach (Button button in new[] { _btn_add, _btn_edit, _btn_delete, _btn_details, _btn_search })
        {
            Color color = ReferenceEquals(button, active_button) ? Color.FromArgb(22, 128, 96) : Color.FromArgb(44, 85, 119);
            button.UseVisualStyleBackColor = false;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = color;
            button.ForeColor = Color.White;
            button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(color, .12f);
            button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(color, .12f);
        }
    }

    private void ResetEditor(bool clear_selection = true)
    {
        _updating_list = true;
        try
        {
            _selected_id = string.Empty;
            _txt_code.Text = _current_action == ProjectAction.Add ? _next_project_id : string.Empty;
            _txt_name.Clear();
            _budget.Value = 0;
            _status.Text = "Chưa bắt đầu";
            _start_date.Value = _deadline.Value = _end_date.Value = DateTime.Today;
            _end_date.Checked = false;
            _department.SelectedIndex = _manager.SelectedIndex = -1;
            _txt_description.Clear();
            if (clear_selection) _project_list.SelectedItems.Clear();
        }
        finally { _updating_list = false; }
        UpdateModePresentation();
    }

    private void SelectFromList()
    {
        if (_current_action is not (ProjectAction.Edit or ProjectAction.Delete)) return;
        if (_project_list.SelectedItems.Count != 1 || _project_list.SelectedItems[0].Tag is not Project item)
        {
            ResetEditor(clear_selection: false);
            return;
        }
        _selected_id = item.Id;
        _txt_code.Text = item.Id;
        _txt_name.Text = item.Name;
        _budget.Value = item.Budget;
        _status.Text = item.Status;
        _start_date.Value = item.StartDate;
        _deadline.Value = item.Deadline;
        _end_date.Value = item.EndDate ?? DateTime.Today;
        _end_date.Checked = item.EndDate.HasValue;
        _department.SelectedValue = item.DepartmentId;
        _manager.SelectedValue = item.ManagerId;
        _txt_description.Text = item.Description;
        UpdateModePresentation();
    }

    private async Task ReloadCoreAsync()
    {
        string department_id = ChoiceId(_search_department), manager_id = ChoiceId(_search_manager);
        var departments = await _lookups.GetDepartmentsAsync();
        var managers = await _lookups.GetEmployeesAsync();
        if (IsDisposed) return;
        BindChoices(_department, departments);
        BindChoices(_manager, managers);
        BindChoices(_search_department, [new LookupItem { Id = "", Name = "Tất cả" }, .. departments]);
        BindChoices(_search_manager, [new LookupItem { Id = "", Name = "Tất cả" }, .. managers]);
        _search_department.SelectedValue = department_id;
        _search_manager.SelectedValue = manager_id;
        var items = await _service.GetAllAsync();
        if (IsDisposed) return;
        _cached_items = new ArrayList(items);
        SearchLayoutHelper.Load(_search_status,items.Select(m=>m.Status));
        RenderList(FilterCachedItems());
        if (_current_action == ProjectAction.Add) await RefreshNextIdCoreAsync();
    }

    private async Task RefreshNextIdCoreAsync()
    {
        string next_id = await _service.GetNextIdPreviewAsync();
        if (IsDisposed) return;
        _next_project_id = next_id;
        if (_current_action == ProjectAction.Add) _txt_code.Text = next_id;
    }

    private async Task SaveAsync()
    {
        if (_busy || _current_action == ProjectAction.Search) return;
        if (_current_action != ProjectAction.Add && _selected_id.Length == 0)
        {
            MessageBox.Show(this, "Chọn một dự án trong bảng bên dưới.", "Chọn dự án", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_current_action == ProjectAction.Delete && MessageBox.Show(this, $"Xóa dự án {_selected_id} - {_txt_name.Text}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunAsync(async () =>
        {
            bool delete_mode = _current_action == ProjectAction.Delete;
            string saved_id = _selected_id;
            if (delete_mode) await _service.DeleteAsync(_selected_id);
            else saved_id = await _service.SaveAsync(new Project
            {
                Id = _current_action == ProjectAction.Add ? string.Empty : _selected_id,
                Name = _txt_name.Text,
                Description = _txt_description.Text,
                Budget = _budget.Value,
                StartDate = _start_date.Value.Date,
                Deadline = _deadline.Value.Date,
                EndDate = _end_date.Checked ? _end_date.Value.Date : null,
                DepartmentId = ChoiceId(_department),
                ManagerId = ChoiceId(_manager),
                Status = _status.Text
            });
            await ReloadCoreAsync();
            if (!IsDisposed) MessageBox.Show(this, delete_mode ? $"Đã xóa dự án {saved_id}." : $"Đã lưu dự án {saved_id}.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Dự án", MessageBoxButtons.OK, ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            if (!IsDisposed) { UseWaitCursor = false; UpdateModePresentation(); }
        }
    }

    private ArrayList FilterCachedItems()
    {
        ArrayList source = _applied_filter is null ? _cached_items : new ArrayList(_service.SearchFiltered(_cached_items, _applied_filter));
        return new ArrayList(_service.Search(source, _quick_search.Text));
    }

    private void ApplySearch()
    {
        try
        {
            var filter = new ProjectSearchFilter
            {
                Id = _search_code.Text,
                Name = _search_name.Text,
                Description = _search_description.Text,
                BudgetFrom = ReadBudget(_search_budget_from, "Ngân sách từ"),
                BudgetTo = ReadBudget(_search_budget_to, "Ngân sách đến"),
                DepartmentId = ChoiceId(_search_department),
                ManagerId = ChoiceId(_search_manager),
                Status = SearchLayoutHelper.Value(_search_status),
                ExactMatch=true,
                StartFrom = _search_start_from.Checked ? _search_start_from.Value.Date : null,
                StartTo = _search_start_to.Checked ? _search_start_to.Value.Date : null,
                MatchAny = _search_match.SelectedIndex == 1,
                ExcludeMatches = _search_exclude.Checked
            };
            var result = _service.SearchFiltered(_cached_items, filter);
            _applied_filter = filter;
            _quick_search.Clear();
            RenderList(new ArrayList(result));
            _search_summary.Text = $"Tìm thấy {result.Count} dự án.";
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void ClearSearch()
    {
        _applied_filter = null;
        _search_code.Clear();
        _search_name.Clear();
        _search_description.Clear();
        _search_budget_from.Clear();
        _search_budget_to.Clear();
        _search_status.SelectedValue="";
        _search_department.SelectedIndex = _search_manager.SelectedIndex = 0;
        _search_start_from.Checked = _search_start_to.Checked = false;
        _search_match.SelectedIndex = 0;
        _search_exclude.Checked = false;
        _quick_search.Clear();
        RenderList(_cached_items);
        _search_summary.Text = "Đã xóa bộ lọc, đang hiển thị toàn bộ dự án.";
    }

    private void RenderList(ArrayList source)
    {
        if (IsDisposed) return;
        _updating_list = true;
        _project_list.BeginUpdate();
        try
        {
            _project_list.Items.Clear();
            foreach (object? instance in source)
                if (instance is Project item)
                    _project_list.Items.Add(new ListViewItem([item.Id, item.Name, item.DepartmentName, item.ManagerName, item.Status,
                        item.Budget.ToString("N2"), item.StartDate.ToString("dd/MM/yyyy"), item.Deadline.ToString("dd/MM/yyyy"),
                        item.EndDate?.ToString("dd/MM/yyyy") ?? "", item.Description])
                    { Tag = item });
        }
        finally { _project_list.EndUpdate(); _updating_list = false; }
        ResetEditor();
        _record_label.Text = $"Đang hiển thị {source.Count} / {_cached_items.Count} dự án.";
    }

    private static decimal? ReadBudget(TextBox input, string label)
    {
        return AdvancedSearchPanel.ReadNumber(input,label);
    }

    private static DateTimePicker DateBox(bool optional) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        ShowCheckBox = optional
    };

    private static ComboBox ChoiceBox() => new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private static string ChoiceId(ComboBox box) => box.SelectedValue as string ?? "";
    private static void BindChoices(ComboBox box, List<LookupItem> choices)
    {
        box.DisplayMember = nameof(LookupItem.Name);
        box.ValueMember = nameof(LookupItem.Id);
        box.DataSource = choices;
        box.SelectedIndex = -1;
    }

    private static Control WithLookup(ComboBox input, bool enabled, Func<Task> lookup)
    {
        var panel = new TableLayoutPanel { ColumnCount = 2, RowCount = 1 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, enabled ? 36 : 0));
        input.Dock = DockStyle.Fill;
        input.Margin = Padding.Empty;
        panel.Controls.Add(input, 0, 0);
        var button = new Button { Text = "…", Dock = DockStyle.Fill, Visible = enabled, Margin = new Padding(3, 0, 0, 0) };
        button.Click += async (_, _) => await lookup();
        panel.Controls.Add(button, 1, 0);
        return panel;
    }

    // Tra cứu trả lựa chọn qua static dùng một lần như các màn hình nhân sự.
    private async Task LookupDepartmentAsync()
    {
        if (_department_service is null) return;
        using var dialog = new DepartmentLookupForm(_department_service, await _department_service.GetAllAsync());
        if (IsDisposed || dialog.ShowDialog(this) != DialogResult.OK) return;
        Department? selected = DepartmentLookupForm.TakeSelection();
        if (selected is not null) _department.SelectedValue = selected.Id;
    }

    private async Task LookupManagerAsync()
    {
        if (_employee_service is null) return;
        using var dialog = new EmployeeLookupForm(_employee_service, await _employee_service.GetAllAsync());
        if (IsDisposed || dialog.ShowDialog(this) != DialogResult.OK) return;
        Employee? selected = EmployeeLookupForm.TakeSelection();
        if (selected is not null) _manager.SelectedValue = selected.Id;
    }

    private enum ProjectAction { Add, Edit, Delete, Search }
}
