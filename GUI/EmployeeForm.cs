using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using BUS;
using DAO;

using SystemParameter = DAO.SystemParameter;

namespace GUI;

/// <summary>
/// Màn hình Hồ sơ Nhân viên tích hợp đầy đủ:
/// - Thuộc tính ERD ([H2])
/// - Tách chế độ Thêm mới và Sửa với Mã NV chỉ đọc khi sửa ([H3])
/// - Nút tra cứu Phòng ban và Chức vụ ([H5])
/// - Tìm kiếm nâng cao AND/OR/NOT trên ArrayList ở BUS ([H6])
/// - Nhập và xuất Excel .xls ([H7])
/// - Đọc tham số lương cơ bản tối thiểu từ DB ([H8])
/// </summary>
public sealed class EmployeeForm : Form
{
    private readonly string _connection_string;
    private readonly EmployeeService _employee_service;
    private readonly DepartmentService _department_service;
    private readonly PositionService _position_service;
    private readonly EmployeeExcelService _excel_service;
    private readonly SystemParameterService _parameter_service;

    private ArrayList _cached_items = new();
    private ArrayList _displayed_items = new();
    private EmployeeSearchFilter? _applied_search_filter;
    private string _selected_id = string.Empty;
    private string? _selected_department_id;
    private string? _selected_position_id;
    private bool _is_edit_mode;
    private bool _updating_inputs;
    private bool _is_committing;
    private EmployeeAction _current_action = EmployeeAction.Add;
    private string _next_employee_id = string.Empty;
    private int _code_preview_version;
    private decimal _min_base_salary = 4960000m;

    private readonly Label _mode_label = new() { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.FromArgb(24, 90, 140), TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _param_hint_label = new() { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _record_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _txt_code = new() { MaxLength = 25, ReadOnly = true, TabStop = false };
    private readonly TextBox _txt_last_name = new() { MaxLength = 100 };
    private readonly TextBox _txt_first_name = new() { MaxLength = 50 };
    private readonly DateTimePicker _dtp_dob = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
    private readonly ComboBox _cmb_gender = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txt_phone = new() { MaxLength = 20 };
    private readonly TextBox _txt_email = new() { MaxLength = 254 };
    private readonly TextBox _txt_dept_display = new() { ReadOnly = true, PlaceholderText = "Chọn phòng ban..." };
    private readonly Button _btn_dept_lookup = new() { Text = "…" };
    private readonly Button _btn_dept_clear = new() { Text = "X" };
    private readonly TextBox _txt_pos_display = new() { ReadOnly = true, PlaceholderText = "Chọn chức vụ..." };
    private readonly Button _btn_pos_lookup = new() { Text = "…" };
    private readonly Button _btn_pos_clear = new() { Text = "X" };
    private readonly DateTimePicker _dtp_hire = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
    private readonly TextBox _txt_salary = new() { PlaceholderText = "0" };
    private readonly ComboBox _cmb_status = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmb_degree = new() { DropDownStyle = ComboBoxStyle.DropDown };

    private readonly Button _btn_add = CreateButton("Thêm");
    private readonly Button _btn_update = CreateButton("Sửa");
    private readonly Button _btn_delete = CreateButton("Xóa");
    private readonly Button _btn_advanced_search = CreateButton("Tìm kiếm nâng cao");
    private readonly Button _btn_commit = CreateButton("Lưu nhân viên mới");
    private readonly Button _btn_new = CreateButton("Làm mới");
    private readonly Button _btn_import_xls = CreateButton("Nhập Excel (.xls)");
    private readonly Button _btn_export_xls = CreateButton("Xuất Excel (.xls)");
    private readonly Button _btn_load = CreateButton("Tải lại");

    private readonly TextBox _txt_quick_search = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm nhanh theo mã, tên, phòng ban, SĐT..." };
    private readonly TextBox _search_name = new() { PlaceholderText = "Ví dụ: Châu" };
    private readonly TextBox _search_code = new() { PlaceholderText = "Ví dụ: NV001" };
    private readonly ComboBox _search_department = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _search_position = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _search_status = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _search_salary_from = new() { PlaceholderText = "Không giới hạn" };
    private readonly TextBox _search_salary_to = new() { PlaceholderText = "Không giới hạn" };
    private readonly DateTimePicker _search_hired_from = CreateSearchDate();
    private readonly DateTimePicker _search_hired_to = CreateSearchDate();
    private readonly ComboBox _search_match = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _search_exclude = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly Label _search_summary = new() { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, Text = "Chưa áp dụng bộ lọc." };
    private readonly Button _btn_apply_adv = CreateButton("Tìm kiếm");
    private readonly Button _btn_clear_adv = CreateButton("Xóa bộ lọc");
    private readonly Panel _advanced_search_panel = new() { Dock = DockStyle.Fill };
    private readonly Panel _content_panel = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _editor_panel = new() { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 5 };
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 7 };
    private readonly TableLayoutPanel _quick_search_panel = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };

