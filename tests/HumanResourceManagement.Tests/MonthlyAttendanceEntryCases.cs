using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class MonthlyAttendanceEntryCases
{
    public static async Task RunAsync()
    {
        foreach(var (month,year,standard) in new[] {(9,2026,26),(10,2026,27),(11,2026,25),(2,2024,25),(2,2026,24)})
            Program.Assert(MonthlyAttendanceBUS.CalculateStandardWorkDays(month,year)==standard,"Công chuẩn theo tháng, năm nhuận và Chủ nhật.");
        var valid=new MonthlyAttendance {EmployeeId=" nv001 ",Month=9,Year=2026,ActualWorkDays=23,
            PaidLeaveDays=1,UnpaidLeaveDays=2,ApprovedLeaveDays=2,UnapprovedLeaveDays=1,OvertimeHours=4.5m,
            StandardWorkDays=999,PayrollWorkDays=999};
        var calculated=MonthlyAttendanceBUS.ValidateManualEntry(valid);
        Program.Assert(calculated.EmployeeId=="NV001" && calculated.StandardWorkDays==26 && calculated.PayrollWorkDays==24
            && valid.StandardWorkDays==999,"Tự tính công chuẩn và công hưởng lương, không cộng trùng nghỉ có phép, không sửa nguồn.");
        var half_day=valid with {ActualWorkDays=23.5m,UnpaidLeaveDays=1.5m,UnapprovedLeaveDays=.5m};
        Program.Assert(MonthlyAttendanceBUS.ValidateManualEntry(half_day).PayrollWorkDays==24.5m,"Nhận nửa ngày và giờ tăng ca lẻ.");
        foreach(var invalid in new[] {
            valid with {EmployeeId=""},valid with {Month=13},valid with {Year=1752},
            valid with {ActualWorkDays=-1},valid with {PaidLeaveDays=-1},valid with {UnpaidLeaveDays=-1},
            valid with {ApprovedLeaveDays=-1},valid with {UnapprovedLeaveDays=-1},valid with {ActualWorkDays=27},
            valid with {ActualWorkDays=22},valid with {ActualWorkDays=24},valid with {ApprovedLeaveDays=0},
            valid with {ApprovedLeaveDays=3},valid with {UnapprovedLeaveDays=2},
            valid with {OvertimeHours=-1},valid with {OvertimeHours=721},valid with {OvertimeHours=1.001m},
            valid with {ActualWorkDays=23.001m},
            valid with {ActualWorkDays=0,PaidLeaveDays=0,UnpaidLeaveDays=26,ApprovedLeaveDays=26,UnapprovedLeaveDays=0,OvertimeHours=1}
        }) await Program.Reject<ArgumentException>(()=>Task.FromResult(MonthlyAttendanceBUS.ValidateManualEntry(invalid)));
        Program.Assert(MonthlyAttendanceBUS.ValidateManualEntry(valid with {ActualWorkDays=26,PaidLeaveDays=0,
            UnpaidLeaveDays=0,ApprovedLeaveDays=0,UnapprovedLeaveDays=0}).PayrollWorkDays==26,"Đi làm đủ công.");
    }

    // Chỉ được gọi trên database GUID riêng của bộ kiểm thử SQL.
    public static async Task RunSqlAsync(string connection)
    {
        var bus=ServiceFactory.CreateMonthlyAttendanceService(connection);
        var dao=new MonthlyAttendanceDAO(new MyConnection(connection));
        var employee=(await ServiceFactory.CreateEmployeeService(connection).GetAllAsync()).First();
        int standard=MonthlyAttendanceBUS.CalculateStandardWorkDays(2,2025);
        var item=new MonthlyAttendance {EmployeeId=employee.Id,Month=2,Year=2025,ActualWorkDays=standard-2,
            PaidLeaveDays=1,UnpaidLeaveDays=1,ApprovedLeaveDays=1,UnapprovedLeaveDays=1,OvertimeHours=3.5m};
        string id=await bus.SaveAsync(item);
        var doc=(await dao.GetByCodeAsync(id))!;
        Program.Assert(id.StartsWith("CCT") && doc.StandardWorkDays==standard && doc.ActualWorkDays==standard-2
            && doc.PayrollWorkDays==standard-1 && doc.OvertimeHours==3.5m,"Nhập tay lưu đúng dù chưa có chấm công ngày, CCT tự sinh.");
        await Program.Reject<InvalidOperationException>(()=>bus.SaveAsync(item));
        await Program.Reject<ArgumentException>(()=>bus.SaveAsync(item with {EmployeeId="NV_KHONG_TON_TAI"}));
        await Program.Reject<ArgumentException>(()=>bus.SaveAsync(item with {Id=id,ActualWorkDays=standard}));
        Program.Assert((await dao.GetByCodeAsync(id))!.ActualWorkDays==standard-2,"Lưu sai tổng không làm đổi dữ liệu.");
        await bus.SaveAsync(item with {Id=id,ActualWorkDays=standard-3,UnpaidLeaveDays=2,UnapprovedLeaveDays=2});
        Program.Assert((await dao.GetByCodeAsync(id))!.PayrollWorkDays==standard-2,"Sửa lưu đúng các số nhập.");
        BangLuongBUS payroll=ServiceFactory.CreatePayrollService(connection);
        var calculated=await payroll.TinhLuongAsync(id,0,0,"Chờ chi trả");
        Program.Assert(calculated.WorkDays==standard-2,"Tính lương dùng công tháng nhập tay.");
        await bus.DeleteAsync(id);
        Program.Assert(await dao.GetByCodeAsync(id) is null,"Xóa bản công nhập tay.");
        Console.WriteLine("PASS SQL: chấm công tháng nhập tay, CCT, trùng kỳ, mã NV, sửa/xóa và tính lương");
    }
}
