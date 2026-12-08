using BUS;
using DAO;

namespace GUI;

internal sealed partial class PayrollForm : SalaryFormBase<Payroll>
{
    private readonly BangLuongBUS _service;
    private readonly TextBox _employee_code = new() { Name = "PayrollEmployeeCodeInput", MaxLength = 25,
        PlaceholderText = "Nhập mã NV, ví dụ NV001", AutoCompleteMode = AutoCompleteMode.SuggestAppend,
        AutoCompleteSource = AutoCompleteSource.CustomSource };
    private readonly System.Windows.Forms.Timer _auto_fill_timer = new() { Interval = 350 };
    private bool _filling_employee;
    private int _auto_fill_version;
    private string _position_allowance_employee_id = "";
    private readonly Label _preview_state = new()
    {
        Name="PayrollAutoCalculationState", AutoEllipsis=true, TextAlign=ContentAlignment.MiddleLeft,
        ForeColor=Color.FromArgb(24,90,140)
    };
    private readonly TextBox _monthly_attendance = new()
    {
        Name="PayrollMonthlyAttendanceInput", PlaceholderText="VD: CCT001, NV001, tên nhân viên hoặc 09/2026; chọn dòng gợi ý",
        AutoCompleteMode=AutoCompleteMode.SuggestAppend, AutoCompleteSource=AutoCompleteSource.CustomSource
    };
    private List<MonthlyAttendance> monthly_attendance_records = [];
    private readonly Dictionary<string,string> attendance_suggestions = new(StringComparer.OrdinalIgnoreCase);
    private readonly NumericUpDown _position_allowance = NumberBox(MaximumMoney);
    private readonly NumericUpDown _penalty = NumberBox(MaximumMoney);
    private readonly TextBox _status = TextBoxFor(50);
    private readonly TextBox _employee_name = OutputBox();
    private readonly TextBox _salary_month = new() {Name="PayrollMonthInput",MaxLength=2,PlaceholderText="VD: 9 (từ 1 đến 12)"};
    private readonly TextBox _salary_year = new() {Name="PayrollYearInput",MaxLength=4,PlaceholderText="VD: 2026"};
    private bool filling_period;
    private readonly TextBox _salary_quarter = OutputBox();
    private readonly TextBox _work_days = OutputBox();
    private readonly TextBox _base_salary = OutputBox();
    private readonly TextBox _holiday_bonus = OutputBox();
    private readonly TextBox _project_bonus = OutputBox();
    private readonly TextBox _seniority_allowance = OutputBox();
    private readonly TextBox _project_allowance = OutputBox();
    private readonly TextBox _net_salary = OutputBox();
    private readonly TextBox penalty_reason = TextBoxFor(500);
    private readonly TextBox position_allowance_reason = TextBoxFor(500);
    private readonly ComboBox penalty_rule = ChoiceBox();
    private List<PenaltyRule> penalty_rules = [];

