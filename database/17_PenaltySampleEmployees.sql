-- Bổ sung 120 nhân viên chưa từng bị phạt, trong bộ mẫu 09-11/2026.
-- Chạy sau script 16. Không thay đổi NV501 hoặc các khoản phạt cũ.
-- Nhiều lỗi: để PenaltyRule_ID NULL, liệt kê từng mã QDP, mã công ngày và tiền trong PenaltyReason.
-- Chạy lại nhận diện bộ mẫu đã bổ sung, không cộng thêm người/lỗi.
USE HumanResourceManagement;
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @dau_mau nvarchar(100)=N'Tình huống thuộc bộ mẫu 120 nhân viên.';
    DECLARE @ds_da_chon nvarchar(3500)=(SELECT CONVERT(nvarchar(3500),value) FROM sys.extended_properties
        WHERE major_id=OBJECT_ID(N'dbo.BangLuong') AND minor_id=0 AND name=N'HRM_PenaltyDemo120');
    IF @ds_da_chon IS NOT NULL
    BEGIN
        IF (SELECT COUNT(DISTINCT value) FROM STRING_SPLIT(@ds_da_chon,N','))<>120
            THROW 51170,N'Metadata của đợt bổ sung không đủ 120 người; dừng để tránh trùng.',1;
        COMMIT TRANSACTION;
        SELECT 120 AS NhanVienDaBoSung,N'Đợt bổ sung đã tồn tại, không thay đổi dữ liệu.' AS KetQua;
        RETURN;
    END;
    DECLARE @da_bo_sung int=(SELECT COUNT(DISTINCT Employee_ID) FROM dbo.BangLuong WHERE CHARINDEX(@dau_mau,PenaltyReason)>0);
    IF @da_bo_sung>0
    BEGIN
        IF @da_bo_sung<>120 THROW 51170,N'Bộ mẫu đã có nhưng không đủ 120 người; dừng để tránh thêm trùng.',1;
        SELECT @ds_da_chon=STRING_AGG(CONVERT(nvarchar(max),Employee_ID),N',') FROM
            (SELECT DISTINCT Employee_ID FROM dbo.BangLuong WHERE CHARINDEX(@dau_mau,PenaltyReason)>0) d;
        EXEC sys.sp_addextendedproperty @name=N'HRM_PenaltyDemo120',@value=@ds_da_chon,
            @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'BangLuong';
        COMMIT TRANSACTION;
        SELECT @da_bo_sung AS NhanVienDaBoSung,N'Bộ mẫu đã tồn tại, không thay đổi dữ liệu.' AS KetQua;
        RETURN;
    END;

    DECLARE @so_nguoi_truoc int=(SELECT COUNT(DISTINCT Employee_ID) FROM dbo.BangLuong WHERE Penalty>0);
    DECLARE @gio_chuan decimal(7,2)=COALESCE((SELECT TRY_CONVERT(decimal(7,2),Value) FROM dbo.ThamSoHeThong WHERE Parameter_ID='STANDARD_WORK_HOURS'),8);
    DECLARE @tre_cho_phep int=COALESCE((SELECT TRY_CONVERT(int,Value) FROM dbo.ThamSoHeThong WHERE Parameter_ID='LATE_THRESHOLD_MINUTES'),15);
    IF @gio_chuan<=0 OR @gio_chuan>16 OR @tre_cho_phep<0 OR @tre_cho_phep>=25
        THROW 51171,N'Tham số giờ làm/ngưỡng đi trễ không phù hợp bộ mẫu này.',1;
    DECLARE @tre_nhe int=@tre_cho_phep+5,@tre_nang int=CASE WHEN @tre_cho_phep+15>45 THEN @tre_cho_phep+15 ELSE 45 END;
    DECLARE @gio_vao time=CONVERT(time,'08:00'),@gio_ra time=CONVERT(time,DATEADD(minute,CONVERT(int,@gio_chuan*60),CONVERT(datetime,'19000101 08:00')));
    DECLARE @trang_thai_nghi varchar(25)=(SELECT TOP(1) AttendanceStatus_ID FROM dbo.TrangThaiChamCong WHERE AttendanceStatus=N'Nghỉ không phép' ORDER BY AttendanceStatus_ID);
    IF @trang_thai_nghi IS NULL THROW 51172,N'Thiếu trạng thái nghỉ không phép.',1;
    SELECT v.Type,r.PenaltyRule_ID,r.Name,r.PenaltyAmount,r.EffectiveDate INTO #QuyDinh
    FROM (VALUES(1,N'Đi trễ dưới 30 phút'),(2,N'Đi trễ từ 30 phút'),(3,N'Về sớm không có phép'),
        (4,N'Không tuân thủ nội quy'),(5,N'Nghỉ không phép')) v(Type,Name)
    JOIN dbo.QuyDinhPhat r ON r.Name=v.Name AND r.PenaltyAmount>0;
    IF (SELECT COUNT(*) FROM #QuyDinh)<>5 THROW 51173,N'Cần đúng 5 quy định phạt mẫu với mức tiền lớn hơn 0.',1;

    -- Ghi lại NV501 và các bảng có thể bị tác động để kiểm chứng sau giao dịch.
    DECLARE @giu_501 nvarchar(max)=(SELECT
        (SELECT * FROM dbo.NhanVien WHERE Employee_ID='NV501' FOR JSON PATH) AS Employee,
        (SELECT * FROM dbo.ChamCongNgay WHERE Employee_ID='NV501' ORDER BY Attendance_ID FOR JSON PATH) AS CongNgay,
        (SELECT * FROM dbo.ChamCongThang WHERE Employee_ID='NV501' ORDER BY MonthlyAttendance_ID FOR JSON PATH) AS MonthlyAttendance,
        (SELECT * FROM dbo.BangLuong WHERE Employee_ID='NV501' ORDER BY Payroll_ID FOR JSON PATH) AS Luong,
        (SELECT * FROM dbo.KhenThuongNhanVien WHERE Employee_ID='NV501' ORDER BY EmployeeReward_ID FOR JSON PATH) AS Bonus
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);

    ;WITH DuDieuKien AS (
        SELECT e.Employee_ID,ROW_NUMBER() OVER(ORDER BY TRY_CONVERT(int,SUBSTRING(e.Employee_ID,3,20)),e.Employee_ID) AS STT
        FROM dbo.NhanVien e
        WHERE e.Employee_ID<>'NV501' AND e.IsActive=1 AND e.HireDate<='20260901'
            AND NOT EXISTS(SELECT 1 FROM dbo.BangLuong p WHERE p.Employee_ID=e.Employee_ID AND p.Penalty>0)
            AND (SELECT COUNT(*) FROM dbo.BangLuong p JOIN dbo.ChamCongThang m ON m.MonthlyAttendance_ID=p.MonthlyAttendance_ID
                AND m.Employee_ID=p.Employee_ID AND m.[Month]=p.SalaryMonth AND m.[Year]=p.SalaryYear
                WHERE p.Employee_ID=e.Employee_ID AND p.SalaryYear=2026 AND p.SalaryMonth BETWEEN 9 AND 11
                    AND p.Penalty=0 AND p.PenaltyRule_ID IS NULL AND NULLIF(LTRIM(RTRIM(p.PenaltyReason)),N'') IS NULL
                    AND p.SourceDetailsJson IS NULL AND m.UnapprovedLeaveDays=0 AND m.StandardWorkDays>0)=3
    )
    SELECT TOP(120) e.Employee_ID,e.STT,CONVERT(int,(e.STT-1)%10+1) AS KichBan,
        p.Payroll_ID,p.MonthlyAttendance_ID,p.SalaryMonth,p.SalaryYear INTO #SelectItem
    FROM DuDieuKien e JOIN dbo.BangLuong p ON p.Employee_ID=e.Employee_ID
        AND p.SalaryYear=2026 AND p.SalaryMonth=9+((e.STT-1)/10)%3
    ORDER BY e.STT;
    IF (SELECT COUNT(*) FROM #SelectItem)<>120 THROW 51174,N'Không đủ 120 nhân viên phù hợp để bổ sung.',1;
    IF EXISTS(SELECT 1 FROM #SelectItem WHERE Employee_ID='NV501') THROW 51175,N'NV501 phải được giữ nguyên.',1;

    SELECT a.Attendance_ID,a.Employee_ID,a.WorkDate,
        ROW_NUMBER() OVER(PARTITION BY a.Employee_ID ORDER BY a.WorkDate,a.Attendance_ID) AS NgaySo INTO #NgayLam
    FROM dbo.ChamCongNgay a JOIN #SelectItem c ON c.Employee_ID=a.Employee_ID
        AND YEAR(a.WorkDate)=c.SalaryYear AND MONTH(a.WorkDate)=c.SalaryMonth
    WHERE a.AttendanceStatus IN(N'Đi làm',N'Có mặt');
    IF EXISTS(SELECT 1 FROM #SelectItem c WHERE (SELECT COUNT(*) FROM #NgayLam n WHERE n.Employee_ID=c.Employee_ID)<3)
        THROW 51176,N'Nhân viên được chọn cần có ít nhất 3 ngày đi làm trong kỳ.',1;

    -- 10 tình huống, 12 người/tình huống: đơn lỗi, nhiều lỗi, lỗi kèm nghỉ không phép.
    SELECT c.Employee_ID,c.Payroll_ID,c.SalaryMonth,c.SalaryYear,c.KichBan,n.Attendance_ID,n.WorkDate,
        v.ThuTu,q.Type,q.PenaltyRule_ID,q.Name,q.PenaltyAmount INTO #Loi
    FROM #SelectItem c
    JOIN (VALUES (1,1,1),(2,1,2),(3,1,3),(4,1,5),(5,1,1),(5,2,3),
        (6,1,2),(6,2,5),(7,1,1),(7,2,3),(7,3,5),(8,1,5),(8,2,5),
        (9,1,4),(10,1,2),(10,2,3),(10,3,4)) v(KichBan,ThuTu,Type) ON v.KichBan=c.KichBan
    JOIN #QuyDinh q ON q.Type=v.Type
    JOIN #NgayLam n ON n.Employee_ID=c.Employee_ID AND n.NgaySo=v.ThuTu;
    IF EXISTS(SELECT 1 FROM #Loi l JOIN #QuyDinh q ON q.Type=l.Type WHERE q.EffectiveDate>l.WorkDate)
        THROW 51177,N'Quy định phạt chưa có hiệu lực ở ngày tình huống mẫu.',1;

    UPDATE a SET
        AttendanceStatus_ID=CASE WHEN l.Type=5 THEN @trang_thai_nghi ELSE a.AttendanceStatus_ID END,
        AttendanceStatus=CASE WHEN l.Type=5 THEN N'Nghỉ không phép' ELSE a.AttendanceStatus END,
        CheckIn=CASE WHEN l.Type=5 THEN CONVERT(time,'00:00')
            WHEN l.Type=1 THEN CONVERT(time,DATEADD(minute,@tre_nhe,CONVERT(datetime,@gio_vao)))
            WHEN l.Type=2 THEN CONVERT(time,DATEADD(minute,@tre_nang,CONVERT(datetime,@gio_vao)))
            WHEN l.Type=3 THEN @gio_vao ELSE a.CheckIn END,
        CheckOut=CASE WHEN l.Type=5 THEN CONVERT(time,'00:00')
            WHEN l.Type IN(1,2) THEN @gio_ra
            WHEN l.Type=3 THEN CONVERT(time,DATEADD(minute,-45,CONVERT(datetime,@gio_ra))) ELSE a.CheckOut END
    FROM dbo.ChamCongNgay a JOIN #Loi l ON l.Attendance_ID=a.Attendance_ID;

    -- Tổng hợp lại công tháng theo đúng quy tắc ChamCongThangBUS.
    SELECT c.MonthlyAttendance_ID,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Đi làm',N'Có mặt') THEN 1 ELSE 0 END) AS DiLam,
        SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ hưởng lương' THEN 1 ELSE 0 END) AS HuongLuong,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Nghỉ không lương',N'Nghỉ có phép',N'Nghỉ không phép') THEN 1 ELSE 0 END) AS KhongLuong,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Nghỉ hưởng lương',N'Nghỉ có phép') THEN 1 ELSE 0 END) AS CoPhep,
        SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ không phép' THEN 1 ELSE 0 END) AS KhongPhep,
        ROUND(SUM(CASE WHEN a.AttendanceStatus IN(N'Đi làm',N'Có mặt') AND h.SoGio>@gio_chuan THEN h.SoGio-@gio_chuan ELSE 0 END),2) AS TangCa
    INTO #CongMoi FROM #SelectItem c JOIN dbo.ChamCongNgay a ON a.Employee_ID=c.Employee_ID
        AND YEAR(a.WorkDate)=c.SalaryYear AND MONTH(a.WorkDate)=c.SalaryMonth
    CROSS APPLY(VALUES((DATEDIFF(minute,a.CheckIn,a.CheckOut)+CASE WHEN a.CheckOut<a.CheckIn THEN 1440 ELSE 0 END)/60.0)) h(SoGio)
    GROUP BY c.MonthlyAttendance_ID;
    UPDATE m SET ActualWorkDays=s.DiLam,PaidLeaveDays=s.HuongLuong,UnpaidLeaveDays=s.KhongLuong,
        ApprovedLeaveDays=s.CoPhep,UnapprovedLeaveDays=s.KhongPhep,OvertimeHours=s.TangCa,PayrollWorkDays=s.DiLam+s.HuongLuong
    FROM dbo.ChamCongThang m JOIN #CongMoi s ON s.MonthlyAttendance_ID=m.MonthlyAttendance_ID;

    -- Không còn thưởng chuyên cần nếu nghỉ không phép hoặc không đủ công theo quy định trong DB.
    DELETE t FROM dbo.KhenThuongNhanVien t JOIN #SelectItem c ON c.Employee_ID=t.Employee_ID
        AND YEAR(t.RewardDate)=c.SalaryYear AND MONTH(t.RewardDate)=c.SalaryMonth
    JOIN dbo.ChamCongThang m ON m.MonthlyAttendance_ID=c.MonthlyAttendance_ID
    JOIN dbo.QuyDinhKhenThuong r ON r.RewardRule_ID=t.RewardRule_ID
    WHERE r.Name=N'Thưởng chuyên cần' AND t.PaymentStatus=N'Chờ chi trả'
        AND (m.UnapprovedLeaveDays>0 OR m.ActualWorkDays<r.MinimumWorkDays);
    DECLARE @thuong_bo int=@@ROWCOUNT;

    SELECT l.Payroll_ID,SUM(l.PenaltyAmount) AS TongPhat,
        CASE WHEN COUNT(DISTINCT l.PenaltyRule_ID)=1 THEN MIN(l.PenaltyRule_ID) END AS MaQuyDinh,
        STRING_AGG(CONVERT(nvarchar(max),CONCAT(l.Name,N' (',l.PenaltyRule_ID,N', ',l.Attendance_ID,N', ',CONVERT(nvarchar(10),l.WorkDate,103),N'): ',
            CASE l.Type WHEN 1 THEN CONCAT(N'vào ',CONVERT(nvarchar(5),a.CheckIn,108),N', trễ ',@tre_nhe,N' phút; ')
                WHEN 2 THEN CONCAT(N'vào ',CONVERT(nvarchar(5),a.CheckIn,108),N', trễ ',@tre_nang,N' phút; ')
                WHEN 3 THEN CONCAT(N'ra ',CONVERT(nvarchar(5),a.CheckOut,108),N', sớm 45 phút; ')
                WHEN 5 THEN N'nghỉ 1 ngày; ' ELSE N'vi phạm nội quy; ' END,
            FORMAT(l.PenaltyAmount,CASE WHEN l.PenaltyAmount=ROUND(l.PenaltyAmount,0) THEN 'N0' ELSE 'N2' END,'vi-VN'),N'đ.')),NCHAR(13)+NCHAR(10))
            WITHIN GROUP(ORDER BY l.ThuTu) AS Reason
    INTO #PhatMoi FROM #Loi l JOIN dbo.ChamCongNgay a ON a.Attendance_ID=l.Attendance_ID GROUP BY l.Payroll_ID;
    IF EXISTS(SELECT 1 FROM #PhatMoi WHERE LEN(Reason)>500) THROW 51178,N'Lý do phạt vượt 500 ký tự; dừng để không cắt nội dung.',1;

    UPDATE p SET WorkDays=m.PayrollWorkDays,BaseSalary=e.CurrentBaseSalary,
        HolidayBonus=ISNULL(t.ThuongKhac,0),ProjectBonus=ISNULL(t.ProjectBonus,0),
        SeniorityAllowance=ISNULL(allowance.ThamNien,0),ProjectAllowance=ISNULL(allowance.Project,0),
        EmployeeAllowance_ID=CASE WHEN allowance.SoKhoan=1 THEN allowance.Id END,
        Penalty=f.TongPhat,PenaltyRule_ID=f.MaQuyDinh,PenaltyReason=f.Reason,
        NetSalary=ROUND(e.CurrentBaseSalary*m.PayrollWorkDays/m.StandardWorkDays,2)+p.PositionAllowance
            +ISNULL(t.ThuongKhac,0)+ISNULL(t.ProjectBonus,0)+ISNULL(allowance.ThamNien,0)+ISNULL(allowance.Project,0)-f.TongPhat
    FROM dbo.BangLuong p JOIN #SelectItem c ON c.Payroll_ID=p.Payroll_ID
    JOIN dbo.ChamCongThang m ON m.MonthlyAttendance_ID=c.MonthlyAttendance_ID
    JOIN dbo.NhanVien e ON e.Employee_ID=c.Employee_ID
    JOIN #PhatMoi f ON f.Payroll_ID=p.Payroll_ID
    OUTER APPLY(SELECT SUM(CASE WHEN Project_ID IS NULL THEN RewardAmount ELSE 0 END) AS ThuongKhac,
        SUM(CASE WHEN Project_ID IS NOT NULL THEN RewardAmount ELSE 0 END) AS ProjectBonus
        FROM dbo.KhenThuongNhanVien WHERE Employee_ID=c.Employee_ID AND YEAR(RewardDate)=c.SalaryYear AND MONTH(RewardDate)=c.SalaryMonth) t
    OUTER APPLY(SELECT COUNT(*) AS SoKhoan,MIN(EmployeeAllowance_ID) AS Id,
        SUM(CASE WHEN Project_ID IS NULL THEN AllowanceAmount ELSE 0 END) AS ThamNien,
        SUM(CASE WHEN Project_ID IS NOT NULL THEN AllowanceAmount ELSE 0 END) AS Project
        FROM dbo.PhuCapNhanVien WHERE Employee_ID=c.Employee_ID
            AND StartDate<=EOMONTH(DATEFROMPARTS(c.SalaryYear,c.SalaryMonth,1))
            AND (EndDate IS NULL OR EndDate>=DATEFROMPARTS(c.SalaryYear,c.SalaryMonth,1))) allowance;

    IF (SELECT COUNT(DISTINCT Employee_ID) FROM dbo.BangLuong WHERE Penalty>0)<>@so_nguoi_truoc+120
        THROW 51179,N'Số nhân viên bị phạt không tăng đúng 120 người.',1;
    IF EXISTS(SELECT 1 FROM dbo.BangLuong p JOIN #SelectItem c ON c.Payroll_ID=p.Payroll_ID JOIN dbo.ChamCongThang m ON m.MonthlyAttendance_ID=p.MonthlyAttendance_ID
        WHERE p.WorkDays<>m.PayrollWorkDays OR p.NetSalary<0 OR p.NetSalary<>
            ROUND(p.BaseSalary*m.PayrollWorkDays/m.StandardWorkDays,2)+p.HolidayBonus+p.ProjectBonus+p.PositionAllowance+p.SeniorityAllowance+p.ProjectAllowance-p.Penalty)
        THROW 51180,N'Bảng lương mới không khớp công tháng hoặc công thức.',1;
    DECLARE @sau_501 nvarchar(max)=(SELECT
        (SELECT * FROM dbo.NhanVien WHERE Employee_ID='NV501' FOR JSON PATH) AS Employee,
        (SELECT * FROM dbo.ChamCongNgay WHERE Employee_ID='NV501' ORDER BY Attendance_ID FOR JSON PATH) AS CongNgay,
        (SELECT * FROM dbo.ChamCongThang WHERE Employee_ID='NV501' ORDER BY MonthlyAttendance_ID FOR JSON PATH) AS MonthlyAttendance,
        (SELECT * FROM dbo.BangLuong WHERE Employee_ID='NV501' ORDER BY Payroll_ID FOR JSON PATH) AS Luong,
        (SELECT * FROM dbo.KhenThuongNhanVien WHERE Employee_ID='NV501' ORDER BY EmployeeReward_ID FOR JSON PATH) AS Bonus
        FOR JSON PATH,WITHOUT_ARRAY_WRAPPER);
    IF @giu_501<>@sau_501 THROW 51181,N'NV501 đã bị thay đổi; hủy toàn bộ cập nhật.',1;
    SELECT @ds_da_chon=STRING_AGG(CONVERT(nvarchar(max),Employee_ID),N',') FROM #SelectItem;
    EXEC sys.sp_addextendedproperty @name=N'HRM_PenaltyDemo120',@value=@ds_da_chon,
        @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'BangLuong';
    IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE major_id=OBJECT_ID(N'dbo.BangLuong') AND minor_id=0 AND name=N'HRM_PenaltyDataOrigin')
        EXEC sys.sp_addextendedproperty @name=N'HRM_PenaltyDataOrigin',
            @value=N'Dữ liệu phạt giả lập phục vụ đồ án; tạo bằng script 17. Không phải chứng từ vi phạm thực tế. Danh sách nhân viên nằm trong HRM_PenaltyDemo120.',
            @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'BangLuong';
    COMMIT TRANSACTION;
    SELECT 120 AS NhanVienThem,@thuong_bo AS KhoanThuongChuyenCanBo;
    SELECT c.KichBan,COUNT(*) AS SoNhanVien,SUM(p.Penalty) AS TongPhat FROM #SelectItem c JOIN dbo.BangLuong p ON p.Payroll_ID=c.Payroll_ID GROUP BY c.KichBan ORDER BY c.KichBan;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
