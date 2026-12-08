using System.Collections;
using System.Globalization;
using BUS;
using DAO;

namespace GUI;

// GUI đổi chế độ và trình bày dữ liệu; kiểm tra nghiệp vụ ở BUS, SQL nằm trong DAO.
public sealed class PositionForm : Form
{
    private readonly PositionBUS _service;
    private readonly EmployeeBUS _employee_service;
    private ArrayList _employees = new();
    private ArrayList _cached_items = new();
    private PositionSearchFilter? _applied_filter;
    private PositionAction _current_action = PositionAction.Add;
    private string _selected_id = string.Empty;
    private string _next_position_id = string.Empty;
    private bool _updating_list;
    private bool _busy;

    private readonly Button _btn_add = CreateButton("Thêm");
    private readonly Button _btn_edit = CreateButton("Sửa");
    private readonly Button _btn_delete = CreateButton("Xóa");
    private readonly Button _btn_search = CreateButton("Tìm kiếm nâng cao");
    private readonly Button _btn_commit = CreateButton("Lưu chức vụ mới");
    private readonly Button _btn_new = CreateButton("Làm mới");
    private readonly Button _load_button = CreateButton("Tải lại");
    private readonly Button _btn_add_employee = new()
    {
        Name = "AddPositionEmployee", Text = "Thêm nhân viên", AutoSize = true,
        Enabled = false, MinimumSize = new Size(150, 30), Margin = new Padding(3),
        BackColor = Color.FromArgb(22, 128, 96), ForeColor = Color.White, FlatStyle = FlatStyle.Flat
    };
    private readonly Label _mode_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _record_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _txt_code = new() { ReadOnly = true, TabStop = false, MaxLength = 25 };
    private readonly TextBox _txt_name = new() { MaxLength = 100 };
    private readonly NumericUpDown _allowance = new() { DecimalPlaces = 2, ThousandsSeparator = true, Minimum = 0, Maximum = 9999999999999999.99m, Increment = 100000 };
    private readonly TextBox _txt_description = new() { MaxLength = 500, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox _quick_search = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm theo mã, tên hoặc mô tả..." };
    private readonly TextBox _search_code = new() { MaxLength = 25, PlaceholderText = "Ví dụ: CV001" };
    private readonly TextBox _search_name = new() { MaxLength = 100, PlaceholderText = "Ví dụ: Nhân sự" };
    private readonly TextBox _search_description = new() { MaxLength = 500, PlaceholderText = "Nhập nội dung cần tìm" };
    private readonly TextBox _search_allowance_from = new() { PlaceholderText = "Không giới hạn" };
    private readonly TextBox _search_allowance_to = new() { PlaceholderText = "Không giới hạn" };
    private readonly ComboBox _search_match = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _search_exclude = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly Button _btn_apply_search = CreateButton("Tìm kiếm");
    private readonly Button _btn_clear_search = CreateButton("Xóa bộ lọc");
    private readonly Label _search_summary = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Text = "Chưa áp dụng bộ lọc." };
    private readonly Panel _content_panel = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _editor_panel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
    private readonly TableLayoutPanel _search_panel = new() { Dock = DockStyle.Fill, Padding = new Padding(4), ColumnCount = 1, RowCount = 4 };
    private readonly TableLayoutPanel _quick_panel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 7 };
    private readonly ListView _position_list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };
    private readonly ListView _employee_list = new()
    {
        Name = "PositionEmployees", Dock = DockStyle.Fill, View = View.Details,
        FullRowSelect = true, MultiSelect = false, HideSelection = false, GridLines = true
    };
    private readonly GroupBox _employee_panel = new()
    {
        Dock = DockStyle.Fill, Text = "Nhân viên — chọn một chức vụ ở bảng trên (nhấp đúp nhân viên để xem chi tiết)"
    };

    public PositionForm(string? connection_string = null)
    {
        string connection = connection_string ?? Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
            ?? "Server=localhost;Database=HumanResourceManagement;Integrated Security=True;TrustServerCertificate=True";
        _service = ServiceFactory.CreatePositionService(connection);
        _employee_service = ServiceFactory.CreateEmployeeService(connection);
        Text = "Chức vụ (Main–Sub)";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1000, 680);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        _search_match.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _search_match.SelectedIndex = 0;
        _position_list.Columns.Add("Mã chức vụ", 110);
        _position_list.Columns.Add("Tên chức vụ", 210);
        _position_list.Columns.Add("Phụ cấp chức vụ (đ)", 160, HorizontalAlignment.Right);
        _position_list.Columns.Add("Mô tả", 285);
        _position_list.Name = "PositionList";
        foreach (var column in new (string Name, int Width)[]
        {
            ("Mã NV", 95), ("Họ và tên", 210), ("Phòng ban", 160),
            ("Ngày vào làm", 120), ("Điện thoại", 130), ("Email", 210), ("Trạng thái", 140)
        }) _employee_list.Columns.Add(column.Name, column.Width);
        BuildLayout();
        HookEvents();
        SwitchMode(PositionAction.Add);
        Shown += async (_, _) => await RunAsync(ReloadCoreAsync);
        TableColumnLayout.Apply(this);
    }

    private void BuildLayout()
    {
        foreach (int height in new[] { 42, 28, 184, 40, 34 })
            _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        toolbar.Controls.AddRange([_btn_add, _btn_edit, _btn_delete, _btn_search]);
        _layout.Controls.Add(toolbar, 0, 0);
        _layout.Controls.Add(_mode_label, 0, 1);

        _editor_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _editor_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _editor_panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        _editor_panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        _editor_panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        _editor_panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        AddField(_editor_panel, "Mã chức vụ:", _txt_code, 0, 0);
        AddField(_editor_panel, "Tên chức vụ:", _txt_name, 0, 1);
        AddField(_editor_panel, "Phụ cấp (đ):", _allowance, 0, 2);
        AddField(_editor_panel, "Mô tả:", _txt_description, 0, 3);
        BuildSearchPanel();
        _content_panel.Controls.Add(_editor_panel);
        _content_panel.Controls.Add(_search_panel);
        _layout.Controls.Add(_content_panel, 0, 2);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        actions.Controls.AddRange([_btn_commit, _btn_new, _load_button]);
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_position_list, () => "Danh sách chức vụ",
            value_properties: new Dictionary<int, string> { [2] = nameof(Position.AllowanceAmount) }));
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_employee_list, () => _employee_panel.Text, "Xuất Excel nhân viên"));
        _layout.Controls.Add(actions, 0, 3);
        _quick_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _quick_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(_quick_panel, "Tìm nhanh:", _quick_search, 0, 0);
        _layout.Controls.Add(_quick_panel, 0, 4);
        // Main: chức vụ. Sub: nhân viên liên kết bằng PositionId của chức vụ đang chọn.
        var main_sub = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty
        };
        main_sub.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        main_sub.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        var position_panel = new GroupBox
        {
            Dock = DockStyle.Fill, Text = "Danh sách chức vụ — chọn một dòng để xem nhân viên"
        };
        position_panel.Controls.Add(_position_list);
        var employee_layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        employee_layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        employee_layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var employee_actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        employee_actions.Controls.Add(_btn_add_employee);
        employee_layout.Controls.Add(employee_actions, 0, 0);
        employee_layout.Controls.Add(_employee_list, 0, 1);
        _employee_panel.Controls.Add(employee_layout);
        main_sub.Controls.Add(position_panel, 0, 0);
        main_sub.Controls.Add(_employee_panel, 0, 1);
        _layout.Controls.Add(main_sub, 0, 5);
        _layout.Controls.Add(_record_label, 0, 6);
        Controls.Add(_layout);
    }

    private void BuildSearchPanel()
    {
        var panel=new AdvancedSearchPanel(matches:_search_match,negate:_search_exclude,search_button:_btn_apply_search,clear_button:_btn_clear_search);
        _search_code.PlaceholderText="VD: CV001";_search_name.PlaceholderText="VD: Trưởng phòng";_search_description.PlaceholderText="VD: quản lý";
        _search_allowance_from.PlaceholderText="Từ; VD: 500.000";_search_allowance_to.PlaceholderText="Đến; VD: 2.000.000";
        panel.AddField("Mã chức vụ:",_search_code);panel.AddField("Tên chức vụ:",_search_name);
        panel.AddField("Phụ cấp từ/đến:",AdvancedSearchPanel.AddField(_search_allowance_from,_search_allowance_to));panel.AddField("Mô tả:",_search_description);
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
            SwitchMode(PositionAction.Add);
            await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_edit.Click += (_, _) => SwitchMode(PositionAction.Edit);
        _btn_delete.Click += (_, _) => SwitchMode(PositionAction.Delete);
        _btn_search.Click += (_, _) => SwitchMode(PositionAction.Search);
        _btn_commit.Click += async (_, _) => await SaveAsync();
        _load_button.Click += async (_, _) => await RunAsync(ReloadCoreAsync);
        _btn_new.Click += async (_, _) =>
        {
            if (_busy) return;
            ResetEditor();
            if (_current_action == PositionAction.Add) await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_apply_search.Click += (_, _) => ApplySearch();
        _btn_clear_search.Click += (_, _) => ClearSearch();
        _quick_search.TextChanged += (_, _) => RenderList(FilterCachedItems());
        _position_list.SelectedIndexChanged += (_, _) =>
        {
            if (_updating_list || _busy) return;
            // Xem nhân viên được ở cả bốn chế độ, kể cả khi chưa bật Sửa/Xóa chức vụ.
            RenderEmployees();
            SelectFromList();
        };
        _employee_list.DoubleClick += (_, _) => OpenSelectedEmployeeDetails();
        _btn_add_employee.Click += async (_, _) => await AddEmployeeAsync();
        _employee_list.KeyDown += (_, args) =>
        {
            if (args.KeyCode != Keys.Enter || args.SuppressKeyPress) return;
            args.SuppressKeyPress = true;
            OpenSelectedEmployeeDetails();
        };
        foreach (TextBox input in new[] { _search_code, _search_name, _search_description, _search_allowance_from, _search_allowance_to })
            input.KeyDown += (_, args) =>
            {
                if (args.KeyCode != Keys.Enter || args.SuppressKeyPress) return;
                args.SuppressKeyPress = true;
                ApplySearch();
            };
    }

    private void SwitchMode(PositionAction action)
    {
        if (_busy) return;
        _current_action = action;
        ResetEditor(clear_selection: action is PositionAction.Add or PositionAction.Search);
        if (action is PositionAction.Edit or PositionAction.Delete) SelectFromList();
        UpdateModePresentation();
    }

    private void UpdateModePresentation()
    {
        bool has_selection = _selected_id.Length > 0;
        bool search_mode = _current_action == PositionAction.Search;
        bool delete_mode = _current_action == PositionAction.Delete;
        _editor_panel.Visible = !search_mode;
        _search_panel.Visible = search_mode;
        if (search_mode) _search_panel.BringToFront(); else _editor_panel.BringToFront();
        _editor_panel.Enabled = !_busy && (_current_action == PositionAction.Add || has_selection);
        _txt_name.ReadOnly = _txt_description.ReadOnly = delete_mode;
        _allowance.ReadOnly = delete_mode;
        _allowance.Enabled = !delete_mode;
        _layout.RowStyles[2].Height = search_mode ? 220 : 184;
        _layout.RowStyles[4].Height = search_mode ? 0 : 34;
        _quick_panel.Visible = !search_mode;
        _btn_new.Visible = _btn_commit.Visible = !search_mode;
        _btn_new.Enabled = _load_button.Enabled = _position_list.Enabled = _employee_list.Enabled = !_busy;
        _btn_add_employee.Enabled = !_busy && _position_list.SelectedItems.Count == 1
            && _position_list.SelectedItems[0].Tag is Position;
        _btn_commit.Enabled = !_busy && (_current_action == PositionAction.Add || has_selection);
        _btn_commit.Text = _current_action switch { PositionAction.Edit => "Lưu thay đổi", PositionAction.Delete => "Xác nhận xóa", _ => "Lưu chức vụ mới" };
        _mode_label.Text = _current_action switch
        {
            PositionAction.Edit => has_selection ? $"Sửa chức vụ [{_selected_id}]" : "Sửa: chọn chức vụ trong bảng bên dưới",
            PositionAction.Delete => has_selection ? $"Xóa chức vụ [{_selected_id}]" : "Xóa: chọn chức vụ trong bảng bên dưới",
            PositionAction.Search => "Tìm kiếm chức vụ",
            _ => "Thêm chức vụ mới"
        };
        Button active_button = _current_action switch { PositionAction.Edit => _btn_edit, PositionAction.Delete => _btn_delete, PositionAction.Search => _btn_search, _ => _btn_add };
        foreach (Button button in new[] { _btn_add, _btn_edit, _btn_delete, _btn_search })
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
            _txt_code.Text = _current_action == PositionAction.Add ? _next_position_id : string.Empty;
            _txt_name.Clear();
            _allowance.Value = 0;
            _txt_description.Clear();
            if (clear_selection) _position_list.SelectedItems.Clear();
        }
        finally { _updating_list = false; }
        RenderEmployees();
        UpdateModePresentation();
    }

    private void SelectFromList()
    {
        if (_current_action is not (PositionAction.Edit or PositionAction.Delete)) return;
        if (_position_list.SelectedItems.Count != 1 || _position_list.SelectedItems[0].Tag is not Position item)
        {
            ResetEditor(clear_selection: false);
            return;
        }
        _selected_id = item.Id;
        _txt_code.Text = item.Id;
        _txt_name.Text = item.Name;
        _allowance.Value = item.AllowanceAmount;
        _txt_description.Text = item.Description;
        UpdateModePresentation();
    }

    private async Task ReloadCoreAsync()
    {
        var items = await _service.GetAllAsync();
        if (IsDisposed) return;
        var employees = await _employee_service.GetAllAsync();
        if (IsDisposed) return;
        _employees = new ArrayList(employees);
        _cached_items = new ArrayList(items);
        RenderList(FilterCachedItems());
        if (_current_action == PositionAction.Add) await RefreshNextIdCoreAsync();
    }

    private async Task RefreshNextIdCoreAsync()
    {
        string next_id = await _service.GetNextIdPreviewAsync();
        if (IsDisposed) return;
        _next_position_id = next_id;
        if (_current_action == PositionAction.Add) _txt_code.Text = next_id;
    }

    private async Task SaveAsync()
    {
        if (_busy || _current_action == PositionAction.Search) return;
        if (_current_action != PositionAction.Add && _selected_id.Length == 0)
        {
            MessageBox.Show(this, "Chọn một chức vụ trong bảng bên dưới.", "Chọn chức vụ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_current_action == PositionAction.Delete && MessageBox.Show(this, $"Xóa chức vụ {_selected_id} - {_txt_name.Text}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunAsync(async () =>
        {
            bool delete_mode = _current_action == PositionAction.Delete;
            string saved_id = _selected_id;
            if (delete_mode) await _service.DeleteAsync(_selected_id);
            else saved_id = await _service.SaveAsync(new Position
            {
                Id = _current_action == PositionAction.Add ? string.Empty : _selected_id,
                Name = _txt_name.Text,
                Description = _txt_description.Text,
                AllowanceAmount = _allowance.Value
            }, is_edit_mode: _current_action == PositionAction.Edit);
            await ReloadCoreAsync();
            if (!IsDisposed) MessageBox.Show(this, delete_mode ? $"Đã xóa chức vụ {saved_id}." : $"Đã lưu chức vụ {saved_id}.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Chức vụ", MessageBoxButtons.OK, ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            if (!IsDisposed) { UseWaitCursor = false; UpdateModePresentation(); }
        }
    }

    private ArrayList FilterCachedItems()
    {
        var source = _applied_filter is null ? _cached_items : _service.SearchFiltered(_cached_items, _applied_filter);
        return _service.Search(source, _quick_search.Text);
    }

    private void ApplySearch()
    {
        try
        {
            var filter = new PositionSearchFilter
            {
                Id = _search_code.Text,
                Name = _search_name.Text,
                Description = _search_description.Text,
                AllowanceFrom = ReadAllowance(_search_allowance_from, "Phụ cấp từ"),
                AllowanceTo = ReadAllowance(_search_allowance_to, "Phụ cấp đến"),
                MatchAny = _search_match.SelectedIndex == 1,
                ExcludeMatches = _search_exclude.Checked
            };
            var result = _service.SearchFiltered(_cached_items, filter);
            _applied_filter = filter;
            _quick_search.Clear();
            RenderList(result);
            _search_summary.Text = $"Tìm thấy {result.Count} chức vụ.";
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void ClearSearch()
    {
        _applied_filter = null;
        _search_code.Clear();
        _search_name.Clear();
        _search_description.Clear();
        _search_allowance_from.Clear();
        _search_allowance_to.Clear();
        _search_match.SelectedIndex = 0;
        _search_exclude.Checked = false;
        _quick_search.Clear();
        RenderList(_cached_items);
        _search_summary.Text = "Đã xóa bộ lọc, đang hiển thị toàn bộ chức vụ.";
    }

    private void RenderList(ArrayList source)
    {
        if (IsDisposed) return;
        _updating_list = true;
        _position_list.BeginUpdate();
        try
        {
            _position_list.Items.Clear();
            foreach (object? instance in source)
                if (instance is Position item)
                    _position_list.Items.Add(new ListViewItem([item.Id, item.Name, item.AllowanceAmount.ToString("N2"), item.Description]) { Tag = item });
        }
        finally { _position_list.EndUpdate(); _updating_list = false; }
        ResetEditor();
        _record_label.Text = $"Đang hiển thị {source.Count} / {_cached_items.Count} chức vụ.";
    }

    private static decimal? ReadAllowance(TextBox input, string label)
    {
        return AdvancedSearchPanel.ReadNumber(input,label);
    }

    private void RenderEmployees()
    {
        if (IsDisposed) return;
        var position = _position_list.SelectedItems.Count == 1
            ? _position_list.SelectedItems[0].Tag as Position : null;
        _btn_add_employee.Enabled = !_busy && position is not null;
        // Tái sử dụng bộ lọc BUS; GUI không viết SQL hoặc tự suy luận liên kết bằng tên chức vụ.
        var items = position is null ? new ArrayList() : _employee_service.SearchFiltered(
            _employees, new EmployeeSearchFilter { PositionId = position.Id });
        _employee_list.BeginUpdate();
        try
        {
            _employee_list.Items.Clear();
            foreach (Employee item in items)
            {
                item.SynchronizeFullName();
                _employee_list.Items.Add(new ListViewItem([
                    item.Id, item.FullName, item.DepartmentName, item.HireDate.ToString("dd/MM/yyyy"),
                    item.PhoneNumber, item.Email ?? "", item.Status
                ]) { Tag = item });
            }
        }
        finally { _employee_list.EndUpdate(); }
        _employee_panel.Text = position is null
            ? "Nhân viên — chọn một chức vụ ở bảng trên (nhấp đúp nhân viên để xem chi tiết)"
            : $"Nhân viên — {position.Id} - {position.Name}: {items.Count} người (nhấp đúp để xem chi tiết)";
    }

    private async Task AddEmployeeAsync()
    {
        // Chỉ được thêm khi Main đã chọn một chức vụ tồn tại.
        if (_busy || _position_list.SelectedItems.Count != 1
            || _position_list.SelectedItems[0].Tag is not Position position) return;
        await RunAsync(async () =>
        {
            var available = (await _employee_service.GetAllAsync())
                .Where(item => !string.Equals(item.PositionId, position.Id, StringComparison.OrdinalIgnoreCase)).ToList();
            if (IsDisposed) return;
            if (available.Count == 0)
            {
                MessageBox.Show(this, "Tất cả nhân viên hiện có đã có chức vụ này.", "Thêm nhân viên",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            UseWaitCursor = false;
            using var dialog = new EmployeeLookupForm(_employee_service, available,
                title: $"Thêm nhân viên vào chức vụ {position.Name}",
                selection_hint: $"Chọn nhân viên đã có để gán chức vụ {position.Name}.\nChức vụ này sẽ thay thế chức vụ hiện tại của nhân viên.", show_membership: true);
            if (dialog.ShowDialog(TopLevelControl ?? this) != DialogResult.OK || IsDisposed) return;
            Employee? selected = EmployeeLookupForm.TakeSelection();
            if (selected is null) return;
            UseWaitCursor = true;
            await _employee_service.AssignPositionAsync(selected.Id, position.Id);
            var employees = await _employee_service.GetAllAsync();
            if (IsDisposed) return;
            _employees = new ArrayList(employees);
            RenderEmployees();
        });
    }

    private void OpenSelectedEmployeeDetails()
    {
        if (_busy || _employee_list.SelectedItems.Count != 1 || _employee_list.SelectedItems[0].Tag is not Employee employee)
            return;

        using var dialog = new EmployeeDetailsDialog(employee);
        dialog.ShowDialog(TopLevelControl ?? this);
    }

    private enum PositionAction { Add, Edit, Delete, Search }
}
