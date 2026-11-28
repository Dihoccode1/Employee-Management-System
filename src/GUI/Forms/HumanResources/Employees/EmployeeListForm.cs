using BUS.HumanResources.Employees;
using DTO.HumanResources.Employees;

namespace GUI.Forms.HumanResources.Employees;

// Hiển thị danh sách từ EmployeeService.cs khi MainForm.cs mở màn hình nhân viên.
internal sealed class EmployeeListForm : Form
{
    private readonly EmployeeService _employeeService;
    private readonly Button _load_button = new() { Text = "Tải danh sách nhân viên", Dock = DockStyle.Top, Height = 44 };
    private readonly DataGridView _employees_grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
    };

    // TƯ DUY: Nhận dịch vụ nhân viên và chuẩn bị cửa sổ đọc danh sách.
    public EmployeeListForm(EmployeeService employee_service)
    {
        // Bước 1: Lưu dịch vụ và cấu hình cửa sổ.
        _employeeService = employee_service;
        Text = "Danh sách nhân viên";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1180, 620);

        // Bước 2: Gắn các cột và đăng ký tải lúc mở hoặc bấm nút.
        InitializeColumns();
        Controls.Add(_employees_grid);
        Controls.Add(_load_button);
        _load_button.Click += async (_, _) => await LoadEmployeesAsync();
        Shown += async (_, _) => await LoadEmployeesAsync();
    }

    // TƯ DUY: Cấu hình các cột hiển thị theo thứ tự của bảng.
    private void InitializeColumns()
    {
        // Bước 1: Gắn tên thuộc tính và định dạng hiển thị theo từng cột.
        AddColumn(nameof(EmployeeDto.Id), "ID");
        AddColumn(nameof(EmployeeDto.EmployeeCode), "Mã NV");
        AddColumn(nameof(EmployeeDto.FullName), "Họ và tên");
        AddColumn(nameof(EmployeeDto.DateOfBirth), "Ngày sinh", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeDto.Gender), "Giới tính");
        AddColumn(nameof(EmployeeDto.PhoneNumber), "Điện thoại");
        AddColumn(nameof(EmployeeDto.Email), "Email");
        AddColumn(nameof(EmployeeDto.DepartmentName), "Phòng ban");
        AddColumn(nameof(EmployeeDto.PositionName), "Chức vụ");
        AddColumn(nameof(EmployeeDto.HireDate), "Ngày vào làm", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeDto.CurrentBaseSalary), "Lương CB", "N0");
        AddColumn(nameof(EmployeeDto.Status), "Trạng thái");
        AddColumn(nameof(EmployeeDto.Degree), "Bằng cấp");
    }

    // TƯ DUY: Nhận tên thuộc tính, tiêu đề và định dạng để thêm một cột.
    private void AddColumn(string propertyName, string headerText, string? format = null)
    {
        // Bước 1: Gắn cột với đúng thuộc tính trên EmployeeDto.
        DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
        {
            DataPropertyName = propertyName,
            HeaderText = headerText
        };
        // Bước 2: Chỉ đổi định dạng mặc định khi có định dạng riêng.
        if (format != null)
        {
            column.DefaultCellStyle.Format = format;
        }
        _employees_grid.Columns.Add(column);
    }

    // TƯ DUY: Tải dữ liệu từ service rồi gắn vào bảng nếu cửa sổ vẫn mở.
    private async Task LoadEmployeesAsync()
    {
        // Bước 1: Tạm khóa nút tải trong lúc lấy dữ liệu.
        _load_button.Enabled = false;
        try
        {
            // Bước 2: Chỉ cập nhật bảng nếu form còn tồn tại.
            List<EmployeeDto> employees = await _employeeService.GetAllAsync();
            if (!IsDisposed)
                _employees_grid.DataSource = employees;
        }
        catch (Exception) when (IsDisposed)
        {
            // Form đã đóng nên không còn nơi hiển thị lỗi.
        }
        catch (Exception)
        {
            MessageBox.Show(this, "Không thể tải dữ liệu. Kiểm tra kết nối và script SQL Server.",
                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            // Bước 3: Mở lại nút tải nếu form vẫn còn dùng được.
            if (!IsDisposed)
                _load_button.Enabled = true;
        }
    }
}
