using BUS;
using DAO;

namespace GUI;

// Bốn chế độ dùng cùng khung với các tab lương; dữ liệu đọc/ghi qua BUS, không có SQL tại GUI.
internal sealed class PenaltyInfoForm : SalaryFormBase<PenaltyInfo>
{
    private readonly PenaltyInfoBUS _service;
    private readonly ComboBox _payroll = ChoiceBox();
    private readonly ComboBox _rule = ChoiceBox();
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly TextBox _reason = TextBoxFor(500);
    private readonly TextBox _employee = OutputBox();
    private readonly TextBox _salary_period = OutputBox();
    private readonly TextBox _net_salary = OutputBox();
    private readonly TextBox _note = OutputBox();
    private List<PenaltyInfo> _salary_periods = [];
    private List<PenaltyRule> _rules = [];
    private PenaltyInfo? _original_record;

    public PenaltyInfoForm(PenaltyInfoBUS service) : base("Thông tin phạt")
    {
        _service = service;
        _payroll.DropDownWidth = 650;
        AddField("Bảng lương / nhân viên", _payroll);
        AddField("Quy định phạt", _rule);
        AddField("Nhân viên", _employee);
        AddField("Kỳ lương", _salary_period);
        AddField("Tiền phạt", _amount);
        AddField("Lý do phạt", _reason);
        AddField("Thực nhận sau phạt", _net_salary);
        AddField("Lưu ý", _note);
        _note.Text = "Xóa chỉ bỏ khoản phạt; bảng lương vẫn được giữ.";

        AddColumn(nameof(PenaltyInfo.Id), "Mã bảng lương");
        AddColumn(nameof(PenaltyInfo.EmployeeId), "Mã nhân viên");
        AddColumn(nameof(PenaltyInfo.EmployeeName), "Nhân viên");
        AddColumn(nameof(PenaltyInfo.Month), "Tháng");
        AddColumn(nameof(PenaltyInfo.Year), "Năm");
        AddColumn(nameof(PenaltyInfo.RuleName), "Quy định phạt");
        AddColumn(nameof(PenaltyInfo.PenaltyAmount), "Tiền phạt", "N2");
        AddColumn(nameof(PenaltyInfo.Reason), "Lý do phạt");
        AddColumn(nameof(PenaltyInfo.NetSalary), "Lương thực nhận", "N2");
        AddColumn(nameof(PenaltyInfo.Status), "Trạng thái bảng lương");

        _payroll.SelectedValueChanged += (_, _) => ShowSalaryPeriod();
        _amount.ValueChanged += (_, _) => ShowNetSalary();
        // Chỉ gợi ý khi người dùng chọn quy định; việc nạp bản ghi cũ giữ nguyên số tiền/lý do.
        _rule.SelectionChangeCommitted += (_, _) =>
        {
            var rule = _rules.FirstOrDefault(item => item.Id == ChoiceId(_rule));
            if (rule is null) return;
            _amount.Value = rule.PenaltyAmount;
            if (string.IsNullOrWhiteSpace(_reason.Text)) _reason.Text = rule.Name;
        };
    }

    // Không sinh mã phạt riêng vì khoản phạt thuộc bảng lương có sẵn.
    protected override Task<string> GetNextIdPreviewAsync() => Task.FromResult("Theo mã bảng lương");

    protected override async Task LoadRecordsAsync()
    {
        _salary_periods = await _service.GetPayrollAsync();
        _rules = await _service.GetRulesAsync();
        BindChoices(_rule, [new() { Id = "", Name = "Không gắn quy định / nhiều lỗi" },
            .._rules.Select(item => new LookupItem { Id = item.Id, Name = item.Name })]);
        SetRecords(_salary_periods.Where(item => item.PenaltyAmount > 0).ToList());
    }

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not PenaltyInfo item) return;
        _selected_id = item.Id;
        // Sửa/xóa chỉ tác động kỳ đã chọn, không cho chuyển khoản phạt sang nhân viên khác.
        BindChoices(_payroll, [CreatePeriodChoice(item)]);
        _payroll.SelectedValue = item.Id;
        _original_record = item;
        _rule.SelectedValue = item.PenaltyRuleId ?? "";
        _amount.Value = item.PenaltyAmount;
        _reason.Text = item.Reason;
        ShowSalaryPeriod();
    }

    protected override void ClearInputs()
    {
        _original_record = null;
        BindChoices(_payroll, _salary_periods.Where(item => item.PenaltyAmount <= 0).Select(CreatePeriodChoice).ToList());
        _rule.SelectedValue = "";
        _amount.Value = 0;
        _reason.Clear();
        _employee.Clear();
        _salary_period.Clear();
        _net_salary.Clear();
    }

    private static LookupItem CreatePeriodChoice(PenaltyInfo item) => new()
    {
        Id = item.Id, Name = $"{item.Id} — {item.EmployeeId} - {item.EmployeeName} — {item.Month:00}/{item.Year}"
    };

    private void ShowSalaryPeriod()
    {
        _original_record = _salary_periods.FirstOrDefault(item => item.Id == ChoiceId(_payroll));
        _employee.Text = _original_record is null ? "" : $"{_original_record.EmployeeId} - {_original_record.EmployeeName}";
        _salary_period.Text = _original_record is null ? "" : $"{_original_record.Month:00}/{_original_record.Year}";
        ShowNetSalary();
    }

    private void ShowNetSalary() => _net_salary.Text = _original_record is null ? "" :
        (_original_record.NetSalary + _original_record.PenaltyAmount - _amount.Value).ToString("N2");

    protected override Task<string> SaveRecordAsync()
    {
        var original_record = _original_record ?? throw new ArgumentException("Hãy chọn bảng lương của nhân viên. Nếu chưa có, lập bảng lương trước.");
        return string.IsNullOrEmpty(_selected_id)
            ? _service.AddAsync(original_record, _amount.Value, _reason.Text, ChoiceId(_rule))
            : _service.UpdateAsync(original_record, _amount.Value, _reason.Text, ChoiceId(_rule));
    }

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(
        _original_record ?? throw new ArgumentException("Hãy chọn khoản phạt cần xóa."));
}
