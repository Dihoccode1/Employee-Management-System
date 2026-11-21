using BUS.SalaryInformation;
using DTO.SalaryInformation.RewardRules;

namespace GUI.Forms.SalaryInformation.RewardRules;

internal sealed class RewardRuleForm : SalaryFormBase<RewardRuleDto>
{
    private readonly SalaryInformationService _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _effective_date = DateBox();

    public RewardRuleForm(SalaryInformationService service)
        : base("Quy định thưởng", "Mức thưởng", item => $"{item.Name} {item.Description} {item.RewardConditions}", item => item.RewardAmount)
    {
        _service = service;
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức thưởng", _amount);
        AddField("Ngày áp dụng", _effective_date);

        AddColumn(nameof(RewardRuleDto.Id), "Mã");
        AddColumn(nameof(RewardRuleDto.Name), "Tên");
        AddColumn(nameof(RewardRuleDto.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(RewardRuleDto.RewardAmount), "Mức thưởng", "N2");
        AddColumn(nameof(RewardRuleDto.EffectiveDate), "Ngày áp dụng", "dd/MM/yyyy");
        AddColumn(nameof(RewardRuleDto.RewardConditions), "Điều kiện");
        AddColumn(nameof(RewardRuleDto.Description), "Mô tả");
    }

    protected override async Task LoadRecordsAsync() => SetRecords(await _service.GetRewardRulesAsync());

    protected override void FillInputs()
    {
        if (Grid.CurrentRow?.DataBoundItem is not RewardRuleDto item)
            return;

        SelectedId = item.Id;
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

    protected override Task<int> SaveRecordAsync() => _service.SaveRewardRuleAsync(new RewardRuleDto
    {
        Id = SelectedId,
        Name = _name.Text,
        Description = _description.Text,
        MinimumWorkDays = _minimum_days.Value,
        RewardConditions = _conditions.Text,
        EffectiveDate = _effective_date.Value.Date,
        RewardAmount = _amount.Value
    });

    protected override Task DeleteRecordAsync() => _service.DeleteRewardRuleAsync(SelectedId);
}
