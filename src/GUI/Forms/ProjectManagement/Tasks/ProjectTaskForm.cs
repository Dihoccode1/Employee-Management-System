using System.Collections;
using BUS.ProjectManagement;
using DTO.ProjectManagement;
using BUS.ProjectManagement.Tasks;
using DTO.ProjectManagement.Tasks;
using BUS.ProjectManagement.ProjectDetails;

namespace GUI.Forms.ProjectManagement.Tasks;

// Hiển thị và nhận thao tác công việc dự án qua ProjectTaskService.cs.
public sealed class ProjectTaskForm : ManagementFormBase
{
    private readonly ProjectTaskService _service;
    private readonly ProjectDetailService _details;
    private ArrayList _items = new();

    private readonly ComboBox _projectDetailIdBox = ChoiceBox();
    private readonly TextBox _nameBox = new() { MaxLength = 200 };
    private readonly TextBox _descriptionBox = new() { MaxLength = 2000 };
    private readonly TextBox _typeBox = new() { MaxLength = 100 };
    private readonly TextBox _priorityBox = new() { MaxLength = 50 };
    private readonly DateTimePicker _startDateBox = DateBox(false);
    private readonly DateTimePicker _deadlineBox = DateBox(false);
    private readonly DateTimePicker _completedDateBox = DateBox(true);
    private readonly NumericUpDown _estimatedHoursBox = NumberBox(99999999.99m);
    private readonly NumericUpDown _completionPercentageBox = NumberBox(100);
    private readonly TextBox _statusBox = new() { MaxLength = 50 };
    private readonly TextBox _notesBox = new() { MaxLength = 2000 };

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình công việc dự án.
    public ProjectTaskForm(ProjectTaskService service, ProjectDetailService details)
        : base("Quản lý công việc")
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị công việc dự án trước khi nhận thao tác.
        _service = service;
        _details = details;

        AddField("Chi tiết dự án", _projectDetailIdBox);
        AddField("Tên", _nameBox);
        AddField("Mô tả", _descriptionBox);
        AddField("Loại công việc", _typeBox);
        AddField("Mức độ ưu tiên", _priorityBox);
        AddField("Ngày bắt đầu", _startDateBox);
        AddField("Hạn hoàn thành", _deadlineBox);
        AddField("Ngày hoàn thành", _completedDateBox);
        AddField("Số giờ dự kiến", _estimatedHoursBox);
        AddField("Tiến độ (%)", _completionPercentageBox);
        AddField("Trạng thái", _statusBox);
        AddField("Ghi chú", _notesBox);

        InitializeColumns();
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình công việc dự án.
    protected override async Task LoadRecordsAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        var details = await _details.GetAllAsync();
        BindChoices(_projectDetailIdBox, details.Select(item => new LookupDto
        {
            Id = item.Id, Name = $"Chi tiết #{item.Id} - {item.ProjectName}"
        }).ToList());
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
        if (Grid.CurrentRow?.DataBoundItem is not ProjectTaskDto item) return;
        SelectedId = item.Id;
        _projectDetailIdBox.SelectedValue = item.ProjectDetailId;
        _nameBox.Text = item.Name;
        _descriptionBox.Text = item.Description;
        _typeBox.Text = item.Type;
        _priorityBox.Text = item.Priority;
        SetDate(_startDateBox, item.StartDate);
        SetDate(_deadlineBox, item.Deadline);
        SetDate(_completedDateBox, item.CompletedDate);
        _estimatedHoursBox.Value = item.EstimatedHours;
        _completionPercentageBox.Value = item.CompletionPercentage;
        _statusBox.Text = item.Status;
        _notesBox.Text = item.Notes;
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    protected override void ClearInputs()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        _projectDetailIdBox.SelectedIndex = -1;
        _nameBox.Text = "";
        _descriptionBox.Text = "";
        _typeBox.Text = "";
        _priorityBox.Text = "";
        SetDate(_startDateBox, DateTime.Today);
        SetDate(_deadlineBox, DateTime.Today);
        SetDate(_completedDateBox, null);
        _estimatedHoursBox.Value = 0;
        _completionPercentageBox.Value = 0;
        _statusBox.Text = "Chưa bắt đầu";
        _notesBox.Text = "";
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected override Task<int> SaveRecordAsync()
    {
        // GUI đọc ô nhập; BUS chịu trách nhiệm kiểm tra trước khi lưu.
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        var item = new ProjectTaskDto
        {
            Id = SelectedId,
            ProjectDetailId = ChoiceId(_projectDetailIdBox),
            Name = _nameBox.Text,
            Description = _descriptionBox.Text,
            Type = _typeBox.Text,
            Priority = _priorityBox.Text,
            StartDate = _startDateBox.Value.Date,
            Deadline = _deadlineBox.Value.Date,
            CompletedDate = OptionalDate(_completedDateBox),
            EstimatedHours = _estimatedHoursBox.Value,
            CompletionPercentage = _completionPercentageBox.Value,
            Status = _statusBox.Text,
            Notes = _notesBox.Text,
        };
        return _service.SaveAsync(item);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa công việc dự án.
    protected override Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _service.DeleteAsync(SelectedId);
    }

    // TƯ DUY: Thiết lập các cột hiển thị công việc dự án.
    private void InitializeColumns()
    {
        // Bước 1: Đặt tiêu đề, trường dữ liệu và định dạng theo thứ tự ban đầu.
        AddColumn(nameof(ProjectTaskDto.Id), "Mã", null);
        AddColumn(nameof(ProjectTaskDto.Name), "Tên", null);
        AddColumn(nameof(ProjectTaskDto.ProjectName), "Dự án", null);
        AddColumn(nameof(ProjectTaskDto.ProjectDetailId), "Chi tiết dự án", null);
        AddColumn(nameof(ProjectTaskDto.Status), "Trạng thái", null);
        AddColumn(nameof(ProjectTaskDto.CompletionPercentage), "Tiến độ (%)", "N2");
        AddColumn(nameof(ProjectTaskDto.Priority), "Mức độ ưu tiên", null);
        AddColumn(nameof(ProjectTaskDto.StartDate), "Ngày bắt đầu", "dd/MM/yyyy");
        AddColumn(nameof(ProjectTaskDto.Deadline), "Hạn hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(ProjectTaskDto.CompletedDate), "Ngày hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(ProjectTaskDto.EstimatedHours), "Số giờ dự kiến", "N2");
        AddColumn(nameof(ProjectTaskDto.Type), "Loại công việc", null);
        AddColumn(nameof(ProjectTaskDto.Description), "Mô tả", null);
        AddColumn(nameof(ProjectTaskDto.Notes), "Ghi chú", null);
    }
}
