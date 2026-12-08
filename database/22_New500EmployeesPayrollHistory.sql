-- Thêm một đợt 500 nhân viên MỚI, hợp đồng và đủ lương 05/2025-11/2026.
-- Chạy bằng sqlcmd -v Apply=0 để xem kế hoạch; Apply=1 để thực hiện sau khi sao lưu.
-- Email của đợt là khóa nhận diện chạy lại; không dùng số NV cố định hoặc sửa nhân viên cũ.
-- Chỉ INSERT. Giữ nguyên toàn bộ lương, phạt, công, hồ sơ và hợp đồng đang có.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 60000;
DECLARE @Apply bit=$(Apply), @Start date='20250501', @End date='20261130';
DECLARE @Hours decimal(9,2)=COALESCE((SELECT TRY_CONVERT(decimal(9,2),Value) FROM dbo.ThamSoHeThong WHERE Parameter_ID='STANDARD_WORK_HOURS'),8);
IF @Hours<>8 THROW 51220,N'Đợt lịch sử này dùng ca 08:00-16:00; cần rà soát khi giờ chuẩn khác 8.',1;

SELECT TOP(500) CONVERT(int,ROW_NUMBER() OVER(ORDER BY object_id)) n INTO #Numbers FROM sys.all_objects;
SELECT Department_ID,ROW_NUMBER() OVER(ORDER BY Department_ID) n INTO #Departments FROM dbo.PhongBan;
DECLARE @DepartmentCount int=(SELECT COUNT(*) FROM #Departments);
IF @DepartmentCount=0 THROW 51221,N'Chưa có phòng ban để phân bổ nhân viên.',1;
SELECT n.n,f.LastName,g.FirstName,CONCAT(f.LastName,N' ',g.FirstName) FullName,
    CONCAT('nhanvien.lichsu202505202611.',RIGHT('0000'+CONVERT(varchar(4),n.n),4),'@gmail.com') Email,
    CONCAT('082',CONVERT(varchar(7),6900000+n.n)) PhoneNumber,
    d.Department_ID,CONCAT('CV00',r.PositionNo) Position_ID,
    DATEFROMPARTS(2019+n.n%6,1+n.n%9,1+n.n%25) HireDate,
    DATEFROMPARTS(1983+n.n%14,1+n.n%12,1+n.n%27) DateOfBirth,
    CASE WHEN g.n IN(1,2,6,7,8,10,12,16,17,18,19) THEN N'Nữ' ELSE N'Nam' END Gender,
    CONVERT(decimal(18,2),CASE r.PositionNo WHEN 8 THEN 45000000 WHEN 7 THEN 35000000 WHEN 4 THEN 25000000
        WHEN 5 THEN 21000000 WHEN 3 THEN 18000000 WHEN 6 THEN 17000000 WHEN 2 THEN 14000000 ELSE 10000000+n.n%5*500000 END) BaseSalary
INTO #EmployeeInput FROM #Numbers n
JOIN (VALUES(1,N'Nguyễn'),(2,N'Trần'),(3,N'Lê'),(4,N'Phạm'),(5,N'Hoàng'),(6,N'Huỳnh'),(7,N'Vũ'),(8,N'Võ'),
    (9,N'Đặng'),(10,N'Bùi'),(11,N'Đỗ'),(12,N'Hồ'),(13,N'Ngô'),(14,N'Dương'),(15,N'Lý'),(16,N'Đinh'),(17,N'Trịnh'),
    (18,N'Phan'),(19,N'Đoàn'),(20,N'Trương'),(21,N'Tạ'),(22,N'Đào'),(23,N'Cao'),(24,N'Mai'),(25,N'Tô')) f(n,LastName) ON f.n=(n.n-1)/20+1
JOIN (VALUES(1,N'Minh Anh'),(2,N'Ngọc Anh'),(3,N'Bảo An'),(4,N'Quốc Bảo'),(5,N'Minh Châu'),(6,N'Thu Hà'),(7,N'Gia Hân'),
    (8,N'Khánh Linh'),(9,N'Quang Huy'),(10,N'Bảo Ngọc'),(11,N'Hoàng Long'),(12,N'Anh Thư'),(13,N'Tuấn Phong'),(14,N'Thanh Phúc'),
    (15,N'Minh Quân'),(16,N'Phương Thảo'),(17,N'Thùy Trang'),(18,N'Hải Yến'),(19,N'Thùy Dương'),(20,N'Nhật Nam')) g(n,FirstName) ON g.n=(n.n-1)%20+1
CROSS APPLY(VALUES(CASE WHEN n.n=500 THEN 8 WHEN n.n%200=0 THEN 7 WHEN n.n%25=0 THEN 4 WHEN n.n%20=0 THEN 5
    WHEN n.n%12=0 THEN 3 WHEN n.n%7=0 THEN 6 WHEN n.n%3=0 THEN 2 ELSE 1 END)) r(PositionNo)
JOIN #Departments d ON d.n=(n.n-1)%@DepartmentCount+1;
IF (SELECT COUNT(*) FROM #EmployeeInput)<>500 OR EXISTS(SELECT 1 FROM #EmployeeInput e LEFT JOIN dbo.ChucVu p ON p.Position_ID=e.Position_ID WHERE p.Position_ID IS NULL)
    THROW 51222,N'Không đủ dữ liệu nhân viên hoặc thiếu chức vụ CV001-CV008.',1;

;WITH days AS (SELECT @Start WorkDate UNION ALL SELECT DATEADD(day,1,WorkDate) FROM days WHERE WorkDate<@End)
SELECT WorkDate,DATEFROMPARTS(YEAR(WorkDate),MONTH(WorkDate),1) MonthStart,
    ROW_NUMBER() OVER(PARTITION BY YEAR(WorkDate),MONTH(WorkDate) ORDER BY WorkDate DESC) ReverseWorkday
INTO #Workdays FROM days WHERE DATEDIFF(day,CONVERT(date,'19000101'),WorkDate)%7<>6 OPTION(MAXRECURSION 1000);
SELECT MonthStart,EOMONTH(MonthStart) MonthEnd,COUNT(*) StandardDays INTO #Periods FROM #Workdays GROUP BY MonthStart;
DECLARE @ExistingBatch int=(SELECT COUNT(*) FROM dbo.NhanVien e JOIN #EmployeeInput i ON i.Email=e.Email);
IF @ExistingBatch NOT IN(0,500) THROW 51223,N'Đợt nhân viên đang thiếu hoặc trùng; cần kiểm tra trước khi nạp.',1;
IF @Apply=0
BEGIN
    SELECT 500 BatchEmployees,500-@ExistingBatch EmployeesToInsert,19 MonthsPerEmployee,9500 ExpectedPayrolls,
        (SELECT COUNT(*)*500 FROM #Workdays) ExpectedDailyAttendance;
    SELECT YEAR(MonthStart) SalaryYear,MONTH(MonthStart) SalaryMonth,StandardDays,500 Employees FROM #Periods ORDER BY MonthStart;
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Lock int;
    EXEC @Lock=sys.sp_getapplock @Resource=N'HRM_New500_Payroll_202505_202611',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @Lock<0 THROW 51224,N'Không lấy được khóa nạp lịch sử lương.',1;
    -- Chụp nguyên bản để kiểm tra các câu lệnh nạp không đụng tới dữ liệu có sẵn.
    SELECT * INTO #BeforeEmployees FROM dbo.NhanVien OPTION(MAXDOP 1);
    SELECT * INTO #BeforeContracts FROM dbo.HopDong OPTION(MAXDOP 1);
    SELECT * INTO #BeforePayroll FROM dbo.BangLuong OPTION(MAXDOP 1);
    SELECT * INTO #BeforeMonthly FROM dbo.ChamCongThang OPTION(MAXDOP 1);
    SELECT * INTO #BeforeDaily FROM dbo.ChamCongNgay OPTION(MAXDOP 1);
    SELECT * INTO #BeforeAllowances FROM dbo.PhuCapNhanVien OPTION(MAXDOP 1);
    SELECT * INTO #BeforeRewards FROM dbo.KhenThuongNhanVien OPTION(MAXDOP 1);
    INSERT dbo.NhanVien(LastName,FirstName,FullName,Email,PhoneNumber,Department_ID,Position_ID,HireDate,DateOfBirth,Gender,IsActive,Status,CurrentBaseSalary,Degree)
    SELECT i.LastName,i.FirstName,i.FullName,i.Email,i.PhoneNumber,i.Department_ID,i.Position_ID,i.HireDate,i.DateOfBirth,i.Gender,1,N'Đang làm việc',i.BaseSalary,
        CASE WHEN i.Position_ID IN('CV004','CV007','CV008') THEN N'Thạc sĩ' ELSE N'Đại học' END
    FROM #EmployeeInput i WHERE NOT EXISTS(SELECT 1 FROM dbo.NhanVien e WHERE e.Email=i.Email);
    DECLARE @NewEmployees int=@@ROWCOUNT;
    SELECT e.Employee_ID,i.n INTO #Batch FROM dbo.NhanVien e JOIN #EmployeeInput i ON i.Email=e.Email;
    CREATE UNIQUE CLUSTERED INDEX IX_Batch ON #Batch(Employee_ID);
    IF (SELECT COUNT(*) FROM #Batch)<>500 THROW 51225,N'Đợt mới không đúng 500 nhân viên.',1;

    INSERT dbo.HopDong(Employee_ID,StartDate,EndDate,BaseSalary,ContractType,Status)
    SELECT e.Employee_ID,e.HireDate,NULL,e.CurrentBaseSalary,N'Không xác định thời hạn',N'Còn hiệu lực'
    FROM dbo.NhanVien e JOIN #Batch b ON b.Employee_ID=e.Employee_ID
    WHERE NOT EXISTS(SELECT 1 FROM dbo.HopDong h WHERE h.Employee_ID=e.Employee_ID);
    DECLARE @NewContracts int=@@ROWCOUNT;
    SELECT b.Employee_ID,b.n,p.MonthStart,p.MonthEnd,p.StandardDays INTO #Needed
    FROM #Batch b CROSS JOIN #Periods p
    WHERE NOT EXISTS(SELECT 1 FROM dbo.BangLuong pay WHERE pay.Employee_ID=b.Employee_ID AND pay.SalaryYear=YEAR(p.MonthStart) AND pay.SalaryMonth=MONTH(p.MonthStart));
    CREATE UNIQUE CLUSTERED INDEX IX_Needed ON #Needed(Employee_ID,MonthStart);
    DECLARE @WorkStatus varchar(25)=(SELECT MIN(AttendanceStatus_ID) FROM dbo.TrangThaiChamCong WHERE AttendanceStatus=N'Đi làm');
    DECLARE @PaidStatus varchar(25)=(SELECT MIN(AttendanceStatus_ID) FROM dbo.TrangThaiChamCong WHERE AttendanceStatus=N'Nghỉ hưởng lương');
    IF @WorkStatus IS NULL OR @PaidStatus IS NULL THROW 51226,N'Thiếu trạng thái Đi làm hoặc Nghỉ hưởng lương.',1;
    -- Đủ lịch thứ Hai-thứ Bảy. Một số người nghỉ phép hưởng lương ngày cuối, vẫn đủ công tính lương.
    INSERT dbo.ChamCongNgay(Employee_ID,AttendanceStatus_ID,WorkDate,CheckIn,CheckOut,AttendanceStatus)
    SELECT n.Employee_ID,CASE WHEN n.n%13=0 AND d.ReverseWorkday=1 THEN @PaidStatus ELSE @WorkStatus END,d.WorkDate,
        CASE WHEN n.n%13=0 AND d.ReverseWorkday=1 THEN '00:00:00' ELSE '08:00:00' END,
        CASE WHEN n.n%13=0 AND d.ReverseWorkday=1 THEN '00:00:00' ELSE '16:00:00' END,
        CASE WHEN n.n%13=0 AND d.ReverseWorkday=1 THEN N'Nghỉ hưởng lương' ELSE N'Đi làm' END
    FROM #Needed n JOIN #Workdays d ON d.MonthStart=n.MonthStart
    WHERE NOT EXISTS(SELECT 1 FROM dbo.ChamCongThang m WHERE m.Employee_ID=n.Employee_ID AND m.[Month]=MONTH(n.MonthStart) AND m.[Year]=YEAR(n.MonthStart))
      AND NOT EXISTS(SELECT 1 FROM dbo.ChamCongNgay a WHERE a.Employee_ID=n.Employee_ID AND a.WorkDate=d.WorkDate);
    DECLARE @NewDaily int=@@ROWCOUNT;
    INSERT dbo.ChamCongThang(Employee_ID,[Month],[Year],StandardWorkDays,ActualWorkDays,PaidLeaveDays,UnpaidLeaveDays,ApprovedLeaveDays,UnapprovedLeaveDays,OvertimeHours,PayrollWorkDays)
    SELECT n.Employee_ID,MONTH(n.MonthStart),YEAR(n.MonthStart),n.StandardDays,
        SUM(CASE WHEN a.AttendanceStatus=N'Đi làm' THEN 1 ELSE 0 END),SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ hưởng lương' THEN 1 ELSE 0 END),0,
        SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ hưởng lương' THEN 1 ELSE 0 END),0,0,COUNT(*)
    FROM #Needed n JOIN dbo.ChamCongNgay a ON a.Employee_ID=n.Employee_ID AND a.WorkDate BETWEEN n.MonthStart AND n.MonthEnd
    WHERE NOT EXISTS(SELECT 1 FROM dbo.ChamCongThang m WHERE m.Employee_ID=n.Employee_ID AND m.[Month]=MONTH(n.MonthStart) AND m.[Year]=YEAR(n.MonthStart))
    GROUP BY n.Employee_ID,n.MonthStart,n.StandardDays;
    DECLARE @NewMonthly int=@@ROWCOUNT;

    -- Mỗi tháng chọn đúng một bậc thâm niên theo ngày vào làm và quy định, không cộng chồng các bậc.
    INSERT dbo.PhuCapNhanVien(Employee_ID,AllowanceRule_ID,Project_ID,AllowanceAmount,StartDate,EndDate,Reason,PaymentStatus)
    SELECT n.Employee_ID,tier.AllowanceRule_ID,NULL,tier.AllowanceAmount,n.MonthStart,n.MonthEnd,
        CONCAT(tier.Name,N'; kỳ ',FORMAT(n.MonthStart,'MM/yyyy'),N'; đủ ngày công theo quy định.'),
        CASE WHEN n.MonthStart='20261101' THEN N'Chờ chi trả' ELSE N'Đã chi trả' END
    FROM #Needed n JOIN dbo.NhanVien e ON e.Employee_ID=n.Employee_ID
    JOIN dbo.ChamCongThang m ON m.Employee_ID=n.Employee_ID AND m.[Month]=MONTH(n.MonthStart) AND m.[Year]=YEAR(n.MonthStart)
    CROSS APPLY(SELECT TOP(1) r.* FROM dbo.QuyDinhPhuCap r WHERE r.IsProjectAllowance=0 AND r.MinimumTenureMonths IS NOT NULL
        AND DATEADD(month,r.MinimumTenureMonths,e.HireDate)<=n.MonthEnd AND m.ActualWorkDays>=r.MinimumWorkDays
        ORDER BY r.MinimumTenureMonths DESC,r.AllowanceAmount DESC,r.AllowanceRule_ID) tier
    WHERE NOT EXISTS(SELECT 1 FROM dbo.PhuCapNhanVien a JOIN dbo.QuyDinhPhuCap r ON r.AllowanceRule_ID=a.AllowanceRule_ID
        WHERE a.Employee_ID=n.Employee_ID AND a.Project_ID IS NULL AND r.MinimumTenureMonths IS NOT NULL
        AND a.StartDate<=n.MonthEnd AND (a.EndDate IS NULL OR a.EndDate>=n.MonthStart));
    DECLARE @NewAllowances int=@@ROWCOUNT;
    INSERT dbo.KhenThuongNhanVien(Employee_ID,RewardRule_ID,Project_ID,RewardDate,Reason,RewardAmount,PaymentStatus)
    SELECT n.Employee_ID,r.RewardRule_ID,NULL,when_paid.RewardDate,CONCAT(r.Name,N'; kỳ ',FORMAT(n.MonthStart,'MM/yyyy'),N'; đủ điều kiện theo quy định.'),r.RewardAmount,
        CASE WHEN n.MonthStart='20261101' THEN N'Chờ chi trả' ELSE N'Đã chi trả' END
    FROM #Needed n JOIN dbo.NhanVien e ON e.Employee_ID=n.Employee_ID
    JOIN dbo.ChamCongThang m ON m.Employee_ID=n.Employee_ID AND m.[Month]=MONTH(n.MonthStart) AND m.[Year]=YEAR(n.MonthStart)
    CROSS JOIN dbo.QuyDinhKhenThuong r
    CROSS APPLY(VALUES(CASE WHEN r.RewardKind='HOLIDAY' AND r.RewardMonth=MONTH(n.MonthStart) AND r.RewardDay BETWEEN 1 AND DAY(n.MonthEnd)
        THEN DATEADD(day,r.RewardDay-1,n.MonthStart) ELSE n.MonthEnd END)) when_paid(RewardDate)
    WHERE r.RewardKind IN('HOLIDAY','ATTENDANCE') AND m.ActualWorkDays>=r.MinimumWorkDays AND r.EffectiveDate<=when_paid.RewardDate AND e.HireDate<=when_paid.RewardDate
      AND ((r.RewardKind='ATTENDANCE' AND m.UnapprovedLeaveDays=0) OR (r.RewardKind='HOLIDAY' AND r.RewardMonth=MONTH(n.MonthStart)
        AND r.RewardDay BETWEEN 1 AND DAY(n.MonthEnd) AND (r.RepeatAnnually=1 OR YEAR(r.EffectiveDate)=YEAR(n.MonthStart))))
      AND NOT EXISTS(SELECT 1 FROM dbo.KhenThuongNhanVien k WHERE k.Employee_ID=n.Employee_ID AND k.RewardRule_ID=r.RewardRule_ID
        AND k.Project_ID IS NULL AND k.RewardDate BETWEEN n.MonthStart AND n.MonthEnd);
    DECLARE @NewRewards int=@@ROWCOUNT;

    INSERT dbo.BangLuong(Employee_ID,EmployeeAllowance_ID,MonthlyAttendance_ID,SalaryMonth,SalaryYear,SalaryQuarter,WorkDays,HolidayBonus,ProjectBonus,
        PositionAllowance,SeniorityAllowance,ProjectAllowance,Penalty,BaseSalary,NetSalary,Status,PenaltyReason,PositionAllowanceReason,SourceDetailsJson,PenaltyRule_ID)
    SELECT n.Employee_ID,CASE WHEN al.AllowanceCount=1 THEN al.AllowanceId END,m.MonthlyAttendance_ID,MONTH(n.MonthStart),YEAR(n.MonthStart),(MONTH(n.MonthStart)-1)/3+1,
        m.PayrollWorkDays,COALESCE(re.Holiday,0),COALESCE(re.Project,0),p.AllowanceAmount,COALESCE(al.Seniority,0),COALESCE(al.Project,0),0,e.CurrentBaseSalary,
        ROUND(e.CurrentBaseSalary*m.PayrollWorkDays/m.StandardWorkDays,2)+p.AllowanceAmount+COALESCE(al.Seniority,0)+COALESCE(al.Project,0)+COALESCE(re.Holiday,0)+COALESCE(re.Project,0),
        CASE WHEN n.MonthStart='20261101' THEN N'Chờ chi trả' ELSE N'Đã chi trả' END,N'',CONCAT(N'Phụ cấp chức vụ ',p.Position_ID,N' - ',p.Name),
        (SELECT JSON_QUERY((SELECT e.IsActive,e.Employee_ID EmployeeId,e.FullName EmployeeName,e.HireDate,e.Position_ID PositionId,p.Name PositionName,
                e.CurrentBaseSalary BaseSalary,p.AllowanceAmount StandardPositionAllowance FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)) EmployeeProfile,
            JSON_QUERY((SELECT m.MonthlyAttendance_ID id,m.Employee_ID employeeId,m.[Month] month,m.[Year] year,m.StandardWorkDays standardWorkDays,
                m.ActualWorkDays actualWorkDays,m.PaidLeaveDays paidLeaveDays,m.UnpaidLeaveDays unpaidLeaveDays,m.ApprovedLeaveDays approvedLeaveDays,
                m.UnapprovedLeaveDays unapprovedLeaveDays,m.OvertimeHours overtimeHours,m.PayrollWorkDays payrollWorkDays,CONCAT(e.Employee_ID,N' - ',e.FullName) employeeName
                FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)) MonthlyAttendance,
            JSON_QUERY((SELECT a.EmployeeAllowance_ID id,a.Employee_ID employeeId,a.AllowanceRule_ID allowanceRuleId,a.Project_ID projectId,a.AllowanceAmount allowanceAmount,
                a.StartDate startDate,a.EndDate endDate,a.Reason reason,a.PaymentStatus paymentStatus,r.Name ruleName,pr.Name projectName
                FROM dbo.PhuCapNhanVien a JOIN dbo.QuyDinhPhuCap r ON r.AllowanceRule_ID=a.AllowanceRule_ID LEFT JOIN dbo.DuAn pr ON pr.Project_ID=a.Project_ID
                WHERE a.Employee_ID=n.Employee_ID AND a.StartDate<=n.MonthEnd AND (a.EndDate IS NULL OR a.EndDate>=n.MonthStart) FOR JSON PATH)) Allowance,
            JSON_QUERY((SELECT k.EmployeeReward_ID id,k.Employee_ID employeeId,k.RewardRule_ID rewardRuleId,k.Project_ID projectId,k.RewardDate rewardDate,k.Reason reason,
                k.RewardAmount rewardAmount,k.PaymentStatus paymentStatus,r.Name ruleName,pr.Name projectName
                FROM dbo.KhenThuongNhanVien k JOIN dbo.QuyDinhKhenThuong r ON r.RewardRule_ID=k.RewardRule_ID LEFT JOIN dbo.DuAn pr ON pr.Project_ID=k.Project_ID
                WHERE k.Employee_ID=n.Employee_ID AND k.RewardDate BETWEEN n.MonthStart AND n.MonthEnd FOR JSON PATH)) Rewards
            FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),NULL
    FROM #Needed n JOIN dbo.NhanVien e ON e.Employee_ID=n.Employee_ID JOIN dbo.ChucVu p ON p.Position_ID=e.Position_ID
    JOIN dbo.ChamCongThang m ON m.Employee_ID=n.Employee_ID AND m.[Month]=MONTH(n.MonthStart) AND m.[Year]=YEAR(n.MonthStart)
    OUTER APPLY(SELECT COUNT(*) AllowanceCount,MIN(a.EmployeeAllowance_ID) AllowanceId,
        SUM(CASE WHEN a.Project_ID IS NULL THEN a.AllowanceAmount ELSE 0 END) Seniority,SUM(CASE WHEN a.Project_ID IS NOT NULL THEN a.AllowanceAmount ELSE 0 END) Project
        FROM dbo.PhuCapNhanVien a WHERE a.Employee_ID=n.Employee_ID AND a.StartDate<=n.MonthEnd AND (a.EndDate IS NULL OR a.EndDate>=n.MonthStart)) al
    OUTER APPLY(SELECT SUM(CASE WHEN k.Project_ID IS NULL THEN k.RewardAmount ELSE 0 END) Holiday,SUM(CASE WHEN k.Project_ID IS NOT NULL THEN k.RewardAmount ELSE 0 END) Project
        FROM dbo.KhenThuongNhanVien k WHERE k.Employee_ID=n.Employee_ID AND k.RewardDate BETWEEN n.MonthStart AND n.MonthEnd) re;
    DECLARE @NewPayrolls int=@@ROWCOUNT;

    IF (SELECT COUNT(*) FROM dbo.BangLuong pay JOIN #Batch b ON b.Employee_ID=pay.Employee_ID WHERE DATEFROMPARTS(pay.SalaryYear,pay.SalaryMonth,1) BETWEEN @Start AND @End)<>9500
        THROW 51227,N'Không đủ 9.500 bảng lương mới.',1;
    IF EXISTS(SELECT 1 FROM #Batch b WHERE (SELECT COUNT(*) FROM dbo.BangLuong pay WHERE pay.Employee_ID=b.Employee_ID
        AND DATEFROMPARTS(pay.SalaryYear,pay.SalaryMonth,1) BETWEEN @Start AND @End)<>19)
        THROW 51228,N'Có nhân viên chưa đủ 19 kỳ lương.',1;
    IF EXISTS(SELECT 1 FROM dbo.BangLuong pay JOIN #Batch b ON b.Employee_ID=pay.Employee_ID JOIN dbo.ChamCongThang m ON m.MonthlyAttendance_ID=pay.MonthlyAttendance_ID
        JOIN dbo.NhanVien e ON e.Employee_ID=b.Employee_ID WHERE m.Employee_ID<>pay.Employee_ID OR m.[Month]<>pay.SalaryMonth OR m.[Year]<>pay.SalaryYear
        OR m.ActualWorkDays+m.PaidLeaveDays+m.UnpaidLeaveDays<>m.StandardWorkDays OR m.PayrollWorkDays<>m.ActualWorkDays+m.PaidLeaveDays
        OR pay.NetSalary<>ROUND(pay.BaseSalary*m.PayrollWorkDays/m.StandardWorkDays,2)+pay.HolidayBonus+pay.ProjectBonus+pay.PositionAllowance+pay.SeniorityAllowance+pay.ProjectAllowance-pay.Penalty
        OR pay.NetSalary<0 OR e.HireDate>DATEFROMPARTS(pay.SalaryYear,pay.SalaryMonth,1) OR ISJSON(pay.SourceDetailsJson)<>1)
        THROW 51229,N'Lương mới sai công thức, kỳ, hồ sơ hoặc nguồn chi tiết.',1;
    IF EXISTS(SELECT * FROM #BeforeEmployees EXCEPT SELECT * FROM dbo.NhanVien)
        OR EXISTS(SELECT * FROM #BeforeContracts EXCEPT SELECT * FROM dbo.HopDong)
        OR EXISTS(SELECT * FROM #BeforePayroll EXCEPT SELECT * FROM dbo.BangLuong)
        OR EXISTS(SELECT * FROM #BeforeMonthly EXCEPT SELECT * FROM dbo.ChamCongThang)
        OR EXISTS(SELECT * FROM #BeforeDaily EXCEPT SELECT * FROM dbo.ChamCongNgay)
        OR EXISTS(SELECT * FROM #BeforeAllowances EXCEPT SELECT * FROM dbo.PhuCapNhanVien)
        OR EXISTS(SELECT * FROM #BeforeRewards EXCEPT SELECT * FROM dbo.KhenThuongNhanVien)
        THROW 51230,N'Dữ liệu cũ bị thay đổi; hủy toàn bộ đợt nạp.',1;
    COMMIT TRANSACTION;
    SELECT @NewEmployees NewEmployees,@NewContracts NewContracts,@NewDaily NewDailyAttendance,@NewMonthly NewMonthlyAttendance,
        @NewAllowances NewAllowances,@NewRewards NewRewards,@NewPayrolls NewPayrolls;
    SELECT MIN(TRY_CONVERT(int,SUBSTRING(Employee_ID,3,20))) FirstEmployeeNumber,MAX(TRY_CONVERT(int,SUBSTRING(Employee_ID,3,20))) LastEmployeeNumber FROM #Batch;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
