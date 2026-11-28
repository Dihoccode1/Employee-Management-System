using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using BUS;
using BUS.HumanResources.Departments;
using BUS.HumanResources.Employees;
using BUS.HumanResources.Positions;
using BUS.ImportExport;
using BUS.Settings;
using DTO.HumanResources.Departments;
using DTO.HumanResources.Employees;
using DTO.HumanResources.Positions;
using GUI.Forms.HumanResources.Contracts;
using GUI.Forms.Lookups;

namespace GUI.Forms.HumanResources.Employees;

// Quản lý hồ sơ qua EmployeeService.cs, tra cứu qua các form chọn
// và gọi EmployeeExcelService.cs để nhập hoặc xuất danh sách.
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
    private readonly List<EmployeeSearchCondition> _advanced_conditions = [];
    private int _selected_id;
    private int? _selected_department_id;
    private string _selected_department_code = string.Empty;
    private int? _selected_position_id;
    private string _selected_position_code = string.Empty;
    private bool _is_edit_mode;
    private decimal _min_base_salary = 4960000m;

    private readonly Label _mode_label = new()
    {
        Location = new Point(16, 10),
        AutoSize = true,
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
        ForeColor = Color.FromArgb(24, 90, 140),
        Text = "Chế độ: Thêm mới nhân viên"
    };
    private readonly Label _param_hint_label = new()
    {
        Location = new Point(360, 11),
        AutoSize = true,
        ForeColor = Color.DimGray,
        Text = "Lương CB tối thiểu theo tham số: đang tải..."
    };

    private readonly TextBox _txt_code = new() { Location = new Point(110, 38), Width = 145, MaxLength = 20 };
    private readonly TextBox _txt_last_name = new() { Location = new Point(110, 70), Width = 145, MaxLength = 100 };
    private readonly TextBox _txt_first_name = new() { Location = new Point(110, 102), Width = 145, MaxLength = 50 };
    private readonly DateTimePicker _dtp_dob = new() { Location = new Point(110, 134), Width = 145, Format = DateTimePickerFormat.Short };
    private readonly ComboBox _cmb_gender = new() { Location = new Point(110, 166), Width = 145, DropDownStyle = ComboBoxStyle.DropDownList };

    private readonly TextBox _txt_phone = new() { Location = new Point(365, 38), Width = 175, MaxLength = 20 };
    private readonly TextBox _txt_email = new() { Location = new Point(365, 70), Width = 175, MaxLength = 254 };
    private readonly TextBox _txt_dept_display = new() { Location = new Point(365, 102), Width = 115, ReadOnly = true, PlaceholderText = "Chọn phòng ban..." };
    private readonly Button _btn_dept_lookup = new() { Text = "…", Location = new Point(484, 101), Width = 30, Height = 25 };
    private readonly Button _btn_dept_clear = new() { Text = "X", Location = new Point(516, 101), Width = 26, Height = 25 };
    private readonly TextBox _txt_pos_display = new() { Location = new Point(365, 134), Width = 115, ReadOnly = true, PlaceholderText = "Chọn chức vụ..." };
    private readonly Button _btn_pos_lookup = new() { Text = "…", Location = new Point(484, 133), Width = 30, Height = 25 };
    private readonly Button _btn_pos_clear = new() { Text = "X", Location = new Point(516, 133), Width = 26, Height = 25 };
    private readonly DateTimePicker _dtp_hire = new() { Location = new Point(365, 166), Width = 175, Format = DateTimePickerFormat.Short };

    private readonly TextBox _txt_salary = new() { Location = new Point(665, 38), Width = 165, PlaceholderText = "0" };
    private readonly ComboBox _cmb_status = new() { Location = new Point(665, 70), Width = 165, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmb_degree = new() { Location = new Point(665, 102), Width = 165, DropDownStyle = ComboBoxStyle.DropDown };

    private readonly Button _btn_new = new() { Text = "Làm mới (Thêm)", Location = new Point(860, 36), Width = 125, Height = 28 };
    private readonly Button _btn_add = new() { Text = "Thêm nhân viên", Location = new Point(995, 36), Width = 125, Height = 28 };
    private readonly Button _btn_update = new() { Text = "Cập nhật (Sửa)", Location = new Point(860, 70), Width = 125, Height = 28 };
    private readonly Button _btn_delete = new() { Text = "Xóa nhân viên", Location = new Point(995, 70), Width = 125, Height = 28 };
    private readonly Button _btn_import_xls = new() { Text = "Nhập Excel (.xls)", Location = new Point(860, 104), Width = 125, Height = 28 };
    private readonly Button _btn_export_xls = new() { Text = "Xuất Excel (.xls)", Location = new Point(995, 104), Width = 125, Height = 28 };
    private readonly Button _btn_contracts = new() { Text = "Hợp đồng (Main–Sub)", Location = new Point(860, 138), Width = 155, Height = 28 };
    private readonly Button _btn_load = new() { Text = "Tải lại", Location = new Point(1025, 138), Width = 95, Height = 28 };

    // Khu vực tìm kiếm cơ bản & nâng cao
    private readonly TextBox _txt_quick_search = new() { Location = new Point(110, 206), Width = 240, PlaceholderText = "Tìm nhanh theo mã, tên, phòng ban, SĐT..." };
    private readonly ComboBox _cmb_logic = new() { Location = new Point(470, 206), Width = 70, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmb_adv_field = new() { Location = new Point(546, 206), Width = 155, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmb_adv_op = new() { Location = new Point(706, 206), Width = 68, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txt_adv_value = new() { Location = new Point(780, 206), Width = 145, PlaceholderText = "Giá trị (vd: 01/01/2024)" };
    private readonly Button _btn_add_cond = new() { Text = "+ ĐK", Location = new Point(930, 204), Width = 52, Height = 27 };
    private readonly Button _btn_apply_adv = new() { Text = "Lọc nâng cao", Location = new Point(986, 204), Width = 100, Height = 27 };
    private readonly Button _btn_clear_adv = new() { Text = "Bỏ lọc", Location = new Point(1090, 204), Width = 68, Height = 27 };
    private readonly ListBox _lst_conditions = new() { Location = new Point(470, 238), Size = new Size(575, 44) };
    private readonly Button _btn_remove_cond = new() { Text = "Xóa ĐK chọn", Location = new Point(1052, 245), Width = 106, Height = 28 };

    private readonly ListView _employee_list = new()
    {
        Location = new Point(16, 290),
        Size = new Size(1142, 410),
        Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false
    };

    // TƯ DUY: Nhận cấu hình kết nối tùy chọn và khởi tạo form hồ sơ.
    public EmployeeForm(string? connection_string = null)
    {
        // Bước 1: Tạo các dịch vụ xử lý dữ liệu.
        _connection_string = connection_string
                             ?? Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
                             ?? "Server=localhost;Database=HumanResourceManagement;Integrated Security=True;TrustServerCertificate=True";
        _employee_service = ServiceFactory.CreateEmployeeService(_connection_string);
        _department_service = ServiceFactory.CreateDepartmentService(_connection_string);
        _position_service = ServiceFactory.CreatePositionService(_connection_string);
        _excel_service = ServiceFactory.CreateEmployeeExcelService(_connection_string);
        _parameter_service = ServiceFactory.CreateSystemParameterService(_connection_string);

        // Bước 2: Cấu hình cửa sổ và gắn các control.
        Text = "Quản lý Hồ sơ Nhân viên";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1180, 720);
        MinimumSize = new Size(1080, 640);
        Font = new Font("Segoe UI", 9.5f);

        InitializeDropdowns();
        InitializeListColumns();
        AddFormControls();
        HookEvents();

        SwitchToAddMode();
        Shown += async (_, _) => await LoadDataAsync();
    }

    // TƯ DUY: Thiết lập giới tính, trạng thái, bằng cấp và lựa chọn bộ lọc.
    private void InitializeDropdowns()
    {
        // Bước 1: Thêm các lựa chọn hồ sơ theo thứ tự hiển thị.
        _cmb_gender.Items.AddRange(["Nam", "Nữ", "Khác"]);
        _cmb_gender.SelectedIndex = 0;

        _cmb_status.Items.AddRange(["Đang làm việc", "Thử việc", "Tạm nghỉ", "Đã nghỉ việc"]);
        _cmb_status.SelectedIndex = 0;

        _cmb_degree.Items.AddRange(["", "Trung cấp", "Cao đẳng", "Đại học", "Thạc sĩ", "Tiến sĩ"]);

        InitializeSearchDropdowns();
    }

    // TƯ DUY: Khởi tạo các cột hiển thị hồ sơ.
    private void InitializeListColumns()
    {
        // Bước 1: Đặt tiêu đề và độ rộng theo từng trường.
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

    // TƯ DUY: Nạp các phần nhập và tìm kiếm vào form.
    private void AddFormControls()
    {
        // Bước 1: Gộp control theo thứ tự cũ rồi thêm một lần.
        List<Control> controls = new List<Control>(BuildEmployeeControls());
        controls.AddRange(BuildSearchControls());
        Controls.AddRange(controls.ToArray());
    }

    // TƯ DUY: Trả về các control chỉnh sửa hồ sơ.
    private Control[] BuildEmployeeControls()
    {
        // Bước 1: Gom nhãn, ô nhập và nút thao tác.
        return new Control[]
        {
            _mode_label, _param_hint_label,
            new Label { Text = "Mã NV:", Location = new Point(16, 41), AutoSize = true }, _txt_code,
            new Label { Text = "Họ:", Location = new Point(16, 73), AutoSize = true }, _txt_last_name,
            new Label { Text = "Tên:", Location = new Point(16, 105), AutoSize = true }, _txt_first_name,
            new Label { Text = "Ngày sinh:", Location = new Point(16, 137), AutoSize = true }, _dtp_dob,
            new Label { Text = "Giới tính:", Location = new Point(16, 169), AutoSize = true }, _cmb_gender,

            new Label { Text = "Điện thoại:", Location = new Point(275, 41), AutoSize = true }, _txt_phone,
            new Label { Text = "Email:", Location = new Point(275, 73), AutoSize = true }, _txt_email,
            new Label { Text = "Phòng ban:", Location = new Point(275, 105), AutoSize = true }, _txt_dept_display, _btn_dept_lookup, _btn_dept_clear,
            new Label { Text = "Chức vụ:", Location = new Point(275, 137), AutoSize = true }, _txt_pos_display, _btn_pos_lookup, _btn_pos_clear,
            new Label { Text = "Ngày vào:", Location = new Point(275, 169), AutoSize = true }, _dtp_hire,

            new Label { Text = "Lương CB:", Location = new Point(560, 41), AutoSize = true }, _txt_salary,
            new Label { Text = "Trạng thái:", Location = new Point(560, 73), AutoSize = true }, _cmb_status,
            new Label { Text = "Bằng cấp:", Location = new Point(560, 105), AutoSize = true }, _cmb_degree,

            _btn_new, _btn_add, _btn_update, _btn_delete,
            _btn_import_xls, _btn_export_xls, _btn_contracts, _btn_load
        };
    }

    // TƯ DUY: Trả về các control tìm kiếm và bảng kết quả.
    private Control[] BuildSearchControls()
    {
        // Bước 1: Gom các lựa chọn lọc, nút và danh sách.
        return new Control[]
        {
            new Label { Text = "Tìm nhanh:", Location = new Point(16, 209), AutoSize = true }, _txt_quick_search,
            new Label { Text = "Tìm nâng cao:", Location = new Point(365, 209), AutoSize = true },
            _cmb_logic, _cmb_adv_field, _cmb_adv_op, _txt_adv_value,
            _btn_add_cond, _btn_apply_adv, _btn_clear_adv,
            _lst_conditions, _btn_remove_cond,
            _employee_list
        };
    }

    // TƯ DUY: Nối thao tác người dùng với hàm xử lý.
    private void HookEvents()
    {
        // Bước 1: Gắn sự kiện cho các control đang có.
        _btn_load.Click += async (_, _) => await LoadDataAsync();
        _btn_new.Click += (_, _) => SwitchToAddMode();
        _btn_add.Click += async (_, _) => await SaveEmployeeAsync(is_edit_mode: false);
        _btn_update.Click += async (_, _) => await SaveEmployeeAsync(is_edit_mode: true);
        _btn_delete.Click += async (_, _) => await DeleteSelectedAsync();

        _btn_dept_lookup.Click += async (_, _) => await PickDepartmentAsync();
        _btn_dept_clear.Click += (_, _) => ClearDepartment();
        _btn_pos_lookup.Click += async (_, _) => await PickPositionAsync();
        _btn_pos_clear.Click += (_, _) => ClearPosition();

        WireSearchEvents();

        _btn_export_xls.Click += (_, _) => ExportExcel();
        _btn_import_xls.Click += async (_, _) => await ImportExcelAsync();
        _btn_contracts.Click += (_, _) => OpenContractsMainSub();

        _employee_list.SelectedIndexChanged += (_, _) => SelectFromList();
    }

    // TƯ DUY: Đưa form về trạng thái nhập hồ sơ mới.
    private void SwitchToAddMode()
    {
        // Bước 1: Xóa lựa chọn cũ và điền các giá trị mặc định.
        _is_edit_mode = false;
        _selected_id = 0;
        _txt_code.Clear();
        _txt_code.ReadOnly = false;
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
        _employee_list.SelectedItems.Clear();

        // Bước 2: Bật các thao tác phù hợp với chế độ thêm.
        _btn_add.Enabled = true;
        _btn_update.Enabled = false;
        _btn_delete.Enabled = false;
        _mode_label.Text = "Chế độ: Thêm mới nhân viên";
    }

    // TƯ DUY: Hiện hồ sơ đã chọn và bật chế độ sửa.
    private void SelectFromList()
    {
        // Bước 1: Kiểm tra lựa chọn rồi đưa dữ liệu lên các ô nhập.
        if (_employee_list.SelectedItems.Count != 1
            || _employee_list.SelectedItems[0].Tag is not EmployeeDto employee)
            return;

        employee.SynchronizeNameFields();
        _is_edit_mode = true;
        _selected_id = employee.Id;
        _txt_code.Text = employee.EmployeeCode;
        // Khi sửa hồ sơ đang chọn, giữ mã nhân viên ở chế độ chỉ đọc.
        _txt_code.ReadOnly = true;
        _txt_last_name.Text = employee.LastName;
        _txt_first_name.Text = employee.FirstName;
        _dtp_dob.Value = employee.DateOfBirth < _dtp_dob.MinDate ? new DateTime(2000, 1, 1) : employee.DateOfBirth;
        _cmb_gender.SelectedItem = employee.Gender;
        _txt_phone.Text = employee.PhoneNumber;
        _txt_email.Text = employee.Email ?? string.Empty;

        // Bước 2: Điền thông tin công việc và bật các nút dùng khi sửa.
        ShowEmploymentDetails(employee);

        _btn_add.Enabled = false;
        _btn_update.Enabled = true;
        _btn_delete.Enabled = true;
        _mode_label.Text = $"Chế độ: Đang sửa nhân viên [{employee.EmployeeCode}]";
    }

    // TƯ DUY: Tải mức lương tối thiểu và danh sách nhân viên.
    private async Task LoadDataAsync()
    {
        // Bước 1: Đọc tham số lương trước khi nạp và lọc danh sách.
        try
        {
            _min_base_salary = await _parameter_service.GetDecimalValueAsync("MIN_BASE_SALARY", 4960000m);
            _param_hint_label.Text = $"Lương CB tối thiểu theo tham số hệ thống: {_min_base_salary:N0} VNĐ";
            if (!_is_edit_mode && string.IsNullOrWhiteSpace(_txt_code.Text))
                _txt_salary.Text = _min_base_salary.ToString("0.##", CultureInfo.InvariantCulture);

            // Bước 2: Áp dụng điều kiện tìm kiếm trước khi hiển thị.
            List<EmployeeDto> list = await _employee_service.GetAllAsync();
            _cached_items = new ArrayList(list);
            ArrayList visible = _advanced_conditions.Count > 0
                ? _employee_service.SearchAdvanced(_cached_items, _advanced_conditions)
                : _employee_service.Search(_cached_items, _txt_quick_search.Text);
            RenderEmployees(visible);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tải danh sách nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // TƯ DUY: Nhận chế độ thêm hoặc sửa rồi gửi hồ sơ cho service.
    private async Task SaveEmployeeAsync(bool is_edit_mode)
    {
        // Bước 1: Kiểm tra lương và lấy dữ liệu trước khi gọi service.
        try
        {
            decimal salary = ReadSalary();
            EmployeeDto employee = ReadEmployeeInput(is_edit_mode, salary);
            await _employee_service.SaveAsync(employee, is_edit_mode);
            // Bước 2: Đặt lại form và tải danh sách sau khi lưu thành công.
            SwitchToAddMode();
            await LoadDataAsync();
            MessageBox.Show(this, is_edit_mode ? "Đã cập nhật hồ sơ nhân viên." : "Đã thêm hồ sơ nhân viên mới.",
                "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Kiểm tra hồ sơ nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // TƯ DUY: Xác nhận và xóa hồ sơ đang chọn.
    private async Task DeleteSelectedAsync()
    {
        // Bước 1: Kiểm tra chế độ sửa và hỏi xác nhận trước khi gọi service.
        if (!_is_edit_mode || string.IsNullOrWhiteSpace(_txt_code.Text))
            return;

        if (MessageBox.Show(this, $"Xóa nhân viên '{_txt_code.Text}'?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        // Bước 2: Xóa hồ sơ rồi tải lại danh sách.
        try
        {
            await _employee_service.DeleteAsync(_txt_code.Text);
            SwitchToAddMode();
            await LoadDataAsync();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // TƯ DUY: Mở danh sách phòng ban và nhận mục người dùng chọn.
    private async Task PickDepartmentAsync()
    {
        // Bước 1: Tải các phòng ban để hiện trong form tra cứu.
        try
        {
            List<DepartmentDto> departments = await _department_service.GetAllAsync();
            using var lookup = new DepartmentLookupForm(_department_service, departments);
            if (lookup.ShowDialog(this) != DialogResult.OK)
                return;

            DepartmentDto? chosen = DepartmentLookupForm.TakeSelection();
            if (chosen is null)
                return;

            _selected_department_id = chosen.Id;
            _selected_department_code = chosen.Code;
            _txt_dept_display.Text = $"{chosen.Code} - {chosen.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu phòng ban", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // TƯ DUY: Mở danh sách chức vụ và nhận mục người dùng chọn.
    private async Task PickPositionAsync()
    {
        // Bước 1: Tải các chức vụ để hiện trong form tra cứu.
        try
        {
            List<PositionDto> positions = await _position_service.GetAllAsync();
            using var lookup = new PositionLookupForm(_position_service, positions);
            if (lookup.ShowDialog(this) != DialogResult.OK)
                return;

            PositionDto? chosen = PositionLookupForm.TakeSelection();
            if (chosen is null)
                return;

            _selected_position_id = chosen.Id;
            _selected_position_code = chosen.Code;
            _txt_pos_display.Text = $"{chosen.Code} - {chosen.Name}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu chức vụ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // TƯ DUY: Xóa thông tin phòng ban đang chọn.
    private void ClearDepartment()
    {
        // Bước 1: Xóa khóa, mã và nội dung hiển thị cùng lúc.
        _selected_department_id = null;
        _selected_department_code = string.Empty;
        _txt_dept_display.Clear();
    }

    // TƯ DUY: Xóa thông tin chức vụ đang chọn.
    private void ClearPosition()
    {
        // Bước 1: Xóa khóa, mã và nội dung hiển thị cùng lúc.
        _selected_position_id = null;
        _selected_position_code = string.Empty;
        _txt_pos_display.Clear();
    }

    // TƯ DUY: Đọc điều kiện nhập và thêm vào bộ lọc nếu hợp lệ.
    private void AddSearchCondition()
    {
        // Bước 1: Đọc trường, toán tử và giá trị trên form.
        string fieldName = _cmb_adv_field.SelectedValue?.ToString() ?? nameof(EmployeeDto.FullName);
        string fieldLabel = _cmb_adv_field.Text;
        string logic = _cmb_logic.SelectedItem?.ToString() ?? "AND";
        string comparisonOperator = _cmb_adv_op.SelectedItem?.ToString() ?? "LIKE";
        string searchValue = _txt_adv_value.Text.Trim();

        if (string.IsNullOrWhiteSpace(searchValue))
        {
            MessageBox.Show(this, "Vui lòng nhập giá trị cho điều kiện tìm kiếm.", "Tìm kiếm nâng cao",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        EmployeeSearchCondition condition = CreateSearchCondition(fieldName, logic, comparisonOperator, searchValue);

        // Bước 2: Chỉ lưu điều kiện nếu service xác nhận hợp lệ.
        if (!CheckSearchCondition(condition))
        {
            return;
        }

        _advanced_conditions.Add(condition);
        _lst_conditions.Items.Add($"[{logic}] {fieldLabel} {comparisonOperator} \"{searchValue}\"");
        _txt_adv_value.Clear();
    }

    // TƯ DUY: Xóa điều kiện được chọn khỏi bộ lọc.
    private void RemoveSelectedCondition()
    {
        // Bước 1: Đối chiếu vị trí trước khi xóa dữ liệu và mục hiển thị.
        int index = _lst_conditions.SelectedIndex;
        if (index < 0 || index >= _advanced_conditions.Count)
            return;

        _advanced_conditions.RemoveAt(index);
        _lst_conditions.Items.RemoveAt(index);
    }

    // TƯ DUY: Áp dụng bộ lọc hiện tại và hiển thị danh sách khớp.
    private void ApplyAdvancedSearch()
    {
        // Bước 1: Lấy thêm điều kiện đang nhập khi cần rồi gọi service.
        try
        {
            if (_advanced_conditions.Count == 0 && !string.IsNullOrWhiteSpace(_txt_adv_value.Text))
                AddSearchCondition();

            if (_advanced_conditions.Count == 0)
            {
                MessageBox.Show(this, "Hãy thêm ít nhất một điều kiện để lọc nâng cao.", "Tìm kiếm nâng cao",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ArrayList result = _employee_service.SearchAdvanced(_cached_items, _advanced_conditions);
            RenderEmployees(result);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, "Điều kiện tìm kiếm không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // TƯ DUY: Xóa bộ lọc và hiển thị lại danh sách đã tải.
    private void ClearAdvancedSearch()
    {
        // Bước 1: Dọn các điều kiện và ô nhập tìm kiếm.
        _advanced_conditions.Clear();
        _lst_conditions.Items.Clear();
        _txt_adv_value.Clear();
        _txt_quick_search.Clear();
        RenderEmployees(_cached_items);
    }

    // TƯ DUY: Xuất danh sách đang hiển thị ra file người dùng chọn.
    private void ExportExcel()
    {
        // Bước 1: Mở hộp thoại lưu rồi gửi đường dẫn và dữ liệu cho service.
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

    // TƯ DUY: Nhập file Excel do người dùng chọn và báo kết quả.
    private async Task ImportExcelAsync()
    {
        // Bước 1: Mở hộp thoại chọn file trước khi gọi service.
        try
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Excel 97-2003 (*.xls)|*.xls|Tất cả tệp (*.*)|*.*",
                Title = "Chọn tệp Excel .xls danh sách nhân viên để nhập"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            EmployeeImportResultDto result = await _excel_service.ImportFromXlsAsync(dialog.FileName);
            if (result.HasErrors)
            {
                ShowImportErrors(result);
                return;
            }

            // Bước 2: Tải lại danh sách sau khi nhập thành công.
            await LoadDataAsync();
            MessageBox.Show(this, $"Đã nhập thành công {result.ImportedCount} nhân viên từ tệp Excel.",
                "Nhập Excel thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi nhập Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // TƯ DUY: Mở form hợp đồng và tải lại hồ sơ khi form đóng.
    private void OpenContractsMainSub()
    {
        // Bước 1: Chuyển mã nhân viên đang chọn sang form hợp đồng.
        using var contract_form = new ContractForm(_connection_string, _txt_code.Text);
        contract_form.ShowDialog(this);
        _ = LoadDataAsync();
    }

    // TƯ DUY: Nhận danh sách và cập nhật bảng đang hiển thị.
    private void RenderEmployees(ArrayList source)
    {
        // Bước 1: Giữ bản sao cho chức năng xuất rồi tạm dừng vẽ khi nạp lại.
        _displayed_items = new ArrayList(source);
        _employee_list.BeginUpdate();
        try
        {
            _employee_list.Items.Clear();
            // Bước 2: Chuyển từng hồ sơ thành một dòng hiển thị.
            foreach (object? obj in source)
            {
                if (obj is not EmployeeDto employee)
                    continue;

                _employee_list.Items.Add(CreateEmployeeListItem(employee));
            }
        }
        finally
        {
            _employee_list.EndUpdate();
        }
    }

    // TƯ DUY: Thiết lập các trường và toán tử cho tìm kiếm nâng cao.
    private void InitializeSearchDropdowns()
    {
        // Bước 1: Nạp phép ghép, trường dữ liệu và phép so sánh.
        _cmb_logic.Items.AddRange(["AND", "OR", "NOT"]);
        _cmb_logic.SelectedIndex = 0;

        var fields = new List<KeyValuePair<string, string>>
        {
            new(nameof(EmployeeDto.FullName), "Họ và tên"),
            new(nameof(EmployeeDto.EmployeeCode), "Mã nhân viên"),
            new(nameof(EmployeeDto.DepartmentCode), "Mã phòng ban"),
            new(nameof(EmployeeDto.DepartmentName), "Tên phòng ban"),
            new(nameof(EmployeeDto.PositionCode), "Mã chức vụ"),
            new(nameof(EmployeeDto.PositionName), "Tên chức vụ"),
            new(nameof(EmployeeDto.Gender), "Giới tính"),
            new(nameof(EmployeeDto.HireDate), "Ngày vào làm"),
            new(nameof(EmployeeDto.DateOfBirth), "Ngày sinh"),
            new(nameof(EmployeeDto.CurrentBaseSalary), "Lương CB hiện hành"),
            new(nameof(EmployeeDto.Status), "Trạng thái"),
            new(nameof(EmployeeDto.Degree), "Bằng cấp"),
            new(nameof(EmployeeDto.PhoneNumber), "Số điện thoại"),
            new(nameof(EmployeeDto.Email), "Email")
        };
        _cmb_adv_field.DisplayMember = "Value";
        _cmb_adv_field.ValueMember = "Key";
        _cmb_adv_field.DataSource = fields;

        _cmb_adv_op.Items.AddRange(["LIKE", "=", "<>", ">", ">=", "<", "<="]);
        _cmb_adv_op.SelectedIndex = 0;
    }

    // TƯ DUY: Nhận hồ sơ và điền thông tin công việc vào form.
    private void ShowEmploymentDetails(EmployeeDto employee)
    {
        // Bước 1: Hiện phòng ban, chức vụ, ngày vào làm, lương và trạng thái.
        _selected_department_id = employee.DepartmentId;
        _selected_department_code = employee.DepartmentCode;
        _txt_dept_display.Text = string.IsNullOrEmpty(employee.DepartmentCode)
            ? string.Empty
            : $"{employee.DepartmentCode} - {employee.DepartmentName}";

        _selected_position_id = employee.PositionId;
        _selected_position_code = employee.PositionCode;
        _txt_pos_display.Text = string.IsNullOrEmpty(employee.PositionCode)
            ? string.Empty
            : $"{employee.PositionCode} - {employee.PositionName}";

        _dtp_hire.Value = employee.HireDate < _dtp_hire.MinDate ? DateTime.Today : employee.HireDate;
        _txt_salary.Text = employee.CurrentBaseSalary.ToString("0.##", CultureInfo.InvariantCulture);
        _cmb_status.SelectedItem = employee.Status;
        _cmb_degree.Text = employee.Degree ?? string.Empty;
    }

    // TƯ DUY: Đọc ô lương và trả về số đã kiểm tra.
    private decimal ReadSalary()
    {
        // Bước 1: Dùng 0 cho ô trống và thử các định dạng số đang hỗ trợ.
        string salaryText = string.IsNullOrWhiteSpace(_txt_salary.Text) ? "0" : _txt_salary.Text.Trim();
        if (!decimal.TryParse(salaryText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal salary)
            && !decimal.TryParse(salaryText, NumberStyles.Number, CultureInfo.CurrentCulture, out salary))
        {
            throw new ArgumentException("Lương cơ bản hiện hành phải là số hợp lệ.");
        }

        return salary;
    }

    // TƯ DUY: Nhận chế độ lưu và lương, trả về hồ sơ lấy từ form.
    private EmployeeDto ReadEmployeeInput(bool isEditMode, decimal salary)
    {
        // Bước 1: Gắn Id khi sửa và gom các giá trị từ control.
        return new EmployeeDto
        {
            Id = isEditMode ? _selected_id : 0,
            EmployeeCode = _txt_code.Text,
            LastName = _txt_last_name.Text,
            FirstName = _txt_first_name.Text,
            DateOfBirth = _dtp_dob.Value.Date,
            Gender = _cmb_gender.SelectedItem?.ToString() ?? "Nam",
            PhoneNumber = _txt_phone.Text,
            Email = _txt_email.Text,
            DepartmentId = _selected_department_id,
            DepartmentCode = _selected_department_code,
            PositionId = _selected_position_id,
            PositionCode = _selected_position_code,
            HireDate = _dtp_hire.Value.Date,
            CurrentBaseSalary = salary,
            Status = _cmb_status.SelectedItem?.ToString() ?? "Đang làm việc",
            Degree = _cmb_degree.Text
        };
    }

    // TƯ DUY: Nhận điều kiện lọc, trả về true nếu service chấp nhận.
    private bool CheckSearchCondition(EmployeeSearchCondition condition)
    {
        // Bước 1: Kiểm tra cú pháp trên danh sách trống trước khi lọc thật.
        // Kiểm tra thử điều kiện qua BUS ngay khi thêm để báo lỗi kiểu dữ liệu sớm.
        try
        {
            _employee_service.SearchAdvanced(new ArrayList(), new[] { condition });
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, "Kiểm tra điều kiện lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        return true;
    }

    // TƯ DUY: Nhận kết quả nhập và hiển thị tối đa 15 lỗi đầu.
    private void ShowImportErrors(EmployeeImportResultDto result)
    {
        // Bước 1: Lấy lỗi theo đúng thứ tự dịch vụ ghi nhận.
        List<string> firstErrors = new List<string>();
        int visibleErrorCount = Math.Min(15, result.Errors.Count);
        for (int errorIndex = 0; errorIndex < visibleErrorCount; errorIndex++)
        {
            firstErrors.Add(result.Errors[errorIndex]);
        }
        string preview = string.Join(Environment.NewLine, firstErrors);
        if (result.Errors.Count > 15)
            preview += $"{Environment.NewLine}... và {result.Errors.Count - 15} lỗi khác.";

        MessageBox.Show(this,
            $"Không thể nhập dữ liệu vì phát hiện {result.Errors.Count} lỗi:\n\n{preview}",
            "Lỗi dữ liệu nhập Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    // TƯ DUY: Nhận hồ sơ, trả về một dòng dùng trong danh sách.
    private static ListViewItem CreateEmployeeListItem(EmployeeDto employee)
    {
        // Bước 1: Đồng bộ họ tên rồi định dạng nội dung cho từng cột.
        employee.SynchronizeNameFields();
        return new ListViewItem(new string[]
        {
            employee.EmployeeCode,
            employee.LastName,
            employee.FirstName,
            employee.DateOfBirth.ToString("dd/MM/yyyy"),
            employee.Gender,
            employee.PhoneNumber,
            employee.Email ?? string.Empty,
            string.IsNullOrEmpty(employee.DepartmentCode) ? string.Empty : $"{employee.DepartmentCode} - {employee.DepartmentName}",
            string.IsNullOrEmpty(employee.PositionCode) ? string.Empty : $"{employee.PositionCode} - {employee.PositionName}",
            employee.HireDate.ToString("dd/MM/yyyy"),
            employee.CurrentBaseSalary.ToString("N0"),
            employee.Status,
            employee.Degree ?? string.Empty
        })
        {
            Tag = employee
        };
    }

    // TƯ DUY: Nối các control tìm nhanh và lọc nâng cao với hàm xử lý.
    private void WireSearchEvents()
    {
        // Bước 1: Tìm lại theo từ khóa hoặc cập nhật điều kiện khi người dùng thao tác.
        _txt_quick_search.TextChanged += (_, _) =>
        {
            ArrayList filtered = _employee_service.Search(_cached_items, _txt_quick_search.Text);
            RenderEmployees(filtered);
        };

        _btn_add_cond.Click += (_, _) => AddSearchCondition();
        _btn_remove_cond.Click += (_, _) => RemoveSelectedCondition();
        _btn_apply_adv.Click += (_, _) => ApplyAdvancedSearch();
        _btn_clear_adv.Click += (_, _) => ClearAdvancedSearch();
    }

    // TƯ DUY: Nhận trường và phép lọc đã nhập, trả về điều kiện gửi cho service.
    private static EmployeeSearchCondition CreateSearchCondition(string fieldName, string logic,
        string comparisonOperator, string searchValue)
    {
        // Bước 1: Giữ từng giá trị từ form để service kiểm tra và áp dụng.
        return new EmployeeSearchCondition
        {
            LogicalOperator = logic,
            FieldName = fieldName,
            ComparisonOperator = comparisonOperator,
            Value = searchValue
        };
    }
}
