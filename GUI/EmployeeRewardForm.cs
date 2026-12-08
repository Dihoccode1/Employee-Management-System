using BUS;
using DAO;

namespace GUI;

internal sealed class EmployeeRewardForm : SalaryFormBase<EmployeeReward>
{
    private readonly KhenThuongNhanVienBUS _service;
    private readonly TextBox _employee_name = OutputBox();
    private readonly ComboBox _rule = ChoiceBox();
    private readonly ComboBox _project = ChoiceBox();
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _start_date = DateBox();
    private readonly TextBox _reason = TextBoxFor(500);
    private readonly TextBox _payment_status = TextBoxFor(50);
    private string _employee_id = string.Empty;
    private List<RewardRule> rules = [];

    public EmployeeRewardForm(KhenThuongNhanVienBUS service, EmployeeBUS employee_service)
        : base("Khen thưởng nhân viên")
    {
        _service = service;
        AddField("Nhân viên", EmployeeField(employee_service, _employee_name, id => _employee_id = id));
        AddField("Quy định thưởng", _rule);
        AddField("Dự án", _project);
        AddField("Số tiền thưởng", _amount);
        AddField("Ngày thưởng", _start_date);
        AddField("Lý do", _reason);
        AddField("Trạng thái chi trả", _payment_status);

        AddColumn(nameof(EmployeeReward.Id), "Mã");
        AddColumn(nameof(EmployeeReward.EmployeeName), "Nhân viên");
        AddColumn(nameof(EmployeeReward.RuleName), "Quy định");
        AddColumn(nameof(EmployeeReward.ProjectName), "Dự án");
        AddColumn(nameof(EmployeeReward.RewardAmount), "Số tiền thưởng", "N2");
        AddColumn(nameof(EmployeeReward.RewardDate), "Ngày thưởng", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeReward.PaymentStatus), "Trạng thái");
        AddColumn(nameof(EmployeeReward.Reason), "Lý do");
        AddDetailsButton(item=>
        {
            using var detail=new EmployeePaymentDetailsDialog(item,rules.FirstOrDefault(q=>q.Id==item.RewardRuleId));
            detail.ShowDialog(TopLevelControl ?? this);
        });
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.XemMaKeTiepAsync();

    protected override async Task LoadRecordsAsync()
    {
        rules = await _service.LayQuyDinhThuongAsync();
        BindChoices(_rule, rules.Select(item => new LookupItem { Id = item.Id, Name = item.Name }).ToList());
        BindOptionalProjects(_project, await _service.LayDuAnAsync());
        SetRecords(await _service.LayDanhSachAsync());
    }

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not EmployeeReward item)
            return;

        _selected_id = item.Id;
        _employee_id = item.EmployeeId;
        _employee_name.Text = item.EmployeeName;
        _rule.SelectedValue = item.RewardRuleId;
        _project.SelectedValue = item.ProjectId ?? string.Empty;
        _amount.Value = item.RewardAmount;
        SetDate(_start_date, item.RewardDate);
        _reason.Text = item.Reason;
        _payment_status.Text = item.PaymentStatus;
    }

    protected override void ClearInputs()
    {
        _employee_id = string.Empty;
        _employee_name.Clear();
        _rule.SelectedIndex = -1;
        _project.SelectedValue = string.Empty;
        _amount.Value = 0;
        SetDate(_start_date, DateTime.Today);
        _reason.Clear();
        _payment_status.Text = "Chờ chi trả";
    }

    protected override Task<string> SaveRecordAsync()
    {
        string project_id = ChoiceId(_project);
        var reward = new EmployeeReward
        {
            Id = _selected_id,
            EmployeeId = _employee_id,
            RewardRuleId = ChoiceId(_rule),
            ProjectId = string.IsNullOrEmpty(project_id) ? null : project_id,
            RewardAmount = _amount.Value,
            RewardDate = _start_date.Value.Date,
            Reason = _reason.Text,
            PaymentStatus = _payment_status.Text
        };
        return string.IsNullOrEmpty(_selected_id) ? _service.ThemAsync(reward) : _service.SuaAsync(reward);
    }

    protected override Task DeleteRecordAsync() => _service.XoaAsync(_selected_id);
}
