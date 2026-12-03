using System.Collections;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class SalaryInfoFilterCases
{
    public static async Task RunAsync()
    {
        await Check<MonthlyAttendance>();await Check<EmployeeAllowance>();await Check<EmployeeReward>();
        await Check<SeniorityAllowanceRule>();await Check<RewardRule>();await Check<PenaltyRule>();
        var source=new ArrayList {new MonthlyAttendance {Id="A",Month=9,Year=2025,PayrollWorkDays=10},new MonthlyAttendance {Id="B",Month=10,Year=2026,PayrollWorkDays=20}};
        var period=new SalaryInfoSearchFilter {MatchAny=true,Conditions=[new() {Field="Month",Text="9"},new() {Field=nameof(MonthlyAttendance.Year),Text="2026"}]};
        Program.Assert(SalaryInfoSearchBUS.Search<MonthlyAttendance>(source,period).Count==0,"Tháng/năm cùng một kỳ, OR không lấy tháng ở năm khác.");
        var filter=new SalaryInfoSearchFilter {Conditions=[new() {Field="PayrollWorkDays",From=10,To=20}]};
        Program.Assert(SalaryInfoSearchBUS.Search<MonthlyAttendance>(source,filter,"A").Single().Id=="A","Tìm nhanh thu hẹp bộ lọc.");
        var result=SalaryInfoSearchBUS.Search<MonthlyAttendance>(source,filter);result.Clear();
        Program.Assert(source.Count==2,"Không làm thay đổi nguồn.");
        var status=new ArrayList {new Project {Id="A",Status="Hoàn thành"},new Project {Id="B",Status="Chưa hoàn thành"}};
        Program.Assert(new ProjectBUS(null!).SearchFiltered(status,new() {Status="Hoàn thành",ExactMatch=true}).Single().Id=="A","Chọn Hoàn thành không lấy Chưa hoàn thành.");
        var task_item=new ArrayList {new ProjectTask {Id="A",Status="Hoàn thành",Type="Kiểm thử",Priority="Cao"},
            new ProjectTask {Id="B",Status="Chưa hoàn thành",Type="Kiểm thử bổ sung",Priority="Rất cao"}};
        foreach(var f in new ProjectTaskSearchFilter[] {new() {Status="Hoàn thành",ExactMatch=true},
            new() {Type="Kiểm thử",ExactMatch=true},new() {Priority="Cao",ExactMatch=true}})
            Program.Assert(new ProjectTaskBUS(null!).SearchFiltered(task_item,f).Single().Id=="A","Loại, ưu tiên, trạng thái chọn đúng giá trị, không khớp chuỗi chứa.");
        var allowance=new ArrayList {new Assignment {Id="A",Status="Hoàn thành"},new Assignment {Id="B",Status="Chưa hoàn thành"}};
        Program.Assert(new AssignmentBUS(null!).SearchFiltered(allowance,new() {Status="Hoàn thành",ExactMatch=true}).Single().Id=="A","Phân công chọn trạng thái chính xác.");
        var detail_record=new ArrayList {new ProjectDetail {Id="A",ProjectId="DA001",Status="Hoàn thành"},
            new ProjectDetail {Id="B",ProjectId="DA001",Status="Chưa hoàn thành"},new ProjectDetail {Id="C",ProjectId="DA002",Status="Chưa hoàn thành"}};
        Program.Assert(new ProjectDetailBUS(null!).SearchFiltered(detail_record,"DA001",new() {Status="Hoàn thành",ExactMatch=true,ExcludeMatches=true}).Single().Id=="B","NOT vẫn giới hạn trong dự án đang chọn.");
        var status_value=new ArrayList {new AttendanceStatusInfo {Id="A",AttendanceStatus="Nghỉ có phép"},new AttendanceStatusInfo {Id="B",AttendanceStatus="Nghỉ có phép không lương"}};
        Program.Assert(new AttendanceStatusBUS(null!).SearchFiltered(status_value,new() {Name="Nghỉ có phép",ExactMatch=true}).Single().Id=="A","Danh mục trạng thái chọn đúng tên.");
        foreach(var condition in new SalaryFilterCondition[] {new() {Field="Month",Text="13"},new() {Field=nameof(MonthlyAttendance.Year),Text="1752"},new() {Field=nameof(MonthlyAttendance.Year),Text="10000"}})
            await Program.Reject<ArgumentException>(()=>Task.FromResult(SalaryInfoSearchBUS.Search<MonthlyAttendance>(source,new() {Conditions=[condition]})));
    }

    private static async Task Check<T>() where T:new()
    {
        var items=SalaryInfoSearchBUS.Fields<T>();var a=new T();var b=new T();
        foreach(var t in items)
        {
            var p=typeof(T).GetProperty(t.Id)!;Program.Assert(p is not null,"Cấu hình chỉ có trường thực của bảng.");
            object? and_match=t.Type switch {SalaryFilterFieldType.NumberRange=>5m,SalaryFilterFieldType.DateRange=>new DateTime(2026,1,1),
                SalaryFilterFieldType.Month=>9,SalaryFilterFieldType.Year=>2025,_=>t.Id=="ProjectId"?null:"A"};
            object vb=t.Type switch {SalaryFilterFieldType.NumberRange=>10m,SalaryFilterFieldType.DateRange=>new DateTime(2026,2,1),
                SalaryFilterFieldType.Month=>10,SalaryFilterFieldType.Year=>2026,_=>"B"};
            p!.SetValue(a,and_match);p.SetValue(b,vb);
        }
        var source=new ArrayList {a!,b!,"bỏ qua"};
        List<T> Find(SalaryInfoSearchFilter filter)=>SalaryInfoSearchBUS.Search<T>(source,filter);
        Program.Assert(Find(new()).Count==2,"Không lọc trả mọi bản ghi đúng kiểu.");
        foreach(var t in items)
        {
            var condition=new SalaryFilterCondition {Field=t.Id};
            condition=t.Type switch
            {
                SalaryFilterFieldType.NumberRange=>condition with {From=5,To=5},
                SalaryFilterFieldType.DateRange=>condition with {FromDate=new(2026,1,1),ToDate=new(2026,1,1)},
                SalaryFilterFieldType.Month=>condition with {Text="9"},SalaryFilterFieldType.Year=>condition with {Text="2025"},
                _=>condition with {Text=t.Id=="ProjectId"?SalaryInfoSearchBUS.NoProject:" a "}
            };
            var filter=new SalaryInfoSearchFilter {Conditions=[condition]};
            Program.Assert(Find(filter).Count==1&&ReferenceEquals(Find(filter)[0],a),$"{typeof(T).Name}: lọc đúng trường {t.Id}.");
            Program.Assert(ReferenceEquals(Find(filter with {Negate=true}).Single(),b),"NOT loại trừ đúng.");
            if(t.Type==SalaryFilterFieldType.NumberRange)
            {
                Program.Assert(Find(filter with {Conditions=[condition with {From=6,To=9}],MatchAny=true}).Count==0,"Hai cận là một khoảng khi OR.");
                Program.Assert(Find(filter with {Conditions=[condition with {From=null,To=5}]}).Count==1,"Cho nhập riêng cận đến.");
                foreach(var invalid in new[] {condition with {From=10,To=5},condition with {From=-1},condition with {From=.001m},condition with {From=t.Maximum+1,To=null}})
                    await Program.Reject<ArgumentException>(()=>Task.FromResult(Find(new() {Conditions=[invalid]})));
            }
            if(t.Type==SalaryFilterFieldType.DateRange)
                await Program.Reject<ArgumentException>(()=>Task.FromResult(Find(new() {Conditions=[condition with {FromDate=new(2026,3,1)}]})));
        }
        await Program.Reject<ArgumentException>(()=>Task.FromResult(Find(new() {Negate=true})));
        await Program.Reject<ArgumentException>(()=>Task.FromResult(Find(new() {Conditions=[new() {Field="KhongThuocBang"}]})));
        var combined=new SalaryInfoSearchFilter {Conditions=[new() {Field="Id",Text="A"},new() {Field=items.First(t=>t.Type==SalaryFilterFieldType.NumberRange).Id,From=10}]};
        Program.Assert(Find(combined).Count==0&&Find(combined with {MatchAny=true}).Count==2,"AND/OR ghép đúng các tiêu chí độc lập.");
    }
}
