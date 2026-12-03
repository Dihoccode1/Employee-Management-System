using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuThem120NguoiBiPhat
{
    public static async Task ThucHienAsync(string chuoi_ket_noi,string goc)
    {
        using var cn=new SqlConnection(chuoi_ket_noi); await cn.OpenAsync();
        async Task Chay(string sql) { using var cmd=new SqlCommand(sql,cn) { CommandTimeout=120 }; await cmd.ExecuteNonQueryAsync(); }
        async Task<string> Doc(string sql) { using var cmd=new SqlCommand(sql,cn); return Convert.ToString(await cmd.ExecuteScalarAsync()) ?? ""; }
        await Chay("""
            SET DATEFIRST 1;
            SELECT Employee_ID INTO #TestNvCu FROM dbo.Employees;
            ;WITH So AS (SELECT 1 n UNION ALL SELECT n+1 FROM So WHERE n<120)
            SELECT 'NV'+FORMAT(n,'000') Ma INTO #TestNv FROM So OPTION(MAXRECURSION 200);
            INSERT #TestNv VALUES('NV501'),('NV700');
            INSERT dbo.Employees(Employee_ID,FullName,HireDate,CurrentBaseSalary)
            SELECT v.Ma,N'Nhân viên kiểm thử phạt '+v.Ma,'20200101',8000000 FROM #TestNv v
            WHERE NOT EXISTS(SELECT 1 FROM dbo.Employees e WHERE e.Employee_ID=v.Ma);
            IF NOT EXISTS(SELECT 1 FROM dbo.AttendanceStatuses WHERE AttendanceStatus=N'Đi làm')
                INSERT dbo.AttendanceStatuses(AttendanceStatus,Description) VALUES(N'Đi làm',N'Kiểm thử');
            IF NOT EXISTS(SELECT 1 FROM dbo.AttendanceStatuses WHERE AttendanceStatus=N'Nghỉ không phép')
                INSERT dbo.AttendanceStatuses(AttendanceStatus,Description) VALUES(N'Nghỉ không phép',N'Kiểm thử');
            IF NOT EXISTS(SELECT 1 FROM dbo.RewardRules WHERE Name=N'Thưởng chuyên cần')
                INSERT dbo.RewardRules(Name,Description,MinimumWorkDays,RewardConditions,RewardAmount,EffectiveDate)
                VALUES(N'Thưởng chuyên cần',N'Kiểm thử',20,N'Không nghỉ không phép trong kỳ.',500000,'20260101');
            ;WITH Ngay AS (SELECT CONVERT(date,'20260901') d UNION ALL SELECT DATEADD(day,1,d) FROM Ngay WHERE d<'20261130')
            SELECT d INTO #TestNgay FROM Ngay WHERE DATEPART(weekday,d)<>7 OPTION(MAXRECURSION 100);
            INSERT dbo.Attendance(Employee_ID,AttendanceStatus_ID,WorkDate,CheckIn,CheckOut,AttendanceStatus)
            SELECT v.Ma,s.AttendanceStatus_ID,d.d,'08:00','16:00',N'Đi làm'
            FROM #TestNv v CROSS JOIN #TestNgay d CROSS JOIN dbo.AttendanceStatuses s
            WHERE s.AttendanceStatus=N'Đi làm';
            INSERT dbo.MonthlyAttendance(Employee_ID,[Month],[Year],StandardWorkDays,ActualWorkDays,PaidLeaveDays,UnpaidLeaveDays,ApprovedLeaveDays,UnapprovedLeaveDays,OvertimeHours,PayrollWorkDays)
            SELECT v.Ma,MONTH(d.d),2026,COUNT(*),COUNT(*),0,0,0,0,0,COUNT(*) FROM #TestNv v CROSS JOIN #TestNgay d GROUP BY v.Ma,MONTH(d.d);
            INSERT dbo.EmployeeRewards(Employee_ID,RewardRule_ID,Project_ID,RewardDate,Reason,RewardAmount,PaymentStatus)
            SELECT v.Ma,r.RewardRule_ID,NULL,'20261130',N'Thưởng chuyên cần tháng 11/2026.',500000,N'Chờ chi trả'
            FROM #TestNv v CROSS JOIN dbo.RewardRules r WHERE r.Name=N'Thưởng chuyên cần';
            INSERT dbo.Payroll(Employee_ID,MonthlyAttendance_ID,SalaryMonth,SalaryYear,SalaryQuarter,WorkDays,HolidayBonus,ProjectBonus,
                PositionAllowance,SeniorityAllowance,ProjectAllowance,Penalty,BaseSalary,NetSalary,Status,PenaltyReason)
            SELECT e.Employee_ID,m.MonthlyAttendance_ID,m.[Month],2026,(m.[Month]-1)/3+1,m.PayrollWorkDays,
                CASE WHEN m.[Month]=11 THEN 500000 ELSE 0 END,0,500000,0,0,
                CASE WHEN e.Employee_ID='NV700' AND m.[Month]=9 THEN 100000 ELSE 0 END,e.CurrentBaseSalary,
                e.CurrentBaseSalary+500000+CASE WHEN m.[Month]=11 THEN 500000 ELSE 0 END-CASE WHEN e.Employee_ID='NV700' AND m.[Month]=9 THEN 100000 ELSE 0 END,
                N'Chờ chi trả',CASE WHEN e.Employee_ID='NV700' AND m.[Month]=9 THEN N'Khoản cũ giữ nguyên' ELSE NULL END
            FROM dbo.Employees e JOIN #TestNv v ON v.Ma=e.Employee_ID JOIN dbo.MonthlyAttendance m ON m.Employee_ID=e.Employee_ID;
            """);
        string truoc501=await Doc("SELECT (SELECT * FROM dbo.Payroll WHERE Employee_ID='NV501' ORDER BY Payroll_ID FOR JSON PATH)+(SELECT * FROM dbo.Attendance WHERE Employee_ID='NV501' ORDER BY Attendance_ID FOR JSON PATH);");
        string truoc700=await Doc("SELECT * FROM dbo.Payroll WHERE Employee_ID='NV700' ORDER BY Payroll_ID FOR JSON PATH;");
        string script=(await File.ReadAllTextAsync(Path.Combine(goc,"co_so_du_lieu","17_Them120NhanVienBiPhat.sql")))
            .Replace("HumanResourceManagement",new SqlConnectionStringBuilder(chuoi_ket_noi).InitialCatalog);
        async Task ApDung() { foreach(string lo in Regex.Split(script,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase)) if(!string.IsNullOrWhiteSpace(lo)) await Chay(lo); }
        await ApDung();
        ChuongTrinh.XacNhan(await Doc("SELECT COUNT(DISTINCT Employee_ID) FROM dbo.Payroll WHERE Penalty>0;")=="121", "Thêm đúng 120 người mới, giữ người bị phạt cũ.");
        ChuongTrinh.XacNhan(await Doc("SELECT COUNT(*) FROM (SELECT KichBan FROM #Chon GROUP BY KichBan HAVING COUNT(*)=12) q;")=="10", "Mười tình huống đều có 12 người.");
        ChuongTrinh.XacNhan(await Doc("SELECT COUNT(*) FROM #Chon c JOIN dbo.Payroll p ON p.Payroll_ID=c.Payroll_ID WHERE c.KichBan IN(5,6,7,10) AND p.PenaltyRule_ID IS NULL;")=="48", "Nhiều loại lỗi liệt kê từng quy định, không gán nhầm một quy định duy nhất.");
        ChuongTrinh.XacNhan(await Doc("SELECT COUNT(*) FROM #Chon c JOIN dbo.MonthlyAttendance m ON m.MonthlyAttendance_ID=c.MonthlyAttendance_ID WHERE c.KichBan=8 AND m.UnapprovedLeaveDays=2;")=="12", "Trường hợp nghỉ hai ngày đồng bộ công tháng.");
        ChuongTrinh.XacNhan(truoc501==await Doc("SELECT (SELECT * FROM dbo.Payroll WHERE Employee_ID='NV501' ORDER BY Payroll_ID FOR JSON PATH)+(SELECT * FROM dbo.Attendance WHERE Employee_ID='NV501' ORDER BY Attendance_ID FOR JSON PATH);")
            && truoc700==await Doc("SELECT * FROM dbo.Payroll WHERE Employee_ID='NV700' ORDER BY Payroll_ID FOR JSON PATH;"), "NV501 và các khoản phạt cũ giữ nguyên.");
        ChuongTrinh.XacNhan(await Doc("SELECT COUNT(*) FROM dbo.EmployeeRewards;")=="106", "Bỏ 16 khoản chuyên cần không còn đủ điều kiện, giữ các khoản khác.");
        var cong=BoTaoDichVu.TaoHangThangChamCongDichVu(chuoi_ket_noi);
        var luong=BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi);
        var ma_da_chon=(await Doc("SELECT STRING_AGG(Payroll_ID,',') FROM #Chon;")).Split(',').ToHashSet();
        var cac_khoan=(await luong.LayDanhSachAsync()).Where(x=>ma_da_chon.Contains(x.Ma)).ToList();
        ChuongTrinh.XacNhan(cac_khoan.Count==120 && cac_khoan.All(x=>!x.LyDoPhat.Contains("bộ mẫu 120")),"Dấu theo dõi nằm trong metadata, không nằm trong lý do hiển thị.");
        foreach(var bl in cac_khoan)
        {
            var cong_da_luu=await new ChamCongThangDAO(new MyConnection(chuoi_ket_noi)).LayTheoMaAsync(bl.MaChamCongThang);
            var cong_tinh=await cong.TinhToanAsync(bl.MaNhanVien,bl.ThangLuong,bl.NamLuong,cong_da_luu!.NgayCongChuan);
            ChuongTrinh.XacNhan(cong_tinh.NgayCongTinhLuong==cong_da_luu.NgayCongTinhLuong && cong_tinh.NgayNghiKhongPhep==cong_da_luu.NgayNghiKhongPhep && cong_tinh.GioTangCa==cong_da_luu.GioTangCa,"Công tháng khớp BUS sau sửa chấm công.");
            var tinh=await luong.TinhLuongAsync(bl.MaChamCongThang,bl.PhuCapChucVu,bl.TienPhat,bl.TrangThai,bl.LyDoPhat,ma_quy_dinh_phat:bl.MaQuyDinhPhat);
            ChuongTrinh.XacNhan(tinh.LuongThucNhan==bl.LuongThucNhan && tinh.ThuongLeTet==bl.ThuongLeTet,"Bảng lương khớp BUS cả thưởng và khoản phạt mới.");
        }
        string lan1=await Doc("SELECT * FROM dbo.Payroll ORDER BY Payroll_ID FOR JSON PATH;");
        await ApDung();
        ChuongTrinh.XacNhan(lan1==await Doc("SELECT * FROM dbo.Payroll ORDER BY Payroll_ID FOR JSON PATH;"),"Chạy lại không thêm hoặc cộng dồn phạt.");
        // Giả lập DB của phiên bản cũ để kiểm tra việc chuyển nhãn ra metadata.
        await Chay("""
            EXEC sys.sp_dropextendedproperty @name=N'HRM_PenaltyDemo120',
                @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'Payroll';
            UPDATE p SET PenaltyReason=PenaltyReason+NCHAR(13)+NCHAR(10)+N'Tình huống thuộc bộ mẫu 120 nhân viên.'
            FROM dbo.Payroll p JOIN #Chon c ON c.Payroll_ID=p.Payroll_ID;
            """);
        string bo_nhan=(await File.ReadAllTextAsync(Path.Combine(goc,"co_so_du_lieu","18_BoNhanDuLieuTrongLyDoPhat.sql")))
            .Replace("HumanResourceManagement",new SqlConnectionStringBuilder(chuoi_ket_noi).InitialCatalog);
        for(int lan=0;lan<2;lan++) foreach(string lo in Regex.Split(bo_nhan,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase))
            if(!string.IsNullOrWhiteSpace(lo)) await Chay(lo);
        ChuongTrinh.XacNhan(lan1==await Doc("SELECT * FROM dbo.Payroll ORDER BY Payroll_ID FOR JSON PATH;"),"Bỏ đúng dòng nhãn, giữ toàn bộ nội dung lỗi và số tiền.");
        ChuongTrinh.XacNhan(await Doc("SELECT COUNT(DISTINCT value) FROM STRING_SPLIT((SELECT CONVERT(nvarchar(3500),value) FROM sys.extended_properties WHERE major_id=OBJECT_ID(N'dbo.Payroll') AND minor_id=0 AND name=N'HRM_PenaltyDemo120'),',');")=="120",
            "Giữ đủ danh sách trong metadata để chống thêm trùng.");
        await ApDung();
        ChuongTrinh.XacNhan(lan1==await Doc("SELECT * FROM dbo.Payroll ORDER BY Payroll_ID FOR JSON PATH;"),"Script 17 nhận diện metadata sau khi bỏ nhãn, không thêm người mới.");
        await Chay("""
            DELETE p FROM dbo.Payroll p JOIN #TestNv v ON v.Ma=p.Employee_ID;
            DELETE r FROM dbo.EmployeeRewards r JOIN #TestNv v ON v.Ma=r.Employee_ID;
            DELETE m FROM dbo.MonthlyAttendance m JOIN #TestNv v ON v.Ma=m.Employee_ID;
            DELETE a FROM dbo.Attendance a JOIN #TestNv v ON v.Ma=a.Employee_ID;
            DELETE e FROM dbo.Employees e JOIN #TestNv v ON v.Ma=e.Employee_ID WHERE NOT EXISTS(SELECT 1 FROM #TestNvCu n WHERE n.Employee_ID=e.Employee_ID);
            """);
        Console.WriteLine("PASS SQL: thêm đúng 120 người, 10 tình huống, NV501 giữ nguyên, công/thưởng/lương khớp BUS và không cộng dồn.");
    }
}
