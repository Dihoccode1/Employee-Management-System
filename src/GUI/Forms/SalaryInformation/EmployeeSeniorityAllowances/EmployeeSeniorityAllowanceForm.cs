using BUS.HumanResources.Employees;
using BUS.SalaryInformation;
using DTO.ProjectManagement;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;

namespace GUI.Forms.SalaryInformation.EmployeeSeniorityAllowances;

// Hiển thị và nhận thao tác phụ cấp thâm niên của nhân viên qua SalaryInformationService.cs.
internal sealed class EmployeeSeniorityAllowanceForm : SalaryFormBase<EmployeeSeniorityAllowanceDto>
{
    private readonly SalaryInformationService _service;
    private readonly TextBox _employee_name = OutputBox();
    private readonly ComboBox _rule = ChoiceBox();
    private readonly ComboBox _project = ChoiceBox();
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _start_date = DateBox();
    private readonly DateTimePicker _end_date = DateBox(true);
    private readonly TextBox _reason = TextBoxFor(500);
    private readonly TextBox _payment_status = TextBoxFor(50);
    private int _employee_id;

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình phụ cấp thâm niên của nhân viên.
    public EmployeeSeniorityAllowanceForm(SalaryInformationService service, EmployeeService employee_service)
        : base("Phụ cấp thâm niên nhân viên", "Số tiền phụ cấp",
            item => $"{item.EmployeeName} {item.RuleName} {item.ProjectName} {item.PaymentStatus}", item => item.AllowanceAmount)
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị phụ cấp thâm niên của nhân viên trước khi nhận thao tác.
        _service = service;
        AddField("Nhân viên", EmployeeField(employee_service, _employee_name, id => _employee_id = id));
        AddField("Quy định phụ cấp", _rule);
        AddField("Dự án", _project);
        AddField("Số tiền phụ cấp", _amount);
        AddField("Ngày bắt đầu", _start_date);
        AddField("Ngày kết thúc", _end_date);
        AddField("Lý do", _reason);
        AddField("Trạng thái chi trả", _payment_status);

        AddColumn(nameof(EmployeeSeniorityAllowanceDto.Id), "Mã");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.EmployeeName), "Nhân viên");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.RuleName), "Quy định");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.ProjectName), "Dự án");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.AllowanceAmount), "Số tiền phụ cấp", "N2");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.StartDate), "Ngày bắt đầu", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.EndDate), "Ngày kết thúc", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.PaymentStatus), "Trạng thái");
        AddColumn(nameof(EmployeeSeniorityAllowanceDto.Reason), "Lý do");
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình phụ cấp thâm niên của nhân viên.
    protected override async Task LoadRecordsAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        var rules = await _service.GetAllowanceRulesAsync();
        BindChoices(_rule, rules.Select(item => new LookupDto { Id = item.Id, Name = item.Name }).ToList());
        BindOptionalProjects(_project, await _service.GetProjectsAsync());
        SetRecords(await _service.GetAllowancesAsync());
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    protected override void FillInputs()
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        if (Grid.CurrentRow?.DataBoundItem is not EmployeeSeniorityAllowanceDto item)
            return;

        SelectedId = item.Id;
        _employee_id = item.EmployeeId;
        _employee_name.Text = item.EmployeeName;
        _rule.SelectedValue = item.AllowanceRuleId;
        _project.SelectedValue = item.ProjectId ?? 0;
        _amount.Value = item.AllowanceAmount;
        SetDate(_start_date, item.StartDate);
        SetDate(_end_date, item.EndDate);
        _reason.Text = item.Reason;
        _payment_status.Text = item.PaymentStatus;
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    protected override void ClearInputs()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        _employee_id = 0;
        _employee_name.Clear();
        _rule.SelectedIndex = -1;
        _project.SelectedValue = 0;
        _amount.Value = 0;
        SetDate(_start_date, DateTime.Today);
        SetDate(_end_date, null);
        _reason.Clear();
        _payment_status.Text = "Chờ chi trả";
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected override Task<int> SaveRecordAsync()
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        int project_id = ChoiceId(_project);
        return _service.SaveAllowanceAsync(new EmployeeSeniorityAllowanceDto
        {
            Id = SelectedId,
            EmployeeId = _employee_id,
            AllowanceRuleId = ChoiceId(_rule),
            ProjectId = project_id == 0 ? null : project_id,
            AllowanceAmount = _amount.Value,
            StartDate = _start_date.Value.Date,
            EndDate = OptionalDate(_end_date),
            Reason = _reason.Text,
            PaymentStatus = _payment_status.Text
        });
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa phụ cấp thâm niên của nhân viên.
    protected override Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _service.DeleteAllowanceAsync(SelectedId);
    }
}
