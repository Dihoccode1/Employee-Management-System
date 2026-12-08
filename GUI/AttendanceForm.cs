using System.Collections;
using BUS;
using DAO;

namespace GUI;

// Hai bảng Main–Sub: trạng thái ở trên, các bản chấm công của trạng thái đó ở dưới.
public sealed class AttendanceForm : Form
{
    private readonly AttendanceBUS _attendance_service;
    private readonly AttendanceStatusBUS _status_service;
    private readonly EmployeeBUS _employee_service;
    private readonly SystemParameterBUS? _parameter_service;
    private ArrayList _statuses = new(), _records = new();
    private List<Employee> _employees = [];
    private AttendanceSearchFilter? _applied_filter;
    private AttendanceAction _current_action = AttendanceAction.Add;
    private string _selected_status_id = "", _editing_record_id = "", _next_id = "", _parameter_text = "";
    private bool _busy, _rendering;
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8) };
    private readonly TableLayoutPanel _editor_layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
    private readonly TableLayoutPanel _editor_fields = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3, Margin = Padding.Empty };
    private readonly AdvancedSearchPanel _advanced_search = new() { Visible = false };
    private readonly ListView _status_list = CreateList(), _attendance_list = CreateList();
    private readonly TextBox _status_search = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, tên hoặc mô tả trạng thái..." };
    private readonly TextBox _record_search = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, nhân viên hoặc ngày..." };
    private readonly EmployeeQuickSearch _employee_quick_search;
    private readonly EmployeeQuickSearch _employee_input_suggestions;
    private readonly TextBox _code_box = new() { ReadOnly = true, TabStop = false };
    private readonly TextBox _employee_name = new() { MaxLength = 150 };
    private readonly ComboBox _entry_status = new()
    {
        Name = "AttendanceEntryStatus", DropDownStyle = ComboBoxStyle.DropDownList,
        DisplayMember = nameof(LookupItem.Name), ValueMember = nameof(LookupItem.Id), BindingContext = new BindingContext()
    };
    private readonly DateTimePicker _work_date = DateBox(false), _check_in = TimeBox(), _check_out = TimeBox();
    private readonly TextBox _filter_code = new() {PlaceholderText="VD: CC001"};
    private readonly ComboBox _filter_employee=SearchLayoutHelper.CreateList();
    private readonly DateTimePicker _filter_from = DateBox(true), _filter_to = DateBox(true);
    private readonly Label _mode_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _message_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Button _btn_add = CreateButton("Thêm"), _btn_edit = CreateButton("Sửa"),
        _btn_delete = CreateButton("Xóa"), _btn_search = CreateButton("Tìm kiếm nâng cao"),
        _btn_commit = CreateButton("Lưu chấm công mới"), _btn_new = CreateButton("Làm mới"),
        _reload_button = CreateButton("Tải lại"), _btn_statuses = CreateButton("Quản lý trạng thái"),
        _btn_employee = CreateButton("…");

    public AttendanceForm(AttendanceBUS attendance_service, AttendanceStatusBUS status_service,
        EmployeeBUS employee_service, SystemParameterBUS? parameter_service = null)
    {
        _employee_quick_search = new EmployeeQuickSearch(_record_search);
        _employee_input_suggestions = new EmployeeQuickSearch(_employee_name);
        _employee_name.Name = "AttendanceEmployeeInput";
        _attendance_list.Name = "AttendanceRecordsList";
        _employee_name.PlaceholderText = "VD: NV001 hoặc tên nhân viên; chọn dòng gợi ý";
        _attendance_service = attendance_service;
        _status_service = status_service;
        _employee_service = employee_service;
        _parameter_service = parameter_service;
        Text = "Quản lý chấm công ngày";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        _status_list.Columns.Add("Mã trạng thái", 115);
        _status_list.Columns.Add("Trạng thái", 230);
        _status_list.Columns.Add("Mô tả", 500);
        foreach (var column in new[] { ("Mã chấm công", 110), ("Nhân viên", 245), ("Ngày", 110),
            ("Giờ vào", 95), ("Giờ ra", 95), ("Trạng thái khi lưu", 190) })
            _attendance_list.Columns.Add(column.Item1, column.Item2);
        BuildLayout();
        HookEvents();
        _filter_from.Checked = _filter_to.Checked = false;
        ResetEditor();
        Shown += async (_, _) => await RunAsync(ReloadCoreAsync);
        FormClosing += (_, args) => args.Cancel = _busy;
        TableColumnLayout.Apply(this);
    }

    private void BuildLayout()
    {
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var modes = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        modes.Controls.AddRange([_btn_add, _btn_edit, _btn_delete, _btn_search]);
        _layout.Controls.Add(modes, 0, 0);
        var status_actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        status_actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        status_actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        status_actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        status_actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        AddField(status_actions, "Tìm trạng thái:", _status_search, 0, 0);
        status_actions.Controls.Add(_reload_button, 2, 0);
        status_actions.Controls.Add(_btn_statuses, 3, 0);
        _layout.Controls.Add(status_actions, 0, 1);
        var status_group = new GroupBox { Text = "1. Trạng thái chấm công — chọn trạng thái để xem dữ liệu", Dock = DockStyle.Fill };
        status_group.Controls.Add(_status_list);
        _layout.Controls.Add(status_group, 0, 2);

        _editor_layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        _editor_layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _editor_layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        _editor_layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        _editor_layout.Controls.Add(_mode_label, 0, 0);
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _editor_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int row = 0; row < 3; row++) _editor_fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
        var employee_field = new TableLayoutPanel { ColumnCount = 2, RowCount = 1 };
        employee_field.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        employee_field.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
        _employee_name.Dock = DockStyle.Fill;
        _employee_name.Margin = Padding.Empty;
        _btn_employee.Dock = DockStyle.Fill;
        _btn_employee.Text = "...";
        _btn_employee.AutoSize = false;
        _btn_employee.MinimumSize = Size.Empty;
        employee_field.Controls.Add(_employee_name, 0, 0);
        employee_field.Controls.Add(_btn_employee, 1, 0);
        AddField(_editor_fields, "Mã chấm công:", _code_box, 0, 0);
        AddField(_editor_fields, "Nhân viên:", employee_field, 2, 0);
        AddField(_editor_fields, "Ngày chấm công:", _work_date, 0, 1);
        AddField(_editor_fields, "Giờ vào:", _check_in, 2, 1);
        AddField(_editor_fields, "Giờ ra:", _check_out, 0, 2);
        AddField(_editor_fields, "Trạng thái:", _entry_status, 2, 2);
        _advanced_search.AddField("Mã chấm công:", _filter_code);
        _advanced_search.AddField("Nhân viên:", _filter_employee);
        _advanced_search.AddField("Chấm công từ/đến:", AdvancedSearchPanel.AddField(_filter_from,_filter_to));
        var content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        content.Controls.Add(_editor_fields);
        content.Controls.Add(_advanced_search);
        _editor_layout.Controls.Add(content, 0, 1);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        actions.Controls.AddRange([_btn_commit, _btn_new]);
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_attendance_list, () => "Chấm công ngày - " + _selected_status_id));
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_status_list, () => "Trạng thái chấm công", "Xuất Excel trạng thái"));
        _editor_layout.Controls.Add(actions, 0, 2);
        var quick = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        quick.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        quick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(quick, "Tìm nhanh:", _record_search, 0, 0);
        _editor_layout.Controls.Add(quick, 0, 3);
        _layout.Controls.Add(_editor_layout, 0, 3);
        var records_group = new GroupBox { Text = "2. Chấm công thuộc trạng thái đang chọn — nhấp đúp để xem chi tiết", Dock = DockStyle.Fill };
        records_group.Controls.Add(_attendance_list);
        _layout.Controls.Add(records_group, 0, 4);
        _layout.Controls.Add(_message_label, 0, 5);
        Controls.Add(_layout);
    }

    private void HookEvents()
    {
        _btn_add.Click += async (_, _) =>
        {
            if (_busy) return;
            SwitchMode(AttendanceAction.Add);
            await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_edit.Click += (_, _) => SwitchMode(AttendanceAction.Edit);
        _btn_delete.Click += (_, _) => SwitchMode(AttendanceAction.Delete);
        _btn_search.Click += (_, _) => SwitchMode(AttendanceAction.Search);
        _btn_commit.Click += async (_, _) => await SaveAsync();
        _reload_button.Click += async (_, _) => await RunAsync(ReloadCoreAsync);
        _btn_new.Click += async (_, _) =>
        {
            if (_busy) return;
            ResetEditor();
            if (_current_action == AttendanceAction.Add) await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_employee.Click += async (_, _) => await RunAsync(PickEmployeeCoreAsync);
        _btn_statuses.Click += async (_, _) => await RunAsync(async () =>
        {
            using var form = new AttendanceStatusForm(_status_service);
            form.ShowDialog(this);
            await ReloadCoreAsync();
        });
        _status_search.TextChanged += (_, _) => { if (!_busy) RenderStatuses(_selected_status_id, _editing_record_id); };
        _record_search.TextChanged += (_, _) => { if (!_busy) RenderRecords(); };
        _status_list.SelectedIndexChanged += (_, _) =>
        {
            if (_rendering || _busy) return;
            SetSelectedStatus();
            RenderRecords();
        };
        _attendance_list.SelectedIndexChanged += (_, _) => { if (!_rendering && !_busy) SelectRecord(); };
        _attendance_list.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                ShowAttendanceDetails(_attendance_list.GetItemAt(args.X, args.Y));
        };
        _attendance_list.KeyDown += (_, args) =>
        {
            if (args.KeyCode != Keys.Enter || _attendance_list.SelectedItems.Count != 1) return;
            args.Handled = args.SuppressKeyPress = true;
            ShowAttendanceDetails(_attendance_list.SelectedItems[0]);
        };
        _advanced_search.SearchRequested += (_, _) => ApplyAdvancedFilter();
        _advanced_search.ClearRequested += (_, _) =>
        {
            if (_busy) return;
            _applied_filter = null;
            _advanced_search.ClearInputs();
            _record_search.Clear();
            RenderRecords();
        };
    }

    private void ShowAttendanceDetails(ListViewItem? row)
    {
        if (_busy || row?.Tag is not Attendance record
            || !string.Equals(record.AttendanceStatusId, _selected_status_id, StringComparison.OrdinalIgnoreCase)) return;
        var employee = _employees.FirstOrDefault(item => string.Equals(item.Id, record.EmployeeId, StringComparison.OrdinalIgnoreCase));
        var status = _statuses.OfType<AttendanceStatusInfo>().FirstOrDefault(item =>
            string.Equals(item.Id, record.AttendanceStatusId, StringComparison.OrdinalIgnoreCase));
        using var dialog = ProjectRecordDetailsDialog.ForAttendance(record, employee, status);
        dialog.ShowDialog(TopLevelControl ?? this);
    }

    private void SwitchMode(AttendanceAction action)
    {
        if (_busy) return;
        _current_action = action;
        ResetEditor(clear_selection: action is AttendanceAction.Add or AttendanceAction.Search);
        if (action is AttendanceAction.Edit or AttendanceAction.Delete) SelectRecord();
    }

    private void UpdateModePresentation()
    {
        bool search_mode = _current_action == AttendanceAction.Search;
        bool delete_mode = _current_action == AttendanceAction.Delete;
        bool has_status = _selected_status_id.Length > 0;
        bool has_record = _editing_record_id.Length > 0;
        _advanced_search.Visible = search_mode;
        _editor_fields.Visible = !search_mode;
        if (search_mode) _advanced_search.BringToFront(); else _editor_fields.BringToFront();
        _advanced_search.Enabled = !_busy && has_status;
        _editor_fields.Enabled = !_busy && (_current_action == AttendanceAction.Add || has_record);
        _employee_name.ReadOnly = delete_mode;
        _entry_status.Enabled = !delete_mode;
        _work_date.Enabled = _check_in.Enabled = _check_out.Enabled = _btn_employee.Enabled = !delete_mode;
        _layout.RowStyles[3].Height = search_mode ? _advanced_search.PanelHeight + 104 : 220;
        _editor_layout.RowStyles[2].Height = 40;
        _btn_commit.Visible = _btn_new.Visible = !search_mode;
        _btn_commit.Enabled = !_busy && (_current_action == AttendanceAction.Add || has_record);
        _btn_new.Enabled = _reload_button.Enabled = _btn_statuses.Enabled = _status_list.Enabled = _attendance_list.Enabled = !_busy;
        _status_search.Enabled = _record_search.Enabled = !_busy;
        _btn_commit.Text = _current_action switch { AttendanceAction.Edit => "Lưu thay đổi", AttendanceAction.Delete => "Xác nhận xóa", _ => "Lưu chấm công mới" };
        _mode_label.Text = _current_action switch
        {
            AttendanceAction.Edit => has_record ? $"Sửa chấm công [{_editing_record_id}]" : "Sửa: chọn bản chấm công trong bảng dưới",
            AttendanceAction.Delete => has_record ? $"Xóa chấm công [{_editing_record_id}]" : "Xóa: chọn bản chấm công trong bảng dưới",
            AttendanceAction.Search => has_status ? $"Tìm kiếm chấm công thuộc trạng thái {_selected_status_id}" : "Chọn trạng thái ở bảng trên để tìm chấm công.",
            _ => "Thêm chấm công mới"
        };
        Button active = _current_action switch { AttendanceAction.Edit => _btn_edit, AttendanceAction.Delete => _btn_delete, AttendanceAction.Search => _btn_search, _ => _btn_add };
        foreach (Button button in new[] { _btn_add, _btn_edit, _btn_delete, _btn_search })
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

    private void ResetEditor(bool clear_selection = true)
    {
        _editing_record_id = "";
        _code_box.Text = _current_action == AttendanceAction.Add ? _next_id : "";
        _employee_name.Clear();
        SelectEntryStatus(_selected_status_id);
        _work_date.Value = DateTime.Today;
        _check_in.Value = _check_out.Value = DateTime.Today;
        if (clear_selection)
        {
            _rendering = true;
            try { _attendance_list.SelectedItems.Clear(); }
            finally { _rendering = false; }
        }
        UpdateModePresentation();
    }

    private void SetSelectedStatus()
    {
        var status = _status_list.SelectedItems.Count == 1 ? _status_list.SelectedItems[0].Tag as AttendanceStatusInfo : null;
        _selected_status_id = status?.Id ?? "";
    }

    private void SelectEntryStatus(string status_id)
    {
        if (_entry_status.DataSource is null) return;
        _entry_status.SelectedValue = status_id;
        if (_entry_status.SelectedIndex < 0 && _entry_status.Items.Count > 0) _entry_status.SelectedIndex = 0;
    }

    private void SelectRecord()
    {
        if (_current_action is AttendanceAction.Add or AttendanceAction.Search) return;
        if (_attendance_list.SelectedItems.Count != 1 || _attendance_list.SelectedItems[0].Tag is not Attendance record)
        {
            ResetEditor(clear_selection: false);
            return;
        }
        _editing_record_id = record.Id;
        _code_box.Text = record.Id;
        _employee_name.Text = $"{record.EmployeeId} - {record.EmployeeName}";
        SelectEntryStatus(record.AttendanceStatusId);
        _work_date.Value = record.WorkDate;
        _check_in.Value = DateTime.Today.Add(record.CheckIn);
        _check_out.Value = DateTime.Today.Add(record.CheckOut);
        UpdateModePresentation();
    }

    private async Task ReloadCoreAsync()
    {
        if (_parameter_service is not null)
        {
            int days = await _parameter_service.GetIntValueAsync("STANDARD_WORK_DAYS", 26);
            decimal hours = await _parameter_service.GetDecimalValueAsync("STANDARD_WORK_HOURS", 8m);
            _parameter_text = $"Công chuẩn: {days} ngày/tháng, {hours:0.##} giờ/ngày";
        }
        var statuses = await _status_service.GetAllAsync();
        var records = await _attendance_service.GetAllAsync();
        var employees = await _employee_service.GetAllAsync();
        string next_id = _current_action == AttendanceAction.Add ? await _attendance_service.GetNextIdPreviewAsync() : _next_id;
        if (IsDisposed) return;
        _statuses = new ArrayList(statuses);
        _records = new ArrayList(records);
        SetEmployeeChoices(employees);
        _entry_status.DataSource = statuses.Select(status => new LookupItem { Id = status.Id, Name = status.AttendanceStatus }).ToList();
        _employee_quick_search.SetEmployees(EmployeeQuickSearchBUS.GetEmployees(records));
        SearchLayoutHelper.LoadLookups(_filter_employee,records.Select(m=>new LookupItem {Id=m.EmployeeId,Name=m.EmployeeName}));
        _next_id = next_id;
        RenderStatuses(_selected_status_id, _editing_record_id);
    }

    private async Task RefreshNextIdCoreAsync()
    {
        string next_id = await _attendance_service.GetNextIdPreviewAsync();
        if (IsDisposed) return;
        _next_id = next_id;
        if (_current_action == AttendanceAction.Add) _code_box.Text = next_id;
    }

    private void RenderStatuses(string status_id, string record_id)
    {
        _rendering = true;
        _status_list.BeginUpdate();
        try
        {
            _status_list.Items.Clear();
            ListViewItem? selected = null;
            foreach (AttendanceStatusInfo status in _status_service.Search(_statuses, _status_search.Text))
            {
                var row = new ListViewItem([status.Id, status.AttendanceStatus, status.Description]) { Tag = status };
                _status_list.Items.Add(row);
                if (status.Id == status_id) selected = row;
            }
            selected ??= _status_list.Items.Count > 0 ? _status_list.Items[0] : null;
            if (selected is not null) selected.Selected = true;
        }
        finally { _status_list.EndUpdate(); _rendering = false; }
        SetSelectedStatus();
        RenderRecords(_selected_status_id == status_id ? record_id : "");
    }

    private void RenderRecords(string record_id = "")
    {
        _rendering = true;
        _attendance_list.BeginUpdate();
        try
        {
            _attendance_list.Items.Clear();
            var source = _applied_filter is null ? _records
                : new ArrayList(_attendance_service.SearchFiltered(_records, _selected_status_id, _applied_filter));
            var scoped_records = _attendance_service.Search(source, _selected_status_id, "").Cast<Attendance>();
            foreach (Attendance record in EmployeeQuickSearchBUS.Search(scoped_records, _record_search.Text,
                         _employee_quick_search.SelectedEmployeeId))
            {
                var row = new ListViewItem([record.Id, $"{record.EmployeeId} - {record.EmployeeName}",
                    record.WorkDate.ToString("dd/MM/yyyy"), record.CheckIn.ToString(@"hh\:mm\:ss"),
                    record.CheckOut.ToString(@"hh\:mm\:ss"), record.AttendanceStatus])
                { Tag = record };
                _attendance_list.Items.Add(row);
                row.Selected = _current_action is AttendanceAction.Edit or AttendanceAction.Delete && record.Id == record_id;
            }
        }
        finally { _attendance_list.EndUpdate(); _rendering = false; }
        ResetEditor(clear_selection: false);
        SelectRecord();
        _message_label.Text = $"Trạng thái {_selected_status_id}: {_attendance_list.Items.Count} bản chấm công. {_parameter_text}";
    }

    private async Task PickEmployeeCoreAsync()
    {
        var employees = await _employee_service.GetAllAsync();
        if (IsDisposed) return;
        SetEmployeeChoices(employees);
        using var form = new EmployeeLookupForm(_employee_service, employees);
        if (IsDisposed || form.ShowDialog(this) != DialogResult.OK) return;
        Employee? selected = EmployeeLookupForm.TakeSelection();
        if (selected is null) return;
        _employee_name.Text = $"{selected.Id} - {selected.FullName}";
    }

    private void SetEmployeeChoices(List<Employee> employees)
    {
        _employees = employees;
        _employee_input_suggestions.SetEmployees(employees.Select(employee => new LookupItem
            { Id = employee.Id, Name = $"{employee.Id} - {employee.FullName}" }).ToList());
    }

    private Attendance ReadAttendanceInput()
    {
        string input = _employee_name.Text.Trim();
        var matches = _employees.Where(employee => string.Equals(employee.Id, input, StringComparison.OrdinalIgnoreCase)
            || string.Equals($"{employee.Id} - {employee.FullName}", input, StringComparison.OrdinalIgnoreCase)
            || string.Equals(employee.FullName, input, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1)
            throw new ArgumentException(matches.Length > 1
                ? "Có nhiều nhân viên trùng tên. Hãy nhập mã NV hoặc chọn đúng dòng gợi ý."
                : "Hãy nhập đúng mã nhân viên hoặc chọn nhân viên trong danh sách gợi ý.");
        string status_id = _entry_status.SelectedValue as string ?? "";
        if (!_statuses.OfType<AttendanceStatusInfo>().Any(status => status.Id == status_id))
            throw new ArgumentException("Hãy chọn trạng thái chấm công.");
        return new Attendance
        {
            Id = _current_action == AttendanceAction.Add ? "" : _editing_record_id,
            EmployeeId = matches[0].Id, AttendanceStatusId = status_id, WorkDate = _work_date.Value.Date,
            CheckIn = _check_in.Value.TimeOfDay, CheckOut = _check_out.Value.TimeOfDay
        };
    }

    private async Task SaveAsync()
    {
        if (_busy || _current_action == AttendanceAction.Search) return;
        if (_current_action != AttendanceAction.Add && _editing_record_id.Length == 0) return;
        if (_current_action == AttendanceAction.Delete && MessageBox.Show(this, $"Xóa chấm công {_editing_record_id}?",
            "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunAsync(async () =>
        {
            bool adding = _current_action == AttendanceAction.Add, deleting = _current_action == AttendanceAction.Delete;
            string saved_id = _editing_record_id;
            if (deleting) await _attendance_service.DeleteAsync(saved_id);
            else
            {
                var record = ReadAttendanceInput();
                saved_id = await _attendance_service.SaveAsync(record);
                _selected_status_id = record.AttendanceStatusId;
                if (!_status_service.Search(_statuses, _status_search.Text).Cast<AttendanceStatusInfo>().Any(status => status.Id == _selected_status_id))
                    _status_search.Clear();
            }
            _editing_record_id = deleting ? "" : saved_id;
            try { await ReloadCoreAsync(); }
            catch
            {
                if (adding) { _current_action = AttendanceAction.Edit; _editing_record_id = saved_id; _code_box.Text = saved_id; }
                throw;
            }
            _message_label.Text = deleting ? $"Đã xóa chấm công {saved_id}." : $"Đã lưu chấm công {saved_id}.";
        });
    }

    private void ApplyAdvancedFilter()
    {
        if (_busy || _selected_status_id.Length == 0) return;
        try
        {
            var filter = new AttendanceSearchFilter
            {
                Id = _filter_code.Text,
                Employee = SearchLayoutHelper.Value(_filter_employee),
                WorkFrom = _filter_from.Checked ? _filter_from.Value.Date : null,
                WorkTo = _filter_to.Checked ? _filter_to.Value.Date : null,
                MatchAny = _advanced_search.MatchAny,
                ExcludeMatches = _advanced_search.ExcludeMatches
            };
            _ = _attendance_service.SearchFiltered(_records, _selected_status_id, filter);
            _applied_filter = filter;
            _record_search.Clear();
            RenderRecords();
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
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
            if (!IsDisposed) MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK,
                ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            if (!IsDisposed) { UseWaitCursor = false; UpdateModePresentation(); }
        }
    }

    private static Button CreateButton(string text) => new() { Text = text, AutoSize = true, MinimumSize = new Size(80, 30), Margin = new Padding(3) };
    private static ListView CreateList() => new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, GridLines = true };
    private static DateTimePicker DateBox(bool optional) => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", ShowCheckBox = optional };
    private static DateTimePicker TimeBox() => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm:ss", ShowUpDown = true };
    private static void AddField(TableLayoutPanel panel, string label, Control input, int column, int row)
    {
        panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, row);
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(3, 4, 8, 3);
        panel.Controls.Add(input, column + 1, row);
    }
    private enum AttendanceAction { Add, Edit, Delete, Search }
}
