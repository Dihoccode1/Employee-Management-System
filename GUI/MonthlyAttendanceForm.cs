using BUS;
using DAO;

namespace GUI;

internal sealed class MonthlyAttendanceForm : SalaryFormBase<MonthlyAttendance>
{
    private readonly MonthlyAttendanceBUS _service;
    private readonly EmployeeBUS _employee_service;
    private readonly TextBox employee_id_input = new() { Name="MonthlyAttendanceEmployeeId", MaxLength=150,
        PlaceholderText="Nhập mã NV hoặc chọn gợi ý", AutoCompleteMode=AutoCompleteMode.SuggestAppend,
        AutoCompleteSource=AutoCompleteSource.CustomSource };
    private readonly TextBox _employee_name = OutputBox();
    private readonly NumericUpDown _month = IntegerBox(1, 12, DateTime.Today.Month);
    private readonly NumericUpDown _year = IntegerBox(1753, 9999, DateTime.Today.Year);
    private readonly TextBox _standard_days = OutputBox();
    private readonly ComboBox _actual_work_days = new() { Name="MonthlyAttendanceWorkDays",
        DropDownStyle=ComboBoxStyle.DropDownList, BindingContext=new BindingContext(), FormatString="0.##" };
    private readonly NumericUpDown _paid_leave_days = CreateDayCountInput("MonthlyAttendancePaidLeave");
    private readonly NumericUpDown _unpaid_leave_days = CreateDayCountInput("MonthlyAttendanceUnpaidLeave");
    private readonly NumericUpDown _approved_leave_days = CreateDayCountInput("MonthlyAttendanceApprovedLeave");
    private readonly NumericUpDown _unapproved_leave_days = CreateDayCountInput("MonthlyAttendanceUnapprovedLeave");
    private readonly NumericUpDown _overtime_hours = CreateDayCountInput("MonthlyAttendanceOvertimeHours",744);
    private readonly TextBox _payroll_work_days = OutputBox();
    private readonly TextBox total_days = OutputBox();
    private List<Employee> employees = [];
    private bool filling;

    public MonthlyAttendanceForm(MonthlyAttendanceBUS service, EmployeeBUS employee_service)
        : base("Thông tin chấm công tháng")
    {
        _service = service;
        _employee_service = employee_service;
        _month.Name="MonthlyAttendanceMonth"; _year.Name="MonthlyAttendanceYear";
        _standard_days.Name="MonthlyAttendanceStandardDays";
        _employee_name.Name="MonthlyAttendanceEmployeeName";
        _payroll_work_days.Name="MonthlyAttendancePayrollDays";
        total_days.Name="MonthlyAttendanceTotalDays";
        AddField("Mã nhân viên", EmployeeField(employee_service, employee_id_input, _ => { }));
        AddField("Tên nhân viên", _employee_name);
        AddField("Tháng", _month);
        AddField("Năm", _year);
        AddField("Ngày công chuẩn", _standard_days);
        AddField("Ngày đi làm", _actual_work_days);
        AddField("Nghỉ hưởng lương", _paid_leave_days);
        AddField("Nghỉ không lương", _unpaid_leave_days);
        AddField("Nghỉ có phép (tổng)", _approved_leave_days);
        AddField("Nghỉ không phép", _unapproved_leave_days);
        AddField("Giờ tăng ca", _overtime_hours);
        AddField("Ngày công tính lương", _payroll_work_days);
        AddField("Tổng ngày / chuẩn", total_days);
        AddField("Cách phân loại nghỉ", new TextBox { ReadOnly=true, Text="Có phép gồm nghỉ hưởng lương và nghỉ có phép không lương." });
        AddButton("Kiểm tra công", PreviewAsync);
        employee_id_input.TextChanged += (_,_) => FormatEmployeeName();
        _month.ValueChanged += (_,_) => { if(!filling) UpdatePeriod(); };
        _year.ValueChanged += (_,_) => { if(!filling) UpdatePeriod(); };
        _actual_work_days.SelectedIndexChanged += (_,_) => UpdateTotals();
        foreach(var o in new[] {_paid_leave_days,_unpaid_leave_days,_approved_leave_days,_unapproved_leave_days,_overtime_hours})
            o.ValueChanged += (_,_) => UpdateTotals();
        UpdatePeriod();

        AddColumn(nameof(MonthlyAttendance.Id), "Mã");
        AddColumn(nameof(MonthlyAttendance.EmployeeName), "Nhân viên");
        AddColumn(nameof(MonthlyAttendance.Month), "Tháng");
        AddColumn(nameof(MonthlyAttendance.Year), "Năm");
        AddColumn(nameof(MonthlyAttendance.StandardWorkDays), "Ngày công chuẩn", "N2");
        AddColumn(nameof(MonthlyAttendance.ActualWorkDays), "Ngày đi làm", "N2");
        AddColumn(nameof(MonthlyAttendance.PaidLeaveDays), "Nghỉ hưởng lương", "N2");
        AddColumn(nameof(MonthlyAttendance.UnpaidLeaveDays), "Nghỉ không lương", "N2");
        AddColumn(nameof(MonthlyAttendance.ApprovedLeaveDays), "Nghỉ có phép", "N2");
        AddColumn(nameof(MonthlyAttendance.UnapprovedLeaveDays), "Nghỉ không phép", "N2");
        AddColumn(nameof(MonthlyAttendance.OvertimeHours), "Giờ tăng ca", "N2");
        AddColumn(nameof(MonthlyAttendance.PayrollWorkDays), "Ngày công tính lương", "N2");
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.GetNextIdPreviewAsync();

    protected override async Task LoadRecordsAsync()
    {
        employees = await _employee_service.GetAllAsync();
        var suggestion = new AutoCompleteStringCollection();
        suggestion.AddRange(employees.Select(n => $"{n.Id} - {n.FullName}").ToArray());
        employee_id_input.AutoCompleteCustomSource = suggestion;
        FormatEmployeeName();
        SetRecords(await _service.GetAllAsync());
    }

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MonthlyAttendance item)
            return;

