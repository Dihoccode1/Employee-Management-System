using BUS;
using DAO;

namespace GUI;

internal sealed class EmployeeSeniorityAllowanceForm : SalaryFormBase<EmployeeSeniorityAllowance>
{
    private readonly PhuCapNhanVienBUS _service;
    private readonly TextBox _employee_name = OutputBox();
    private readonly ComboBox _rule = ChoiceBox();
    private readonly ComboBox _project = ChoiceBox();
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _start_date = DateBox();
    private readonly DateTimePicker _end_date = DateBox(true);
    private readonly TextBox _reason = TextBoxFor(500);
    private readonly TextBox _payment_status = TextBoxFor(50);
    private string _employee_id = string.Empty;

    public EmployeeSeniorityAllowanceForm(PhuCapNhanVienBUS service, EmployeeService employee_service)
        : base("Phụ cấp thâm niên nhân viên", "Số tiền phụ cấp",
            item => $"{item.Id} {item.EmployeeName} {item.RuleName} {item.ProjectName} {item.PaymentStatus}", item => item.AllowanceAmount)
    {
        _service = service;
        AddField("Nhân viên", EmployeeField(employee_service, _employee_name, id => _employee_id = id));
        AddField("Quy định phụ cấp", _rule);
        AddField("Dự án", _project);
        AddField("Số tiền phụ cấp", _amount);
        AddField("Ngày bắt đầu", _start_date);
        AddField("Ngày kết thúc", _end_date);
        AddField("Lý do", _reason);
        AddField("Trạng thái chi trả", _payment_status);

        AddColumn(nameof(EmployeeSeniorityAllowance.Id), "Mã");
        AddColumn(nameof(EmployeeSeniorityAllowance.EmployeeName), "Nhân viên");
        AddColumn(nameof(EmployeeSeniorityAllowance.RuleName), "Quy định");
        AddColumn(nameof(EmployeeSeniorityAllowance.ProjectName), "Dự án");
        AddColumn(nameof(EmployeeSeniorityAllowance.AllowanceAmount), "Số tiền phụ cấp", "N2");
        AddColumn(nameof(EmployeeSeniorityAllowance.StartDate), "Ngày bắt đầu", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeSeniorityAllowance.EndDate), "Ngày kết thúc", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeSeniorityAllowance.PaymentStatus), "Trạng thái");
        AddColumn(nameof(EmployeeSeniorityAllowance.Reason), "Lý do");
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.XemMaTiepTheoAsync();

    protected override async Task LoadRecordsAsync()
    {
        var rules = await _service.LayQuyDinhPhuCapAsync();
        BindChoices(_rule, rules.Select(item => new Lookup { Id = item.Id, Name = item.Name }).ToList());
        BindOptionalProjects(_project, await _service.LayDanhSachDuAnAsync());
        SetRecords(await _service.LayDanhSachAsync());
    }

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not EmployeeSeniorityAllowance item)
            return;

        _selected_id = item.Id;
        _employee_id = item.EmployeeId;
        _employee_name.Text = item.EmployeeName;
        _rule.SelectedValue = item.AllowanceRuleId;
        _project.SelectedValue = item.ProjectId ?? string.Empty;
        _amount.Value = item.AllowanceAmount;
        SetDate(_start_date, item.StartDate);
        SetDate(_end_date, item.EndDate);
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
        SetDate(_end_date, null);
        _reason.Clear();
        _payment_status.Text = "Chờ chi trả";
    }

    protected override Task<string> SaveRecordAsync()
    {
        string project_id = ChoiceId(_project);
        var phu_cap = new EmployeeSeniorityAllowance
        {
            Id = _selected_id,
            EmployeeId = _employee_id,
            AllowanceRuleId = ChoiceId(_rule),
            ProjectId = string.IsNullOrEmpty(project_id) ? null : project_id,
            AllowanceAmount = _amount.Value,
            StartDate = _start_date.Value.Date,
            EndDate = OptionalDate(_end_date),
            Reason = _reason.Text,
            PaymentStatus = _payment_status.Text
        };
        return string.IsNullOrEmpty(_selected_id) ? _service.ThemAsync(phu_cap) : _service.SuaAsync(phu_cap);
    }

    protected override Task DeleteRecordAsync() => _service.XoaAsync(_selected_id);
}
