using DAO;

namespace BUS;

public sealed class PayrollLeaveBUS(PayrollInputsDAO data)
{
    public async Task<PayrollLeaveDetails> GetAsync(string employee_id,int month,int year)
    {
        SalaryValidation.PositiveId(employee_id,"nhân viên");
        var (start,end)=SalaryValidation.MonthRange(month,year);
        return Build(await data.GetAttendanceDetailsAsync(employee_id,start,end),employee_id,month,year);
    }

    public static PayrollLeaveDetails Build(IEnumerable<PayrollAttendanceDay> records,string employee_id,int month,int year)
    {
        ArgumentNullException.ThrowIfNull(records);
        SalaryValidation.PositiveId(employee_id,"nhân viên");
        var (start,end)=SalaryValidation.MonthRange(month,year);
        var daily=records.Where(day=>string.Equals(day.EmployeeId,employee_id,StringComparison.OrdinalIgnoreCase)
            && day.WorkDate.Date>=start && day.WorkDate.Date<=end).OrderBy(day=>day.WorkDate).ToList();
        var leave=daily.Where(day=>!string.Equals(day.Status.Trim(),"Đi làm",StringComparison.OrdinalIgnoreCase)
            && !string.Equals(day.Status.Trim(),"Có mặt",StringComparison.OrdinalIgnoreCase)).ToList();
        return new(employee_id,month,year,daily.Count,leave);
    }
}
