using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class CreationPeriodCases
{
    public static async Task RunAsync()
    {
        // So theo cả năm và tháng: tháng 12 năm trước vẫn nhỏ hơn tháng 1 năm nay.
        foreach(var today in new[] {new DateTime(2026,1,1),new DateTime(2026,12,31),new DateTime(2024,2,29)})
        {
            var period=new DateTime(today.Year,today.Month,1);
            CreationPeriodValidation.Period(period.Month,period.Year,"Kỳ",today);
            CreationPeriodValidation.Period(period.AddMonths(-1).Month,period.AddMonths(-1).Year,"Kỳ",today);
            await Program.Reject<ArgumentException>(()=>
            {
                var after=period.AddMonths(1);CreationPeriodValidation.Period(after.Month,after.Year,"Kỳ",today);return Task.CompletedTask;
            });
            await Program.Reject<ArgumentException>(()=>
            {CreationPeriodValidation.Period(1,today.Year+1,"Kỳ",today);return Task.CompletedTask;});
        }
        var current=CreationPeriodValidation.CurrentDate;
        var future=new DateTime(current.Year,current.Month,1).AddMonths(1);
        CreationPeriodValidation.Day(new DateTime(current.Year,current.Month,DateTime.DaysInMonth(current.Year,current.Month)),"Cuối tháng hiện tại");
        var new_attendance=new MonthlyAttendance {EmployeeId="NV001",Month=future.Month,Year=future.Year,
            ActualWorkDays=MonthlyAttendanceBUS.CalculateStandardWorkDays(future.Month,future.Year)};
        Employee EmployeeSample(DateTime hire_date)=>new() {LastName="Kiểm thử",FirstName="Kỳ",DateOfBirth=new(1990,1,1),HireDate=hire_date,CurrentBaseSalary=10000000};
        var extra_lines=new Func<Task>[]
        {
            ()=>new MonthlyAttendanceBUS(null!,null!).SaveAsync(new_attendance),
            ()=>new MonthlyAttendanceBUS(null!,null!).SaveAsync("","NV001",future.Month,future.Year,26),
            ()=>{new BangLuongBUS(null!,null!,null!).Them(new() {SalaryMonth=future.Month,SalaryYear=future.Year});return Task.CompletedTask;},
            ()=>new AttendanceBUS(null!).SaveAsync(new() {EmployeeId="NV001",AttendanceStatusId="TTCC001",WorkDate=future}),
            ()=>{new KhenThuongNhanVienBUS(null!,null!,null!).Them(new() {RewardDate=future});return Task.CompletedTask;},
            ()=>new EmployeeBUS(null!).AddAsync(EmployeeSample(future)),
            ()=>new EmployeeBUS(null!).AddBatchAsync([EmployeeSample(future)]),
            ()=>new ProjectBUS(null!).SaveAsync(new() {EndDate=future}),
            ()=>new ProjectTaskBUS(null!).SaveAsync(new() {CompletedDate=future}),
            ()=>new AssignmentBUS(null!).SaveAsync(new() {AssignedDate=future}),
            ()=>new AssignmentBUS(null!).SaveAsync(new() {AssignedDate=current,CompletedDate=future})
        };
        // DAO null để khẳng định mọi đường trên chặn trước khi đọc/ghi SQL.
        foreach(var is_new in extra_lines)
        {
            try {await is_new();throw new Exception("Đã cho thêm kỳ tương lai");}
            catch(ArgumentException ex) {Program.Assert(ex.Message.Contains("vượt tháng hiện tại"),"Thông báo đúng nguyên nhân kỳ tương lai.");}
        }
        var project_dao=new FakeProjectDAO();
        var project=new Project {Name="Kế hoạch",DepartmentId="PB001",ManagerId="NV001",Status="Dự kiến",StartDate=future,Deadline=future.AddMonths(2)};
        await new ProjectBUS(project_dao).SaveAsync(project);
        var task_item=new ProjectTask {Name="Dự kiến",ProjectDetailId="CTDA001",Status="Dự kiến",StartDate=future,Deadline=future.AddMonths(2)};
        var task_dao=new FakeProjectTaskDAO();await new ProjectTaskBUS(task_dao).SaveAsync(task_item);
        var assignment_dao=new FakeAssignmentDAO();
        await new AssignmentBUS(assignment_dao).SaveAsync(new() {TaskId="CVIEC001",EmployeeId="NV001",Status="Dự kiến",AssignedDate=current,StartDate=future,Deadline=future.AddMonths(2)});
        Program.Assert(project_dao.WriteCount==1&&task_dao.WriteCount==1&&assignment_dao.WriteCount==1,"Cho lập kế hoạch dự án, công việc và phân công trong tương lai.");
        project.Id="DA001";project.EndDate=future.AddMonths(3);
        await new ProjectBUS(project_dao).SaveAsync(project);
        Program.Assert(project_dao.WriteCount==2,"Quy tắc chỉ áp dụng Thêm, không đổi chế độ Sửa.");
    }

    public static async Task RunSqlAsync(string connection)
    {
        var current=CreationPeriodValidation.CurrentDate;
        var after=new DateTime(current.Year,current.Month,1).AddMonths(1);
        var employee=(await ServiceFactory.CreateEmployeeService(connection).GetAllAsync()).First();
        BangLuongBUS stream=ServiceFactory.CreatePayrollService(connection);
        var attendance_service=new MonthlyAttendanceDAO(new MyConnection(connection));
        string monthly_record=await attendance_service.SaveAsync(new() {EmployeeId=employee.Id,Month=after.Month,Year=after.Year,StandardWorkDays=26,ActualWorkDays=26,PayrollWorkDays=26});
        int before=(await stream.LayDanhSachAsync()).Count;
        await Program.Reject<ArgumentException>(()=>stream.ThemAsync(monthly_record,0,0,"Chờ chi trả"));
        Program.Assert((await stream.LayDanhSachAsync()).Count==before,"WinForms/Web/API dùng ThemAsync đều không lưu bảng lương kỳ tương lai.");
        await attendance_service.DeleteAsync(monthly_record);
        var employee_service=ServiceFactory.CreateEmployeeService(connection);
        int employee_count=(await employee_service.GetAllAsync()).Count;
        await Program.Reject<ArgumentException>(()=>employee_service.AddBatchAsync([
            new() {LastName="Kiểm thử",FirstName="Hợp lệ",DateOfBirth=new(1990,1,1),HireDate=current,CurrentBaseSalary=10000000},
            new() {LastName="Kiểm thử",FirstName="Tương lai",DateOfBirth=new(1990,1,1),HireDate=after,CurrentBaseSalary=10000000}
        ]));
        Program.Assert((await employee_service.GetAllAsync()).Count==employee_count,"Đường nhập Excel qua ThemLoAsync có dòng tương lai thì không lưu dở dang dòng hợp lệ.");
        var reward_rule_item=ServiceFactory.CreateRewardRuleService(connection);
        string regular=await reward_rule_item.SaveAsync(new() {Name="Hiệu lực tương lai",EffectiveDate=after});
        var penalty_rule_item=ServiceFactory.CreatePenaltyRuleService(connection);
        string penalty=await penalty_rule_item.SaveAsync(new() {Name="Hiệu lực tương lai",EffectiveDate=after});
        var allowance_rule_item=ServiceFactory.CreateSeniorityAllowanceRuleService(connection);
        string allowance_rule_value=await allowance_rule_item.SaveAsync(new() {Name="Phụ cấp dự kiến"});
        PhuCapNhanVienBUS allowance=ServiceFactory.CreateEmployeeSeniorityAllowanceService(connection);
        string allowance_id=await allowance.ThemAsync(new() {EmployeeId=employee.Id,AllowanceRuleId=allowance_rule_value,StartDate=after,EndDate=after.AddMonths(2),PaymentStatus="Chờ chi trả",AllowanceAmount=100000});
        Program.Assert((await allowance.LayDanhSachAsync()).Single(p=>p.Id==allowance_id).StartDate==after,"Phụ cấp dự kiến và hiệu lực quy định được phép ở tương lai.");
        await allowance.XoaAsync(allowance_id);await allowance_rule_item.DeleteAsync(allowance_rule_value);await reward_rule_item.DeleteAsync(regular);await penalty_rule_item.DeleteAsync(penalty);
        Console.WriteLine("PASS SQL: chặn thêm lương tương lai qua BUS; vẫn lập trước phụ cấp và hiệu lực quy định");
    }
}
