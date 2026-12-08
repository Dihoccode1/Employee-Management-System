using BUS;
using DAO;

namespace GUI;

internal sealed class RewardRuleForm : SalaryFormBase<RewardRule>
{
    private readonly RewardRuleBUS _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _effective_date = DateBox();
    private readonly ComboBox _kind = ChoiceBox();
    private readonly NumericUpDown _month = IntegerBox(0,12,0), _day = IntegerBox(0,31,0);
    private readonly CheckBox _annual = new() { Text = "Lặp lại hàng năm" };

    public RewardRuleForm(RewardRuleBUS service)
        : base("Quy định thưởng")
    {
        _service = service;
        BindChoices(_kind, [new() { Id="MANUAL",Name="Xét thủ công" },new() { Id="HOLIDAY",Name="Lễ/Tết theo ngày" },
            new() { Id="ATTENDANCE",Name="Chuyên cần trong tháng" },new() { Id="PROJECT",Name="Thưởng dự án" }]);
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức thưởng", _amount);
        AddField("Ngày áp dụng", _effective_date);
        AddField("Loại quy định", _kind); AddField("Lặp lịch lễ", _annual);
        AddField("Tháng lễ/Tết", _month); AddField("Ngày lễ/Tết", _day);

        AddColumn(nameof(RewardRule.Id), "Mã");
        AddColumn(nameof(RewardRule.Name), "Tên");
        AddColumn(nameof(RewardRule.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(RewardRule.RewardAmount), "Mức thưởng", "N2");
        AddColumn(nameof(RewardRule.EffectiveDate), "Ngày áp dụng", "dd/MM/yyyy");
        AddColumn(nameof(RewardRule.RewardCondition), "Điều kiện");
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
        _conditions.Text = item.RewardCondition;
        _amount.Value = item.RewardAmount;
        SetDate(_effective_date, item.EffectiveDate);
        _kind.SelectedValue=item.RewardKind; _month.Value=item.RewardMonth??0; _day.Value=item.RewardDay??0; _annual.Checked=item.RepeatAnnually;
    }

    protected override void ClearInputs()
    {
        _name.Clear();
        _description.Clear();
        _minimum_days.Value = 0;
        _conditions.Clear();
        _amount.Value = 0;
        SetDate(_effective_date, DateTime.Today);
        _kind.SelectedValue="MANUAL"; _month.Value=_day.Value=0; _annual.Checked=false;
    }

    protected override Task<string> SaveRecordAsync() => _service.SaveAsync(new RewardRule
    {
        Id = _selected_id,
        Name = _name.Text,
        Description = _description.Text,
        MinimumWorkDays = _minimum_days.Value,
        RewardCondition = _conditions.Text,
        EffectiveDate = _effective_date.Value.Date,
        RewardAmount = _amount.Value, RewardKind=ChoiceId(_kind), RepeatAnnually=_annual.Checked,
        RewardMonth=_month.Value==0?null:(int)_month.Value, RewardDay=_day.Value==0?null:(int)_day.Value
    });

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(_selected_id);
}
