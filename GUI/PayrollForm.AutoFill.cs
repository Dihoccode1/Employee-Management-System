using DAO;

namespace GUI;

internal sealed partial class PayrollForm
{
    private void ScheduleAutoFill()
    {
        if (_filling_employee || filling_period || IsBusy || IsDisposed) return;
        _auto_fill_version++;
        _auto_fill_timer.Stop();
        ClearPayrollPreview();
        _monthly_attendance.Clear();
        UpdateSalaryQuarter();
        _preview_state.ForeColor=Color.FromArgb(24,90,140);
        _preview_state.Text=string.IsNullOrWhiteSpace(_employee_code.Text)
            ? "Nhập mã nhân viên để tự tính các khoản tiền theo kỳ lương." : "Đang tính tiền theo mã nhân viên và kỳ lương...";
        if (!string.IsNullOrWhiteSpace(_employee_code.Text)) _auto_fill_timer.Start();
    }

    private async Task AutoFillAsync(int version)
    {
        if (IsBusy || IsDisposed) return;
        string code = _employee_code.Text.Trim().ToUpperInvariant();
        bool IsCurrent() => !IsDisposed && !IsBusy && version == _auto_fill_version;
        try
        {
            var profile = await _service.LayHoSoNhanVienAsync(code);
            if (!IsCurrent()) return;
            if (profile is null)
            {
                _employee_name.PlaceholderText = "Không tìm thấy mã nhân viên này";
                _preview_state.Text="Không tìm thấy mã nhân viên. Nhập đầy đủ mã, ví dụ NV001.";
                return;
            }
            // Đổi nhân viên thì điền đúng phụ cấp chức vụ của người đó, không giữ tiền người trước.
            if (!string.Equals(_position_allowance_employee_id,code,StringComparison.OrdinalIgnoreCase))
            {
                _filling_employee=true;
                try { _position_allowance.Value=profile.StandardPositionAllowance; _position_allowance_employee_id=code; }
                finally { _filling_employee=false; }
            }
            _employee_name.Text = $"{profile.EmployeeId} - {profile.EmployeeName}";
            _base_salary.Text = profile.BaseSalary.ToString("N2");
            if (!int.TryParse(_salary_month.Text, out int month) || month is < 1 or > 12
                || !int.TryParse(_salary_year.Text, out int year) || year is < 1753 or > 9999)
            {
                _preview_state.Text="Nhập tháng từ 1–12 và năm hợp lệ để tính tiền.";
                return;
            }
            var attendance = monthly_attendance_records.FirstOrDefault(item =>
                string.Equals(item.EmployeeId, code, StringComparison.OrdinalIgnoreCase) && item.Month == month && item.Year == year);
            if (attendance is null)
            {
                _monthly_attendance.PlaceholderText = $"{code} chưa có công tháng {month:00}/{year}";
                _preview_state.ForeColor=Color.FromArgb(168,88,0);
                _preview_state.Text=$"Chưa có công tháng {month:00}/{year}. Chọn kỳ đã có công để tính các khoản còn lại.";
                return;
            }
            _monthly_attendance.Text = FormatAttendanceSuggestion(attendance);
            _work_days.Text = attendance.PayrollWorkDays.ToString("N2");
            var preview = _selected_id.Length>0 ? await _service.TinhLuongAsync(attendance.Id,_position_allowance.Value,_penalty.Value,_status.Text,
                penalty_reason.Text,position_allowance_reason.Text,ChoiceId(penalty_rule)) : await _service.PayrollEntry.PreviewAsync(attendance.Id, _position_allowance.Value, _penalty.Value,
                _status.Text, penalty_reason.Text, position_allowance_reason.Text, ChoiceId(penalty_rule), ReadProjectEntry());
            if (IsCurrent()) ShowResult(preview);
        }
        catch (Exception error)
        {
            if (!IsCurrent()) return;
            _net_salary.Clear();
            _net_salary.PlaceholderText = error is ArgumentException or InvalidOperationException
                ? error.Message : "Không tải được thông tin lương. Hãy thử Tính lương hoặc Tải lại.";
            _preview_state.ForeColor=Color.FromArgb(168,88,0);
            _preview_state.Text=_net_salary.PlaceholderText;
        }
    }
}
