-- Rải lịch cho đúng 2.000 dự án của script 23, khớp lịch sử nhân viên mới 05/2025-11/2026.
-- sqlcmd -v Apply=0 để xem; Apply=1 để cập nhật sau khi sao lưu.
-- Giữ nguyên mã, tên, nhóm nhân viên và số lượng; không sửa công hoặc bảng lương.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 60000;
DECLARE @Apply bit=$(Apply),@First date='20250501',@Last date='20261130',@AsOf date='20261205';
SELECT p.Project_ID,p.Department_ID,TRY_CONVERT(int,RIGHT(p.Name,4)) n
INTO #Batch FROM dbo.DuAn p
WHERE TRY_CONVERT(bigint,SUBSTRING(p.Project_ID,3,23)) BETWEEN 91 AND 2090
    AND p.Name LIKE N'% - Đợt [0-9][0-9][0-9][0-9]';
CREATE UNIQUE CLUSTERED INDEX IX_Batch ON #Batch(Project_ID);
IF (SELECT COUNT(*) FROM #Batch)<>2000 OR EXISTS(SELECT n FROM #Batch GROUP BY n HAVING COUNT(*)<>1)
    THROW 51260,N'Không xác định được đúng đợt 2.000 dự án của script 23.',1;
IF EXISTS(SELECT 1 FROM #Batch b WHERE (SELECT COUNT(*) FROM dbo.ThanhVienDuAn m WHERE m.Project_ID=b.Project_ID)<>4
    OR (SELECT COUNT(*) FROM dbo.ChiTietDuAn d WHERE d.Project_ID=b.Project_ID)<>3)
    THROW 51261,N'Số chi tiết hoặc nhóm thành viên đã thay đổi; cần kiểm tra trước khi dời lịch.',1;

-- Khoảng ngày hợp lệ của từng nhóm bắt đầu sau người vào làm muộn nhất, kể cả quản lý.
SELECT b.*,hire.LastHire,CASE WHEN hire.LastHire>@First THEN hire.LastHire ELSE @First END Earliest
INTO #Eligible FROM #Batch b
CROSS APPLY(SELECT MAX(e.HireDate) LastHire FROM dbo.NhanVien e WHERE e.Employee_ID IN
    (SELECT m.Employee_ID FROM dbo.ThanhVienDuAn m WHERE m.Project_ID=b.Project_ID
     UNION SELECT p.Manager_ID FROM dbo.DuAn p WHERE p.Project_ID=b.Project_ID)) hire;
IF EXISTS(SELECT 1 FROM #Eligible WHERE LastHire IS NULL OR Earliest>@Last)
    THROW 51262,N'Có nhóm chưa đủ điều kiện làm việc trong khoảng lịch dự kiến.',1;
SELECT e.Project_ID,e.n,e.LastHire,
    DATEADD(day,CASE WHEN weekday_number.n>=5 THEN 7-weekday_number.n ELSE 0 END,candidate.StartDate) StartDate
INTO #ProjectDates FROM #Eligible e
CROSS APPLY(VALUES(DATEADD(day,CONVERT(int,(CONVERT(bigint,e.n)*421+
    TRY_CONVERT(int,SUBSTRING(e.Department_ID,3,23))*37)%(DATEDIFF(day,e.Earliest,@Last)+1)),e.Earliest))) candidate(StartDate)
CROSS APPLY(VALUES(DATEDIFF(day,CONVERT(date,'19000101'),candidate.StartDate)%7)) weekday_number(n);
IF EXISTS(SELECT 1 FROM #ProjectDates WHERE StartDate<LastHire OR StartDate<@First OR StartDate>@Last)
    THROW 51263,N'Lịch dự án nằm ngoài khoảng hợp lệ.',1;

SELECT d.ProjectDetail_ID,d.Project_ID,CONVERT(int,ROW_NUMBER() OVER(PARTITION BY d.Project_ID
    ORDER BY TRY_CONVERT(bigint,SUBSTRING(d.ProjectDetail_ID,5,21)))) PhaseNo
INTO #Details FROM dbo.ChiTietDuAn d JOIN #Batch b ON b.Project_ID=d.Project_ID;
SELECT d.*,p.StartDate ProjectStart,18+(p.n*7+d.PhaseNo*11)%15 PhaseDays
INTO #PhaseLengths FROM #Details d JOIN #ProjectDates p ON p.Project_ID=d.Project_ID;
SELECT lengths.*,SUM(PhaseDays) OVER(PARTITION BY Project_ID ORDER BY PhaseNo ROWS UNBOUNDED PRECEDING) EndOffset
INTO #PhaseOffsets FROM #PhaseLengths lengths;
SELECT ProjectDetail_ID,Project_ID,PhaseNo,PhaseDays,
    DATEADD(day,EndOffset-PhaseDays,ProjectStart) StartDate,DATEADD(day,EndOffset-1,ProjectStart) Deadline
INTO #PhaseDates FROM #PhaseOffsets;

SELECT t.Task_ID,t.ProjectDetail_ID,t.EstimatedHours,d.Project_ID,
    CONVERT(int,ROW_NUMBER() OVER(PARTITION BY t.ProjectDetail_ID ORDER BY
        CASE WHEN t.Type=N'Phân tích' THEN 0 ELSE 1 END,TRY_CONVERT(bigint,SUBSTRING(t.Task_ID,6,20)))) TaskNo
INTO #Tasks FROM dbo.CongViec t JOIN #Details d ON d.ProjectDetail_ID=t.ProjectDetail_ID;
CREATE UNIQUE CLUSTERED INDEX IX_Tasks ON #Tasks(Task_ID);
IF (SELECT COUNT(*) FROM #Tasks)<>12000 OR EXISTS(SELECT ProjectDetail_ID FROM #Tasks GROUP BY ProjectDetail_ID HAVING COUNT(*)<>2)
    THROW 51264,N'Mỗi chi tiết phải có đúng hai công việc trong đợt dời lịch.',1;
-- Khảo sát diễn ra trước, triển khai diễn ra sau; không đặt cả hai việc cùng một khoảng ngày.
SELECT t.*,CASE WHEN t.TaskNo=1 THEN d.StartDate ELSE DATEADD(day,d.PhaseDays/3,d.StartDate) END StartDate,
    CASE WHEN t.TaskNo=1 THEN DATEADD(day,d.PhaseDays/3-1,d.StartDate) ELSE d.Deadline END Deadline
INTO #TaskDates FROM #Tasks t JOIN #PhaseDates d ON d.ProjectDetail_ID=t.ProjectDetail_ID;
SELECT dates.*,CONVERT(decimal(5,2),CASE WHEN Deadline<=@AsOf THEN 100 WHEN StartDate>@AsOf THEN 0
    ELSE (DATEDIFF(day,StartDate,@AsOf)+1)*100/(DATEDIFF(day,StartDate,Deadline)+1) END) Progress,
    CASE WHEN Deadline<=@AsOf THEN Deadline END CompletedDate,
    CASE WHEN Deadline<=@AsOf THEN N'Hoàn thành' WHEN StartDate>@AsOf THEN N'Chưa bắt đầu' ELSE N'Đang thực hiện' END Status
INTO #TaskSchedule FROM #TaskDates dates;
SELECT d.ProjectDetail_ID,d.Project_ID,d.StartDate,d.Deadline,
    CONVERT(decimal(5,2),ROUND(SUM(t.Progress*CASE WHEN t.EstimatedHours>0 THEN t.EstimatedHours ELSE 1 END)
        /SUM(CASE WHEN t.EstimatedHours>0 THEN t.EstimatedHours ELSE 1 END),2)) Progress
INTO #DetailSchedule FROM #PhaseDates d JOIN #TaskSchedule t ON t.ProjectDetail_ID=d.ProjectDetail_ID
GROUP BY d.ProjectDetail_ID,d.Project_ID,d.StartDate,d.Deadline;
SELECT p.Project_ID,p.StartDate,MAX(d.Deadline) Deadline,
    CASE WHEN MAX(d.Deadline)<=@AsOf THEN MAX(d.Deadline) END EndDate,
    CASE WHEN MAX(d.Deadline)<=@AsOf THEN N'Hoàn thành' WHEN p.StartDate>@AsOf THEN N'Chưa bắt đầu' ELSE N'Đang thực hiện' END Status
INTO #ProjectSchedule FROM #ProjectDates p JOIN #DetailSchedule d ON d.Project_ID=p.Project_ID
GROUP BY p.Project_ID,p.StartDate;
IF @Apply=0
BEGIN
    SELECT COUNT(*) Projects,MIN(StartDate) FirstStart,MAX(StartDate) LastStart,COUNT(DISTINCT StartDate) DistinctStartDates,
        MIN(Deadline) FirstDeadline,MAX(Deadline) LastDeadline FROM #ProjectSchedule;
    SELECT YEAR(StartDate) StartYear,MONTH(StartDate) StartMonth,COUNT(*) Projects,COUNT(DISTINCT StartDate) DistinctStartDates
    FROM #ProjectSchedule GROUP BY YEAR(StartDate),MONTH(StartDate) ORDER BY StartYear,StartMonth;
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Lock int;
    EXEC @Lock=sys.sp_getapplock @Resource=N'HRM_New2000Projects_20261205',
        @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @Lock<0 THROW 51265,N'Không lấy được khóa cập nhật lịch dự án.',1;
    -- Không dời lịch nếu đã phát sinh chứng từ tài chính cho các dự án này.
    IF EXISTS(SELECT 1 FROM dbo.PhuCapNhanVien a JOIN #Batch b ON b.Project_ID=a.Project_ID)
        OR EXISTS(SELECT 1 FROM dbo.KhenThuongNhanVien r JOIN #Batch b ON b.Project_ID=r.Project_ID)
        THROW 51266,N'Đợt dự án đã có phụ cấp/thưởng; cần đối chiếu chứng từ trước khi dời lịch.',1;
    SELECT * INTO #OtherProjects FROM dbo.DuAn p WHERE NOT EXISTS(SELECT 1 FROM #Batch b WHERE b.Project_ID=p.Project_ID) OPTION(MAXDOP 1,MAX_GRANT_PERCENT=1);
    SELECT * INTO #OtherDetails FROM dbo.ChiTietDuAn d WHERE NOT EXISTS(SELECT 1 FROM #Details target WHERE target.ProjectDetail_ID=d.ProjectDetail_ID) OPTION(MAXDOP 1,MAX_GRANT_PERCENT=1);
    SELECT * INTO #OtherTasks FROM dbo.CongViec t WHERE NOT EXISTS(SELECT 1 FROM #Tasks target WHERE target.Task_ID=t.Task_ID) OPTION(MAXDOP 1,MAX_GRANT_PERCENT=1);
    SELECT * INTO #OtherAssignments FROM dbo.PhanCong a WHERE NOT EXISTS(SELECT 1 FROM #Tasks target WHERE target.Task_ID=a.Task_ID) OPTION(MAXDOP 1,MAX_GRANT_PERCENT=1);
    SELECT Payroll_ID,NetSalary,Status,HASHBYTES('SHA2_256',COALESCE(SourceDetailsJson,N'')) SourceHash
    INTO #BeforePayroll FROM dbo.BangLuong;

    UPDATE p SET StartDate=s.StartDate,Deadline=s.Deadline,EndDate=s.EndDate,Status=s.Status
    FROM dbo.DuAn p JOIN #ProjectSchedule s ON s.Project_ID=p.Project_ID
    WHERE EXISTS(SELECT p.StartDate,p.Deadline,p.EndDate,p.Status EXCEPT SELECT s.StartDate,s.Deadline,s.EndDate,s.Status);
    DECLARE @ProjectsUpdated int=@@ROWCOUNT;
    UPDATE d SET CompletionPercentage=s.Progress,Status=CASE WHEN s.Progress=100 THEN N'Hoàn thành' WHEN s.Progress=0 THEN N'Chưa bắt đầu' ELSE N'Đang thực hiện' END
    FROM dbo.ChiTietDuAn d JOIN #DetailSchedule s ON s.ProjectDetail_ID=d.ProjectDetail_ID
    WHERE d.CompletionPercentage<>s.Progress OR d.Status<>CASE WHEN s.Progress=100 THEN N'Hoàn thành' WHEN s.Progress=0 THEN N'Chưa bắt đầu' ELSE N'Đang thực hiện' END;
    DECLARE @DetailsUpdated int=@@ROWCOUNT;
    UPDATE t SET StartDate=s.StartDate,Deadline=s.Deadline,CompletedDate=s.CompletedDate,CompletionPercentage=s.Progress,Status=s.Status
    FROM dbo.CongViec t JOIN #TaskSchedule s ON s.Task_ID=t.Task_ID
    WHERE EXISTS(SELECT t.StartDate,t.Deadline,t.CompletedDate,t.CompletionPercentage,t.Status
        EXCEPT SELECT s.StartDate,s.Deadline,s.CompletedDate,s.Progress,s.Status);
    DECLARE @TasksUpdated int=@@ROWCOUNT;
    UPDATE a SET AssignedDate=p.StartDate,StartDate=s.StartDate,Deadline=s.Deadline,CompletedDate=s.CompletedDate,
        CompletionPercentage=s.Progress,Status=s.Status,ContributionScore=CASE WHEN s.Progress=100 THEN 25 ELSE 0 END
    FROM dbo.PhanCong a JOIN #TaskSchedule s ON s.Task_ID=a.Task_ID JOIN #ProjectSchedule p ON p.Project_ID=s.Project_ID
    WHERE EXISTS(SELECT a.AssignedDate,a.StartDate,a.Deadline,a.CompletedDate,a.CompletionPercentage,a.Status,a.ContributionScore
        EXCEPT SELECT p.StartDate,s.StartDate,s.Deadline,s.CompletedDate,s.Progress,s.Status,CASE WHEN s.Progress=100 THEN 25 ELSE 0 END);
    DECLARE @AssignmentsUpdated int=@@ROWCOUNT;
    UPDATE m SET JoinedDate=p.StartDate FROM dbo.ThanhVienDuAn m JOIN #ProjectSchedule p ON p.Project_ID=m.Project_ID
    WHERE m.JoinedDate<>p.StartDate;
    DECLARE @MembersUpdated int=@@ROWCOUNT;

    IF (SELECT COUNT(*) FROM dbo.DuAn p JOIN #Batch b ON b.Project_ID=p.Project_ID)<>2000
        OR (SELECT COUNT(*) FROM dbo.ChiTietDuAn d JOIN #Details target ON target.ProjectDetail_ID=d.ProjectDetail_ID)<>6000
        OR (SELECT COUNT(*) FROM dbo.CongViec t JOIN #Tasks target ON target.Task_ID=t.Task_ID)<>12000
        OR (SELECT COUNT(*) FROM dbo.PhanCong a JOIN #Tasks target ON target.Task_ID=a.Task_ID)<>48000
        OR (SELECT COUNT(*) FROM dbo.ThanhVienDuAn m JOIN #Batch b ON b.Project_ID=m.Project_ID)<>8000
        THROW 51267,N'Số lượng của đợt dự án đã thay đổi; hủy cập nhật.',1;
    IF EXISTS(SELECT 1 FROM dbo.PhanCong a JOIN #TaskSchedule t ON t.Task_ID=a.Task_ID
        JOIN dbo.NhanVien e ON e.Employee_ID=a.Employee_ID JOIN dbo.DuAn p ON p.Project_ID=t.Project_ID
        LEFT JOIN dbo.ThanhVienDuAn m ON m.Project_ID=p.Project_ID AND m.Employee_ID=a.Employee_ID
        WHERE e.HireDate>a.AssignedDate OR a.AssignedDate>a.StartDate OR e.HireDate>a.StartDate
            OR a.StartDate<p.StartDate OR a.Deadline>p.Deadline OR a.StartDate>a.Deadline
            OR a.Status<>t.Status OR a.CompletionPercentage<>t.Progress
            OR m.Employee_ID IS NULL OR m.JoinedDate> a.StartDate OR e.HireDate>m.JoinedDate
            OR e.Department_ID<>p.Department_ID OR (a.CompletedDate IS NOT NULL AND a.CompletedDate>@AsOf))
        THROW 51268,N'Lịch phân công không khớp nhân viên, dự án hoặc tiến độ.',1;
    IF EXISTS(SELECT * FROM #OtherProjects EXCEPT SELECT * FROM dbo.DuAn)
        OR EXISTS(SELECT * FROM #OtherDetails EXCEPT SELECT * FROM dbo.ChiTietDuAn)
        OR EXISTS(SELECT * FROM #OtherTasks EXCEPT SELECT * FROM dbo.CongViec)
        OR EXISTS(SELECT * FROM #OtherAssignments EXCEPT SELECT * FROM dbo.PhanCong)
        OR EXISTS(SELECT * FROM #BeforePayroll EXCEPT SELECT Payroll_ID,NetSalary,Status,
            HASHBYTES('SHA2_256',COALESCE(SourceDetailsJson,N'')) FROM dbo.BangLuong)
        OR (SELECT COUNT(*) FROM #BeforePayroll)<>(SELECT COUNT(*) FROM dbo.BangLuong)
        THROW 51269,N'Dữ liệu ngoài đợt dự án hoặc bảng lương bị thay đổi; hủy cập nhật.',1;
    COMMIT TRANSACTION;
    SELECT @ProjectsUpdated ProjectsUpdated,@DetailsUpdated DetailsUpdated,@TasksUpdated TasksUpdated,
        @AssignmentsUpdated AssignmentsUpdated,@MembersUpdated MembersUpdated;
    SELECT MIN(StartDate) FirstStart,MAX(StartDate) LastStart,COUNT(DISTINCT StartDate) DistinctStartDates FROM #ProjectSchedule;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
