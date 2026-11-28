using BUS.HumanResources.Employees;
using BUS.SalaryInformation;
using DTO.ProjectManagement;
using DTO.SalaryInformation.EmployeeRewards;

namespace GUI.Forms.SalaryInformation.EmployeeRewards;

// Hiển thị và nhận thao tác khoản thưởng nhân viên qua SalaryInformationService.cs.
internal sealed class EmployeeRewardForm : SalaryFormBase<EmployeeRewardDto>
{
    private readonly SalaryInformationService _service;
    private readonly TextBox _employee_name = OutputBox();
    private readonly ComboBox _rule = ChoiceBox();
    private readonly ComboBox _project = ChoiceBox();
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _start_date = DateBox();
    private readonly TextBox _reason = TextBoxFor(500);
    private readonly TextBox _payment_status = TextBoxFor(50);
    private int _employee_id;

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình khoản thưởng nhân viên.
    public EmployeeRewardForm(SalaryInformationService service, EmployeeService employee_service)
        : base("Khen thưởng nhân viên", "Số tiền thưởng",
            item => $"{item.EmployeeName} {item.RuleName} {item.ProjectName} {item.PaymentStatus}", item => item.RewardAmount)
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị khoản thưởng nhân viên trước khi nhận thao tác.
        _service = service;
        AddField("Nhân viên", EmployeeField(employee_service, _employee_name, id => _employee_id = id));
        AddField("Quy định thưởng", _rule);
        AddField("Dự án", _project);
        AddField("Số tiền thưởng", _amount);
        AddField("Ngày thưởng", _start_date);
        AddField("Lý do", _reason);
        AddField("Trạng thái chi trả", _payment_status);

        AddColumn(nameof(EmployeeRewardDto.Id), "Mã");
        AddColumn(nameof(EmployeeRewardDto.EmployeeName), "Nhân viên");
        AddColumn(nameof(EmployeeRewardDto.RuleName), "Quy định");
        AddColumn(nameof(EmployeeRewardDto.ProjectName), "Dự án");
        AddColumn(nameof(EmployeeRewardDto.RewardAmount), "Số tiền thưởng", "N2");
        AddColumn(nameof(EmployeeRewardDto.RewardDate), "Ngày thưởng", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeRewardDto.PaymentStatus), "Trạng thái");
        AddColumn(nameof(EmployeeRewardDto.Reason), "Lý do");
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình khoản thưởng nhân viên.
    protected override async Task LoadRecordsAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        var rules = await _service.GetRewardRulesAsync();
        BindChoices(_rule, rules.Select(item => new LookupDto { Id = item.Id, Name = item.Name }).ToList());
        BindOptionalProjects(_project, await _service.GetProjectsAsync());
        SetRecords(await _service.GetRewardsAsync());
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    protected override void FillInputs()
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        if (Grid.CurrentRow?.DataBoundItem is not EmployeeRewardDto item)
            return;

        SelectedId = item.Id;
        _employee_id = item.EmployeeId;
        _employee_name.Text = item.EmployeeName;
        _rule.SelectedValue = item.RewardRuleId;
        _project.SelectedValue = item.ProjectId ?? 0;
        _amount.Value = item.RewardAmount;
        SetDate(_start_date, item.RewardDate);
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
        _reason.Clear();
        _payment_status.Text = "Chờ chi trả";
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected override Task<int> SaveRecordAsync()
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        int project_id = ChoiceId(_project);
        return _service.SaveRewardAsync(new EmployeeRewardDto
        {
            Id = SelectedId,
            EmployeeId = _employee_id,
            RewardRuleId = ChoiceId(_rule),
            ProjectId = project_id == 0 ? null : project_id,
            RewardAmount = _amount.Value,
            RewardDate = _start_date.Value.Date,
            Reason = _reason.Text,
            PaymentStatus = _payment_status.Text
        });
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa khoản thưởng nhân viên.
    protected override Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _service.DeleteRewardAsync(SelectedId);
    }
}
