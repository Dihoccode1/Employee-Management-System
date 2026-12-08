using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class AnnualPayrollCases
{
    public static async Task RunAsync()
    {
        var first=new Payroll {Id="BL1",EmployeeId="NV001",EmployeeName="NV001 - Nguyễn An",SalaryMonth=1,SalaryYear=2026,
            WorkDays=20,BaseSalary=1000,HolidayBonus=100,ProjectBonus=200,PositionAllowance=50,SeniorityAllowance=25,ProjectAllowance=75,
            Penalty=40,NetSalary=1410,Status="Đã chi trả"};
        var second=first with {Id="BL2",SalaryMonth=2,WorkDays=18,BaseSalary=999999,HolidayBonus=0,ProjectBonus=0,
            PositionAllowance=30,SeniorityAllowance=20,ProjectAllowance=10,Penalty=10,NetSalary=1850,Status="Chờ chi trả"};
        var third=new Payroll {Id="BL3",EmployeeId="NV001",EmployeeName=first.EmployeeName,SalaryMonth=3,SalaryYear=2026,WorkDays=10,NetSalary=500,Status="Đang rà soát"};
        var source=new[] {third,first,second,first with {Id="OTHER",EmployeeId="NV002",NetSalary=999},first with {Id="OLD",SalaryYear=2025,NetSalary=777}};
        var year=AnnualPayrollBUS.Summarize(source,"nv001",2026);
        Program.Assert(year.MonthCount==3&&year.MonthlyPayrolls.Select(p=>p.Id).SequenceEqual(["BL1","BL2","BL3"]),"Tổng hợp đúng nhân viên/năm và sắp tháng, không mặc định 12 tháng.");
        Program.Assert(year.WorkDays==48&&year.AttendanceSalary==3300&&year.HolidayBonus==100&&year.ProjectBonus==200
            &&year.PositionAllowance==80&&year.SeniorityAllowance==45&&year.ProjectAllowance==85&&year.Penalty==50
            &&year.TotalIncome==3810&&year.NetSalary==3760,"Tổng từng khoản khớp tiền đã lưu; không cộng lương cơ bản tham chiếu hoặc tính lại theo mức mới.");
        Program.Assert(year.PaidAmount==1410&&year.PendingAmount==1850&&year.OtherStatusAmount==500
            &&year.PaidAmount+year.PendingAmount+year.OtherStatusAmount==year.NetSalary,"Phân biệt đã chi, chờ chi và trạng thái chưa xác định.");
        first.Id="Đã đổi ngoài nguồn";
        Program.Assert(year.MonthlyPayrolls[0].Id=="BL1"&&year.NetSalary==3760,"Bản tổng hợp giữ bản chụp các tháng, không ghi sửa nguồn.");
        var report=AnnualPayrollBUS.CreateReport(year);
        Program.Assert(report.SourceNote.Contains("3/12")&&report.SourceNote.Contains("01, 02, 03")&&report.Sources.Single().Rows.Count==3,
            "Báo cáo rõ các tháng đã có và có danh sách chứng từ tháng.");
        foreach(var p in year.MonthlyPayrolls)
        {
            var rows=AnnualPayrollBUS.MonthlyComponents(p);
            Program.Assert(rows.Single(r=>r.ComponentName=="Thưởng lễ/Tết và khác").Amount==p.HolidayBonus
                &&rows.Single(r=>r.ComponentName=="Phụ cấp chức vụ").Amount==p.PositionAllowance
                &&rows.Single(r=>r.ComponentName=="Tiền phạt (trừ)").Amount==p.Penalty
                &&rows.Single(r=>r.ComponentName=="LƯƠNG THỰC NHẬN").Amount==p.NetSalary,"Từng khoản giữ số của từng tháng, kể cả tháng có khoản bằng 0.");
            Program.Assert(report.Components.Single(r=>r.ComponentName==$"Tháng {p.SalaryMonth:00}/{p.SalaryYear} - Thưởng lễ/Tết và khác").Amount==p.HolidayBonus,
                "Báo cáo xuất tách khoản theo từng tháng.");
        }
        Program.Assert(!report.Components.Any(r=>r.ComponentName=="Phụ cấp chức vụ")&&report.Components.Any(r=>r.ComponentName=="LƯƠNG THỰC NHẬN NĂM"),
            "Các khoản chi tiết không gộp thành số năm; phần tổng kết năm đặt riêng.");
        var exported=Path.Combine(Path.GetTempPath(),"LuongNam_"+Guid.NewGuid().ToString("N")+".xlsx");
        try
        {
            new PayrollDetailsExportBUS().ExportExcel(exported,report);
            using var zip=ZipFile.OpenRead(exported);
            XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            XDocument Read(string part){using var stream=zip.GetEntry(part)!.Open();return XDocument.Load(stream);}
            var overview=Read("xl/worksheets/sheet1.xml");var months=Read("xl/worksheets/sheet2.xml");
            string text=string.Join(" ",overview.Descendants(ns+"t").Select(t=>t.Value));
            Program.Assert(text.Contains("BẢNG LƯƠNG NĂM 2026")&&text.Contains("Năm 2026")&&!text.Contains("01/2026 - Quý")
                &&!text.Contains("Lương cơ bản (đ)"),"Excel năm có tiêu đề/kỳ năm, không dùng nhầm tiêu đề bảng lương tháng.");
            Program.Assert(overview.Descendants(ns+"v").Any(v=>v.Value==3760m.ToString(CultureInfo.InvariantCulture))
                &&months.Descendants(ns+"t").Any(t=>t.Value=="BL2")&&months.Descendants(ns+"t").Any(t=>t.Value=="Đang rà soát"),"Xuất năm đủ tiền tổng, mã các tháng và trạng thái thực.");
            Program.Assert(text.Contains("Tháng 01/2026 - Thưởng lễ/Tết và khác")&&text.Contains("Tháng 02/2026 - Phụ cấp chức vụ")
                &&text.Contains("Tháng 03/2026 - Tiền phạt (trừ)"),"Excel xuất đủ từng khoản theo từng tháng.");
        }
        finally {if(File.Exists(exported))File.Delete(exported);}
        await Program.Reject<InvalidOperationException>(()=>Task.FromResult(AnnualPayrollBUS.Summarize([second,second with {Id="TRUNG"}],"NV001",2026)));
        await Program.Reject<ArgumentException>(()=>Task.FromResult(AnnualPayrollBUS.Summarize([second with {SalaryMonth=13}],"NV001",2026)));
        await Program.Reject<ArgumentException>(()=>Task.FromResult(AnnualPayrollBUS.Summarize(source,"NV001",10000)));
        Program.Assert(AnnualPayrollBUS.Summarize(source,"NV001",2024).MonthCount==0,"Năm không có dữ liệu không tự tạo tháng hay tiền.");
    }
}