    public PayrollForm(BangLuongBUS service)
        : base("Bảng lương", use_shared_filter: false)
    {
        _service = service;
        InitializeProjectEntry();
        InitializePayrollFilter();
        _monthly_attendance.ReadOnly = true;
        _monthly_attendance.PlaceholderText = "Tự tìm theo mã nhân viên và tháng/năm";
        AddField("Mã nhân viên", _employee_code);
        AddField("Nhân viên", _employee_name);
        AddField("Tháng", _salary_month);
        AddField("Năm", _salary_year);
        AddField("Chấm công tháng", _monthly_attendance);
        AddField("Dự án tham gia", _entry_project);
        AddField("Quy định PC dự án", _entry_allowance_rule);
        AddField("Phụ cấp DA mới", _entry_allowance_amount);
        AddField("Quy định thưởng DA", _entry_reward_rule);
        AddField("Thưởng DA mới", _entry_reward_amount);
        AddField("Phụ cấp chức vụ", WithExample(_position_allowance,"VD: 500.000đ; không có: 0"));
        AddField("Tiền phạt", WithExample(_penalty,"VD: 100.000đ; không có: 0"));
        AddField("Trạng thái", _status);
        AddField("Quy định phạt", penalty_rule);
        AddField("Lý do phạt", penalty_reason);
        AddField("Ghi chú PC chức vụ", position_allowance_reason);
        AddField("Kết quả tự tính", _preview_state);
        AddField("Ngày công", _work_days);
        AddField("Lương cơ bản", _base_salary);
        AddField("Thưởng lễ/Tết", _holiday_bonus);
        AddField("Thưởng dự án", _project_bonus);
        AddField("Phụ cấp thâm niên", _seniority_allowance);
        AddField("Phụ cấp dự án", _project_allowance);
        AddField("Lương thực nhận", _net_salary);
        AddButton("Tính lương", PreviewAsync);
        _status.PlaceholderText="VD: Chờ chi trả hoặc Đã chi trả";
        penalty_reason.PlaceholderText="VD: Đi trễ ngày 02/12; chọn quy định phạt để điền sẵn";
        position_allowance_reason.PlaceholderText="VD: Phụ cấp trưởng phòng; bỏ trống nếu không điều chỉnh";
        foreach(var o in new[] {_employee_name,_salary_quarter,_work_days})
            o.PlaceholderText="Tự hiện theo nhân viên và kỳ lương";
        foreach(var o in new[] {_base_salary,_holiday_bonus,_project_bonus,_seniority_allowance,_project_allowance,_net_salary})
        {
            o.PlaceholderText="Tự tính theo kỳ và quy định";
            o.BackColor=Color.White;
            o.ForeColor=Color.FromArgb(24,54,75);
            o.TextAlign=HorizontalAlignment.Right;
        }
        foreach(var o in new[] {_entry_allowance_amount,_entry_reward_amount})
        {
            o.BackColor=Color.White;
            o.TextAlign=HorizontalAlignment.Right;
        }
        _employee_code.TextChanged += (_,_) => ScheduleAutoFill();
        _position_allowance.ValueChanged += (_,_) => ScheduleAutoFill();
        _penalty.ValueChanged += (_,_) => ScheduleAutoFill();
        _status.TextChanged += (_,_) => ScheduleAutoFill();
        penalty_reason.TextChanged += (_,_) => ScheduleAutoFill();
        position_allowance_reason.TextChanged += (_,_) => ScheduleAutoFill();
        penalty_rule.SelectedValueChanged += (_,_) => ScheduleAutoFill();
        _auto_fill_timer.Tick += async (_,_) => { _auto_fill_timer.Stop(); await AutoFillAsync(_auto_fill_version); };
        Disposed += (_,_) => { _auto_fill_version++; _auto_fill_timer.Dispose(); };
        _salary_month.TextChanged += (_,_) => ChangeSalaryPeriod();
        _salary_year.TextChanged += (_,_) => ChangeSalaryPeriod();

        AddColumn(nameof(Payroll.Id), "Mã");
        AddColumn(nameof(Payroll.EmployeeName), "Nhân viên");
        AddColumn(nameof(Payroll.SalaryMonth), "Tháng");
        AddColumn(nameof(Payroll.SalaryYear), "Năm");
        AddColumn(nameof(Payroll.SalaryQuarter), "Quý");
        AddColumn(nameof(Payroll.WorkDays), "Ngày công", "N2");
        AddColumn(nameof(Payroll.BaseSalary), "Lương cơ bản", "N2");
        AddColumn(nameof(Payroll.HolidayBonus), "Thưởng lễ/Tết", "N2");
        AddColumn(nameof(Payroll.ProjectBonus), "Thưởng dự án", "N2");
        AddColumn(nameof(Payroll.SeniorityAllowance), "Phụ cấp thâm niên", "N2");
        AddColumn(nameof(Payroll.ProjectAllowance), "Phụ cấp dự án", "N2");
        AddColumn(nameof(Payroll.NetSalary), "Lương thực nhận", "N2");
        AddColumn(nameof(Payroll.PositionAllowance), "Phụ cấp chức vụ", "N2");
        AddColumn(nameof(Payroll.Penalty), "Tiền phạt", "N2");
        AddColumn(nameof(Payroll.Status), "Trạng thái");
        penalty_rule.Name = "PenaltyRuleSelection";
        penalty_rule.SelectionChangeCommitted += (_, _) =>
        {
            var rule = penalty_rules.FirstOrDefault(q => q.Id == ChoiceId(penalty_rule));
            if (rule is null) return;
            _penalty.Value = rule.PenaltyAmount;
            penalty_reason.Text = rule.Name;
        };
        _grid.CellDoubleClick += async (_, e) => await OpenSalaryExplanationAsync(e);
        _grid.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
                e.ToolTipText = _grid.Rows[e.RowIndex].DataBoundItem is CompanyPayrollRow row
                    && _grid.Columns[e.ColumnIndex].DataPropertyName is nameof(CompanyPayrollRow.Note) or nameof(CompanyPayrollRow.Projects)
                        ? _grid.Columns[e.ColumnIndex].DataPropertyName==nameof(CompanyPayrollRow.Note)?row.Note:row.Projects
                        : "Nhấp đúp để xem nguồn và cách tính của khoản này.";
        };
        InitializeCompanyPayroll();
    }

    private async Task OpenSalaryExplanationAsync(DataGridViewCellEventArgs e)
    {
        if (!_grid.Enabled || e.RowIndex < 0 || e.ColumnIndex < 0) return;
        if(_grid.Rows[e.RowIndex].DataBoundItem is CompanyPayrollRow {IsSummary:true})
        {
            await OpenPayrollDetailsAsync();
            return;
        }
        if (GetPayrollRecord(_grid.Rows[e.RowIndex].DataBoundItem) is not Payroll payroll_record)
        {
            await OpenPayrollDetailsAsync();
            return;
        }
        string column = _grid.Columns[e.ColumnIndex].DataPropertyName;
        string[] components = [nameof(Payroll.BaseSalary), nameof(Payroll.WorkDays), nameof(Payroll.HolidayBonus),
            nameof(Payroll.ProjectBonus), nameof(Payroll.SeniorityAllowance), nameof(Payroll.ProjectAllowance),
            nameof(Payroll.PositionAllowance), nameof(Payroll.Penalty), nameof(Payroll.NetSalary)];
        if (!components.Contains(column)) { await OpenPayrollDetailsAsync(payroll_record); return; }
        await RunAsync(async () =>
        {
            var explanation = await _service.LayGiaiThichAsync(payroll_record, column);
            if (IsDisposed) return;
            using var dialog = new SalaryExplanationDialog(payroll_record, explanation);
            dialog.ShowDialog(TopLevelControl ?? this);
        });
    }

    // Mở bản ghi đang chọn, kể cả sau khi tìm kiếm hoặc sắp xếp bảng.
    private async Task OpenPayrollDetailsAsync(Payroll? record = null)
    {
        record??=Controls.OfType<CompanyPayrollEditDialog>().FirstOrDefault()?.SelectedPayroll;
        if (record is null && _grid.SelectedRows.Count != 1) return;
        var company_row=record is null?_grid.CurrentRow?.DataBoundItem as CompanyPayrollRow:null;
        if (record is null && company_row is {Payroll:null})
        {
            using var missing=new CompanyPayrollRowInfoDialog(company_row);
            missing.ShowDialog(TopLevelControl??this);
            return;
        }
        if ((record ?? GetPayrollRecord(_grid.CurrentRow?.DataBoundItem)) is not Payroll payroll_record) return;
        await RunAsync(async () =>
        {
            if(company_row is {AnnualSummary:{} year_summary})
            {
                var year_components=await _service.LayTatCaGiaiThichAsync(payroll_record);
                if(IsDisposed)return;
                using var year_detail=new PayrollDetailsDialog(payroll_record,year_components,year_summary,company_row,show_annual_first:true);
                year_detail.ShowDialog(TopLevelControl??this);
                return;
            }
            // Bảng chính ẩn các cột phụ; đọc đúng kỳ để hiển thị chúng trong popup.
            if(company_row is null || company_row.EmployeeId!=payroll_record.EmployeeId
                || company_row.SalaryMonth!=payroll_record.SalaryMonth || company_row.SalaryYear!=payroll_record.SalaryYear)
            {
                var context=await _service.CompanyPayroll.PreviewAsync(payroll_record.SalaryMonth,payroll_record.SalaryYear);
                company_row=context.Rows.FirstOrDefault(row=>row.EmployeeId==payroll_record.EmployeeId);
            }
            while(!IsDisposed)
            {
                var components=await _service.LayTatCaGiaiThichAsync(payroll_record);
                if(IsDisposed)return;
                var annual=AnnualPayrollBUS.Summarize(Records.OfType<Payroll>(),payroll_record.EmployeeId,payroll_record.SalaryYear);
                using var detail=new PayrollDetailsDialog(payroll_record,components,annual,company_row);
                if(company_row is not {IsSaved:false})detail.EnableEditing(_service);
                detail.ShowDialog(TopLevelControl??this);
                if(!detail.SavedChanges)break;
                var all=await _service.LayDanhSachAsync();
                if(IsDisposed)return;
                SetRecords(all);LoadStatusFilter(all);
                payroll_record=all.First(item=>item.Id==payroll_record.Id);
                var updated=await _service.CompanyPayroll.PreviewAsync(payroll_record.SalaryMonth,payroll_record.SalaryYear);
                company_row=updated.Rows.FirstOrDefault(item=>item.EmployeeId==payroll_record.EmployeeId);
                if(IsAddMode)await LoadCompanyCoreAsync();
            }
        });
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.XemMaKeTiepAsync();

    protected override async Task LoadRecordsAsync()
    {
        payroll_load_failed=false;
        try
        {
            penalty_rules = await _service.LayQuyDinhPhatAsync();
            await LoadProjectEntryOptionsAsync();
            BindChoices();
            BindChoices(penalty_rule, new List<LookupItem> { new() { Id = "", Name = "Không chọn / nhập tiền phạt thủ công" } }
                .Concat(penalty_rules.Select(q => new LookupItem { Id = q.Id, Name = $"{q.Id} - {q.Name} ({q.PenaltyAmount:N0} đ)" })).ToList());
            monthly_attendance_records = await _service.LayChamCongThangAsync();
            var employee_codes = new AutoCompleteStringCollection();
            employee_codes.AddRange(monthly_attendance_records.Select(item => item.EmployeeId).Distinct().Order().ToArray());
            _employee_code.AutoCompleteCustomSource = employee_codes;
            LoadMonthlyAttendanceSuggestions();
            var payroll_records = await _service.LayDanhSachAsync();
            SetRecords(payroll_records);
            LoadStatusFilter(payroll_records);
            await LoadCompanyPeriodAsync();
        }
        catch
        {
            payroll_load_failed=true;
            throw;
        }
    }

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Payroll item)
            return;

        _filling_employee = true;
        _auto_fill_timer.Stop(); _auto_fill_version++;
        _selected_id = item.Id;
        _employee_code.Text = item.EmployeeId;
        _position_allowance_employee_id=item.EmployeeId;
        ClearProjectEntry();
        var attendance_service=monthly_attendance_records.FirstOrDefault(c=>c.Id==item.MonthlyAttendanceId);
        _monthly_attendance.Text = attendance_service is null ? item.MonthlyAttendanceId : FormatAttendanceSuggestion(attendance_service);
        _position_allowance.Value = item.PositionAllowance;
        _penalty.Value = item.Penalty;
        penalty_rule.SelectedValue = item.PenaltyRuleId ?? "";
        _status.Text = item.Status;
        penalty_reason.Text = item.PenaltyReason;
        position_allowance_reason.Text = item.PositionAllowanceReason;
        ShowResult(item);
        _filling_employee = false;
    }

    protected override void ClearInputs()
    {
        _filling_employee = true;
        _auto_fill_timer.Stop(); _auto_fill_version++;
        if (IsAddMode && _company_panel is not null)
        {
            _filling_employee=false;
            return;
        }
        _employee_code.Clear();
        _position_allowance_employee_id="";
        _preview_state.Text="Nhập mã nhân viên để tự tính các khoản tiền theo kỳ lương.";
        _employee_name.PlaceholderText="Tự hiện theo mã nhân viên";
        _monthly_attendance.PlaceholderText="Tự tìm theo mã nhân viên và tháng/năm";
        _net_salary.PlaceholderText="Tự tính theo kỳ và quy định";
        ClearProjectEntry();
        _monthly_attendance.Clear();
        _position_allowance.Value = 0;
        _penalty.Value = 0;
        penalty_rule.SelectedValue = "";
        _status.Text = "Chờ chi trả";
        penalty_reason.Clear();
        position_allowance_reason.Clear();
        // Mở đúng kỳ công gần nhất đang có dữ liệu; tháng/năm vẫn hiện rõ và đổi được.
        var latest_period=monthly_attendance_records
            .Where(item=>item.Year<DateTime.Today.Year || item.Year==DateTime.Today.Year && item.Month<=DateTime.Today.Month)
            .OrderByDescending(item=>item.Year).ThenByDescending(item=>item.Month).FirstOrDefault();
        FillSalaryPeriod(latest_period?.Month??DateTime.Today.Month, latest_period?.Year??DateTime.Today.Year);
        ClearPayrollPreview();
        UpdateSalaryQuarter();
        _filling_employee = false;
    }

    private void ClearPayrollPreview()
    {
        _employee_name.Clear();
        _salary_quarter.Clear();
        _work_days.Clear();
        _base_salary.Clear();
        _holiday_bonus.Clear();
        _project_bonus.Clear();
        _seniority_allowance.Clear();
        _project_allowance.Clear();
        _net_salary.Clear();
    }

    private async Task PreviewAsync()
    {
        var result = _selected_id.Length>0 ? await _service.TinhLuongAsync(ChoiceId(),_position_allowance.Value,_penalty.Value,_status.Text,
            penalty_reason.Text,position_allowance_reason.Text,ChoiceId(penalty_rule)) : await _service.PayrollEntry.PreviewAsync(
            ChoiceId(), _position_allowance.Value, _penalty.Value, _status.Text,
            penalty_reason.Text, position_allowance_reason.Text, ChoiceId(penalty_rule), ReadProjectEntry());
        ShowResult(result);
    }

    private void ShowResult(Payroll item)
    {
        _employee_name.Text = item.EmployeeName;
        FillSalaryPeriod(item.SalaryMonth,item.SalaryYear);
        _salary_quarter.Text = item.SalaryQuarter.ToString();
        _work_days.Text = item.WorkDays.ToString("N2");
        _base_salary.Text = item.BaseSalary.ToString("N2");
        _holiday_bonus.Text = item.HolidayBonus.ToString("N2");
        _project_bonus.Text = item.ProjectBonus.ToString("N2");
        _seniority_allowance.Text = item.SeniorityAllowance.ToString("N2");
        _project_allowance.Text = item.ProjectAllowance.ToString("N2");
        _net_salary.Text = item.NetSalary.ToString("N2");
        _preview_state.Text=$"Đã tính kỳ {item.SalaryMonth:00}/{item.SalaryYear} — các ô kết quả chỉ để xem.";
        _preview_state.ForeColor=Color.FromArgb(22,128,96);
    }

    protected override Task<string> SaveRecordAsync()
    {
        string attendance_id=ChoiceId();
        if (_penalty.Value > 0 && string.IsNullOrWhiteSpace(penalty_reason.Text))
            throw new ArgumentException("Hãy nhập lý do phạt trước khi lưu bảng lương có tiền phạt.");
        return string.IsNullOrEmpty(_selected_id)
            ? _service.PayrollEntry.SaveAsync(attendance_id, _position_allowance.Value, _penalty.Value, _status.Text,
                penalty_reason.Text, position_allowance_reason.Text, ChoiceId(penalty_rule), ReadProjectEntry())
            : _service.SuaAsync(_selected_id, attendance_id, _position_allowance.Value, _penalty.Value, _status.Text,
                penalty_reason.Text, position_allowance_reason.Text, ChoiceId(penalty_rule));
    }

    protected override Task DeleteRecordAsync() => _service.XoaAsync(_selected_id);

    private static string FormatAttendanceSuggestion(MonthlyAttendance c) => $"{c.Id} - {c.EmployeeName} · {c.Month:00}/{c.Year}";

    private void LoadMonthlyAttendanceSuggestions()
    {
        attendance_suggestions.Clear();
        foreach(var c in monthly_attendance_records)
        {
            string name=c.EmployeeName.StartsWith(c.EmployeeId+" - ",StringComparison.OrdinalIgnoreCase)
                ? c.EmployeeName[(c.EmployeeId.Length+3)..] : c.EmployeeName;
            // Mỗi dòng đều có mã CCT để phân biệt một người có nhiều kỳ công.
            foreach(string suggestion in new[] {FormatAttendanceSuggestion(c),$"{c.EmployeeName} · {c.Month:00}/{c.Year} · {c.Id}",
                $"{name} · {c.Month:00}/{c.Year} · {c.Id}",$"{c.Month:00}/{c.Year} · {c.EmployeeName} · {c.Id}"})
                attendance_suggestions[suggestion]=c.Id;
        }
        var source=new AutoCompleteStringCollection();
        source.AddRange(attendance_suggestions.Keys.ToArray());
        _monthly_attendance.AutoCompleteCustomSource=source;
    }

    private MonthlyAttendance? MonthlyAttendanceInput()
    {
        string text_value=_monthly_attendance.Text.Trim();
        var attendance_service=monthly_attendance_records.FirstOrDefault(c=>string.Equals(c.Id,text_value,StringComparison.OrdinalIgnoreCase));
        if(attendance_service is not null) return attendance_service;
        return attendance_suggestions.TryGetValue(text_value,out string? id) ? monthly_attendance_records.FirstOrDefault(c=>c.Id==id) : null;
    }

    private void FillSalaryPeriod(int month,int year)
    {
        filling_period=true;
        try { _salary_month.Text=month.ToString(); _salary_year.Text=year.ToString(); }
        finally { filling_period=false; }
        UpdateSalaryQuarter();
    }

    private void ChangeSalaryPeriod()
    {
        if(filling_period) return;
        ScheduleAutoFill();
        UpdateSalaryQuarter();
    }

    private void UpdateSalaryQuarter() => _salary_quarter.Text =
        int.TryParse(_salary_month.Text.Trim(),out int month) && month is >=1 and <=12 ? ((month-1)/3+1).ToString() : "";

    private string ChoiceId()
    {
        if(!int.TryParse(_salary_month.Text.Trim(),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int month)
            || month is <1 or >12) throw new ArgumentException("Tháng lương phải là số từ 1 đến 12. Ví dụ: 9.");
        if(!int.TryParse(_salary_year.Text.Trim(),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int year)
            || year is <1753 or >9999) throw new ArgumentException("Năm lương phải từ 1753 đến 9999. Ví dụ: 2026.");
        if(string.IsNullOrEmpty(_selected_id)) CreationPeriodValidation.Period(month,year,"Kỳ bảng lương");
        var selected=MonthlyAttendanceInput() ?? throw new ArgumentException("Hãy nhập đúng mã CCT hoặc chọn một dòng gợi ý có nhân viên và tháng/năm.");
        // Khi đổi kỳ, lấy đúng công của cùng nhân viên; không dùng công tháng cũ để tính tháng mới.
        var matches_period=monthly_attendance_records.FirstOrDefault(c=>c.EmployeeId==selected.EmployeeId && c.Month==month && c.Year==year)
            ?? throw new ArgumentException($"Nhân viên {selected.EmployeeId} chưa có chấm công tháng {month:00}/{year}. Hãy lập chấm công tháng trước.");
        if(matches_period.Id!=selected.Id) _monthly_attendance.Text=FormatAttendanceSuggestion(matches_period);
        return matches_period.Id;
    }

    private static Control WithExample(Control o, string example)
    {
        var row=new TableLayoutPanel {ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));
        o.Dock=DockStyle.Fill; o.Margin=Padding.Empty;
        row.Controls.Add(o,0,0);
        row.Controls.Add(new Label {Text=example,Dock=DockStyle.Fill,ForeColor=Color.DimGray,
            TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(6,0,0,0),AutoEllipsis=true},1,0);
        return row;
    }
}
