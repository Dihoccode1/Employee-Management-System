using DAO;

namespace GUI;

// GUI dùng chung cho bốn chế độ; BUS kiểm tra nghiệp vụ, DAO truy cập SQL.
public abstract class ActionManagementFormBase : Form
{
    protected readonly DataGridView _grid = new();
    protected readonly TextBox _search_box = new();
    protected string _selected_id = "";
    protected readonly AdvancedSearchPanel _advanced_search = new() { Visible = false };
    private readonly string _entity_name;
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(8) };
    private readonly TableLayoutPanel _editor = new() { Dock = DockStyle.Fill, ColumnCount = 4, AutoScroll = true };
    private readonly Button _btn_add = CreateButton("Thêm");
    private readonly Button _btn_edit = CreateButton("Sửa");
    private readonly Button _btn_delete = CreateButton("Xóa");
    private readonly Button _btn_search = CreateButton("Tìm kiếm nâng cao");
    private readonly Button _btn_commit = CreateButton("Lưu");
    private readonly Button _btn_new = CreateButton("Làm mới");
    private readonly Button _reload_button = CreateButton("Tải lại");
    private readonly TextBox _code_box = new() { Dock = DockStyle.Fill, ReadOnly = true, TabStop = false };
    private readonly Label _code_label = new() { Text = "Mã:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _mode_label = new() { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(24, 90, 140), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Label _message_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private RecordAction _current_action = RecordAction.Add;
    private string _next_id = "";
    private bool _busy, _binding;
    private readonly Dictionary<TextBox, bool> _original_read_only = new();
    private readonly List<Button> _extra_actions = new();
    protected bool IsBusy => _busy;
    protected bool IsAddMode => _current_action == RecordAction.Add;
    private Control? _add_mode_view;
    private int _add_mode_height;
    protected virtual void OnActionChanged() { }
    protected virtual Task<bool> EditRecordsAsync()=>Task.FromResult(false);
    protected virtual bool IsEditPageOpen=>false;
    protected virtual Task<bool> DeleteRecordsAsync()=>Task.FromResult(false);
    protected virtual bool IsDeletePageOpen=>false;
    protected void RefreshActionPresentation()=>UpdateModePresentation();
    protected virtual bool CanChangeAction()=>true;

    protected void ShowPageBelowToolbar(Control page)
    {
        void PositionPage(object? sender,EventArgs args)
        {
            int top=_layout.Top+_layout.Padding.Top+_layout.GetRowHeights()[0];
            page.Bounds=new Rectangle(0,top,ClientSize.Width,Math.Max(0,ClientSize.Height-top));
            page.BringToFront();
        }
        page.Dock=DockStyle.None;
        Controls.Add(page);
        _layout.Layout+=PositionPage;
        page.Disposed+=(_,_)=>_layout.Layout-=PositionPage;
        PositionPage(null,EventArgs.Empty);
    }
    protected virtual bool CanAddRecord => true;
    protected virtual bool ShowEditAction => true;

    protected ActionManagementFormBase(string title, string entity_name)
    {
        _entity_name = entity_name;
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        foreach (int height in new[] { 42, 34, 36, 84, 40 })
            _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var modes = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        modes.Controls.AddRange([_btn_add, _btn_edit, _btn_delete, _btn_search]);
        _layout.Controls.Add(modes, 0, 0);
        var mode_info = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        mode_info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mode_info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        mode_info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        mode_info.Controls.Add(_mode_label, 0, 0);
        mode_info.Controls.Add(_code_label, 1, 0);
        mode_info.Controls.Add(_code_box, 2, 0);
        _layout.Controls.Add(mode_info, 0, 1);
        var search = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        search.Controls.Add(new Label { Text = "Tìm nhanh:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        _search_box.Dock = DockStyle.Fill;
        _search_box.PlaceholderText = "Tìm mã, tên, trạng thái...";
        search.Controls.Add(_search_box, 1, 0);
        search.Controls.Add(_reload_button, 2, 0);
        _layout.Controls.Add(search, 0, 2);
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        content.Controls.Add(_editor);
        content.Controls.Add(_advanced_search);
        _layout.Controls.Add(content, 0, 3);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        actions.Controls.AddRange([_btn_commit, _btn_new]);
        actions.Controls.Add(SearchResultsExcelExport.CreateButton(_grid, () => Text));
        _layout.Controls.Add(actions, 0, 4);
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoGenerateColumns = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.DataBindingComplete += (_, _) => _message_label.Text = $"Đang hiển thị {_grid.Rows.Count} bản ghi.";
        _layout.Controls.Add(_grid, 0, 5);
        _layout.Controls.Add(_message_label, 0, 6);
        Controls.Add(_layout);
        // Cửa sổ thấp vẫn chừa chỗ cho bảng; phần nhập liệu dài cuộn trong vùng riêng.
        _layout.ClientSizeChanged += (_, _) => UpdateEditorHeight();
        _advanced_search.AutoScroll = true;
        _btn_add.Click += async (_, _) =>
        {
            if (_busy) return;
            SwitchMode(RecordAction.Add);
            await RunAsync(RefreshNextIdCoreAsync);
        };
        _btn_edit.Click += async (_, _) => {if(!_busy && !await EditRecordsAsync())SwitchMode(RecordAction.Edit);};
        _btn_delete.Click += async (_, _) => {if(!_busy && !await DeleteRecordsAsync())SwitchMode(RecordAction.Delete);};
        _btn_search.Click += (_, _) => SwitchMode(RecordAction.Search);
        _advanced_search.SearchRequested += (_, _) => ApplyAdvancedFilter();
        _advanced_search.ClearRequested += (_, _) =>
        {
            if (_busy) return;
            ClearAdvancedFilter();
            _advanced_search.ClearInputs();
            _search_box.Clear();
            RenderRecords();
        };
        _btn_commit.Click += async (_, _) => await SaveAsync();
        _reload_button.Click += async (_, _) => await RunAsync(ReloadCoreAsync);
        _btn_new.Click += async (_, _) =>
        {
            if (_busy) return;
            ResetInputs();
            if (_current_action == RecordAction.Add) await RunAsync(RefreshNextIdCoreAsync);
        };
        _search_box.TextChanged += (_, _) => { if (!_busy) RenderRecords(); };
        _grid.SelectionChanged += (_, _) => { if (!_busy && !_binding) SelectRecord(); };
        // SelectionChanged có thể chạy trước khi CurrentRow chuyển sang dòng vừa chọn.
        _grid.CurrentCellChanged += (_, _) => { if (!_busy && !_binding) SelectRecord(); };
        Shown += async (_, _) => await RunAsync(ReloadCoreAsync);
        FormClosing += (_, args) => args.Cancel = _busy;
        UpdateModePresentation();
        TableColumnLayout.Apply(this);
    }

    private static Button CreateButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        MinimumSize = new Size(80, 30),
        Margin = new Padding(3)
    };

    private void SwitchMode(RecordAction action)
    {
        if (_busy) return;
        if(!CanChangeAction())return;
        _current_action = action;
        _binding = true;
        try { OnActionChanged(); }
        finally { _binding = false; }
        ResetInputs(clear_selection: action is RecordAction.Add or RecordAction.Search);
        if (action is RecordAction.Edit or RecordAction.Delete) SelectRecord();
    }

    private void UpdateModePresentation()
    {
        _btn_edit.Visible=ShowEditAction;
        bool has_selection = _selected_id.Length > 0;
        bool search_mode = _current_action == RecordAction.Search;
        bool custom_add = IsAddMode && _add_mode_view is not null;
        _editor.Visible = !search_mode && !custom_add;
        if (_add_mode_view is not null)
        {
            _add_mode_view.Visible = custom_add;
            _add_mode_view.Enabled = !_busy;
            if (custom_add) _add_mode_view.BringToFront();
        }
        _advanced_search.Visible = search_mode;
        _advanced_search.Enabled = !_busy;
        if (search_mode) _advanced_search.BringToFront(); else if (!custom_add) _editor.BringToFront();
        _layout.RowStyles[4].Height = custom_add ? 0 : 40;
        _layout.GetControlFromPosition(0,4)!.Visible = !custom_add;
        UpdateEditorHeight();
        _btn_new.Visible = _btn_commit.Visible = !search_mode;
        _code_box.Visible = !search_mode && !custom_add;
        _code_label.Visible = !search_mode && !custom_add;
        bool can_edit = _current_action == RecordAction.Add ? CanAddRecord : has_selection;
        _editor.Enabled = !_busy && can_edit;
        SetEditorReadOnly(_editor, _current_action == RecordAction.Delete);
        _btn_commit.Enabled = !_busy && can_edit;
        foreach (Button button in _extra_actions)
        {
            button.Visible = !search_mode;
            button.Enabled = !_busy && can_edit && _current_action != RecordAction.Delete;
        }
        _btn_commit.Text = _current_action switch
        {
            RecordAction.Edit => "Lưu thay đổi",
            RecordAction.Delete => "Xác nhận xóa",
            _ => $"Lưu {_entity_name} mới"
        };
        _mode_label.Text = _current_action switch
        {
            RecordAction.Edit => has_selection ? $"Sửa {_entity_name} [{_selected_id}]" : $"Sửa: chọn {_entity_name} trong bảng bên dưới",
            RecordAction.Delete => has_selection ? $"Xóa {_entity_name} [{_selected_id}]" : $"Xóa: chọn {_entity_name} trong bảng bên dưới",
            RecordAction.Search => $"Tìm kiếm {_entity_name}",
            _ => $"Thêm {_entity_name} mới"
        };
        _btn_new.Enabled = _reload_button.Enabled = _search_box.Enabled = _grid.Enabled = !_busy;
        if (custom_add) _mode_label.Text = $"Thêm: chọn kỳ để lập {_entity_name} toàn công ty";
        Button active = IsDeletePageOpen ? _btn_delete : IsEditPageOpen ? _btn_edit : _current_action switch { RecordAction.Edit => _btn_edit, RecordAction.Delete => _btn_delete, RecordAction.Search => _btn_search, _ => _btn_add };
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

    private void SetEditorReadOnly(Control container, bool read_only)
    {
        foreach (Control input in container.Controls)
        {
            switch (input)
            {
                case TextBox text:
                    if (!_original_read_only.ContainsKey(text)) _original_read_only[text] = text.ReadOnly;
                    text.ReadOnly = read_only || _original_read_only[text];
                    break;
                case NumericUpDown number: number.ReadOnly = read_only; number.Enabled = !read_only; break;
                case ComboBox or DateTimePicker or Button: input.Enabled = !read_only; break;
                default: SetEditorReadOnly(input, read_only); break;
            }
        }
    }

    private void UpdateEditorHeight()
    {
        bool search = _current_action == RecordAction.Search;
        int desired = IsAddMode && _add_mode_view is not null ? _add_mode_height
            : search ? _advanced_search.PanelHeight : _editor.RowCount * 36 + 8;
        int fixed_rows_height = 42 + 34 + 36 + 40 + 28 + _layout.Padding.Vertical;
        int available = Math.Max(80, _layout.ClientSize.Height - fixed_rows_height - 150);
        int height = Math.Min(desired, available);
        if (Math.Abs(_layout.RowStyles[3].Height - height) >= 1)
            _layout.RowStyles[3].Height = height;
    }

    private void ResetInputs(bool clear_selection = true)
    {
        _binding = true;
        try
        {
            _selected_id = "";
            if (clear_selection) { _grid.ClearSelection(); _grid.CurrentCell = null; }
            ClearInputs();
            _code_box.Text = _current_action == RecordAction.Add ? _next_id : "";
        }
        finally { _binding = false; }
        UpdateModePresentation();
    }

    protected void ConfigureAddModeView(Control view, int height)
    {
        _add_mode_view=view;
        _add_mode_height=height;
        view.Dock=DockStyle.Fill;
        _editor.Parent!.Controls.Add(view);
        UpdateModePresentation();
    }

    private void SelectRecord()
    {
        if (_current_action is RecordAction.Add or RecordAction.Search) return;
        if (_grid.SelectedRows.Count != 1 || _grid.CurrentRow?.DataBoundItem is null)
        {
            ResetInputs(clear_selection: false);
            return;
        }
        FillInputs();
        _code_box.Text = _selected_id;
        UpdateModePresentation();
    }

    protected void RenderRecords()
    {
        _binding = true;
        try { ApplySearch(); }
        finally { _binding = false; }
        ResetInputs();
        _message_label.Text = $"Đang hiển thị {_grid.Rows.Count} bản ghi.";
    }

    // Giữ nguyên các chế độ và vùng nhập; thay bảng đơn bằng hai bảng có quan hệ Main–Sub.
    protected (GroupBox Main, GroupBox Sub) ConfigureMasterDetailView(Control main_content, string main_title, string sub_title)
    {
        _btn_commit.Parent!.Controls.Add(SearchResultsExcelExport.CreateButton(main_content, () => main_title, "Xuất Excel bảng trên"));
        _layout.Controls.Remove(_grid);
        var tables = new TableLayoutPanel
        {
            Name = "MasterDetailLayout", Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Margin = Padding.Empty
        };
        tables.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tables.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        tables.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        var main = new GroupBox { Text = main_title, Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(3, 0, 3, 6) };
        var sub = new GroupBox { Text = sub_title, Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(3, 0, 3, 0) };
        main_content.Dock = DockStyle.Fill;
        main.Controls.Add(main_content);
        sub.Controls.Add(_grid);
        tables.Controls.Add(main, 0, 0);
        tables.Controls.Add(sub, 0, 1);
        _layout.Controls.Add(tables, 0, 5);
        return (main, sub);
    }

    private async Task ReloadCoreAsync()
    {
        _binding = true;
        try { await LoadRecordsAsync(); }
        finally { _binding = false; }
        if (IsDisposed) return;
        if (_current_action == RecordAction.Add) await RefreshNextIdCoreAsync();
        if (!IsDisposed) RenderRecords();
    }

    private async Task RefreshNextIdCoreAsync()
    {
        string next_id = await GetNextIdPreviewAsync();
        if (IsDisposed) return;
        _next_id = next_id;
        if (_current_action == RecordAction.Add) _code_box.Text = next_id;
    }

    private async Task SaveAsync()
    {
        if (_current_action == RecordAction.Search) return;
        if (_busy || (_current_action != RecordAction.Add && _selected_id.Length == 0)) return;
        if (_current_action == RecordAction.Delete && MessageBox.Show(this,
            $"Xóa {_entity_name} {_selected_id}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunAsync(async () =>
        {
            bool adding = _current_action == RecordAction.Add;
            bool deleting = _current_action == RecordAction.Delete;
            string saved_id = _selected_id;
            if (deleting) await DeleteRecordAsync();
            else saved_id = await SaveRecordAsync();
            // Ghi nhớ khóa đã lưu để không tạo trùng nếu tải lại gặp lỗi.
            _selected_id = deleting ? "" : saved_id;
            try { await ReloadCoreAsync(); }
            catch
            {
                if (adding) { _current_action = RecordAction.Edit; _selected_id = saved_id; _code_box.Text = saved_id; }
                throw;
            }
            _message_label.Text = deleting ? $"Đã xóa {_entity_name} {saved_id}." : $"Đã lưu {_entity_name} {saved_id}.";
        });
    }

    protected async Task RunAsync(Func<Task> action)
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

    // Thêm thao tác xem vào hàng nút phía trên, ngay trước nút tìm kiếm.
    protected Button AddActionButton(string text, Action action)
    {
        var button = CreateButton(text);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Color.FromArgb(44, 85, 119);
        button.ForeColor = Color.White;
        button.Click += (_, _) => { if (!_busy) action(); };
        Control button_row = _btn_search.Parent!;
        button_row.Controls.Add(button);
        button_row.Controls.SetChildIndex(button, button_row.Controls.GetChildIndex(_btn_search));
        return button;
    }

    protected void AddButton(string text, Func<Task> action)
    {
        var button = CreateButton(text);
        button.Click += async (_, _) =>
        {
            if (_current_action is RecordAction.Add or RecordAction.Edit) await RunAsync(action);
        };
        _extra_actions.Add(button);
        _btn_commit.Parent!.Controls.Add(button);
    }

    protected void AddRecordDetails<T>(Func<T, Task> showDetails)
    {
        var button = CreateButton("Xem chi tiết");
        button.BackColor = Color.FromArgb(44, 85, 119);
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.UseVisualStyleBackColor = false;
        var toolbar = _btn_search.Parent!.Controls;
        toolbar.Add(button);
        toolbar.SetChildIndex(button, toolbar.GetChildIndex(_btn_search));

        void UpdateButton() => button.Enabled = _grid.Enabled && _grid.SelectedRows.Count == 1;
        Task OpenAsync(DataGridViewRow? row) =>
            row?.DataBoundItem is T item ? RunAsync(() => showDetails(item)) : Task.CompletedTask;

        _grid.SelectionChanged += (_, _) => UpdateButton();
        _grid.EnabledChanged += (_, _) => UpdateButton();
        button.Click += async (_, _) =>
        {
            if (_grid.SelectedRows.Count == 1) await OpenAsync(_grid.SelectedRows[0]);
        };
        _grid.CellMouseDoubleClick += async (_, args) =>
        {
            if (args.RowIndex >= 0 && args.Button == MouseButtons.Left)
                await OpenAsync(_grid.Rows[args.RowIndex]);
        };
        UpdateButton();
    }

    protected void AddField(string label, Control input)
    {
        int index = _editor.Controls.Count / 2, row = index / 2, column = (index % 2) * 2;
        if (row >= _editor.RowCount)
        {
            _editor.RowCount = row + 1;
            _editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            UpdateEditorHeight();
        }
        _editor.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, row);
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(3, 5, 8, 4);
        _editor.Controls.Add(input, column + 1, row);
    }

    protected void AddFieldWithLookup(string label, Control input, EventHandler on_lookup_click)
    {
        var container = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        container.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        input.Dock = DockStyle.Fill;
        input.Margin = Padding.Empty;
        var button = new Button { Text = "…", Dock = DockStyle.Fill, Margin = new Padding(3, 0, 0, 0) };
        button.Click += on_lookup_click;
        container.Controls.Add(input, 0, 0);
        container.Controls.Add(button, 1, 0);
        AddField(label, container);
    }

    protected void AddColumn(string property, string title, string? format = null)
    {
        var column = new DataGridViewTextBoxColumn { DataPropertyName = property, HeaderText = title };
        if (format is not null) column.DefaultCellStyle.Format = format;
        _grid.Columns.Add(column);
    }

    protected static ComboBox ChoiceBox() => new() { DropDownStyle = ComboBoxStyle.DropDownList };
    protected static DateTimePicker DateBox(bool optional = false) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        ShowCheckBox = optional
    };
    protected static NumericUpDown NumberBox(decimal maximum) => new()
    {
        Minimum = 0,
        Maximum = maximum,
        DecimalPlaces = 2,
        ThousandsSeparator = true
    };
    protected static void BindChoices(ComboBox box, List<LookupItem> choices)
    {
        box.DisplayMember = nameof(LookupItem.Name);
        box.ValueMember = nameof(LookupItem.Id);
        box.DataSource = choices;
        box.SelectedIndex = -1;
    }
    protected static string ChoiceId(ComboBox box) => box.SelectedValue as string ?? "";
    protected static DateTime? OptionalDate(DateTimePicker box) => box.Checked ? box.Value.Date : null;
    protected static void SetDate(DateTimePicker box, DateTime? value)
    {
        box.Value = value ?? DateTime.Today;
        if (box.ShowCheckBox) box.Checked = value.HasValue;
    }

    private void ApplyAdvancedFilter()
    {
        if (_busy) return;
        try
        {
            SetAdvancedFilter();
            _search_box.Clear();
            RenderRecords();
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    protected static void BindSearchChoices(ComboBox box, List<LookupItem> choices)
    {
        string previous_id = ChoiceId(box);
        BindChoices(box, [new LookupItem { Id = "", Name = "Tất cả" }, .. choices]);
        box.SelectedValue = previous_id;
    }

    protected abstract void SetAdvancedFilter();
    protected abstract void ClearAdvancedFilter();
    protected abstract Task<string> GetNextIdPreviewAsync();
    protected abstract Task LoadRecordsAsync();
    protected abstract void ApplySearch();
    protected abstract void FillInputs();
    protected abstract void ClearInputs();
    protected abstract Task<string> SaveRecordAsync();
    protected abstract Task DeleteRecordAsync();
    private enum RecordAction { Add, Edit, Delete, Search }
}
