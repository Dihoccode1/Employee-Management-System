using System.Globalization;
using DAO;

namespace BUS;

// Tổng hợp số đã lưu, không lấy mức lương hiện hành nhân 12 và không cập nhật database.
public static class AnnualPayrollBUS
{
    public static decimal AttendanceSalary(Payroll p)=>p.NetSalary+p.Penalty-p.HolidayBonus-p.ProjectBonus
        -p.PositionAllowance-p.SeniorityAllowance-p.ProjectAllowance;

    public static IReadOnlyList<PayrollReportRow> MonthlyComponents(Payroll p)
    {
        string basis=$"Bảng lương {p.Id} · Tháng {p.SalaryMonth:00}/{p.SalaryYear}";
        return [
            new("Lương theo ngày công",$"{basis}\nChấm công: {p.MonthlyAttendanceId} · Ngày công: {p.WorkDays:0.##}\nLương cơ bản tháng: {p.BaseSalary.ToString("#,##0.##",CultureInfo.GetCultureInfo("vi-VN"))} đ",AttendanceSalary(p)),
            new("Thưởng lễ/Tết và khác",basis,p.HolidayBonus),new("Thưởng dự án",basis,p.ProjectBonus),
            new("Phụ cấp chức vụ",basis,p.PositionAllowance),new("Phụ cấp thâm niên",basis,p.SeniorityAllowance),
            new("Phụ cấp dự án",basis,p.ProjectAllowance),new("Tổng thu nhập",basis,p.NetSalary+p.Penalty,true),
            new("Tiền phạt (trừ)",basis,p.Penalty),new("LƯƠNG THỰC NHẬN",$"{basis}\nTrạng thái: {p.Status}",p.NetSalary,true)];
    }

    public static AnnualPayrollSummary Summarize(IEnumerable<Payroll> source,string employee_id,int year,int? quarter=null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if(string.IsNullOrWhiteSpace(employee_id))throw new ArgumentException("Hãy chọn nhân viên cần xem lương năm.");
        if(year is <1753 or >9999)throw new ArgumentException("Năm phải từ 1753 đến 9999.");
        if(quarter is <1 or >4)throw new ArgumentException("Quý phải từ 1 đến 4.");
        var months=source.Where(p=>p.SalaryYear==year&&string.Equals(p.EmployeeId,employee_id.Trim(),StringComparison.OrdinalIgnoreCase))
            .Where(p=>quarter is null || (p.SalaryMonth-1)/3+1==quarter)
            .OrderBy(p=>p.SalaryMonth).Select(p=>p with {}).ToArray();
        if(months.Any(p=>p.SalaryMonth is <1 or >12))throw new ArgumentException("Có bảng lương ghi tháng không hợp lệ.");
        if(months.GroupBy(p=>p.SalaryMonth).Any(g=>g.Count()>1))
            throw new InvalidOperationException("Nhân viên có nhiều bảng lương cùng tháng/năm. Cần kiểm tra trước khi tổng hợp.");
        bool Paid(Payroll p)=>string.Equals(p.Status.Trim(),"Đã chi trả",StringComparison.OrdinalIgnoreCase);
        bool Pending(Payroll p)=>string.Equals(p.Status.Trim(),"Chờ chi trả",StringComparison.OrdinalIgnoreCase)
            ||string.Equals(p.Status.Trim(),"Chưa chi trả",StringComparison.OrdinalIgnoreCase);
        return new()
        {
            EmployeeId=employee_id.Trim(),EmployeeName=months.LastOrDefault()?.EmployeeName ?? employee_id.Trim(),Year=year,Quarter=quarter,
            MonthlyPayrolls=Array.AsReadOnly(months),WorkDays=months.Sum(p=>p.WorkDays),AttendanceSalary=months.Sum(AttendanceSalary),
            HolidayBonus=months.Sum(p=>p.HolidayBonus),ProjectBonus=months.Sum(p=>p.ProjectBonus),
            PositionAllowance=months.Sum(p=>p.PositionAllowance),SeniorityAllowance=months.Sum(p=>p.SeniorityAllowance),
            ProjectAllowance=months.Sum(p=>p.ProjectAllowance),Penalty=months.Sum(p=>p.Penalty),NetSalary=months.Sum(p=>p.NetSalary),
            PaidAmount=months.Where(Paid).Sum(p=>p.NetSalary),PendingAmount=months.Where(Pending).Sum(p=>p.NetSalary),
            OtherStatusAmount=months.Where(p=>!Paid(p)&&!Pending(p)).Sum(p=>p.NetSalary)
        };
    }

    public static PayrollDetailsReport CreateReport(AnnualPayrollSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        if(summary.MonthCount==0)throw new ArgumentException("Chưa có bảng lương tháng để tổng hợp trong kỳ.");
        string number(decimal n)=>n.ToString("#,##0.##",CultureInfo.GetCultureInfo("vi-VN"));
        string months=string.Join(", ",summary.MonthlyPayrolls.Select(p=>p.SalaryMonth.ToString("00")));
        string note=$"Tổng hợp {summary.MonthCount}/{summary.ExpectedMonthCount} tháng đã có bảng lương: {months}, {summary.PeriodLabel}.";
        var monthly_source=new SalaryComponentExplanation
        {
            Property="AnnualMonthlyPayrolls",Title="Bảng lương các tháng",Unit="đ",HasSavedSource=true,
            SavedAmount=summary.NetSalary,SourceTotal=summary.NetSalary,SourceNote=note,
            Explanation="Số tiền lấy từ từng bảng lương đã lưu; không tính lại theo hồ sơ hoặc quy định hiện hành.",
            Columns=["Tháng","Mã bảng lương","Ngày công","Lương theo công (đ)","Thưởng (đ)","Phụ cấp (đ)","Phạt (đ)","Thực nhận (đ)","Trạng thái"],
            Rows=summary.MonthlyPayrolls.Select(p=>new object?[] {p.SalaryMonth,p.Id,p.WorkDays,AttendanceSalary(p),p.HolidayBonus+p.ProjectBonus,
                p.PositionAllowance+p.SeniorityAllowance+p.ProjectAllowance,p.Penalty,p.NetSalary,p.Status}).ToList()
        };
        var report=new PayrollDetailsReport {Payroll=summary.MonthlyPayrolls[0],AnnualSummary=summary,SourceNote=note,Sources=[monthly_source]};
        foreach(var p in summary.MonthlyPayrolls)
            report.Components.AddRange(MonthlyComponents(p).Select(c=>c with {ComponentName=$"Tháng {p.SalaryMonth:00}/{p.SalaryYear} - {c.ComponentName}"}));
        report.Components.AddRange([
            new($"TỔNG THU NHẬP {summary.PeriodUnit.ToUpperInvariant()}",$"Tổng của {summary.MonthCount} tháng đã có bảng lương.",summary.TotalIncome,true),
            new($"TỔNG TIỀN PHẠT {summary.PeriodUnit.ToUpperInvariant()}","Tổng tiền phạt của các tháng trên.",summary.Penalty,true),
            new($"LƯƠNG THỰC NHẬN {summary.PeriodUnit.ToUpperInvariant()}",$"{number(summary.TotalIncome)} đ − {number(summary.Penalty)} đ",summary.NetSalary,true),
            new("Đã chi trả","Cộng các tháng có trạng thái Đã chi trả.",summary.PaidAmount),
            new("Chờ/chưa chi trả","Cộng các tháng có trạng thái Chờ chi trả hoặc Chưa chi trả.",summary.PendingAmount)]);
        if(summary.OtherStatusAmount!=0)report.Components.Add(new("Trạng thái khác","Chưa xếp vào Đã chi trả hoặc Chờ/chưa chi trả.",summary.OtherStatusAmount));
        return report;
    }
}
