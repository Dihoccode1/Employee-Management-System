using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace HumanResourceManagement.Tests;

internal static class PenaltySampleCases
{
    public static async Task RunAsync(string connection_string,string origin)
    {
        using var cn=new SqlConnection(connection_string); await cn.OpenAsync();
        async Task Run(string sql) { using var cmd=new SqlCommand(sql,cn) { CommandTimeout=120 }; await cmd.ExecuteNonQueryAsync(); }
        async Task<string> Read(string sql) { using var cmd=new SqlCommand(sql,cn); return Convert.ToString(await cmd.ExecuteScalarAsync()) ?? ""; }
        await Run("""
            SET DATEFIRST 1;
            SELECT Employee_ID INTO #TestNvCu FROM dbo.NhanVien;
            ;WITH Number AS (SELECT 1 n UNION ALL SELECT n+1 FROM Number WHERE n<120)
            SELECT 'NV'+FORMAT(n,'000') Id INTO #TestNv FROM Number OPTION(MAXRECURSION 200);
            INSERT #TestNv VALUES('NV501'),('NV700');
            INSERT dbo.NhanVien(Employee_ID,FullName,HireDate,CurrentBaseSalary)
            SELECT v.Id,N'Nhân viên kiểm thử phạt '+v.Id,'20200101',8000000 FROM #TestNv v
            WHERE NOT EXISTS(SELECT 1 FROM dbo.NhanVien e WHERE e.Employee_ID=v.Id);
            IF NOT EXISTS(SELECT 1 FROM dbo.TrangThaiChamCong WHERE AttendanceStatus=N'Đi làm')
                INSERT dbo.TrangThaiChamCong(AttendanceStatus,Description) VALUES(N'Đi làm',N'Kiểm thử');
            IF NOT EXISTS(SELECT 1 FROM dbo.TrangThaiChamCong WHERE AttendanceStatus=N'Nghỉ không phép')
                INSERT dbo.TrangThaiChamCong(AttendanceStatus,Description) VALUES(N'Nghỉ không phép',N'Kiểm thử');
            IF NOT EXISTS(SELECT 1 FROM dbo.QuyDinhKhenThuong WHERE Name=N'Thưởng chuyên cần')
                INSERT dbo.QuyDinhKhenThuong(Name,Description,MinimumWorkDays,RewardConditions,RewardAmount,EffectiveDate)
                VALUES(N'Thưởng chuyên cần',N'Kiểm thử',20,N'Không nghỉ không phép trong kỳ.',500000,'20260101');
            ;WITH Day AS (SELECT CONVERT(date,'20260901') d UNION ALL SELECT DATEADD(day,1,d) FROM Day WHERE d<'20261130')
            SELECT d INTO #TestNgay FROM Day WHERE DATEPART(weekday,d)<>7 OPTION(MAXRECURSION 100);
            INSERT dbo.ChamCongNgay(Employee_ID,AttendanceStatus_ID,WorkDate,CheckIn,CheckOut,AttendanceStatus)
            SELECT v.Id,s.AttendanceStatus_ID,d.d,'08:00','16:00',N'Đi làm'
            FROM #TestNv v CROSS JOIN #TestNgay d CROSS JOIN dbo.TrangThaiChamCong s
            WHERE s.AttendanceStatus=N'Đi làm';
            INSERT dbo.ChamCongThang(Employee_ID,[Month],[Year],StandardWorkDays,ActualWorkDays,PaidLeaveDays,UnpaidLeaveDays,ApprovedLeaveDays,UnapprovedLeaveDays,OvertimeHours,PayrollWorkDays)
            SELECT v.Id,MONTH(d.d),2026,COUNT(*),COUNT(*),0,0,0,0,0,COUNT(*) FROM #TestNv v CROSS JOIN #TestNgay d GROUP BY v.Id,MONTH(d.d);
            INSERT dbo.KhenThuongNhanVien(Employee_ID,RewardRule_ID,Project_ID,RewardDate,Reason,RewardAmount,PaymentStatus)
            SELECT v.Id,r.RewardRule_ID,NULL,'20261130',N'Thưởng chuyên cần tháng 11/2026.',500000,N'Chờ chi trả'
            FROM #TestNv v CROSS JOIN dbo.QuyDinhKhenThuong r WHERE r.Name=N'Thưởng chuyên cần';
            INSERT dbo.BangLuong(Employee_ID,MonthlyAttendance_ID,SalaryMonth,SalaryYear,SalaryQuarter,WorkDays,HolidayBonus,ProjectBonus,
                PositionAllowance,SeniorityAllowance,ProjectAllowance,Penalty,BaseSalary,NetSalary,Status,PenaltyReason)
            SELECT e.Employee_ID,m.MonthlyAttendance_ID,m.[Month],2026,(m.[Month]-1)/3+1,m.PayrollWorkDays,
                CASE WHEN m.[Month]=11 THEN 500000 ELSE 0 END,0,500000,0,0,
                CASE WHEN e.Employee_ID='NV700' AND m.[Month]=9 THEN 100000 ELSE 0 END,e.CurrentBaseSalary,
                e.CurrentBaseSalary+500000+CASE WHEN m.[Month]=11 THEN 500000 ELSE 0 END-CASE WHEN e.Employee_ID='NV700' AND m.[Month]=9 THEN 100000 ELSE 0 END,
                N'Chờ chi trả',CASE WHEN e.Employee_ID='NV700' AND m.[Month]=9 THEN N'Khoản cũ giữ nguyên' ELSE NULL END
            FROM dbo.NhanVien e JOIN #TestNv v ON v.Id=e.Employee_ID JOIN dbo.ChamCongThang m ON m.Employee_ID=e.Employee_ID;
            """);
        string before_employee_501=await Read("SELECT (SELECT * FROM dbo.BangLuong WHERE Employee_ID='NV501' ORDER BY Payroll_ID FOR JSON PATH)+(SELECT * FROM dbo.ChamCongNgay WHERE Employee_ID='NV501' ORDER BY Attendance_ID FOR JSON PATH);");
        string before_employee_700=await Read("SELECT * FROM dbo.BangLuong WHERE Employee_ID='NV700' ORDER BY Payroll_ID FOR JSON PATH;");
        string script=(await File.ReadAllTextAsync(Path.Combine(origin,"database","17_PenaltySampleEmployees.sql")))
            .Replace("HumanResourceManagement",new SqlConnectionStringBuilder(connection_string).InitialCatalog);
        async Task Apply() { foreach(string batch in Regex.Split(script,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase)) if(!string.IsNullOrWhiteSpace(batch)) await Run(batch); }
        await Apply();
        Program.Assert(await Read("SELECT COUNT(DISTINCT Employee_ID) FROM dbo.BangLuong WHERE Penalty>0;")=="121", "Thêm đúng 120 người mới, giữ người bị phạt cũ.");
        Program.Assert(await Read("SELECT COUNT(*) FROM (SELECT KichBan FROM #SelectItem GROUP BY KichBan HAVING COUNT(*)=12) q;")=="10", "Mười tình huống đều có 12 người.");
        Program.Assert(await Read("SELECT COUNT(*) FROM #SelectItem c JOIN dbo.BangLuong p ON p.Payroll_ID=c.Payroll_ID WHERE c.KichBan IN(5,6,7,10) AND p.PenaltyRule_ID IS NULL;")=="48", "Nhiều loại lỗi liệt kê từng quy định, không gán nhầm một quy định duy nhất.");
        Program.Assert(await Read("SELECT COUNT(*) FROM #SelectItem c JOIN dbo.ChamCongThang m ON m.MonthlyAttendance_ID=c.MonthlyAttendance_ID WHERE c.KichBan=8 AND m.UnapprovedLeaveDays=2;")=="12", "Trường hợp nghỉ hai ngày đồng bộ công tháng.");
        Program.Assert(before_employee_501==await Read("SELECT (SELECT * FROM dbo.BangLuong WHERE Employee_ID='NV501' ORDER BY Payroll_ID FOR JSON PATH)+(SELECT * FROM dbo.ChamCongNgay WHERE Employee_ID='NV501' ORDER BY Attendance_ID FOR JSON PATH);")
            && before_employee_700==await Read("SELECT * FROM dbo.BangLuong WHERE Employee_ID='NV700' ORDER BY Payroll_ID FOR JSON PATH;"), "NV501 và các khoản phạt cũ giữ nguyên.");
        Program.Assert(await Read("SELECT COUNT(*) FROM dbo.KhenThuongNhanVien;")=="106", "Bỏ 16 khoản chuyên cần không còn đủ điều kiện, giữ các khoản khác.");
        var attendance_service=ServiceFactory.CreateMonthlyAttendanceService(connection_string);
        BangLuongBUS stream=ServiceFactory.CreatePayrollService(connection_string);
        var selected_id=(await Read("SELECT STRING_AGG(Payroll_ID,',') FROM #SelectItem;")).Split(',').ToHashSet();
        var components=(await stream.LayDanhSachAsync()).Where(x=>selected_id.Contains(x.Id)).ToList();
        Program.Assert(components.Count==120 && components.All(x=>!x.PenaltyReason.Contains("bộ mẫu 120")),"Dấu theo dõi nằm trong metadata, không nằm trong lý do hiển thị.");
        foreach(var payroll_record in components)
        {
            var saved_attendance=await new MonthlyAttendanceDAO(new MyConnection(connection_string)).GetByCodeAsync(payroll_record.MonthlyAttendanceId);
            var payroll_work_days=await attendance_service.CalculateAsync(payroll_record.EmployeeId,payroll_record.SalaryMonth,payroll_record.SalaryYear,saved_attendance!.StandardWorkDays);
            Program.Assert(payroll_work_days.PayrollWorkDays==saved_attendance.PayrollWorkDays && payroll_work_days.UnapprovedLeaveDays==saved_attendance.UnapprovedLeaveDays && payroll_work_days.OvertimeHours==saved_attendance.OvertimeHours,"Công tháng khớp BUS sau sửa chấm công.");
            var calculated=await stream.TinhLuongAsync(payroll_record.MonthlyAttendanceId,payroll_record.PositionAllowance,payroll_record.Penalty,payroll_record.Status,payroll_record.PenaltyReason,ma_quy_dinh_phat:payroll_record.PenaltyRuleId);
            Program.Assert(calculated.NetSalary==payroll_record.NetSalary && calculated.HolidayBonus==payroll_record.HolidayBonus,"Bảng lương khớp BUS cả thưởng và khoản phạt mới.");
        }
        string first_run=await Read("SELECT * FROM dbo.BangLuong ORDER BY Payroll_ID FOR JSON PATH;");
        await Apply();
        Program.Assert(first_run==await Read("SELECT * FROM dbo.BangLuong ORDER BY Payroll_ID FOR JSON PATH;"),"Chạy lại không thêm hoặc cộng dồn phạt.");
        // Giả lập DB của phiên bản cũ để kiểm tra việc chuyển nhãn ra metadata.
        await Run("""
            EXEC sys.sp_dropextendedproperty @name=N'HRM_PenaltyDemo120',
                @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'BangLuong';
            UPDATE p SET PenaltyReason=PenaltyReason+NCHAR(13)+NCHAR(10)+N'Tình huống thuộc bộ mẫu 120 nhân viên.'
            FROM dbo.BangLuong p JOIN #SelectItem c ON c.Payroll_ID=p.Payroll_ID;
            """);
        string labels=(await File.ReadAllTextAsync(Path.Combine(origin,"database","18_PenaltyReasonDisplay.sql")))
            .Replace("HumanResourceManagement",new SqlConnectionStringBuilder(connection_string).InitialCatalog);
        for(int attempt=0;attempt<2;attempt++) foreach(string batch in Regex.Split(labels,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase))
            if(!string.IsNullOrWhiteSpace(batch)) await Run(batch);
        Program.Assert(first_run==await Read("SELECT * FROM dbo.BangLuong ORDER BY Payroll_ID FOR JSON PATH;"),"Bỏ đúng dòng nhãn, giữ toàn bộ nội dung lỗi và số tiền.");
        Program.Assert(await Read("SELECT COUNT(DISTINCT value) FROM STRING_SPLIT((SELECT CONVERT(nvarchar(3500),value) FROM sys.extended_properties WHERE major_id=OBJECT_ID(N'dbo.BangLuong') AND minor_id=0 AND name=N'HRM_PenaltyDemo120'),',');")=="120",
            "Giữ đủ danh sách trong metadata để chống thêm trùng.");
        await Apply();
        Program.Assert(first_run==await Read("SELECT * FROM dbo.BangLuong ORDER BY Payroll_ID FOR JSON PATH;"),"Script 17 nhận diện metadata sau khi bỏ nhãn, không thêm người mới.");
        await Run("""
            DELETE p FROM dbo.BangLuong p JOIN #TestNv v ON v.Id=p.Employee_ID;
            DELETE r FROM dbo.KhenThuongNhanVien r JOIN #TestNv v ON v.Id=r.Employee_ID;
            DELETE m FROM dbo.ChamCongThang m JOIN #TestNv v ON v.Id=m.Employee_ID;
            DELETE a FROM dbo.ChamCongNgay a JOIN #TestNv v ON v.Id=a.Employee_ID;
            DELETE e FROM dbo.NhanVien e JOIN #TestNv v ON v.Id=e.Employee_ID WHERE NOT EXISTS(SELECT 1 FROM #TestNvCu n WHERE n.Employee_ID=e.Employee_ID);
            """);
        Console.WriteLine("PASS SQL: thêm đúng 120 người, 10 tình huống, NV501 giữ nguyên, công/thưởng/lương khớp BUS và không cộng dồn.");
    }
}
