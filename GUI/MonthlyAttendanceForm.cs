using BUS;
using DAO;

namespace GUI;

internal sealed class MonthlyAttendanceForm : SalaryFormBase<MonthlyAttendance>
{
    private readonly MonthlyAttendanceService _service;
    private readonly TextBox _employee_name = OutputBox();
    private readonly NumericUpDown _month = IntegerBox(1, 12, DateTime.Today.Month);
    private readonly NumericUpDown _year = IntegerBox(1753, 9999, DateTime.Today.Year);
    private readonly NumericUpDown _standard_days = NumberBox(31);
    private readonly TextBox _actual_work_days = OutputBox();
    private readonly TextBox _paid_leave_days = OutputBox();
    private readonly TextBox _unpaid_leave_days = OutputBox();
    private readonly TextBox _approved_leave_days = OutputBox();
    private readonly TextBox _unapproved_leave_days = OutputBox();
    private readonly TextBox _overtime_hours = OutputBox();
    private readonly TextBox _payroll_work_days = OutputBox();
    private string _employee_id = string.Empty;

    public MonthlyAttendanceForm(MonthlyAttendanceService service, EmployeeService employee_service)
        : base("Thông tin chấm công tháng", "Ngày công tính lương",
            item => $"{item.Id} {item.EmployeeName} {item.Month:00}/{item.Year}", item => item.PayrollWorkDays)
    {
        _service = service;
        AddField("Nhân viên", EmployeeField(employee_service, _employee_name, id => _employee_id = id));
        AddField("Tháng", _month);
        AddField("Năm", _year);
        AddField("Ngày công chuẩn", _standard_days);
        AddField("Ngày đi làm", _actual_work_days);
        AddField("Nghỉ hưởng lương", _paid_leave_days);
        AddField("Nghỉ không lương", _unpaid_leave_days);
        AddField("Nghỉ có phép", _approved_leave_days);
        AddField("Nghỉ không phép", _unapproved_leave_days);
        AddField("Giờ tăng ca", _overtime_hours);
        AddField("Ngày công tính lương", _payroll_work_days);
        AddButton("Tổng hợp công", PreviewAsync);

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

    protected override async Task LoadRecordsAsync() => SetRecords(await _service.GetAllAsync());

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MonthlyAttendance item)
            return;

        _selected_id = item.Id;
        _employee_id = item.EmployeeId;
        _employee_name.Text = item.EmployeeName;
        _month.Value = item.Month;
        _year.Value = item.Year;
        _standard_days.Value = item.StandardWorkDays;
        ShowResult(item);
    }

    protected override void ClearInputs()
    {
        _employee_id = string.Empty;
        _employee_name.Clear();
        _month.Value = DateTime.Today.Month;
        _year.Value = DateTime.Today.Year;
        _standard_days.Value = 0;
        _actual_work_days.Clear();
        _paid_leave_days.Clear();
        _unpaid_leave_days.Clear();
        _approved_leave_days.Clear();
        _unapproved_leave_days.Clear();
        _overtime_hours.Clear();
        _payroll_work_days.Clear();
    }

    private async Task PreviewAsync()
    {
        var result = await _service.CalculateAsync(
            _employee_id, (int)_month.Value, (int)_year.Value, _standard_days.Value);
        ShowResult(result);
    }

    private void ShowResult(MonthlyAttendance item)
    {
        _actual_work_days.Text = item.ActualWorkDays.ToString("N2");
        _paid_leave_days.Text = item.PaidLeaveDays.ToString("N2");
        _unpaid_leave_days.Text = item.UnpaidLeaveDays.ToString("N2");
        _approved_leave_days.Text = item.ApprovedLeaveDays.ToString("N2");
        _unapproved_leave_days.Text = item.UnapprovedLeaveDays.ToString("N2");
        _overtime_hours.Text = item.OvertimeHours.ToString("N2");
        _payroll_work_days.Text = item.PayrollWorkDays.ToString("N2");
    }

    protected override Task<string> SaveRecordAsync() => _service.SaveAsync(
        _selected_id, _employee_id, (int)_month.Value, (int)_year.Value, _standard_days.Value);

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(_selected_id);
}
