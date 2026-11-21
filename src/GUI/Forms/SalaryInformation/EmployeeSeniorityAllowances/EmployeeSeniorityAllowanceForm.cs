using BUS.HumanResources.Employees;
using BUS.SalaryInformation;
using DTO.ProjectManagement;
using DTO.SalaryInformation.EmployeeSeniorityAllowances;

namespace GUI.Forms.SalaryInformation.EmployeeSeniorityAllowances;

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

    public EmployeeSeniorityAllowanceForm(SalaryInformationService service, EmployeeService employee_service)
        : base("Phụ cấp thâm niên nhân viên", "Số tiền phụ cấp",
            item => $"{item.EmployeeName} {item.RuleName} {item.ProjectName} {item.PaymentStatus}", item => item.AllowanceAmount)
    {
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

    protected override async Task LoadRecordsAsync()
    {
        var rules = await _service.GetAllowanceRulesAsync();
        BindChoices(_rule, rules.Select(item => new LookupDto { Id = item.Id, Name = item.Name }).ToList());
        BindOptionalProjects(_project, await _service.GetProjectsAsync());
        SetRecords(await _service.GetAllowancesAsync());
    }

    protected override void FillInputs()
    {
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

    protected override void ClearInputs()
    {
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

    protected override Task<int> SaveRecordAsync()
    {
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

    protected override Task DeleteRecordAsync() => _service.DeleteAllowanceAsync(SelectedId);
}
