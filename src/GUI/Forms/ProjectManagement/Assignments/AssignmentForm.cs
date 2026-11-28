using System.Collections;
using BUS.HumanResources.Employees;
using BUS.ProjectManagement;
using DTO.HumanResources.Employees;
using DTO.ProjectManagement;
using BUS.ProjectManagement.Assignments;
using DTO.ProjectManagement.Assignments;
using BUS.ProjectManagement.Tasks;
using GUI.Forms.Lookups;

namespace GUI.Forms.ProjectManagement.Assignments;

// Hiển thị và nhận thao tác phân công qua AssignmentService.cs.
public sealed class AssignmentForm : ManagementFormBase
{
    private readonly AssignmentService _service;
    private readonly ProjectTaskService _tasks;
    private readonly ProjectLookupService _lookups;
    private readonly EmployeeService? _employee_service;
    private ArrayList _items = new();

    private readonly ComboBox _taskIdBox = ChoiceBox();
    private readonly ComboBox _employeeIdBox = ChoiceBox();
    private readonly DateTimePicker _assignedDateBox = DateBox(false);
    private readonly DateTimePicker _startDateBox = DateBox(false);
    private readonly DateTimePicker _deadlineBox = DateBox(false);
    private readonly DateTimePicker _completedDateBox = DateBox(true);
    private readonly NumericUpDown _completionPercentageBox = NumberBox(100);
    private readonly NumericUpDown _contributionScoreBox = NumberBox(100);
    private readonly TextBox _statusBox = new() { MaxLength = 50 };
    private readonly TextBox _notesBox = new() { MaxLength = 2000 };

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình phân công.
    public AssignmentForm(
        AssignmentService service,
        ProjectTaskService tasks,
        ProjectLookupService lookups,
        EmployeeService? employee_service = null)
        : base("Quản lý phân công")
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị phân công trước khi nhận thao tác.
        _service = service;
        _tasks = tasks;
        _lookups = lookups;
        _employee_service = employee_service;

        AddField("Công việc", _taskIdBox);
        if (_employee_service is not null)
            AddFieldWithLookup("Nhân viên", _employeeIdBox, (_, _) => _ = LookupEmployeeAsync());
        else
            AddField("Nhân viên", _employeeIdBox);
        AddField("Ngày phân công", _assignedDateBox);
        AddField("Ngày bắt đầu", _startDateBox);
        AddField("Hạn hoàn thành", _deadlineBox);
        AddField("Ngày hoàn thành", _completedDateBox);
        AddField("Tiến độ (%)", _completionPercentageBox);
        AddField("Điểm đóng góp (0-100)", _contributionScoreBox);
        AddField("Trạng thái", _statusBox);
        AddField("Ghi chú", _notesBox);

