using BUS;
using DAO;

namespace GUI;

internal sealed class SeniorityAllowanceRuleForm : SalaryFormBase<SeniorityAllowanceRule>
{
    private readonly SeniorityAllowanceRuleBUS _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly TextBox _tenure_months = new() { PlaceholderText = "Số tháng, bỏ trống nếu không xét thâm niên" };
    private readonly CheckBox _project_rule = new() { Text = "Áp dụng cho dự án" };

    public SeniorityAllowanceRuleForm(SeniorityAllowanceRuleBUS service)
        : base("Quy định phụ cấp")
    {
        _service = service;
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức phụ cấp", _amount);
        AddField("Thâm niên tối thiểu", _tenure_months);
        AddField("Loại phụ cấp", _project_rule);

        AddColumn(nameof(SeniorityAllowanceRule.Id), "Mã");
        AddColumn(nameof(SeniorityAllowanceRule.Name), "Tên");
        AddColumn(nameof(SeniorityAllowanceRule.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(SeniorityAllowanceRule.AllowanceAmount), "Mức phụ cấp", "N2");
        AddColumn(nameof(SeniorityAllowanceRule.EligibilityCondition), "Điều kiện");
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
        _conditions.Text = item.EligibilityCondition;
        _amount.Value = item.AllowanceAmount;
        _tenure_months.Text = item.MinimumTenureMonths?.ToString() ?? "";
        _project_rule.Checked = item.IsProjectAllowance;
    }

    protected override void ClearInputs()
    {
        _name.Clear();
        _description.Clear();
        _minimum_days.Value = 0;
        _conditions.Clear();
        _amount.Value = 0;
        _tenure_months.Clear(); _project_rule.Checked = false;
    }

    protected override Task<string> SaveRecordAsync() => _service.SaveAsync(new SeniorityAllowanceRule
    {
        Id = _selected_id,
        Name = _name.Text,
        Description = _description.Text,
        MinimumWorkDays = _minimum_days.Value,
        EligibilityCondition = _conditions.Text,
        AllowanceAmount = _amount.Value,
        MinimumTenureMonths = string.IsNullOrWhiteSpace(_tenure_months.Text) ? null : int.TryParse(_tenure_months.Text, out int months)
            ? months : throw new ArgumentException("Thâm niên phải là số tháng nguyên."),
        IsProjectAllowance = _project_rule.Checked
    });

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(_selected_id);
}
