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
    private readonly DataGridView _employee_grid = new()
    {
        Name = "PenaltyEmployeeMainGrid", AutoGenerateColumns = false, ReadOnly = true,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, MultiSelect = false,
        RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White
    };
    private readonly GroupBox _employee_group, _penalty_group;
    private string _selected_employee_id = "";
    private PenaltyEmployeeSummary? _selected_employee;
    private bool _binding_employees, _changing_employee;

    protected override bool CanAddRecord => !string.IsNullOrEmpty(_selected_employee_id);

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
        AddColumn(nameof(PenaltyInfo.Month), "Tháng");
        AddColumn(nameof(PenaltyInfo.Year), "Năm");
        AddColumn(nameof(PenaltyInfo.RuleName), "Quy định phạt");
        AddColumn(nameof(PenaltyInfo.PenaltyAmount), "Tiền phạt", "N2");
        AddColumn(nameof(PenaltyInfo.Reason), "Lý do phạt");
        AddColumn(nameof(PenaltyInfo.NetSalary), "Lương thực nhận", "N2");
        AddColumn(nameof(PenaltyInfo.Status), "Trạng thái bảng lương");

        AddEmployeeColumn(nameof(PenaltyEmployeeSummary.EmployeeId), "Mã nhân viên");
        AddEmployeeColumn(nameof(PenaltyEmployeeSummary.EmployeeName), "Nhân viên");
        AddEmployeeColumn(nameof(PenaltyEmployeeSummary.PenaltyPeriodCount), "Số kỳ có phạt");
        AddEmployeeColumn(nameof(PenaltyEmployeeSummary.TotalPenalty), "Tổng tiền phạt", "N2");
        _grid.Name = "PenaltyDetailSubGrid";
        (_employee_group, _penalty_group) = ConfigureMasterDetailView(_employee_grid,
            "1. Nhân viên có bảng lương — chọn để xem thông tin phạt", "2. Các khoản phạt theo kỳ lương");
        StyleGrid(_employee_grid);
        StyleGrid(_grid);
        TableColumnLayout.Apply(_employee_grid);
        _employee_grid.SelectionChanged += (_, _) => SelectEmployee();
        _grid.EnabledChanged += (_, _) => _employee_grid.Enabled = _grid.Enabled;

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
        // Có cả nhân viên chưa bị phạt để có thể chọn Main và thêm phạt cho kỳ lương của họ.
        SetRecords(_salary_periods);
    }

    protected override void ApplySearch()
    {
        var records = SearchRecords();
        var employees = _service.SummarizeEmployees(records);
        _selected_employee = employees.FirstOrDefault(item => string.Equals(item.EmployeeId, _selected_employee_id, StringComparison.OrdinalIgnoreCase))
            ?? employees.FirstOrDefault(item => item.PenaltyPeriodCount > 0) ?? employees.FirstOrDefault();
        _selected_employee_id = _selected_employee?.EmployeeId ?? "";
        // Chọn dòng Main chỉ đổi Sub; không gán lại DataSource ngay trong sự kiện của Main.
        if (!_changing_employee)
        {
            _binding_employees = true;
            try
            {
                _employee_grid.DataSource = employees;
                _employee_grid.ClearSelection();
                _employee_grid.CurrentCell = null;
                foreach (DataGridViewRow row in _employee_grid.Rows)
                    if (row.DataBoundItem is PenaltyEmployeeSummary item && item.EmployeeId == _selected_employee_id)
                    {
                        _employee_grid.CurrentCell = row.Cells[0];
                        row.Selected = true;
                        break;
                    }
            }
            finally { _binding_employees = false; }
        }
        _grid.DataSource = _service.GetEmployeePenalties(records, _selected_employee_id);
        _employee_group.Text = $"1. Nhân viên có bảng lương ({employees.Count}) — chọn để xem hoặc thêm phạt";
        _penalty_group.Text = _selected_employee is null ? "2. Chưa có nhân viên khớp bộ lọc"
            : $"2. Khoản phạt của {_selected_employee.EmployeeId} - {_selected_employee.EmployeeName} ({_grid.Rows.Count} kỳ)";
    }

    private void SelectEmployee()
    {
        if (_binding_employees || IsBusy || _employee_grid.SelectedRows.Count != 1
            || _employee_grid.SelectedRows[0].DataBoundItem is not PenaltyEmployeeSummary item
            || item.EmployeeId == _selected_employee_id) return;
        _selected_employee_id = item.EmployeeId;
        // Đổi Main phải bỏ bản ghi đang sửa/xóa để không thao tác nhầm nhân viên.
        _changing_employee = true;
        try { RenderRecords(); }
        finally { _changing_employee = false; }
    }

    private void AddEmployeeColumn(string property, string title, string? format = null)
    {
        var column = new DataGridViewTextBoxColumn { DataPropertyName = property, HeaderText = title };
        if (format is not null) column.DefaultCellStyle.Format = format;
        _employee_grid.Columns.Add(column);
    }

    private static void StyleGrid(DataGridView grid)
    {
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(44, 85, 119);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 251);
        grid.RowTemplate.Height = 27;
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
        BindChoices(_payroll, _service.GetAvailablePayroll(_salary_periods, _selected_employee_id).Select(CreatePeriodChoice).ToList());
        _rule.SelectedValue = "";
        _amount.Value = 0;
        _reason.Clear();
        _employee.Text = SelectedEmployeeText();
        _salary_period.Clear();
        _net_salary.Clear();
    }

    private static LookupItem CreatePeriodChoice(PenaltyInfo item) => new()
    {
        Id = item.Id, Name = $"{item.Id} — {item.EmployeeId} - {item.EmployeeName} — {item.Month:00}/{item.Year}"
    };

    private void ShowSalaryPeriod()
    {
        _original_record = _salary_periods.FirstOrDefault(item => item.Id == ChoiceId(_payroll)
            && string.Equals(item.EmployeeId, _selected_employee_id, StringComparison.OrdinalIgnoreCase));
        _employee.Text = _original_record is null ? SelectedEmployeeText() : $"{_original_record.EmployeeId} - {_original_record.EmployeeName}";
        _salary_period.Text = _original_record is null ? "" : $"{_original_record.Month:00}/{_original_record.Year}";
        ShowNetSalary();
    }

    private void ShowNetSalary() => _net_salary.Text = _original_record is null ? "" :
        (_original_record.NetSalary + _original_record.PenaltyAmount - _amount.Value).ToString("N2");

    private string SelectedEmployeeText() => _selected_employee is null ? "" :
        $"{_selected_employee.EmployeeId} - {_selected_employee.EmployeeName}";

    protected override Task<string> SaveRecordAsync()
    {
        var original_record = _original_record ?? throw new ArgumentException("Hãy chọn bảng lương của nhân viên. Nếu chưa có, lập bảng lương trước.");
        if (!string.Equals(original_record.EmployeeId, _selected_employee_id, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Hãy chọn lại kỳ lương của nhân viên đang chọn ở bảng trên.");
        return string.IsNullOrEmpty(_selected_id)
            ? _service.AddAsync(original_record, _amount.Value, _reason.Text, ChoiceId(_rule))
            : _service.UpdateAsync(original_record, _amount.Value, _reason.Text, ChoiceId(_rule));
    }

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(
        _original_record ?? throw new ArgumentException("Hãy chọn khoản phạt cần xóa."));
}
