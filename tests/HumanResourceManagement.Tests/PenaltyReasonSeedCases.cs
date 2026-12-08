using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace HumanResourceManagement.Tests;

internal static class PenaltyReasonSeedCases
{
    public static async Task RunAsync(string connection_string, string origin)
    {
        var connection = new MyConnection(connection_string);
        var monthly_attendance_dao = new MonthlyAttendanceDAO(connection);
        var attendance_dao = new AttendanceDAO(connection);
        BangLuongDAO payroll_dao = new BangLuongDAO(connection);
        var status_dao = new AttendanceStatusDAO(connection);
        string status_id = await status_dao.SaveAsync("", "Nghỉ không phép", "Kiểm tra bổ sung lý do");
        var inserted_employee = new List<string>();
        // Dành riêng BL004 cho tình huống mẫu; các fixture tự sinh dùng từ BL005 trở đi.
        using (var cn = new SqlConnection(connection_string))
        {
            await cn.OpenAsync();
            using var command = new SqlCommand("""
                IF (SELECT COALESCE(CONVERT(bigint,current_value),0) FROM sys.sequences WHERE object_id=OBJECT_ID(N'dbo.Payroll_KeySequence')) < 4
                    ALTER SEQUENCE dbo.Payroll_KeySequence RESTART WITH 5;
                INSERT dbo.NhanVien (Employee_ID,FullName,HireDate,CurrentBaseSalary)
                OUTPUT INSERTED.Employee_ID
                SELECT v.Id,N'Nhân viên kiểm thử phạt','20260101',10000000
                FROM (VALUES ('NV002'),('NV003')) v(Id)
                WHERE NOT EXISTS (SELECT 1 FROM dbo.NhanVien e WHERE e.Employee_ID=v.Id);
                """, cn);
            using var doc = await command.ExecuteReaderAsync();
            while (await doc.ReadAsync()) inserted_employee.Add(doc.GetString(0));
        }
        var attendance_ids = new List<string>();
        var daily_attendance_ids = new List<string>();
        var payroll_ids = new List<string>();
        async Task<string> Create(string employee,int month,int year,decimal penalty,int day_count,int actual_day_count,string reason="",bool has_source=false)
        {
            string attendance_service = await monthly_attendance_dao.SaveAsync(new() { EmployeeId=employee,Month=month,Year=year,StandardWorkDays=26,ActualWorkDays=26-day_count,
                PayrollWorkDays=26-day_count,UnapprovedLeaveDays=day_count });
            attendance_ids.Add(attendance_service);
            for(int i=0;i<actual_day_count;i++) daily_attendance_ids.Add(await attendance_dao.SaveAsync(new()
            {
                EmployeeId=employee,AttendanceStatusId=status_id,WorkDate=new(year,month,10+i),CheckIn=TimeSpan.Zero,CheckOut=TimeSpan.Zero
            }));
            string id=payroll_dao.Them(new() { EmployeeId=employee,MonthlyAttendanceId=attendance_service,SalaryMonth=month,SalaryYear=year,SalaryQuarter=(month-1)/3+1,
                WorkDays=26-day_count,BaseSalary=10000000,Penalty=penalty,NetSalary=10000000-penalty,Status="Chờ chi trả",PenaltyReason=reason,
                SourceDetails=has_source ? new() : null });
            payroll_ids.Add(id); return id;
        }
        string matches=await Create("NV001",9,2026,200000,2,2);
        string existing=await Create("NV001",10,2026,100000,1,1,"Biên bản đã nhập, giữ nguyên");
        string saved_source=await Create("NV001",11,2026,100000,1,1,has_source:true);
        string invalid_amount=await Create("NV003",9,2026,150000,1,1);
        string missing_date=await Create("NV003",10,2026,100000,1,0);
        string outside_period=await Create("NV003",11,2027,100000,1,1);
        string sample_attendance=await monthly_attendance_dao.SaveAsync(new() { EmployeeId="NV002",Month=11,Year=2026,StandardWorkDays=25,ActualWorkDays=25,PayrollWorkDays=25 });
        attendance_ids.Add(sample_attendance);
        using(var cn=new SqlConnection(connection_string))
        {
            await cn.OpenAsync();
            using var command=new SqlCommand("""
                INSERT dbo.BangLuong (Payroll_ID,Employee_ID,MonthlyAttendance_ID,SalaryMonth,SalaryYear,SalaryQuarter,WorkDays,
                    HolidayBonus,ProjectBonus,PositionAllowance,SeniorityAllowance,ProjectAllowance,Penalty,BaseSalary,NetSalary,Status)
                VALUES ('BL004','NV002',@Cong,11,2026,4,25,0,0,0,0,0,100000,10000000,9900000,N'Chờ chi trả');
                """,cn);
            command.Parameters.AddWithValue("@Cong",sample_attendance); await command.ExecuteNonQueryAsync();
        }
        payroll_ids.Add("BL004");
        var before=(await payroll_dao.DocDanhSachAsync()).ToDictionary(x=>x.Id);
        string script=await File.ReadAllTextAsync(Path.Combine(origin,"database","16_PenaltyReasonSeed.sql"));
        script=script.Replace("HumanResourceManagement",new SqlConnectionStringBuilder(connection_string).InitialCatalog);
        for(int attempt=0;attempt<2;attempt++)
        {
            using var cn=new SqlConnection(connection_string); await cn.OpenAsync();
            foreach(string batch in Regex.Split(script,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase))
            {
                if(string.IsNullOrWhiteSpace(batch)) continue;
                using var command=new SqlCommand(batch,cn); await command.ExecuteNonQueryAsync();
            }
        }
        var after=(await payroll_dao.DocDanhSachAsync()).ToDictionary(x=>x.Id);
        Program.Assert(after[matches].PenaltyReason.Contains("2 ngày") && after[matches].PenaltyReason.Contains("10/09/2026")
            && after[matches].PenaltyReason.Contains("11/09/2026") && after[matches].PenaltyRule?.Name=="Nghỉ không phép",
            "Lý do có đúng số ngày, ngày nghỉ và quy định tương ứng với dữ liệu mẫu.");
        Program.Assert(after["BL004"].PenaltyReason.Contains("minh họa bổ sung") && after["BL004"].PenaltyRule?.Name=="Không tuân thủ nội quy",
            "Khoản nhập tay được đánh dấu rõ là tình huống minh họa, không bịa căn cứ chấm công.");
        foreach(string id in new[]{saved_source,invalid_amount,missing_date,outside_period})
            Program.Assert(after[id].PenaltyReason=="" && after[id].PenaltyRuleId is null,"Không suy đoán cho bản ghi thiếu hoặc lệch căn cứ.");
        Program.Assert(after[existing].PenaltyReason==before[existing].PenaltyReason && after.Values.All(x=>x.Penalty==before[x.Id].Penalty && x.NetSalary==before[x.Id].NetSalary),
            "Giữ lý do đã nhập và toàn bộ tiền phạt/lương thực nhận.");
        foreach(string id in payroll_ids) await new BangLuongBUS(payroll_dao,monthly_attendance_dao,new PayrollInputsDAO(connection)).XoaAsync(id);
        foreach(string id in daily_attendance_ids) await attendance_dao.DeleteAsync(id);
        foreach(string id in attendance_ids) await monthly_attendance_dao.DeleteAsync(id);
        await status_dao.DeleteAsync(status_id);
        foreach (string id in inserted_employee) await new EmployeeDAO(connection).DeleteAsync(id);
        Console.WriteLine("PASS SQL: bổ sung lý do mẫu, đối chiếu căn cứ, giữ tiền/lý do cũ và chạy lại không trùng.");
    }
}
