using System.Collections;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class PayrollFilterCases
{
    public static async Task RunAsync()
    {
        var b1 = new Payroll { Id="BL001",EmployeeId="NV001",EmployeeName="Nguyễn An",SalaryMonth=9,SalaryYear=2026,SalaryQuarter=3,
            Status="Đã chi trả",NetSalary=1000,BaseSalary=1200,WorkDays=26 };
        var b2 = new Payroll { Id="BL002",EmployeeId="NV002",EmployeeName="Trần Bình",SalaryMonth=10,SalaryYear=2026,SalaryQuarter=4,
            Status="Chờ chi trả",NetSalary=2000,BaseSalary=2200,WorkDays=25.5m,Penalty=100.25m,PenaltyReason="Đi trễ QDP001",
            HolidayBonus=20,ProjectBonus=30,PositionAllowance=5,SeniorityAllowance=10,ProjectAllowance=15 };
        var b3 = new Payroll { Id="BL003",EmployeeId="NV003",EmployeeName="Lê An",SalaryMonth=11,SalaryYear=2026,SalaryQuarter=4,
            Status="Đã chi trả",NetSalary=3000,Penalty=300,PenaltyReason="Nghỉ không phép QDP005" };
        var b4 = new Payroll { Id="BL004",EmployeeId="NV004",EmployeeName="Đỗ Vũ",SalaryMonth=9,SalaryYear=2025,SalaryQuarter=3,
            Status="Chờ chi trả",NetSalary=1500,Penalty=100,PenaltyReason="Về sớm QDP003" };
        var source = new ArrayList { b1,b2,b3,b4,"ignore" };
        List<Payroll> Find(PayrollSearchFilter f,string quick="") => PayrollSearchBUS.Search(source,f,quick);
        void HasId(PayrollSearchFilter f,params string[] id) => Program.Assert(Find(f).Select(b=>b.Id).SequenceEqual(id),"Lọc đúng các mã theo tiêu chí đã chọn.");
        HasId(new(),"BL001","BL002","BL003","BL004");
        HasId(new() {Month=9,Year=2026,Quarter=3},"BL001");
        HasId(new() {Quarter=4},"BL002","BL003");
        HasId(new() {Status="  đÃ CHI trả  ",HasPenalty=true},"BL003");
        HasId(new() {HasPenalty=false},"BL001");
        HasId(new() {PenaltyFrom=100.25m,PenaltyTo=300},"BL002","BL003");
        HasId(new() {EmployeeId=" nv002 ",PenaltyReason=PenaltyReasonMatchMode.AccordingToRule,PenaltyRuleId=" QDP001 "},"BL002");
        HasId(new() {PenaltyReason=PenaltyReasonMatchMode.AccordingToRule,PenaltyRuleId="qdp005"},"BL003");
        HasId(new() {Status="không tồn tại"});
        var or_match = new PayrollSearchFilter { Month=9,Year=2026,EmployeeId="NV003",Join=SalarySearchJoin.Any };
        HasId(or_match,"BL001","BL003");
        HasId(or_match with {Negate=true},"BL002","BL004");
        Program.Assert(Find(or_match,"NV001").Single().Id=="BL001" && Find(or_match with {Negate=true},"NV004").Single().Id=="BL004",
            "Tìm nhanh luôn thu hẹp kết quả OR/NOT.");
        Program.Assert(Find(new(),"11/2026").Single().Id=="BL003","Tìm nhanh nhận kỳ và các mã nguồn.");
        HasId(new() {PenaltyFrom=101,PenaltyTo=299,Join=SalarySearchJoin.Any});
        HasId(new() {NetSalaryFrom=1500,NetSalaryTo=2000},"BL002","BL004");
        HasId(new() {NetSalaryFrom=2000},"BL002","BL003");
        HasId(new() {NetSalaryTo=1500},"BL001","BL004");
        HasId(new() {NetSalaryFrom=0,NetSalaryTo=0});
        HasId(new() {NetSalaryFrom=2000,NetSalaryTo=2000},"BL002");
        HasId(new() {NetSalaryFrom=1500,NetSalaryTo=2500,PenaltyFrom=100.25m,PenaltyTo=300},"BL002");
        var or_range=new PayrollSearchFilter {NetSalaryFrom=1500,NetSalaryTo=2000,Month=9,Year=2026,Join=SalarySearchJoin.Any};
        HasId(or_range,"BL001","BL002","BL004");
        HasId(or_range with {Negate=true},"BL003");
        foreach(var invalid in new PayrollSearchFilter[] { new() {Month=0},new() {Month=13},new() {Year=1752},new() {Year=10000},
            new() {Quarter=0},new() {Quarter=5},new() {Month=9,Quarter=4},new() {PenaltyFrom=300,PenaltyTo=100},new() {PenaltyFrom=-1},
            new() {NetSalaryFrom=-1},new() {NetSalaryTo=1.001m},new() {NetSalaryFrom=3000,NetSalaryTo=2000},
            new() {Negate=true},new() {Join=(SalarySearchJoin)99},new() {PenaltyReason=(PenaltyReasonMatchMode)99},
            new() {PenaltyReason=PenaltyReasonMatchMode.AccordingToRule},
            new() {PenaltyReason=PenaltyReasonMatchMode.AccordingToRule,PenaltyRuleId="QDP001 lỗi"} })
            await Program.Reject<ArgumentException>(()=>Task.FromResult(Find(invalid)));
        var errors = new ArrayList
        {
            new Payroll {Id="don",Penalty=300,PenaltyRuleId="QDP004",PenaltyReason="Vi phạm nội quy"},
            new Payroll {Id="nhieu",Penalty=350,PenaltyReason="Đi trễ (QDP001); về sớm (QDP003); nghỉ (QDP005)"},
            new Payroll {Id="lap",Penalty=200,PenaltyReason="Nghỉ ngày 1 (QDP005); nghỉ ngày 2 (QDP005)"},
            new Payroll {Id="ma_dai",Penalty=100,PenaltyReason="QDP0010"},
            new Payroll {Id="khac",Penalty=100,PenaltyReason="Lý do riêng chưa gắn quy định"},
            new Payroll {Id="khong_phat",Penalty=0,PenaltyRuleId="QDP004",PenaltyReason="QDP001 QDP005"}
        };
        void ValidateReason(PenaltyReasonMatchMode type_value,string id,params string[] result) => Program.Assert(
            PayrollSearchBUS.Search(errors,new() {PenaltyReason=type_value,PenaltyRuleId=id})
                .Select(b=>b.Id).SequenceEqual(result),"Lọc theo quy định, nhiều lỗi và lý do khác đúng mã chứng từ.");
        ValidateReason(PenaltyReasonMatchMode.AccordingToRule,"QDP004","don");
        ValidateReason(PenaltyReasonMatchMode.AccordingToRule,"QDP001","nhieu");
        ValidateReason(PenaltyReasonMatchMode.AccordingToRule,"QDP003","nhieu");
        ValidateReason(PenaltyReasonMatchMode.AccordingToRule,"QDP005","nhieu","lap");
        ValidateReason(PenaltyReasonMatchMode.MultipleReasons,"","nhieu","lap");
        ValidateReason(PenaltyReasonMatchMode.Other,"","khac");
        HasId(new() {Month=10,Status="Chờ chi trả",PenaltyFrom=100,PenaltyTo=101,
            PenaltyReason=PenaltyReasonMatchMode.AccordingToRule,PenaltyRuleId="QDP001"},"BL002");
        var result=Find(new()); result.Clear();
        Program.Assert(source.Count==5 && Find(new()).Count==4,"Lọc và sửa kết quả không làm thay đổi danh sách gốc.");
    }
}
