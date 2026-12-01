using BUS;
using DAO;

namespace GUI;

internal sealed class SeniorityAllowanceRuleForm : SalaryFormBase<SeniorityAllowanceRule>
{
    private readonly SeniorityAllowanceRuleService _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);

    public SeniorityAllowanceRuleForm(SeniorityAllowanceRuleService service)
        : base("Quy định phụ cấp thâm niên", "Mức phụ cấp", item => $"{item.Id} {item.Name} {item.Description} {item.EligibilityConditions}", item => item.AllowanceAmount)
    {
        _service = service;
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức phụ cấp", _amount);

        AddColumn(nameof(SeniorityAllowanceRule.Id), "Mã");
        AddColumn(nameof(SeniorityAllowanceRule.Name), "Tên");
        AddColumn(nameof(SeniorityAllowanceRule.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(SeniorityAllowanceRule.AllowanceAmount), "Mức phụ cấp", "N2");
        AddColumn(nameof(SeniorityAllowanceRule.EligibilityConditions), "Điều kiện");
        AddColumn(nameof(SeniorityAllowanceRule.Description), "Mô tả");
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.GetNextIdPreviewAsync();

    protected override async Task LoadRecordsAsync() => SetRecords(await _service.GetAllAsync());

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not SeniorityAllowanceRule item)
            return;

        _selected_id = item.Id;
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

    protected override Task<string> SaveRecordAsync() => _service.SaveAsync(new SeniorityAllowanceRule
    {
        Id = _selected_id,
        Name = _name.Text,
        Description = _description.Text,
        MinimumWorkDays = _minimum_days.Value,
        EligibilityConditions = _conditions.Text,
        AllowanceAmount = _amount.Value
    });

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(_selected_id);
}
