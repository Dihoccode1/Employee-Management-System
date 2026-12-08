using BUS;
using DAO;

namespace GUI;

internal sealed partial class EmployeeAllowanceForm : SalaryFormBase<EmployeeAllowance>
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
    private List<SeniorityAllowanceRule> rules = [];

    public EmployeeAllowanceForm(PhuCapNhanVienBUS service, EmployeeBUS employee_service)
        : base("Phụ cấp nhân viên")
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

        AddColumn(nameof(EmployeeAllowance.Id), "Mã");
        AddColumn(nameof(EmployeeAllowance.EmployeeName), "Nhân viên");
        AddColumn(nameof(EmployeeAllowance.RuleName), "Quy định");
        AddColumn(nameof(EmployeeAllowance.ProjectName), "Dự án");
        AddColumn(nameof(EmployeeAllowance.AllowanceAmount), "Số tiền phụ cấp", "N2");
        AddColumn(nameof(EmployeeAllowance.StartDate), "Ngày bắt đầu", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeAllowance.EndDate), "Ngày kết thúc", "dd/MM/yyyy");
        AddColumn(nameof(EmployeeAllowance.PaymentStatus), "Trạng thái");
        AddColumn(nameof(EmployeeAllowance.Reason), "Lý do");
        InitializeCompanyAllowance();
        var details=AddActionButton("Xem chi tiết",()=>
        {
            var item=_grid.CurrentRow?.DataBoundItem switch {EmployeeAllowance allowance=>allowance,CompanyAllowanceRow row=>row.Allowance,_=>null};
            if(item is null)
            {
                if(_grid.CurrentRow?.DataBoundItem is CompanyAllowanceRow row) MessageBox.Show(this,row.Note,"Thông tin phụ cấp",MessageBoxButtons.OK,MessageBoxIcon.Information);
                return;
            }
            using var detail=new EmployeePaymentDetailsDialog(item,rules.FirstOrDefault(q=>q.Id==item.AllowanceRuleId));
            detail.ShowDialog(TopLevelControl ?? this);
        });
        void UpdateDetails()=>details.Enabled=_grid.Enabled && _grid.SelectedRows.Count==1;
        _grid.SelectionChanged+=(_,_)=>UpdateDetails(); _grid.EnabledChanged+=(_,_)=>UpdateDetails();
        _grid.DataBindingComplete+=(_,_)=>UpdateDetails(); UpdateDetails();
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.XemMaKeTiepAsync();

    protected override async Task LoadRecordsAsync()
    {
        rules = await _service.LayQuyDinhPhuCapAsync();
        BindChoices(_rule, rules.Select(item => new LookupItem { Id = item.Id, Name = item.Name }).ToList());
        BindOptionalProjects(_project, await _service.LayDuAnAsync());
        SetRecords(await _service.LayDanhSachAsync());
        await LoadCompanyAllowancePeriodAsync();
    }

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not EmployeeAllowance item)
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
        var allowance_item = new EmployeeAllowance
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
        return string.IsNullOrEmpty(_selected_id) ? _service.ThemAsync(allowance_item) : _service.SuaAsync(allowance_item);
    }

    protected override Task DeleteRecordAsync() => _service.XoaAsync(_selected_id);
}
