using System.Collections;
using BUS;
using DAO;

namespace GUI;

// GUI đổi chế độ và trình bày dữ liệu; kiểm tra nghiệp vụ ở BUS, SQL nằm trong DAO.
public sealed class DepartmentForm : Form
{
    private readonly DepartmentService _service;
    private ArrayList _cached_items = new();
    private DepartmentSearchFilter? _applied_filter;
    private DepartmentAction _current_action = DepartmentAction.Add;
    private string _selected_id = string.Empty;
    private string _next_department_id = string.Empty;
    private bool _updating_list;
    private bool _busy;

    private readonly Button _btn_add = CreateButton("Thêm");
    private readonly Button _btn_edit = CreateButton("Sửa");
    private readonly Button _btn_delete = CreateButton("Xóa");
    private readonly Button _btn_search = CreateButton("Tìm kiếm nâng cao");
    private readonly Button _btn_commit = CreateButton("Lưu phòng ban mới");
    private readonly Button _btn_new = CreateButton("Làm mới");
    private readonly Button _btn_load = CreateButton("Tải lại");
    private readonly Label _mode_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _record_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _txt_code = new() { ReadOnly = true, TabStop = false, MaxLength = 25 };
    private readonly TextBox _txt_name = new() { MaxLength = 100 };
    private readonly TextBox _txt_description = new() { MaxLength = 500, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox _quick_search = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm theo mã, tên hoặc mô tả..." };
    private readonly TextBox _search_code = new() { MaxLength = 25, PlaceholderText = "Ví dụ: PB001" };
    private readonly TextBox _search_name = new() { MaxLength = 100, PlaceholderText = "Ví dụ: Nhân sự" };
    private readonly TextBox _search_description = new() { MaxLength = 500, PlaceholderText = "Nhập nội dung cần tìm" };
    private readonly ComboBox _search_match = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _search_exclude = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly Button _btn_apply_search = CreateButton("Tìm kiếm");
    private readonly Button _btn_clear_search = CreateButton("Xóa bộ lọc");
    private readonly Label _search_summary = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Text = "Chưa áp dụng bộ lọc." };
    private readonly Panel _content_panel = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _editor_panel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
    private readonly TableLayoutPanel _search_panel = new() { Dock = DockStyle.Fill, Padding = new Padding(4), ColumnCount = 1, RowCount = 4 };
    private readonly TableLayoutPanel _quick_panel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 7 };
    private readonly ListView _department_list = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
        MultiSelect = false, HideSelection = false, GridLines = true
    };

    public DepartmentForm(string? connection_string = null)
    {
        string connection = connection_string ?? Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
            ?? "Server=localhost;Database=HumanResourceManagement;Integrated Security=True;TrustServerCertificate=True";
        _service = ServiceFactory.CreateDepartmentService(connection);
        Text = "Quản lý Phòng ban";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        _search_match.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _search_match.SelectedIndex = 0;
        _department_list.Columns.Add("Mã phòng ban", 130);
        _department_list.Columns.Add("Tên phòng ban", 230);
        _department_list.Columns.Add("Mô tả", 325);
        BuildLayout();
        HookEvents();
        SwitchMode(DepartmentAction.Add);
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
        _editor_panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        AddField(_editor_panel, "Mã phòng ban:", _txt_code, 0, 0);
        AddField(_editor_panel, "Tên phòng ban:", _txt_name, 0, 1);
        AddField(_editor_panel, "Mô tả:", _txt_description, 0, 2);
        BuildSearchPanel();
        _content_panel.Controls.Add(_editor_panel);
        _content_panel.Controls.Add(_search_panel);
        _layout.Controls.Add(_content_panel, 0, 2);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        actions.Controls.AddRange([_btn_commit, _btn_new, _btn_load]);
        _layout.Controls.Add(actions, 0, 3);
        _quick_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _quick_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(_quick_panel, "Tìm nhanh:", _quick_search, 0, 0);
        _layout.Controls.Add(_quick_panel, 0, 4);
        _layout.Controls.Add(_department_list, 0, 5);
        _layout.Controls.Add(_record_label, 0, 6);
        Controls.Add(_layout);
    }

    private void BuildSearchPanel()
    {
        _search_panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        _search_panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        _search_panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        _search_panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _search_panel.Controls.Add(new Label { Text = "Nhập một phần mã, tên hoặc mô tả. Bỏ trống mục không cần lọc.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        AddField(fields, "Mã PB:", _search_code, 0, 0);
        AddField(fields, "Tên phòng ban:", _search_name, 2, 0);
        AddField(fields, "Mô tả:", _search_description, 0, 1);
        fields.SetColumnSpan(_search_description, 3);
        _search_panel.Controls.Add(fields, 0, 1);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _search_match.Margin = new Padding(3, 5, 3, 3);
        _btn_apply_search.BackColor = Color.FromArgb(22, 128, 96);
        _btn_apply_search.ForeColor = Color.White;
        _btn_apply_search.FlatStyle = FlatStyle.Flat;
        _btn_apply_search.FlatAppearance.BorderSize = 0;
        actions.Controls.AddRange([_search_match, _search_exclude, _btn_apply_search, _btn_clear_search]);
        _search_panel.Controls.Add(actions, 0, 2);
        _search_panel.Controls.Add(_search_summary, 0, 3);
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
            SwitchMode(DepartmentAction.Add);
            await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_edit.Click += (_, _) => SwitchMode(DepartmentAction.Edit);
        _btn_delete.Click += (_, _) => SwitchMode(DepartmentAction.Delete);
        _btn_search.Click += (_, _) => SwitchMode(DepartmentAction.Search);
        _btn_commit.Click += async (_, _) => await CommitAsync();
        _btn_load.Click += async (_, _) => await RunAsync(ReloadCoreAsync);
        _btn_new.Click += async (_, _) =>
        {
            if (_busy) return;
            ResetEditor();
            if (_current_action == DepartmentAction.Add) await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_apply_search.Click += (_, _) => ApplySearch();
        _btn_clear_search.Click += (_, _) => ClearSearch();
        _quick_search.TextChanged += (_, _) => RenderList(FilterCachedItems());
        _department_list.SelectedIndexChanged += (_, _) =>
        {
            if (!_updating_list && !_busy) SelectFromList();
        };
        foreach (TextBox input in new[] { _search_code, _search_name, _search_description })
            input.KeyDown += (_, args) =>
            {
                if (args.KeyCode != Keys.Enter) return;
                args.SuppressKeyPress = true;
                ApplySearch();
            };
    }

    private void SwitchMode(DepartmentAction action)
    {
        if (_busy) return;
        _current_action = action;
        ResetEditor(clear_selection: action is DepartmentAction.Add or DepartmentAction.Search);
        if (action is DepartmentAction.Edit or DepartmentAction.Delete) SelectFromList();
        UpdateModePresentation();
    }

    private void UpdateModePresentation()
    {
        bool has_selection = _selected_id.Length > 0;
        bool search_mode = _current_action == DepartmentAction.Search;
        bool delete_mode = _current_action == DepartmentAction.Delete;
        _editor_panel.Visible = !search_mode;
        _search_panel.Visible = search_mode;
        if (search_mode) _search_panel.BringToFront(); else _editor_panel.BringToFront();
        _editor_panel.Enabled = !_busy && (_current_action == DepartmentAction.Add || has_selection);
        _txt_name.ReadOnly = _txt_description.ReadOnly = delete_mode;
        _layout.RowStyles[4].Height = search_mode ? 0 : 34;
        _quick_panel.Visible = !search_mode;
        _btn_new.Visible = _btn_commit.Visible = !search_mode;
        _btn_new.Enabled = _btn_load.Enabled = _department_list.Enabled = !_busy;
        _btn_commit.Enabled = !_busy && (_current_action == DepartmentAction.Add || has_selection);
        _btn_commit.Text = _current_action switch { DepartmentAction.Edit => "Lưu thay đổi", DepartmentAction.Delete => "Xác nhận xóa", _ => "Lưu phòng ban mới" };
        _mode_label.Text = _current_action switch
        {
            DepartmentAction.Edit => has_selection ? $"Sửa phòng ban [{_selected_id}]" : "Sửa: chọn phòng ban trong bảng bên dưới",
            DepartmentAction.Delete => has_selection ? $"Xóa phòng ban [{_selected_id}]" : "Xóa: chọn phòng ban trong bảng bên dưới",
            DepartmentAction.Search => "Tìm kiếm phòng ban",
            _ => "Thêm phòng ban mới"
        };
        Button active_button = _current_action switch { DepartmentAction.Edit => _btn_edit, DepartmentAction.Delete => _btn_delete, DepartmentAction.Search => _btn_search, _ => _btn_add };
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
            _txt_code.Text = _current_action == DepartmentAction.Add ? _next_department_id : string.Empty;
            _txt_name.Clear();
            _txt_description.Clear();
            if (clear_selection) _department_list.SelectedItems.Clear();
        }
        finally { _updating_list = false; }
        UpdateModePresentation();
    }

    private void SelectFromList()
    {
        if (_current_action is not (DepartmentAction.Edit or DepartmentAction.Delete)) return;
        if (_department_list.SelectedItems.Count != 1 || _department_list.SelectedItems[0].Tag is not Department item)
        {
            ResetEditor(clear_selection: false);
            return;
        }
        _selected_id = item.Id;
        _txt_code.Text = item.Id;
        _txt_name.Text = item.Name;
        _txt_description.Text = item.Description;
        UpdateModePresentation();
    }

    private async Task ReloadCoreAsync()
    {
        var items = await _service.GetAllAsync();
        if (IsDisposed) return;
        _cached_items = new ArrayList(items);
        RenderList(FilterCachedItems());
        if (_current_action == DepartmentAction.Add) await RefreshNextIdCoreAsync();
    }

    private async Task RefreshNextIdCoreAsync()
    {
        string next_id = await _service.GetNextIdPreviewAsync();
        if (IsDisposed) return;
        _next_department_id = next_id;
        if (_current_action == DepartmentAction.Add) _txt_code.Text = next_id;
    }

    private async Task CommitAsync()
    {
        if (_busy || _current_action == DepartmentAction.Search) return;
        if (_current_action != DepartmentAction.Add && _selected_id.Length == 0)
        {
            MessageBox.Show(this, "Chọn một phòng ban trong bảng bên dưới.", "Chọn phòng ban", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_current_action == DepartmentAction.Delete && MessageBox.Show(this, $"Xóa phòng ban {_selected_id} - {_txt_name.Text}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunAsync(async () =>
        {
            bool delete_mode = _current_action == DepartmentAction.Delete;
            string saved_id = _selected_id;
            if (delete_mode) await _service.DeleteAsync(_selected_id);
            else saved_id = await _service.SaveAsync(new Department
            {
                Id = _current_action == DepartmentAction.Add ? string.Empty : _selected_id,
                Name = _txt_name.Text, Description = _txt_description.Text
            }, is_edit_mode: _current_action == DepartmentAction.Edit);
            await ReloadCoreAsync();
            if (!IsDisposed) MessageBox.Show(this, delete_mode ? $"Đã xóa phòng ban {saved_id}." : $"Đã lưu phòng ban {saved_id}.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Phòng ban", MessageBoxButtons.OK, ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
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
            var filter = new DepartmentSearchFilter { Code = _search_code.Text, Name = _search_name.Text, Description = _search_description.Text, MatchAny = _search_match.SelectedIndex == 1, ExcludeMatches = _search_exclude.Checked };
            var result = _service.SearchFiltered(_cached_items, filter);
            _applied_filter = filter;
            _quick_search.Clear();
            RenderList(result);
            _search_summary.Text = $"Tìm thấy {result.Count} phòng ban.";
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void ClearSearch()
    {
        _applied_filter = null;
        _search_code.Clear();
        _search_name.Clear();
        _search_description.Clear();
        _search_match.SelectedIndex = 0;
        _search_exclude.Checked = false;
        _quick_search.Clear();
        RenderList(_cached_items);
        _search_summary.Text = "Đã xóa bộ lọc, đang hiển thị toàn bộ phòng ban.";
    }

    private void RenderList(ArrayList source)
    {
        if (IsDisposed) return;
        _updating_list = true;
        _department_list.BeginUpdate();
        try
        {
            _department_list.Items.Clear();
            foreach (object? obj in source)
                if (obj is Department item)
                    _department_list.Items.Add(new ListViewItem([item.Id, item.Name, item.Description]) { Tag = item });
        }
        finally { _department_list.EndUpdate(); _updating_list = false; }
        ResetEditor();
        _record_label.Text = $"Đang hiển thị {source.Count} / {_cached_items.Count} phòng ban.";
    }

    private enum DepartmentAction { Add, Edit, Delete, Search }
}
