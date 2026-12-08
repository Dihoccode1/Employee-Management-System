-- Dữ liệu MẪU đủ cả tháng 12/2026 để thử tính lương, kể cả ngày sau thời điểm nạp.
-- Chỉ thêm công ngày/công tháng; không thêm lương, phụ cấp, thưởng hoặc phạt.
-- sqlcmd -v Apply=0 để xem kế hoạch; Apply=1 để nạp sau khi sao lưu.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 60000;
DECLARE @Apply bit=$(Apply),@Start date='20261201',@End date='20261231';
DECLARE @Hours decimal(9,2)=TRY_CONVERT(decimal(9,2),(SELECT Value FROM dbo.ThamSoHeThong WHERE Parameter_ID='STANDARD_WORK_HOURS'));
IF @Hours IS NULL OR @Hours<>8 THROW 51280,N'Dữ liệu mẫu này dùng ca 8 giờ; cần đối chiếu tham số giờ làm trước khi nạp.',1;
SELECT DATEADD(day,CONVERT(int,n)-1,@Start) WorkDate INTO #Calendar
FROM (SELECT TOP(31) ROW_NUMBER() OVER(ORDER BY object_id) n FROM sys.all_objects) numbers
WHERE DATEDIFF(day,CONVERT(date,'19000101'),DATEADD(day,CONVERT(int,n)-1,@Start))%7<>6;
DECLARE @StandardDays int=(SELECT COUNT(*) FROM #Calendar);
SELECT Employee_ID,HireDate,TRY_CONVERT(int,SUBSTRING(Employee_ID,3,23)) EmployeeNumber
INTO #Employees FROM dbo.NhanVien WHERE IsActive=1 AND HireDate<=@End;
IF EXISTS(SELECT 1 FROM #Employees WHERE HireDate>@Start OR EmployeeNumber IS NULL)
    THROW 51281,N'Có nhân viên vào giữa kỳ hoặc mã khác mẫu NV; cần lập lịch riêng cho người đó.',1;
IF (SELECT COUNT(*) FROM dbo.TrangThaiChamCong WHERE AttendanceStatus IN
    (N'Đi làm',N'Nghỉ hưởng lương',N'Nghỉ có phép',N'Nghỉ không phép'))<>4
    THROW 51282,N'Thiếu hoặc trùng trạng thái chấm công cần dùng.',1;
DECLARE @ExistingMonthly int=(SELECT COUNT(*) FROM #Employees e JOIN dbo.ChamCongThang m
    ON m.Employee_ID=e.Employee_ID AND m.Month=12 AND m.Year=2026);
IF @Apply=0
BEGIN
    SELECT (SELECT COUNT(*) FROM #Employees) EligibleEmployees,@StandardDays StandardWorkDays,
        (SELECT COUNT(*) FROM #Employees e CROSS JOIN #Calendar d
         WHERE NOT EXISTS(SELECT 1 FROM dbo.ChamCongThang m WHERE m.Employee_ID=e.Employee_ID AND m.Month=12 AND m.Year=2026)
           AND NOT EXISTS(SELECT 1 FROM dbo.BangLuong p WHERE p.Employee_ID=e.Employee_ID AND p.SalaryMonth=12 AND p.SalaryYear=2026)
           AND NOT EXISTS(SELECT 1 FROM dbo.ChamCongNgay a WHERE a.Employee_ID=e.Employee_ID AND a.WorkDate=d.WorkDate)) DailyToInsert,
        (SELECT COUNT(*) FROM #Employees)-@ExistingMonthly MonthlyMissing;
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Lock int;
    EXEC @Lock=sys.sp_getapplock @Resource=N'HRM_SampleAttendance_202612',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @Lock<0 THROW 51283,N'Không lấy được khóa nạp công tháng 12.',1;
    SELECT e.* INTO #Needed FROM #Employees e
    WHERE NOT EXISTS(SELECT 1 FROM dbo.ChamCongThang m WITH(UPDLOCK,HOLDLOCK) WHERE m.Employee_ID=e.Employee_ID AND m.Month=12 AND m.Year=2026)
        AND NOT EXISTS(SELECT 1 FROM dbo.BangLuong p WHERE p.Employee_ID=e.Employee_ID AND p.SalaryMonth=12 AND p.SalaryYear=2026);
    SELECT * INTO #BeforeDaily FROM dbo.ChamCongNgay WHERE WorkDate BETWEEN @Start AND @End OPTION(MAXDOP 1);
    SELECT * INTO #BeforeMonthly FROM dbo.ChamCongThang WHERE Month=12 AND Year=2026 OPTION(MAXDOP 1);
    SELECT Payroll_ID,NetSalary,Status,HASHBYTES('SHA2_256',COALESCE(SourceDetailsJson,N'')) SourceHash INTO #BeforePayroll
    FROM dbo.BangLuong OPTION(MAXDOP 1);
    DECLARE @AllowancesBefore bigint=(SELECT COUNT_BIG(*) FROM dbo.PhuCapNhanVien),
        @RewardsBefore bigint=(SELECT COUNT_BIG(*) FROM dbo.KhenThuongNhanVien);

    INSERT dbo.ChamCongNgay(Employee_ID,AttendanceStatus_ID,WorkDate,CheckIn,CheckOut,AttendanceStatus)
    SELECT e.Employee_ID,s.AttendanceStatus_ID,d.WorkDate,
        CASE WHEN pattern.Status=N'Đi làm' THEN '08:00:00' ELSE '00:00:00' END,
        CASE WHEN pattern.Status<>N'Đi làm' THEN '00:00:00'
            WHEN e.EmployeeNumber%10=0 AND DAY(d.WorkDate)%7=3 THEN '18:00:00' ELSE '16:00:00' END,
        pattern.Status
    FROM #Needed e CROSS JOIN #Calendar d
    CROSS APPLY(VALUES(CASE
        WHEN DAY(d.WorkDate)=5 AND e.EmployeeNumber%17=0 THEN N'Nghỉ có phép'
        WHEN DAY(d.WorkDate)=12 AND e.EmployeeNumber%23=0 THEN N'Nghỉ không phép'
        WHEN DAY(d.WorkDate)=19 AND e.EmployeeNumber%13=0 THEN N'Nghỉ hưởng lương'
        WHEN DAY(d.WorkDate)=26 AND e.EmployeeNumber%29=0 THEN N'Nghỉ có phép'
        WHEN DAY(d.WorkDate)=21 AND e.EmployeeNumber%31=0 THEN N'Nghỉ hưởng lương'
        ELSE N'Đi làm' END)) pattern(Status)
    JOIN dbo.TrangThaiChamCong s ON s.AttendanceStatus=pattern.Status
    WHERE e.HireDate<=d.WorkDate AND NOT EXISTS(SELECT 1 FROM dbo.ChamCongNgay a
        WHERE a.Employee_ID=e.Employee_ID AND a.WorkDate=d.WorkDate);
    DECLARE @NewDaily int=@@ROWCOUNT;

    IF EXISTS(SELECT 1 FROM dbo.ChamCongNgay a JOIN #Needed e ON e.Employee_ID=a.Employee_ID
        WHERE a.WorkDate BETWEEN @Start AND @End AND a.AttendanceStatus NOT IN
            (N'Đi làm',N'Có mặt',N'Nghỉ hưởng lương',N'Nghỉ có phép',N'Nghỉ không phép'))
        THROW 51284,N'Có công ngày cũ dùng loại nghỉ khác; không tự ghi đè hoặc suy đoán công tháng.',1;
    SELECT a.Employee_ID,COUNT(*) DaysRecorded,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Đi làm',N'Có mặt') THEN 1 ELSE 0 END) ActualDays,
        SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ hưởng lương' THEN 1 ELSE 0 END) PaidDays,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Nghỉ có phép',N'Nghỉ không phép') THEN 1 ELSE 0 END) UnpaidDays,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Nghỉ hưởng lương',N'Nghỉ có phép') THEN 1 ELSE 0 END) ApprovedDays,
        SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ không phép' THEN 1 ELSE 0 END) UnapprovedDays,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Đi làm',N'Có mặt') AND worked.Hours>@Hours THEN worked.Hours-@Hours ELSE 0 END) OvertimeHours
    INTO #Monthly FROM dbo.ChamCongNgay a JOIN #Needed e ON e.Employee_ID=a.Employee_ID
    CROSS APPLY(VALUES((DATEDIFF(minute,a.CheckIn,a.CheckOut)+CASE WHEN a.CheckOut<a.CheckIn THEN 1440 ELSE 0 END)/60.0)) worked(Hours)
    WHERE a.WorkDate BETWEEN @Start AND @End
    GROUP BY a.Employee_ID;
    IF EXISTS(SELECT 1 FROM #Needed e LEFT JOIN #Monthly m ON m.Employee_ID=e.Employee_ID
        WHERE m.Employee_ID IS NULL OR m.DaysRecorded<>@StandardDays OR m.ActualDays+m.PaidDays+m.UnpaidDays<>@StandardDays
            OR m.ApprovedDays-m.PaidDays+m.UnapprovedDays<>m.UnpaidDays)
        THROW 51285,N'Công ngày chưa đủ lịch hoặc không khớp phân loại nghỉ; hủy đợt nạp.',1;
    INSERT dbo.ChamCongThang(Employee_ID,Month,Year,StandardWorkDays,ActualWorkDays,PaidLeaveDays,UnpaidLeaveDays,
        ApprovedLeaveDays,UnapprovedLeaveDays,OvertimeHours,PayrollWorkDays)
    SELECT Employee_ID,12,2026,@StandardDays,ActualDays,PaidDays,UnpaidDays,ApprovedDays,UnapprovedDays,
        ROUND(OvertimeHours,2),ActualDays+PaidDays FROM #Monthly;
    DECLARE @NewMonthly int=@@ROWCOUNT;

    IF @NewMonthly<>(SELECT COUNT(*) FROM #Needed)
        THROW 51286,N'Không đủ công tháng cho các nhân viên trong đợt.',1;
    IF EXISTS(SELECT * FROM #BeforeDaily EXCEPT SELECT * FROM dbo.ChamCongNgay)
        OR EXISTS(SELECT * FROM #BeforeMonthly EXCEPT SELECT * FROM dbo.ChamCongThang)
        OR EXISTS(SELECT * FROM #BeforePayroll EXCEPT SELECT Payroll_ID,NetSalary,Status,
            HASHBYTES('SHA2_256',COALESCE(SourceDetailsJson,N'')) FROM dbo.BangLuong)
        OR (SELECT COUNT(*) FROM #BeforePayroll)<>(SELECT COUNT(*) FROM dbo.BangLuong)
        OR @AllowancesBefore<>(SELECT COUNT_BIG(*) FROM dbo.PhuCapNhanVien)
        OR @RewardsBefore<>(SELECT COUNT_BIG(*) FROM dbo.KhenThuongNhanVien)
        THROW 51287,N'Công cũ hoặc chứng từ lương, phụ cấp, thưởng bị thay đổi; hủy đợt nạp.',1;
    COMMIT TRANSACTION;
    SELECT @NewDaily NewDailyAttendance,@NewMonthly NewMonthlyAttendance,@StandardDays StandardWorkDays;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
