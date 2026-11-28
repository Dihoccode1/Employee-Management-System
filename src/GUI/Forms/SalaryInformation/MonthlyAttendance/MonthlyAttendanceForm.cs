using BUS.HumanResources.Employees;
using BUS.SalaryInformation;
using DTO.SalaryInformation.MonthlyAttendance;

namespace GUI.Forms.SalaryInformation.MonthlyAttendance;

// Hiển thị và nhận thao tác chấm công theo tháng qua SalaryInformationService.cs.
internal sealed class MonthlyAttendanceForm : SalaryFormBase<MonthlyAttendanceDto>
{
    private readonly SalaryInformationService _service;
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
    private int _employee_id;

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình chấm công theo tháng.
    public MonthlyAttendanceForm(SalaryInformationService service, EmployeeService employee_service)
        : base("Thông tin chấm công tháng", "Ngày công tính lương",
            item => $"{item.EmployeeName} {item.Month:00}/{item.Year}", item => item.PayrollWorkDays)
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị chấm công theo tháng trước khi nhận thao tác.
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

        InitializeColumns();
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình chấm công theo tháng.
    protected override async Task LoadRecordsAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        SetRecords(await _service.GetMonthlyAttendanceAsync());
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    protected override void FillInputs()
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        if (Grid.CurrentRow?.DataBoundItem is not MonthlyAttendanceDto item)
            return;

        SelectedId = item.Id;
        _employee_id = item.EmployeeId;
        _employee_name.Text = item.EmployeeName;
        _month.Value = item.Month;
        _year.Value = item.Year;
        _standard_days.Value = item.StandardWorkDays;
        ShowResult(item);
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    protected override void ClearInputs()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        _employee_id = 0;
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

    // TƯ DUY: Hiển thị kết quả tính từ dữ liệu đang nhập mà người dùng có thể xem trước.
    private async Task PreviewAsync()
    {
        // Bước 1: Dùng thông tin của kỳ và các khoản hiện tại để cập nhật ô kết quả.
        var result = await _service.CalculateMonthlyAttendanceAsync(
            _employee_id, (int)_month.Value, (int)_year.Value, _standard_days.Value);
        ShowResult(result);
    }

    // TƯ DUY: Hiển thị kết quả tính từ dữ liệu đang nhập mà người dùng có thể xem trước.
    private void ShowResult(MonthlyAttendanceDto item)
    {
        // Bước 1: Dùng thông tin của kỳ và các khoản hiện tại để cập nhật ô kết quả.
        _actual_work_days.Text = item.ActualWorkDays.ToString("N2");
        _paid_leave_days.Text = item.PaidLeaveDays.ToString("N2");
        _unpaid_leave_days.Text = item.UnpaidLeaveDays.ToString("N2");
        _approved_leave_days.Text = item.ApprovedLeaveDays.ToString("N2");
        _unapproved_leave_days.Text = item.UnapprovedLeaveDays.ToString("N2");
        _overtime_hours.Text = item.OvertimeHours.ToString("N2");
        _payroll_work_days.Text = item.PayrollWorkDays.ToString("N2");
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected override Task<int> SaveRecordAsync()
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        return _service.SaveMonthlyAttendanceAsync(
        SelectedId, _employee_id, (int)_month.Value, (int)_year.Value, _standard_days.Value);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chấm công theo tháng.
    protected override Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _service.DeleteMonthlyAttendanceAsync(SelectedId);
    }

    // TƯ DUY: Thiết lập các cột hiển thị chấm công tháng.
    private void InitializeColumns()
    {
        // Bước 1: Đặt tiêu đề, trường dữ liệu và định dạng theo thứ tự ban đầu.
        AddColumn(nameof(MonthlyAttendanceDto.Id), "Mã");
        AddColumn(nameof(MonthlyAttendanceDto.EmployeeName), "Nhân viên");
        AddColumn(nameof(MonthlyAttendanceDto.Month), "Tháng");
        AddColumn(nameof(MonthlyAttendanceDto.Year), "Năm");
        AddColumn(nameof(MonthlyAttendanceDto.StandardWorkDays), "Ngày công chuẩn", "N2");
        AddColumn(nameof(MonthlyAttendanceDto.ActualWorkDays), "Ngày đi làm", "N2");
        AddColumn(nameof(MonthlyAttendanceDto.PaidLeaveDays), "Nghỉ hưởng lương", "N2");
        AddColumn(nameof(MonthlyAttendanceDto.UnpaidLeaveDays), "Nghỉ không lương", "N2");
        AddColumn(nameof(MonthlyAttendanceDto.ApprovedLeaveDays), "Nghỉ có phép", "N2");
        AddColumn(nameof(MonthlyAttendanceDto.UnapprovedLeaveDays), "Nghỉ không phép", "N2");
        AddColumn(nameof(MonthlyAttendanceDto.OvertimeHours), "Giờ tăng ca", "N2");
        AddColumn(nameof(MonthlyAttendanceDto.PayrollWorkDays), "Ngày công tính lương", "N2");
    }
}
