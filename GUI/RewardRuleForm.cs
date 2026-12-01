using BUS;
using DAO;

namespace GUI;

internal sealed class RewardRuleForm : SalaryFormBase<RewardRule>
{
    private readonly RewardRuleService _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _effective_date = DateBox();

    public RewardRuleForm(RewardRuleService service)
        : base("Quy định thưởng", "Mức thưởng", item => $"{item.Id} {item.Name} {item.Description} {item.RewardConditions}", item => item.RewardAmount)
    {
        _service = service;
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức thưởng", _amount);
        AddField("Ngày áp dụng", _effective_date);

        AddColumn(nameof(RewardRule.Id), "Mã");
        AddColumn(nameof(RewardRule.Name), "Tên");
        AddColumn(nameof(RewardRule.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(RewardRule.RewardAmount), "Mức thưởng", "N2");
        AddColumn(nameof(RewardRule.EffectiveDate), "Ngày áp dụng", "dd/MM/yyyy");
        AddColumn(nameof(RewardRule.RewardConditions), "Điều kiện");
        AddColumn(nameof(RewardRule.Description), "Mô tả");
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.GetNextIdPreviewAsync();

    protected override async Task LoadRecordsAsync() => SetRecords(await _service.GetAllAsync());

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not RewardRule item)
            return;

        _selected_id = item.Id;
        _name.Text = item.Name;
        _description.Text = item.Description;
        _minimum_days.Value = item.MinimumWorkDays;
        _conditions.Text = item.RewardConditions;
        _amount.Value = item.RewardAmount;
        SetDate(_effective_date, item.EffectiveDate);
    }

    protected override void ClearInputs()
    {
        _name.Clear();
        _description.Clear();
        _minimum_days.Value = 0;
        _conditions.Clear();
        _amount.Value = 0;
        SetDate(_effective_date, DateTime.Today);
    }

    protected override Task<string> SaveRecordAsync() => _service.SaveAsync(new RewardRule
    {
        Id = _selected_id,
        Name = _name.Text,
        Description = _description.Text,
        MinimumWorkDays = _minimum_days.Value,
        RewardConditions = _conditions.Text,
        EffectiveDate = _effective_date.Value.Date,
        RewardAmount = _amount.Value
    });

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(_selected_id);
}