        _selected_id = item.Id;
        filling=true;
        try
        {
            employee_id_input.Text = item.EmployeeId;
            _month.Value = item.Month; _year.Value = item.Year;
            UpdatePeriod(item.ActualWorkDays);
            _paid_leave_days.Value=item.PaidLeaveDays;
            _unpaid_leave_days.Value=item.UnpaidLeaveDays;
            _approved_leave_days.Value=item.ApprovedLeaveDays;
            _unapproved_leave_days.Value=item.UnapprovedLeaveDays;
            _overtime_hours.Value=item.OvertimeHours;
        }
        finally {filling=false;}
        UpdateTotals();
    }

    protected override void ClearInputs()
    {
        filling=true;
        try
        {
            employee_id_input.Clear(); _employee_name.Clear();
            _month.Value=DateTime.Today.Month; _year.Value=DateTime.Today.Year;
            UpdatePeriod(0);
            foreach(var o in new[] {_paid_leave_days,_unpaid_leave_days,_approved_leave_days,_unapproved_leave_days,_overtime_hours}) o.Value=0;
        }
        finally {filling=false;}
        UpdateTotals();
    }

    private Task PreviewAsync()
    {
        _ = MonthlyAttendanceBUS.ValidateManualEntry(ReadInput());
        UpdateTotals();
        MessageBox.Show(this,"Số ngày hợp lệ, tổng ngày khớp công chuẩn.","Kiểm tra công",MessageBoxButtons.OK,MessageBoxIcon.Information);
        return Task.CompletedTask;
    }

    private static NumericUpDown CreateDayCountInput(string name, decimal maximum=31) => new()
        {Name=name,Maximum=maximum,DecimalPlaces=2,Increment=0.5m};

    private string EmployeeIdInput() => employee_id_input.Text.Split(" - ",2,StringSplitOptions.None)[0].Trim().ToUpperInvariant();

    private void FormatEmployeeName() => _employee_name.Text =
        employees.FirstOrDefault(n=>string.Equals(n.Id,EmployeeIdInput(),StringComparison.OrdinalIgnoreCase))?.FullName ?? "";

    private void UpdatePeriod(decimal? work_date=null)
    {
        decimal standard=MonthlyAttendanceBUS.CalculateStandardWorkDays((int)_month.Value,(int)_year.Value);
        _standard_days.Text=$"{standard:0.##} ngày (trừ Chủ nhật)";
        decimal selected=work_date ?? (_actual_work_days.SelectedItem is decimal number ? number : 0);
        var days=Enumerable.Range(0,(int)standard*2+1).Select(n=>n/2m).ToList();
        if(selected<=standard && !days.Contains(selected)) {days.Add(selected);days.Sort();}
        _actual_work_days.DataSource=days;
        _actual_work_days.SelectedItem=selected;
        UpdateTotals();
    }

    private void UpdateTotals()
    {
        if(filling) return;
        decimal work=_actual_work_days.SelectedItem is decimal number ? number : 0;
        decimal total=work+_paid_leave_days.Value+_unpaid_leave_days.Value;
        decimal standard=MonthlyAttendanceBUS.CalculateStandardWorkDays((int)_month.Value,(int)_year.Value);
        total_days.Text=$"{total:0.##} / {standard:0.##} ngày";
        total_days.ForeColor=total==standard ? Color.DarkGreen : Color.Firebrick;
        _payroll_work_days.Text=$"{work+_paid_leave_days.Value:0.##}";
    }

    private MonthlyAttendance ReadInput()
    {
        if(string.IsNullOrEmpty(_selected_id)) CreationPeriodValidation.Period((int)_month.Value,(int)_year.Value,"Kỳ chấm công tháng");
        if(_actual_work_days.SelectedItem is not decimal work)
            throw new ArgumentException("Hãy chọn số ngày đi làm trong công chuẩn của tháng.");
        if(!employees.Any(n=>string.Equals(n.Id,EmployeeIdInput(),StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Mã nhân viên không tồn tại. Hãy nhập mã hoặc chọn từ gợi ý.");
        return new() {Id=_selected_id,EmployeeId=EmployeeIdInput(),Month=(int)_month.Value,Year=(int)_year.Value,
            ActualWorkDays=work,PaidLeaveDays=_paid_leave_days.Value,UnpaidLeaveDays=_unpaid_leave_days.Value,
            ApprovedLeaveDays=_approved_leave_days.Value,UnapprovedLeaveDays=_unapproved_leave_days.Value,OvertimeHours=_overtime_hours.Value};
    }

    protected override Task<string> SaveRecordAsync() => _service.SaveAsync(ReadInput());

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(_selected_id);
}
