using System.Collections;
using System.Text.RegularExpressions;
using DAO;

namespace BUS;

public static class PayrollSearchBUS
{
    private static readonly Regex rule_id_in_reason = new(@"\bQDP[0-9]+\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    public static List<Payroll> Search(ArrayList source, PayrollSearchFilter filter, string quick_keyword = "")
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (!Enum.IsDefined(filter.Join)) throw new ArgumentException("Cách ghép điều kiện không hợp lệ.");
        if (!Enum.IsDefined(filter.PenaltyReason)) throw new ArgumentException("Lựa chọn lý do phạt không hợp lệ.");
        string rule_id = (filter.PenaltyRuleId ?? "").Trim();
        if (filter.PenaltyReason == PenaltyReasonMatchMode.AccordingToRule && (rule_id.Length > 25 || !Regex.IsMatch(rule_id,@"^QDP[0-9]+$",RegexOptions.IgnoreCase)))
            throw new ArgumentException("Hãy chọn quy định phạt hợp lệ.");
        if (filter.Month is < 1 or > 12) throw new ArgumentException("Tháng phải từ 1 đến 12.");
        if (filter.Year is < 1753 or > 9999) throw new ArgumentException("Năm phải từ 1753 đến 9999.");
        if (filter.Quarter is < 1 or > 4) throw new ArgumentException("Quý phải từ 1 đến 4.");
        if (filter.Month is int month && filter.Quarter is int quarter && (month - 1) / 3 + 1 != quarter)
            throw new ArgumentException("Tháng đã chọn không thuộc quý đã chọn.");
        foreach (var (number, label) in new[] { (filter.PenaltyFrom, "Tiền phạt từ"), (filter.PenaltyTo, "Tiền phạt đến"),
            (filter.NetSalaryFrom, "Lương thực nhận từ"), (filter.NetSalaryTo, "Lương thực nhận đến") })
            if (number is decimal value) SalaryValidation.Number(value, label, SalaryValidation.MaximumMoney);
        if (filter.PenaltyFrom > filter.PenaltyTo) throw new ArgumentException("Tiền phạt từ không được lớn hơn tiền phạt đến.");
        if (filter.NetSalaryFrom > filter.NetSalaryTo) throw new ArgumentException("Lương thực nhận từ không được lớn hơn lương thực nhận đến.");

        string keyword = (filter.Keyword ?? "").Trim(), employee_id = (filter.EmployeeId ?? "").Trim();
        string status = (filter.Status ?? "").Trim();
        string quick = (quick_keyword ?? "").Trim();
        var conditions = new List<Func<Payroll, bool>>();
        if (keyword.Length > 0) conditions.Add(payroll_record => ContainsText(Text(payroll_record), keyword));
        if (employee_id.Length > 0) conditions.Add(payroll_record => ContainsText(payroll_record.EmployeeId, employee_id));
        if (status.Length > 0) conditions.Add(payroll_record => string.Equals(payroll_record.Status.Trim(), status, StringComparison.OrdinalIgnoreCase));
        if (filter.PenaltyReason != PenaltyReasonMatchMode.All)
            conditions.Add(payroll_record => MatchPenaltyReason(payroll_record,filter.PenaltyReason,rule_id));
        // Tháng/năm/quý là một kỳ; mỗi cặp cận tiền là một khoảng, kể cả khi chọn OR.
        if (filter.Month.HasValue || filter.Year.HasValue || filter.Quarter.HasValue)
            conditions.Add(payroll_record => (!filter.Month.HasValue || payroll_record.SalaryMonth == filter.Month)
                && (!filter.Year.HasValue || payroll_record.SalaryYear == filter.Year) && (!filter.Quarter.HasValue || payroll_record.SalaryQuarter == filter.Quarter));
        if (filter.HasPenalty is bool has_penalty) conditions.Add(payroll_record => has_penalty ? payroll_record.Penalty > 0 : payroll_record.Penalty == 0);
        if (filter.PenaltyFrom.HasValue || filter.PenaltyTo.HasValue)
            conditions.Add(payroll_record => (!filter.PenaltyFrom.HasValue || payroll_record.Penalty >= filter.PenaltyFrom)
                && (!filter.PenaltyTo.HasValue || payroll_record.Penalty <= filter.PenaltyTo));
        if (filter.NetSalaryFrom.HasValue || filter.NetSalaryTo.HasValue)
            conditions.Add(payroll_record => (!filter.NetSalaryFrom.HasValue || payroll_record.NetSalary >= filter.NetSalaryFrom)
                && (!filter.NetSalaryTo.HasValue || payroll_record.NetSalary <= filter.NetSalaryTo));
        if (filter.Negate && conditions.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");

        return source.OfType<Payroll>().Where(payroll_record =>
        {
            bool matches = conditions.Count == 0 || (filter.Join == SalarySearchJoin.All
                ? conditions.All(condition => condition(payroll_record)) : conditions.Any(condition => condition(payroll_record)));
            if (filter.Negate) matches = !matches;
            return matches && (quick.Length == 0 || ContainsText(Text(payroll_record), quick));
        }).ToList();
    }

    private static bool ContainsText(string text, string from) => text.Contains(from, StringComparison.OrdinalIgnoreCase);
    private static bool MatchPenaltyReason(Payroll payroll_record, PenaltyReasonMatchMode type_value, string id)
    {
        if (payroll_record.Penalty <= 0) return false;
        var codes = rule_id_in_reason.Matches(payroll_record.PenaltyReason);
        return type_value switch
        {
            PenaltyReasonMatchMode.AccordingToRule => string.Equals(payroll_record.PenaltyRuleId,id,StringComparison.OrdinalIgnoreCase)
                || codes.Any(m => string.Equals(m.Value,id,StringComparison.OrdinalIgnoreCase)),
            PenaltyReasonMatchMode.MultipleReasons => codes.Count >= 2,
            PenaltyReasonMatchMode.Other => string.IsNullOrWhiteSpace(payroll_record.PenaltyRuleId) && codes.Count == 0,
            _ => true
        };
    }
    private static string Text(Payroll payroll_record) => $"{payroll_record.Id} {payroll_record.EmployeeId} {payroll_record.EmployeeName} {payroll_record.Status} {payroll_record.MonthlyAttendanceId} {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} {payroll_record.PenaltyRuleId} {payroll_record.PenaltyReason}";
}
