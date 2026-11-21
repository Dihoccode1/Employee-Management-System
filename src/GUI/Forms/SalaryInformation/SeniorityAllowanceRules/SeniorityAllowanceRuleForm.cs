using BUS.SalaryInformation;
using DTO.SalaryInformation.SeniorityAllowanceRules;

namespace GUI.Forms.SalaryInformation.SeniorityAllowanceRules;

internal sealed class SeniorityAllowanceRuleForm : SalaryFormBase<SeniorityAllowanceRuleDto>
{
    private readonly SalaryInformationService _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);

    public SeniorityAllowanceRuleForm(SalaryInformationService service)
        : base("Quy định phụ cấp thâm niên", "Mức phụ cấp", item => $"{item.Name} {item.Description} {item.EligibilityConditions}", item => item.AllowanceAmount)
    {
        _service = service;
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức phụ cấp", _amount);

        AddColumn(nameof(SeniorityAllowanceRuleDto.Id), "Mã");
        AddColumn(nameof(SeniorityAllowanceRuleDto.Name), "Tên");
        AddColumn(nameof(SeniorityAllowanceRuleDto.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(SeniorityAllowanceRuleDto.AllowanceAmount), "Mức phụ cấp", "N2");
        AddColumn(nameof(SeniorityAllowanceRuleDto.EligibilityConditions), "Điều kiện");
        AddColumn(nameof(SeniorityAllowanceRuleDto.Description), "Mô tả");
    }

    protected override async Task LoadRecordsAsync() => SetRecords(await _service.GetAllowanceRulesAsync());

    protected override void FillInputs()
    {
        if (Grid.CurrentRow?.DataBoundItem is not SeniorityAllowanceRuleDto item)
            return;

        SelectedId = item.Id;
        _name.Text = item.Name;
        _description.Text = item.Description;
        _minimum_days.Value = item.MinimumWorkDays;
        _conditions.Text = item.EligibilityConditions;
        _amount.Value = item.AllowanceAmount;
    }

    protected override void ClearInputs()
    {
        _name.Clear();
        _description.Clear();
        _minimum_days.Value = 0;
        _conditions.Clear();
        _amount.Value = 0;
    }

    protected override Task<int> SaveRecordAsync() => _service.SaveAllowanceRuleAsync(new SeniorityAllowanceRuleDto
    {
        Id = SelectedId,
        Name = _name.Text,
        Description = _description.Text,
        MinimumWorkDays = _minimum_days.Value,
        EligibilityConditions = _conditions.Text,
        AllowanceAmount = _amount.Value
    });

    protected override Task DeleteRecordAsync() => _service.DeleteAllowanceRuleAsync(SelectedId);
}