        InitializeColumns();
    }

    // TƯ DUY: Mở hộp thoại tra cứu và cập nhật vùng nhập nếu người dùng chọn.
    private async Task LookupEmployeeAsync()
    {
        // Bước 1: Tải danh sách cần chọn trước khi mở hộp thoại.
        if (_employee_service is null)
            return;

        try
        {
            List<EmployeeDto> employees = await _employee_service.GetAllAsync();
            using var dialog = new EmployeeLookupForm(_employee_service, employees);
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            EmployeeDto? selected = EmployeeLookupForm.TakeSelection();
            if (selected is not null)
                _employeeIdBox.SelectedValue = selected.Id;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình phân công.
    protected override async Task LoadRecordsAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        var tasks = await _tasks.GetAllAsync();
        BindChoices(_taskIdBox, tasks.Select(item => new LookupDto
        {
            Id = item.Id, Name = $"#{item.Id} - {item.Name} ({item.ProjectName})"
        }).ToList());
        BindChoices(_employeeIdBox, await _lookups.GetEmployeesAsync());
        _items = new ArrayList(await _service.GetAllAsync());
    }

    // TƯ DUY: Cập nhật bộ lọc hoặc hiển thị danh sách theo bộ lọc hiện tại.
    protected override void ApplySearch()
    {
        // Bước 1: Đọc điều kiện nhập trên form rồi áp dụng theo quy tắc của service.
        Grid.DataSource = _service.Search(_items, SearchBox.Text);
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    protected override void FillInputs()
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        if (Grid.CurrentRow?.DataBoundItem is not AssignmentDto item) return;
        SelectedId = item.Id;
        _taskIdBox.SelectedValue = item.TaskId;
        _employeeIdBox.SelectedValue = item.EmployeeId;
        SetDate(_assignedDateBox, item.AssignedDate);
        SetDate(_startDateBox, item.StartDate);
        SetDate(_deadlineBox, item.Deadline);
        SetDate(_completedDateBox, item.CompletedDate);
        _completionPercentageBox.Value = item.CompletionPercentage;
        _contributionScoreBox.Value = item.ContributionScore;
        _statusBox.Text = item.Status;
        _notesBox.Text = item.Notes;
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    protected override void ClearInputs()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        _taskIdBox.SelectedIndex = -1;
        _employeeIdBox.SelectedIndex = -1;
        SetDate(_assignedDateBox, DateTime.Today);
        SetDate(_startDateBox, DateTime.Today);
        SetDate(_deadlineBox, DateTime.Today);
        SetDate(_completedDateBox, null);
        _completionPercentageBox.Value = 0;
        _contributionScoreBox.Value = 0;
        _statusBox.Text = "Chưa bắt đầu";
        _notesBox.Text = "";
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected override Task<int> SaveRecordAsync()
    {
        // GUI đọc ô nhập; BUS chịu trách nhiệm kiểm tra trước khi lưu.
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        var item = new AssignmentDto
        {
            Id = SelectedId,
            TaskId = ChoiceId(_taskIdBox),
            EmployeeId = ChoiceId(_employeeIdBox),
            AssignedDate = _assignedDateBox.Value.Date,
            StartDate = _startDateBox.Value.Date,
            Deadline = _deadlineBox.Value.Date,
            CompletedDate = OptionalDate(_completedDateBox),
            CompletionPercentage = _completionPercentageBox.Value,
            ContributionScore = _contributionScoreBox.Value,
            Status = _statusBox.Text,
            Notes = _notesBox.Text,
        };
        return _service.SaveAsync(item);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa phân công.
    protected override Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _service.DeleteAsync(SelectedId);
    }

    // TƯ DUY: Thiết lập các cột hiển thị phân công.
    private void InitializeColumns()
    {
        // Bước 1: Đặt tiêu đề, trường dữ liệu và định dạng theo thứ tự ban đầu.
        AddColumn(nameof(AssignmentDto.Id), "Mã", null);
        AddColumn(nameof(AssignmentDto.TaskName), "Công việc", null);
        AddColumn(nameof(AssignmentDto.EmployeeCode), "Mã NV", null);
        AddColumn(nameof(AssignmentDto.EmployeeName), "Nhân viên", null);
        AddColumn(nameof(AssignmentDto.ProjectName), "Dự án", null);
        AddColumn(nameof(AssignmentDto.CompletionPercentage), "Tiến độ (%)", "N2");
        AddColumn(nameof(AssignmentDto.ContributionScore), "Điểm đóng góp", "N2");
        AddColumn(nameof(AssignmentDto.Status), "Trạng thái", null);
        AddColumn(nameof(AssignmentDto.AssignedDate), "Ngày phân công", "dd/MM/yyyy");
        AddColumn(nameof(AssignmentDto.StartDate), "Ngày bắt đầu", "dd/MM/yyyy");
        AddColumn(nameof(AssignmentDto.Deadline), "Hạn hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(AssignmentDto.CompletedDate), "Ngày hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(AssignmentDto.Notes), "Ghi chú", null);
    }
}
