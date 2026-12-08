using System.Globalization;
using DAO;

namespace BUS;

// Đối chiếu đúng kỳ/nhân viên; ưu tiên nguồn đã chụp khi tính và lưu bảng lương.
public sealed class SalaryExplanationBUS(PayrollInputsDAO data, MonthlyAttendanceDAO monthly_attendance)
{
    public async Task<SalaryComponentExplanation> GetAsync(Payroll payroll_record, string property)
    {
        ArgumentNullException.ThrowIfNull(payroll_record);
        return Explain(payroll_record, property, await GetSourceAsync(payroll_record));
    }

    // Cửa sổ tổng quan tải nguồn một lần cho tất cả khoản của cùng bảng lương.
    public async Task<List<SalaryComponentExplanation>> GetAllAsync(Payroll payroll_record)
    {
        ArgumentNullException.ThrowIfNull(payroll_record);
        var source = await GetSourceAsync(payroll_record);
        string[] components = [nameof(Payroll.BaseSalary), nameof(Payroll.WorkDays),
            nameof(Payroll.HolidayBonus), nameof(Payroll.ProjectBonus), nameof(Payroll.PositionAllowance),
            nameof(Payroll.SeniorityAllowance), nameof(Payroll.ProjectAllowance), nameof(Payroll.Penalty),
            nameof(Payroll.NetSalary)];
        return components.Select(column => Explain(payroll_record, column, source)).ToList();
    }

    private async Task<PayrollSourceDetails> GetSourceAsync(Payroll payroll_record)
    {
        if (payroll_record.SourceDetails is { } saved) return saved;
        var period = SalaryValidation.MonthRange(payroll_record.SalaryMonth, payroll_record.SalaryYear);
        return new PayrollSourceDetails
        {
            EmployeeProfile = await data.GetPayrollProfileAsync(payroll_record.EmployeeId) ?? new PayrollEmployeeProfile(),
            MonthlyAttendance = await monthly_attendance.GetByCodeAsync(payroll_record.MonthlyAttendanceId),
            Allowance = await data.GetAllowancesAsync(payroll_record.EmployeeId, period.StartDate, period.EndDate),
            Rewards = await data.GetRewardsAsync(payroll_record.EmployeeId, period.StartDate, period.EndDate),
            PenaltyRule = payroll_record.PenaltyRule
        };
    }

