using BUS.SalaryInformation;
using DTO.ProjectManagement;
using DTO.SalaryInformation.Payroll;

namespace GUI.Forms.SalaryInformation.Payroll;

internal sealed class PayrollForm : SalaryFormBase<PayrollDto>
{
    private readonly SalaryInformationService _service;
    private readonly ComboBox _monthly_attendance = ChoiceBox();
    private readonly NumericUpDown _position_allowance = NumberBox(MaximumMoney);
    private readonly NumericUpDown _penalty = NumberBox(MaximumMoney);
    private readonly TextBox _status = TextBoxFor(50);
    private readonly TextBox _employee_name = OutputBox();
    private readonly TextBox _salary_month = OutputBox();
    private readonly TextBox _salary_year = OutputBox();
    private readonly TextBox _salary_quarter = OutputBox();
    private readonly TextBox _work_days = OutputBox();
    private readonly TextBox _base_salary = OutputBox();
    private readonly TextBox _holiday_bonus = OutputBox();
    private readonly TextBox _project_bonus = OutputBox();
    private readonly TextBox _seniority_allowance = OutputBox();
    private readonly TextBox _project_allowance = OutputBox();
    private readonly TextBox _net_salary = OutputBox();

    public PayrollForm(SalaryInformationService service)
        : base("Bảng lương", "Lương thực nhận",
            item => $"{item.EmployeeName} {item.SalaryMonth:00}/{item.SalaryYear} {item.Status}", item => item.NetSalary)
    {
        _service = service;
        AddField("Chấm công tháng", _monthly_attendance);
        AddField("Phụ cấp chức vụ", _position_allowance);
        AddField("Tiền phạt", _penalty);
        AddField("Trạng thái", _status);
        AddField("Nhân viên", _employee_name);
        AddField("Tháng", _salary_month);
        AddField("Năm", _salary_year);
        AddField("Quý", _salary_quarter);
        AddField("Ngày công", _work_days);
        AddField("Lương cơ bản", _base_salary);
        AddField("Thưởng lễ/Tết", _holiday_bonus);
        AddField("Thưởng dự án", _project_bonus);
        AddField("Phụ cấp thâm niên", _seniority_allowance);
        AddField("Phụ cấp dự án", _project_allowance);
        AddField("Lương thực nhận", _net_salary);
        AddButton("Tính lương", PreviewAsync);

        AddColumn(nameof(PayrollDto.Id), "Mã");
        AddColumn(nameof(PayrollDto.EmployeeName), "Nhân viên");
        AddColumn(nameof(PayrollDto.SalaryMonth), "Tháng");
        AddColumn(nameof(PayrollDto.SalaryYear), "Năm");
        AddColumn(nameof(PayrollDto.SalaryQuarter), "Quý");
        AddColumn(nameof(PayrollDto.WorkDays), "Ngày công", "N2");
        AddColumn(nameof(PayrollDto.BaseSalary), "Lương cơ bản", "N2");
        AddColumn(nameof(PayrollDto.HolidayBonus), "Thưởng lễ/Tết", "N2");
        AddColumn(nameof(PayrollDto.ProjectBonus), "Thưởng dự án", "N2");
        AddColumn(nameof(PayrollDto.SeniorityAllowance), "Phụ cấp thâm niên", "N2");
        AddColumn(nameof(PayrollDto.ProjectAllowance), "Phụ cấp dự án", "N2");
        AddColumn(nameof(PayrollDto.NetSalary), "Lương thực nhận", "N2");
        AddColumn(nameof(PayrollDto.PositionAllowance), "Phụ cấp chức vụ", "N2");
        AddColumn(nameof(PayrollDto.Penalty), "Tiền phạt", "N2");
        AddColumn(nameof(PayrollDto.Status), "Trạng thái");
    }

    protected override async Task LoadRecordsAsync()
    {
        var records = await _service.GetMonthlyAttendanceAsync();
        BindChoices(_monthly_attendance, records.Select(item => new LookupDto
        {
            Id = item.Id, Name = $"{item.EmployeeName} · {item.Month:00}/{item.Year}"
        }).ToList());
        SetRecords(await _service.GetPayrollAsync());
    }

    protected override void FillInputs()
    {
        if (Grid.CurrentRow?.DataBoundItem is not PayrollDto item)
            return;

        SelectedId = item.Id;
        _monthly_attendance.SelectedValue = item.MonthlyAttendanceId;
        _position_allowance.Value = item.PositionAllowance;
        _penalty.Value = item.Penalty;
        _status.Text = item.Status;
        ShowResult(item);
    }

    protected override void ClearInputs()
    {
        _monthly_attendance.SelectedIndex = -1;
        _position_allowance.Value = 0;
        _penalty.Value = 0;
        _status.Text = "Chờ chi trả";
        _employee_name.Clear();
        _salary_month.Clear();
        _salary_year.Clear();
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
        var result = await _service.CalculatePayrollAsync(
            ChoiceId(_monthly_attendance), _position_allowance.Value, _penalty.Value, _status.Text);
        ShowResult(result);
    }

    private void ShowResult(PayrollDto item)
    {
        _employee_name.Text = item.EmployeeName;
        _salary_month.Text = item.SalaryMonth.ToString();
        _salary_year.Text = item.SalaryYear.ToString();
        _salary_quarter.Text = item.SalaryQuarter.ToString();
        _work_days.Text = item.WorkDays.ToString("N2");
        _base_salary.Text = item.BaseSalary.ToString("N2");
        _holiday_bonus.Text = item.HolidayBonus.ToString("N2");
        _project_bonus.Text = item.ProjectBonus.ToString("N2");
        _seniority_allowance.Text = item.SeniorityAllowance.ToString("N2");
        _project_allowance.Text = item.ProjectAllowance.ToString("N2");
        _net_salary.Text = item.NetSalary.ToString("N2");
    }

    protected override Task<int> SaveRecordAsync() => _service.SavePayrollAsync(
        SelectedId, ChoiceId(_monthly_attendance), _position_allowance.Value, _penalty.Value, _status.Text);

    protected override Task DeleteRecordAsync() => _service.DeletePayrollAsync(SelectedId);
}
