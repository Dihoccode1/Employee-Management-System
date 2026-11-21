using BUS.HumanResources.Employees;
using BUS.SalaryInformation;
using DTO.ProjectManagement;
using DTO.SalaryInformation.EmployeeRewards;

namespace GUI.Forms.SalaryInformation.EmployeeRewards;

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

    public EmployeeRewardForm(SalaryInformationService service, EmployeeService employee_service)
        : base("Khen thưởng nhân viên", "Số tiền thưởng",
            item => $"{item.EmployeeName} {item.RuleName} {item.ProjectName} {item.PaymentStatus}", item => item.RewardAmount)
    {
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

    protected override async Task LoadRecordsAsync()
    {
        var rules = await _service.GetRewardRulesAsync();
        BindChoices(_rule, rules.Select(item => new LookupDto { Id = item.Id, Name = item.Name }).ToList());
        BindOptionalProjects(_project, await _service.GetProjectsAsync());
        SetRecords(await _service.GetRewardsAsync());
    }

    protected override void FillInputs()
    {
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

    protected override void ClearInputs()
    {
        _employee_id = 0;
        _employee_name.Clear();
        _rule.SelectedIndex = -1;
        _project.SelectedValue = 0;
        _amount.Value = 0;
        SetDate(_start_date, DateTime.Today);
        _reason.Clear();
        _payment_status.Text = "Chờ chi trả";
    }

    protected override Task<int> SaveRecordAsync()
    {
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

    protected override Task DeleteRecordAsync() => _service.DeleteRewardAsync(SelectedId);
}