    private readonly ListView _employee_list = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
        MultiSelect = false, HideSelection = false, GridLines = true
    };

    public EmployeeForm(string? connection_string = null)
    {
        _connection_string = connection_string
                             ?? Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
                             ?? "Server=localhost;Database=HumanResourceManagement;Integrated Security=True;TrustServerCertificate=True";
        _employee_service = ServiceFactory.CreateEmployeeService(_connection_string);
        _department_service = ServiceFactory.CreateDepartmentService(_connection_string);
        _position_service = ServiceFactory.CreatePositionService(_connection_string);
        _excel_service = ServiceFactory.CreateEmployeeExcelService(_connection_string);
        _parameter_service = ServiceFactory.CreateSystemParameterService(_connection_string);

        Text = "Quản lý Hồ sơ Nhân viên";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1180, 720);
        MinimumSize = new Size(760, 560);
        Font = new Font("Segoe UI", 9.5f);

        InitializeDropdowns();
        InitializeListColumns();
        AddFormControls();
        HookEvents();

        SwitchMode(EmployeeAction.Add);
        Shown += async (_, _) => await LoadDataAsync();
        TableColumnLayout.Apply(this);
    }

    private void InitializeDropdowns()
    {
        _cmb_gender.Items.AddRange(["Nam", "Nữ", "Khác"]);
        _cmb_gender.SelectedIndex = 0;

        _cmb_status.Items.AddRange(["Đang làm việc", "Thử việc", "Tạm nghỉ", "Đã nghỉ việc"]);
        _cmb_status.SelectedIndex = 0;

        _cmb_degree.Items.AddRange(["", "Trung cấp", "Cao đẳng", "Đại học", "Thạc sĩ", "Tiến sĩ"]);

        _search_match.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _search_match.SelectedIndex = 0;
        BindSearchOptions(_search_department, []);
        BindSearchOptions(_search_position, []);
        BindSearchOptions(_search_status, []);
    }

    private void InitializeListColumns()
    {
        _employee_list.Columns.Add("Mã NV", 85);
        _employee_list.Columns.Add("Họ", 110);
        _employee_list.Columns.Add("Tên", 80);
        _employee_list.Columns.Add("Ngày sinh", 95);
        _employee_list.Columns.Add("Giới tính", 70);
        _employee_list.Columns.Add("Điện thoại", 100);
        _employee_list.Columns.Add("Email", 155);
        _employee_list.Columns.Add("Phòng ban", 130);
        _employee_list.Columns.Add("Chức vụ", 110);
        _employee_list.Columns.Add("Ngày vào làm", 95);
        _employee_list.Columns.Add("Lương CB", 105);
        _employee_list.Columns.Add("Trạng thái", 110);
        _employee_list.Columns.Add("Bằng cấp", 95);
    }

    private void AddFormControls()
    {
        // Bốn thao tác chính luôn ở đầu form, không bị khuất khi nhúng trong menu trái.
        var root = _layout;
        foreach (int height in new[] { 42, 26, 166, 36, 34 })
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        toolbar.Controls.AddRange([_btn_add, _btn_update, _btn_delete, _btn_advanced_search]);
        root.Controls.Add(toolbar, 0, 0);
        var mode_panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        mode_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        mode_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        mode_panel.Controls.Add(_mode_label, 0, 0);
        mode_panel.Controls.Add(_param_hint_label, 1, 0);
        root.Controls.Add(mode_panel, 0, 1);

        var editor = _editor_panel;
        for (int group = 0; group < 3; group++)
        {
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        }
        for (int row = 0; row < 5; row++) editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        (string Label, Control Input)[] fields =
        [
            ("Mã NV:", _txt_code), ("Điện thoại:", _txt_phone), ("Lương CB:", _txt_salary),
            ("Họ:", _txt_last_name), ("Email:", _txt_email), ("Trạng thái:", _cmb_status),
            ("Tên:", _txt_first_name), ("Phòng ban:", CreateLookup(_txt_dept_display, _btn_dept_lookup, _btn_dept_clear)), ("Bằng cấp:", _cmb_degree),
            ("Ngày sinh:", _dtp_dob), ("Chức vụ:", CreateLookup(_txt_pos_display, _btn_pos_lookup, _btn_pos_clear)), ("Ngày vào:", _dtp_hire),
            ("Giới tính:", _cmb_gender)
        ];
        for (int index = 0; index < fields.Length; index++)
        {
            int column = index % 3 * 2;
            int row = index / 3;
            editor.Controls.Add(new Label { Text = fields[index].Label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, row);
            fields[index].Input.Dock = DockStyle.Fill;
            fields[index].Input.Margin = new Padding(3, 4, 8, 3);
            editor.Controls.Add(fields[index].Input, column + 1, row);
        }
        _content_panel.Controls.Add(editor);
        root.Controls.Add(_content_panel, 0, 2);
        var utilities = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        utilities.Controls.AddRange([_btn_commit, _btn_new, _btn_load, _btn_import_xls, _btn_export_xls]);
        root.Controls.Add(utilities, 0, 3);
        var quick_search = _quick_search_panel;
        quick_search.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        quick_search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        quick_search.Controls.Add(new Label { Text = "Tìm nhanh:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        quick_search.Controls.Add(_txt_quick_search, 1, 0);
        root.Controls.Add(quick_search, 0, 4);
        root.Controls.Add(_employee_list, 0, 5);
        root.Controls.Add(_record_label, 0, 6);
        Controls.Add(root);
        BuildAdvancedSearchPanel();
        _content_panel.Controls.Add(_advanced_search_panel);
    }

    private static Button CreateButton(string text) => new()
    {
        Text = text, AutoSize = true, MinimumSize = new Size(80, 30), Margin = new Padding(3)
    };

    // Các thao tác dùng chung một màu; chỉ thao tác hiện tại được làm nổi bật.
    private void SetActiveAction(Button active_button)
    {
        Color normal_color = Color.FromArgb(44, 85, 119);
        Color active_color = Color.FromArgb(22, 128, 96);
        foreach (Button button in new[] { _btn_add, _btn_update, _btn_delete, _btn_advanced_search })
        {
            Color color = ReferenceEquals(button, active_button) ? active_color : normal_color;
            button.UseVisualStyleBackColor = false;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = color;
            button.ForeColor = Color.White;
            button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(color, .12f);
            button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(color, .12f);
        }
    }

    private static Control CreateLookup(TextBox display, Button lookup_button, Button clear_button)
    {
        var panel = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 26));
        Control[] controls = [display, lookup_button, clear_button];
        for (int index = 0; index < controls.Length; index++)
        {
            controls[index].Dock = DockStyle.Fill;
            controls[index].Margin = Padding.Empty;
            panel.Controls.Add(controls[index], index, 0);
        }
        return panel;
    }

    private void BuildAdvancedSearchPanel()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4), ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = "Họ tên khớp nguyên từ (An không khớp Anh). Ô trống được bỏ qua; lương tính bằng đồng.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 3 };
        for (int group = 0; group < 3; group++)
        {
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        }
        for (int row = 0; row < 3; row++) fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        (string Label, Control Input)[] inputs =
        [
            ("Họ và tên:", _search_name), ("Mã NV:", _search_code), ("Phòng ban:", _search_department),
            ("Chức vụ:", _search_position), ("Trạng thái:", _search_status), ("Lương từ:", _search_salary_from),
            ("Ngày vào từ:", _search_hired_from), ("Đến ngày:", _search_hired_to), ("Lương đến:", _search_salary_to)
        ];
        for (int index = 0; index < inputs.Length; index++)
        {
            int column = index % 3 * 2;
            int row = index / 3;
            fields.Controls.Add(new Label { Text = inputs[index].Label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, row);
            inputs[index].Input.Dock = DockStyle.Fill;
            inputs[index].Input.Margin = new Padding(3, 4, 8, 3);
            fields.Controls.Add(inputs[index].Input, column + 1, row);
        }
        layout.Controls.Add(fields, 0, 1);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _search_match.Margin = new Padding(3, 5, 3, 3);
        _btn_apply_adv.FlatStyle = FlatStyle.Flat;
        _btn_apply_adv.FlatAppearance.BorderSize = 0;
        _btn_apply_adv.BackColor = Color.FromArgb(22, 128, 96);
        _btn_apply_adv.ForeColor = Color.White;
        buttons.Controls.AddRange([_search_match, _search_exclude, _btn_apply_adv, _btn_clear_adv]);
        layout.Controls.Add(buttons, 0, 2);
        layout.Controls.Add(_search_summary, 0, 3);
        _advanced_search_panel.Controls.Add(layout);
    }

    private static DateTimePicker CreateSearchDate() => new()
    {
        Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", ShowCheckBox = true, Value = DateTime.Today, Checked = false
    };

    private static void BindSearchOptions(ComboBox combo, IEnumerable<SearchOption> values)
    {
        string selected_id = combo.SelectedValue?.ToString() ?? string.Empty;
        var options = new List<SearchOption> { new("", "Tất cả") };
        options.AddRange(values);
        combo.BindingContext ??= new BindingContext();
        combo.DisplayMember = nameof(SearchOption.Label);
        combo.ValueMember = nameof(SearchOption.Id);
        combo.DataSource = options;
        combo.SelectedIndex = Math.Max(0, options.FindIndex(option => option.Id == selected_id));
    }

    // Bốn nút chỉ chuyển chế độ. Lưu/xác nhận xóa nằm trong vùng chức năng bên dưới.
    private void SwitchMode(EmployeeAction action)
    {
        if (_is_committing) return;
        _current_action = action;
        ResetEmployeeEditor(clear_selection: action is EmployeeAction.Add or EmployeeAction.Search);
        if (action is EmployeeAction.Edit or EmployeeAction.Delete) SelectFromList();
        UpdateModePresentation();
    }

    private void UpdateModePresentation()
    {
        bool has_selection = _is_edit_mode && !string.IsNullOrWhiteSpace(_selected_id);
        bool search_mode = _current_action == EmployeeAction.Search;
        _layout.RowStyles[2].Height = search_mode ? 208 : 166;
        _layout.RowStyles[4].Height = search_mode ? 0 : 34;
        _quick_search_panel.Visible = !search_mode;
        _param_hint_label.Visible = !search_mode;
        _btn_new.Visible = _btn_import_xls.Visible = !search_mode;
        _editor_panel.Visible = !search_mode;
        _advanced_search_panel.Visible = search_mode;
        if (search_mode) _advanced_search_panel.BringToFront(); else _editor_panel.BringToFront();
        _editor_panel.Enabled = !_is_committing && (_current_action == EmployeeAction.Add || _current_action == EmployeeAction.Edit && has_selection);
        _btn_commit.Visible = !search_mode;
        _btn_commit.Enabled = !_is_committing && (_current_action == EmployeeAction.Add || has_selection);
        _btn_commit.Text = _current_action switch
        {
            EmployeeAction.Edit => "Lưu thay đổi", EmployeeAction.Delete => "Xác nhận xóa", _ => "Lưu nhân viên mới"
        };
        _mode_label.Text = _current_action switch
        {
            EmployeeAction.Add => "Thêm nhân viên mới",
            EmployeeAction.Edit => has_selection ? $"Sửa nhân viên [{_selected_id}]" : "Sửa: chọn nhân viên trong bảng bên dưới",
            EmployeeAction.Delete => has_selection ? $"Xóa nhân viên [{_selected_id}]" : "Xóa: chọn nhân viên trong bảng bên dưới",
            _ => "Tìm kiếm nhân viên"
        };
        SetActiveAction(_current_action switch
        {
            EmployeeAction.Edit => _btn_update, EmployeeAction.Delete => _btn_delete,
            EmployeeAction.Search => _btn_advanced_search, _ => _btn_add
        });
    }

    private async Task CommitCurrentActionAsync()
    {
        if (_is_committing || _current_action == EmployeeAction.Search) return;
        if (_current_action != EmployeeAction.Add && (!_is_edit_mode || string.IsNullOrWhiteSpace(_selected_id)))
        {
            MessageBox.Show(this, "Vui lòng chọn một nhân viên trong bảng bên dưới.", "Chọn nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        _is_committing = true;
        _content_panel.Enabled = false;
        UpdateModePresentation();
        try
        {
            if (_current_action == EmployeeAction.Delete) await DeleteSelectedAsync();
            else await SaveEmployeeAsync(is_edit_mode: _current_action == EmployeeAction.Edit);
        }
        finally
        {
            _is_committing = false;
            if (!IsDisposed) { _content_panel.Enabled = true; UpdateModePresentation(); }
        }
    }

    private void HookEvents()
    {
        _btn_load.Click += async (_, _) => await LoadDataAsync();
        _btn_new.Click += async (_, _) =>
        {
            if (_is_committing) return;
            if (_current_action == EmployeeAction.Search) ClearAdvancedSearch();
            else
            {
                ResetEmployeeEditor();
                if (_current_action == EmployeeAction.Add) await RefreshNextEmployeeIdAsync();
            }
        };
        _btn_add.Click += async (_, _) =>
        {
            if (_is_committing) return;
            SwitchMode(EmployeeAction.Add);
            await RefreshNextEmployeeIdAsync();
        };
        _btn_update.Click += (_, _) => SwitchMode(EmployeeAction.Edit);
        _btn_delete.Click += (_, _) => SwitchMode(EmployeeAction.Delete);
        _btn_advanced_search.Click += (_, _) => SwitchMode(EmployeeAction.Search);
        _btn_commit.Click += async (_, _) => await CommitCurrentActionAsync();

        _btn_dept_lookup.Click += async (_, _) => await PickDepartmentAsync();
        _btn_dept_clear.Click += (_, _) => ClearDepartment();
        _btn_pos_lookup.Click += async (_, _) => await PickPositionAsync();
        _btn_pos_clear.Click += (_, _) => ClearPosition();

        _txt_quick_search.TextChanged += (_, _) =>
        {
            RenderEmployees(FilterCachedEmployees());
        };

        _btn_apply_adv.Click += (_, _) => ApplyAdvancedSearch();
        _btn_clear_adv.Click += (_, _) => ClearAdvancedSearch();
        foreach (TextBox input in new[] { _search_name, _search_code, _search_salary_from, _search_salary_to })
            input.KeyDown += (_, args) =>
            {
                if (args.KeyCode != Keys.Enter) return;
                args.SuppressKeyPress = true;
                ApplyAdvancedSearch();
            };

        _btn_export_xls.Click += (_, _) => ExportExcel();
        _btn_import_xls.Click += async (_, _) => await ImportExcelAsync();

        _employee_list.SelectedIndexChanged += (_, _) =>
        {
            if (!_updating_inputs && !_is_committing) SelectFromList();
        };
    }

    private void ResetEmployeeEditor(bool clear_selection = true)
    {
        _updating_inputs = true;
        _is_edit_mode = false;
        _selected_id = string.Empty;
        _txt_code.Text = _current_action == EmployeeAction.Add ? _next_employee_id : string.Empty;
        _txt_code.ReadOnly = true;
        _txt_last_name.Clear();
        _txt_first_name.Clear();
        _dtp_dob.Value = new DateTime(2000, 1, 1);
        _cmb_gender.SelectedIndex = 0;
        _txt_phone.Clear();
        _txt_email.Clear();
        ClearDepartment();
        ClearPosition();
        _dtp_hire.Value = DateTime.Today;
        _txt_salary.Text = _min_base_salary.ToString("0.##", CultureInfo.InvariantCulture);
        _cmb_status.SelectedIndex = 0;
        _cmb_degree.Text = string.Empty;
        if (clear_selection) _employee_list.SelectedItems.Clear();
        _updating_inputs = false;
        UpdateModePresentation();
    }

    private void SelectFromList()
    {
        if (_current_action is not (EmployeeAction.Edit or EmployeeAction.Delete)) return;
        if (_employee_list.SelectedItems.Count != 1
            || _employee_list.SelectedItems[0].Tag is not Employee emp)
        {
            ResetEmployeeEditor(clear_selection: false);
            return;
        }

        emp.SynchronizeNameFields();
        _is_edit_mode = true;
        _selected_id = emp.Id;
        _txt_code.Text = emp.Id;
        // Khi sửa hồ sơ đang chọn, giữ mã nhân viên ở chế độ chỉ đọc.
        _txt_code.ReadOnly = true;
        _txt_last_name.Text = emp.LastName;
        _txt_first_name.Text = emp.FirstName;
        _dtp_dob.Value = emp.DateOfBirth < _dtp_dob.MinDate ? new DateTime(2000, 1, 1) : emp.DateOfBirth;
        _cmb_gender.SelectedItem = emp.Gender;
        _txt_phone.Text = emp.PhoneNumber;
        _txt_email.Text = emp.Email ?? string.Empty;

        _selected_department_id = emp.DepartmentId;
        _txt_dept_display.Text = string.IsNullOrEmpty(emp.DepartmentId)
            ? string.Empty
            : $"{emp.DepartmentId} - {emp.DepartmentName}";

        _selected_position_id = emp.PositionId;
        _txt_pos_display.Text = string.IsNullOrEmpty(emp.PositionId)
            ? string.Empty
            : $"{emp.PositionId} - {emp.PositionName}";

        _dtp_hire.Value = emp.HireDate < _dtp_hire.MinDate ? DateTime.Today : emp.HireDate;
        _txt_salary.Text = emp.CurrentBaseSalary.ToString("0.##", CultureInfo.InvariantCulture);
        _cmb_status.SelectedItem = emp.Status;
        _cmb_degree.Text = emp.Degree ?? string.Empty;

        UpdateModePresentation();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            _min_base_salary = await _parameter_service.GetDecimalValueAsync("MIN_BASE_SALARY", 4960000m);
            _param_hint_label.Text = $"Lương CB tối thiểu theo tham số hệ thống: {_min_base_salary:N0} VNĐ";
            if (!_is_edit_mode && string.IsNullOrWhiteSpace(_txt_code.Text))
                _txt_salary.Text = _min_base_salary.ToString("0.##", CultureInfo.InvariantCulture);

            List<Employee> list = await _employee_service.GetAllAsync();
            _cached_items = new ArrayList(list);
            var departments = await _department_service.GetAllAsync();
            var positions = await _position_service.GetAllAsync();
            BindSearchOptions(_search_department, departments.Select(item => new SearchOption(item.Id, item.Name)));
            BindSearchOptions(_search_position, positions.Select(item => new SearchOption(item.Id, item.Name)));
            BindSearchOptions(_search_status, list.Select(item => item.Status).Where(status => !string.IsNullOrWhiteSpace(status))
                .Distinct().OrderBy(status => status).Select(status => new SearchOption(status, status)));
            RenderEmployees(FilterCachedEmployees());
            if (_current_action == EmployeeAction.Add) await RefreshNextEmployeeIdAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tải danh sách nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task SaveEmployeeAsync(bool is_edit_mode)
    {
        try
        {
            string raw_salary = string.IsNullOrWhiteSpace(_txt_salary.Text) ? "0" : _txt_salary.Text.Trim();
            if (!decimal.TryParse(raw_salary, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal salary)
                && !decimal.TryParse(raw_salary, NumberStyles.Number, CultureInfo.CurrentCulture, out salary))
            {
                throw new ArgumentException("Lương cơ bản hiện hành phải là số hợp lệ.");
            }

            var dto = new Employee
            {
                Id = is_edit_mode ? _selected_id : string.Empty,
                LastName = _txt_last_name.Text,
                FirstName = _txt_first_name.Text,
                DateOfBirth = _dtp_dob.Value.Date,
                Gender = _cmb_gender.SelectedItem?.ToString() ?? "Nam",
                PhoneNumber = _txt_phone.Text,
                Email = _txt_email.Text,
                DepartmentId = _selected_department_id,
                PositionId = _selected_position_id,
                HireDate = _dtp_hire.Value.Date,
                CurrentBaseSalary = salary,
                Status = _cmb_status.SelectedItem?.ToString() ?? "Đang làm việc",
                Degree = _cmb_degree.Text
            };

            string saved_id = await _employee_service.SaveAsync(dto, is_edit_mode);
            ResetEmployeeEditor();
            await LoadDataAsync();
            MessageBox.Show(this, is_edit_mode ? $"Đã cập nhật hồ sơ nhân viên {saved_id}." : $"Đã thêm nhân viên {saved_id}.",
                "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Kiểm tra hồ sơ nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task RefreshNextEmployeeIdAsync()
    {
        int request_version = ++_code_preview_version;
        if (_current_action == EmployeeAction.Add) _txt_code.PlaceholderText = "Đang lấy mã...";
        try
        {
            string next_id = await _employee_service.GetNextIdPreviewAsync();
            if (IsDisposed || request_version != _code_preview_version) return;
            _next_employee_id = next_id;
            if (_current_action == EmployeeAction.Add && !_is_edit_mode) _txt_code.Text = next_id;
        }
        catch (Exception ex)
        {
            if (IsDisposed || request_version != _code_preview_version) return;
            _next_employee_id = string.Empty;
            if (_current_action != EmployeeAction.Add) return;
            _txt_code.Clear();
            _txt_code.PlaceholderText = "Chưa lấy được mã";
            MessageBox.Show(this, ex.Message, "Mã nhân viên tự động", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (!_is_edit_mode || string.IsNullOrWhiteSpace(_txt_code.Text))
            return;

        if (MessageBox.Show(this, $"Xóa nhân viên '{_txt_code.Text}'?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            await _employee_service.DeleteAsync(_txt_code.Text);
            ResetEmployeeEditor();
            await LoadDataAsync();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task PickDepartmentAsync()
    {
        try
        {
            List<Department> departments = await _department_service.GetAllAsync();
            using var lookup = new DepartmentLookupForm(_department_service, departments);
            if (lookup.ShowDialog(this) != DialogResult.OK)
                return;

            Department? chosen = DepartmentLookupForm.TakeSelection();
            if (chosen is null)
                return;

            _selected_department_id = chosen.Id;
            _txt_dept_display.Text = $"{chosen.Id} - {chosen.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu phòng ban", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task PickPositionAsync()
    {
        try
        {
            List<Position> positions = await _position_service.GetAllAsync();
            using var lookup = new PositionLookupForm(_position_service, positions);
            if (lookup.ShowDialog(this) != DialogResult.OK)
                return;

            Position? chosen = PositionLookupForm.TakeSelection();
            if (chosen is null)
                return;

            _selected_position_id = chosen.Id;
            _txt_pos_display.Text = $"{chosen.Id} - {chosen.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu chức vụ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearDepartment()
    {
        _selected_department_id = null;
        _txt_dept_display.Clear();
    }

    private void ClearPosition()
    {
        _selected_position_id = null;
        _txt_pos_display.Clear();
    }

    private void ApplyAdvancedSearch()
    {
        try
        {
            var filter = new EmployeeSearchFilter
            {
                Name = _search_name.Text.Trim(), EmployeeId = _search_code.Text.Trim(),
                DepartmentId = _search_department.SelectedValue?.ToString() ?? "",
                PositionId = _search_position.SelectedValue?.ToString() ?? "",
                Status = _search_status.SelectedValue?.ToString() ?? "",
                SalaryFrom = ReadSearchSalary(_search_salary_from, "Lương từ"),
                SalaryTo = ReadSearchSalary(_search_salary_to, "Lương đến"),
                HiredFrom = _search_hired_from.Checked ? _search_hired_from.Value.Date : null,
                HiredTo = _search_hired_to.Checked ? _search_hired_to.Value.Date : null,
                MatchAny = _search_match.SelectedIndex == 1, ExcludeMatches = _search_exclude.Checked
            };
            // Chỉ thay bộ lọc đang áp dụng sau khi BUS kiểm tra hợp lệ.
            var result = _employee_service.SearchFiltered(_cached_items, filter);
            _applied_search_filter = filter;
            _txt_quick_search.Clear();
            RenderEmployees(result);
            _search_summary.Text = $"Tìm thấy {result.Count} nhân viên. Có thể sửa các ô phía trên rồi bấm Tìm kiếm lại.";
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private ArrayList FilterCachedEmployees()
    {
        var source = _applied_search_filter is null ? _cached_items : _employee_service.SearchFiltered(_cached_items, _applied_search_filter);
        return _employee_service.Search(source, _txt_quick_search.Text);
    }

    private static decimal? ReadSearchSalary(TextBox input, string label)
    {
        if (string.IsNullOrWhiteSpace(input.Text)) return null;
        if (decimal.TryParse(input.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out decimal value)
            || decimal.TryParse(input.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value)) return value;
        input.Focus();
        throw new ArgumentException($"{label} phải là số tiền hợp lệ, ví dụ 10000000.");
    }

    private void ClearAdvancedSearch()
    {
        _applied_search_filter = null;
        _search_name.Clear();
        _search_code.Clear();
        _search_salary_from.Clear();
        _search_salary_to.Clear();
        _search_department.SelectedIndex = _search_position.SelectedIndex = _search_status.SelectedIndex = 0;
        _search_hired_from.Checked = _search_hired_to.Checked = false;
        _search_match.SelectedIndex = 0;
        _search_exclude.Checked = false;
        _txt_quick_search.Clear();
        RenderEmployees(_cached_items);
        _search_summary.Text = "Đã xóa bộ lọc, đang hiển thị toàn bộ nhân viên.";
    }

    private void ExportExcel()
    {
        try
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Excel 97-2003 (*.xls)|*.xls",
                FileName = $"DanhSachNhanVien_{DateTime.Now:yyyyMMdd_HHmm}.xls",
                Title = "Xuất danh sách nhân viên ra Excel .xls"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            _excel_service.ExportToXls(dialog.FileName, _displayed_items);
            MessageBox.Show(this, $"Đã xuất {_displayed_items.Count} nhân viên ra tệp:\n{dialog.FileName}",
                "Xuất Excel thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ImportExcelAsync()
    {
        try
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Excel 97-2003 (*.xls)|*.xls|Tất cả tệp (*.*)|*.*",
                Title = "Chọn tệp Excel .xls danh sách nhân viên để nhập"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            EmployeeImportResult result = await _excel_service.ImportFromXlsAsync(dialog.FileName);
            if (result.HasErrors)
            {
                string preview = string.Join(Environment.NewLine, result.Errors.Take(15));
                if (result.Errors.Count > 15)
                    preview += $"{Environment.NewLine}... và {result.Errors.Count - 15} lỗi khác.";

                MessageBox.Show(this,
                    $"Không thể nhập dữ liệu vì phát hiện {result.Errors.Count} lỗi:\n\n{preview}",
                    "Lỗi dữ liệu nhập Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await LoadDataAsync();
            MessageBox.Show(this, $"Đã nhập thành công {result.ImportedCount} nhân viên từ tệp Excel.",
                "Nhập Excel thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi nhập Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RenderEmployees(ArrayList source)
    {
        _displayed_items = new ArrayList(source);
        _updating_inputs = true;
        _employee_list.BeginUpdate();
        try
        {
            _employee_list.Items.Clear();
            foreach (object? obj in source)
            {
                if (obj is not Employee emp)
                    continue;

                emp.SynchronizeNameFields();
                _employee_list.Items.Add(new ListViewItem([
                    emp.Id,
                    emp.LastName,
                    emp.FirstName,
                    emp.DateOfBirth.ToString("dd/MM/yyyy"),
                    emp.Gender,
                    emp.PhoneNumber,
                    emp.Email ?? string.Empty,
                    string.IsNullOrEmpty(emp.DepartmentId) ? string.Empty : $"{emp.DepartmentId} - {emp.DepartmentName}",
                    string.IsNullOrEmpty(emp.PositionId) ? string.Empty : $"{emp.PositionId} - {emp.PositionName}",
                    emp.HireDate.ToString("dd/MM/yyyy"),
                    emp.CurrentBaseSalary.ToString("N0"),
                    emp.Status,
                    emp.Degree ?? string.Empty
                ])
                {
                    Tag = emp
                });
            }
        }
        finally
        {
            _employee_list.EndUpdate();
            _updating_inputs = false;
        }
        ResetEmployeeEditor();
        _record_label.Text = $"Đang hiển thị {_displayed_items.Count} / {_cached_items.Count} nhân viên.";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _advanced_search_panel.Dispose();
        base.Dispose(disposing);
    }

    private enum EmployeeAction { Add, Edit, Delete, Search }
    private sealed record SearchOption(string Id, string Label);
}
