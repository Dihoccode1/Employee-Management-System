namespace DAO;

public sealed record PayrollAttendanceDay(string EmployeeId,DateTime WorkDate,string Status,
    string StatusDescription,TimeSpan CheckIn,TimeSpan CheckOut);

public sealed record PayrollLeaveDetails(string EmployeeId,int Month,int Year,int DailyRecordCount,
    IReadOnlyList<PayrollAttendanceDay> Days);
