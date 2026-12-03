using BUS;
using DAO;

namespace GUI;

internal sealed class PenaltyRuleForm : SalaryFormBase<PenaltyRule>
{
    private readonly PenaltyRuleBUS service;
    private readonly TextBox name = TextBoxFor(100);
    private readonly TextBox description = TextBoxFor(500);
    private readonly NumericUpDown amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker date = DateBox();
    public PenaltyRuleForm(PenaltyRuleBUS service)
        : base("Quy định phạt")
    {
        this.service = service;
        AddField("Tên quy định", name); AddField("Lý do / mô tả", description);
        AddField("Mức phạt", amount); AddField("Ngày áp dụng", date);
        AddColumn(nameof(PenaltyRule.Id), "Mã"); AddColumn(nameof(PenaltyRule.Name), "Tên quy định");
        AddColumn(nameof(PenaltyRule.PenaltyAmount), "Mức phạt", "N2");
        AddColumn(nameof(PenaltyRule.EffectiveDate), "Ngày áp dụng", "dd/MM/yyyy");
        AddColumn(nameof(PenaltyRule.Description), "Lý do / mô tả");
    }
    protected override Task<string> GetNextIdPreviewAsync() => service.GetNextIdPreviewAsync();
    protected override async Task LoadRecordsAsync() => SetRecords(await service.GetAllAsync());
    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not PenaltyRule q) return;
        _selected_id = q.Id; name.Text = q.Name; description.Text = q.Description;
        amount.Value = q.PenaltyAmount; SetDate(date, q.EffectiveDate);
    }
    protected override void ClearInputs()
    {
        name.Clear(); description.Clear(); amount.Value = 0; SetDate(date, DateTime.Today);
    }
    protected override Task<string> SaveRecordAsync() => service.SaveAsync(new()
    {
        Id = _selected_id, Name = name.Text, Description = description.Text,
        PenaltyAmount = amount.Value, EffectiveDate = date.Value.Date
    });
    protected override Task DeleteRecordAsync() => service.DeleteAsync(_selected_id);
}