    private static SalaryComponentExplanation Explain(Payroll payroll_record, string property, PayrollSourceDetails source)
    {
        bool saved = payroll_record.SourceDetails is not null;
        SalaryComponentExplanation CreateNew(string name, decimal number, string explanation, params string[] column) => new()
        {
            Title = name, SavedAmount = number, Explanation = explanation, Columns = column.ToList(), HasSavedSource = saved
        };
        SalaryComponentExplanation result;
        switch (property)
        {
            case nameof(Payroll.HolidayBonus):
            case nameof(Payroll.ProjectBonus):
                bool project_bonus = property == nameof(Payroll.ProjectBonus);
                result = CreateNew(project_bonus ? "Chi tiết thưởng dự án" : "Chi tiết thưởng lễ/Tết và thưởng khác",
                    project_bonus ? payroll_record.ProjectBonus : payroll_record.HolidayBonus,
                    project_bonus ? "Cộng các khoản thưởng có mã dự án, ngày thưởng nằm trong tháng lương."
                        : "Cộng các khoản thưởng không gắn dự án trong tháng, gồm thưởng lễ/Tết, chuyên cần hoặc khoản khác theo chứng từ.",
                    "Mã thưởng", "Mã quy định", "Quy định thưởng", "Mã dự án", "Dự án", "Ngày thưởng", "Lý do", "Số tiền (đ)");
                var regular = source.Rewards.Where(t => (t.ProjectId is not null) == project_bonus).ToList();
                foreach (var t in regular)
                    result.Rows.Add([t.Id, t.RewardRuleId, t.RuleName, t.ProjectId, t.ProjectName,
                        t.RewardDate, Reason(t.Reason), t.RewardAmount]);
                result.SourceTotal = regular.Sum(t => t.RewardAmount);
                break;

            case nameof(Payroll.SeniorityAllowance):
            case nameof(Payroll.ProjectAllowance):
                bool project_allowance = property == nameof(Payroll.ProjectAllowance);
                result = CreateNew(project_allowance ? "Chi tiết phụ cấp dự án" : "Chi tiết phụ cấp thâm niên",
                    project_allowance ? payroll_record.ProjectAllowance : payroll_record.SeniorityAllowance,
                    "Cộng các khoản phụ cấp có thời gian hiệu lực giao với tháng lương. "
                        + (project_allowance ? "Chỉ lấy các khoản gắn mã dự án."
                            : $"Chỉ lấy các khoản không gắn dự án. Ngày vào làm: {source.EmployeeProfile.HireDate:dd/MM/yyyy}."),
                    "Mã phụ cấp", "Mã quy định", "Quy định phụ cấp", "Mã dự án", "Dự án", "Từ ngày", "Đến ngày", "Lý do", "Số tiền (đ)");
                var allowance_item = source.Allowance.Where(p => (p.ProjectId is not null) == project_allowance).ToList();
                foreach (var p in allowance_item)
                    result.Rows.Add([p.Id, p.AllowanceRuleId, p.RuleName, p.ProjectId, p.ProjectName,
                        p.StartDate, p.EndDate, Reason(p.Reason), p.AllowanceAmount]);
                result.SourceTotal = allowance_item.Sum(p => p.AllowanceAmount);
                break;

            case nameof(Payroll.PositionAllowance):
                result = CreateNew("Chi tiết phụ cấp chức vụ", payroll_record.PositionAllowance,
                    "Phụ cấp chức vụ là số tiền được nhập khi lập bảng lương. Mức của chức vụ là căn cứ tham khảo, không tự thay thế số đã lưu.",
                    "Mã chức vụ", "Chức vụ", "Mức theo chức vụ (đ)", "Số tiền đã lưu (đ)", "Lý do / ghi chú");
                string reason = payroll_record.PositionAllowanceReason;
                if (string.IsNullOrWhiteSpace(reason))
                    reason = payroll_record.PositionAllowance == source.EmployeeProfile.StandardPositionAllowance
                        ? "Số đã lưu bằng mức phụ cấp của chức vụ trong nguồn đối chiếu."
                        : "Số nhập khi lập bảng lương khác mức chức vụ; chưa lưu lý do điều chỉnh.";
                result.Rows.Add([source.EmployeeProfile.PositionId, source.EmployeeProfile.PositionName,
                    source.EmployeeProfile.StandardPositionAllowance, payroll_record.PositionAllowance, reason]);
                break;

            case nameof(Payroll.Penalty):
                result = CreateNew("Chi tiết tiền phạt", payroll_record.Penalty,
                    "Tiền phạt được nhập khi lập bảng lương; không tự suy ra nguyên nhân từ ngày nghỉ hoặc số tiền.",
                    "Căn cứ", "Chi tiết", "Số tiền (đ)");
                string penalty_reason = payroll_record.Penalty == 0 ? NoRecordedComponent(payroll_record, property) : string.IsNullOrWhiteSpace(payroll_record.PenaltyReason)
                    ? "Chưa có lý do phạt được lưu. Cần bổ sung ở màn hình Sửa bảng lương." : payroll_record.PenaltyReason;
                result.Rows.Add([payroll_record.Id, penalty_reason, payroll_record.Penalty]);
                var penalty_rule = source.PenaltyRule ?? payroll_record.PenaltyRule;
                if (penalty_rule is not null)
                    result.Rows.Add([penalty_rule.Id,
                        $"Quy định: {penalty_rule.Name}. Mức tham khảo: {Number(penalty_rule.PenaltyAmount)} đ. "
                        + $"Hiệu lực: {penalty_rule.EffectiveDate:dd/MM/yyyy}. {penalty_rule.Description} "
                        + "Số tiền áp dụng là khoản đã lưu ở dòng bảng lương.", null]);
                if (source.MonthlyAttendance is { } attendance_service)
                    result.Rows.Add([attendance_service.Id, $"Chấm công tham khảo: {attendance_service.UnapprovedLeaveDays:N2} ngày nghỉ không phép; "
                        + $"{attendance_service.UnpaidLeaveDays:N2} ngày nghỉ không lương. Đây không phải lý do phạt nếu chưa được ghi nhận.", null]);
                result.SourceTotal = payroll_record.Penalty;
                break;

            case nameof(Payroll.BaseSalary):
                result = CreateNew("Chi tiết lương cơ bản", payroll_record.BaseSalary,
                    "Lương cơ bản được lấy từ hồ sơ nhân viên khi tính lương, trước khi quy đổi theo ngày công.",
                    "Mã nhân viên", "Nhân viên", "Ngày vào làm", "Mã chức vụ", "Chức vụ", "Lương trong nguồn (đ)");
                result.Rows.Add([payroll_record.EmployeeId, source.EmployeeProfile.EmployeeName, source.EmployeeProfile.HireDate,
                    source.EmployeeProfile.PositionId, source.EmployeeProfile.PositionName, source.EmployeeProfile.BaseSalary]);
                result.SourceTotal = source.EmployeeProfile.BaseSalary;
                break;

            case nameof(Payroll.WorkDays):
                result = new SalaryComponentExplanation
                {
                    Title = "Chi tiết ngày công tính lương", SavedAmount = payroll_record.WorkDays, Unit = "ngày", HasSavedSource = saved,
                    Explanation = "Công tính lương = ngày đi làm + ngày nghỉ hưởng lương. Giờ tăng ca được theo dõi riêng, không tự cộng thành ngày công.",
                    Columns = ["Mã công tháng", "Công chuẩn", "Đi làm", "Nghỉ hưởng lương", "Nghỉ không lương", "Nghỉ không phép", "Giờ tăng ca", "Công tính lương"]
                };
                if (source.MonthlyAttendance is { } c)
                {
                    result.Rows.Add([c.Id, c.StandardWorkDays, c.ActualWorkDays, c.PaidLeaveDays,
                        c.UnpaidLeaveDays, c.UnapprovedLeaveDays, c.OvertimeHours, c.PayrollWorkDays]);
                    result.SourceTotal = c.PayrollWorkDays;
                }
                break;

            case nameof(Payroll.NetSalary):
                result = CreateNew("Giải thích lương thực nhận", payroll_record.NetSalary,
                    "Thực nhận = lương theo công + thưởng lễ/Tết, thưởng khác + thưởng dự án + các phụ cấp − tiền phạt.",
                    "Khoản", "Cách tính / căn cứ", "Số tiền (đ)");
                decimal attendance_salary;
                if (source.MonthlyAttendance is { StandardWorkDays: > 0 } m)
                {
                    attendance_salary = SalaryValidation.Round(payroll_record.BaseSalary * payroll_record.WorkDays / m.StandardWorkDays);
                    result.Rows.Add(["Lương theo ngày công", $"{Number(payroll_record.BaseSalary)} × {Number(payroll_record.WorkDays)} / {Number(m.StandardWorkDays)}", attendance_salary]);
                }
                else
                {
                    attendance_salary = payroll_record.NetSalary - payroll_record.HolidayBonus - payroll_record.ProjectBonus - payroll_record.PositionAllowance - payroll_record.SeniorityAllowance - payroll_record.ProjectAllowance + payroll_record.Penalty;
                    result.Rows.Add(["Lương theo ngày công", "Không còn công chuẩn nguồn; phần lương này được suy ra từ tổng đã lưu.", attendance_salary]);
                }
                result.Rows.Add(["Thưởng lễ/Tết và khác", "Nhấp đúp cột thưởng để xem từng mã và lý do.", payroll_record.HolidayBonus]);
                result.Rows.Add(["Thưởng dự án", "Nhấp đúp cột thưởng dự án để xem mã và tên dự án.", payroll_record.ProjectBonus]);
                result.Rows.Add(["Phụ cấp chức vụ", payroll_record.PositionAllowanceReason, payroll_record.PositionAllowance]);
                result.Rows.Add(["Phụ cấp thâm niên", "Các khoản phụ cấp không gắn dự án.", payroll_record.SeniorityAllowance]);
                result.Rows.Add(["Phụ cấp dự án", "Các khoản phụ cấp gắn dự án.", payroll_record.ProjectAllowance]);
                result.Rows.Add(["Tiền phạt (trừ)", Reason(payroll_record.PenaltyReason), -payroll_record.Penalty]);
                result.SourceTotal = attendance_salary + payroll_record.HolidayBonus + payroll_record.ProjectBonus + payroll_record.PositionAllowance + payroll_record.SeniorityAllowance + payroll_record.ProjectAllowance - payroll_record.Penalty;
                break;

            default:
                throw new ArgumentException("Cột này không phải khoản lương cần giải thích.");
        }
        result.Property = property;
        if (result.Rows.Count == 0 && result.SavedAmount != 0)
            result.PeriodNotice = $"Tháng {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} đã ghi nhận {ComponentName(property)} "
                + $"{Number(result.SavedAmount)} {result.Unit}, nhưng chưa có chi tiết nguồn để đối chiếu.";
        else if (result.Rows.Count == 0 && property == nameof(Payroll.WorkDays))
            result.PeriodNotice = $"Tháng {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} chưa có dữ liệu chấm công tháng để đối chiếu.";
        else if (result.SavedAmount == 0)
            result.PeriodNotice = NoRecordedComponent(payroll_record, property);
        result.SourceNote = saved ? "Nguồn đã được lưu cùng bảng lương tại lần tính/lưu gần nhất."
            : "Bảng lương cũ chưa lưu chi tiết nguồn. Đang đối chiếu với chứng từ và hồ sơ hiện tại; dữ liệu có thể đã thay đổi.";
        if (result.SourceTotal is decimal total && total != result.SavedAmount)
            result.SourceNote += $" Tổng nguồn {Number(total)} {result.Unit} khác số đã lưu {Number(result.SavedAmount)} {result.Unit}. Không tự sửa số tiền bảng lương.";
        return result;
    }

    private static string Reason(string text_value) => string.IsNullOrWhiteSpace(text_value) ? "Chưa ghi lý do." : text_value;
    private static string NoRecordedComponent(Payroll payroll_record, string property) =>
        $"Tháng {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} không phát sinh {ComponentName(property)} trong bảng lương này.";

    private static string ComponentName(string property) => property switch
    {
        nameof(Payroll.HolidayBonus) => "thưởng lễ/Tết hoặc thưởng khác",
        nameof(Payroll.ProjectBonus) => "thưởng dự án",
        nameof(Payroll.PositionAllowance) => "phụ cấp chức vụ",
        nameof(Payroll.SeniorityAllowance) => "phụ cấp thâm niên",
        nameof(Payroll.ProjectAllowance) => "phụ cấp dự án",
        nameof(Payroll.Penalty) => "tiền phạt",
        nameof(Payroll.WorkDays) => "ngày công tính lương",
        nameof(Payroll.BaseSalary) => "lương cơ bản",
        _ => "lương thực nhận"
    };
    private static string Number(decimal number) => number.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"));
}
