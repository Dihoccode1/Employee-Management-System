-- Thêm 2.000 dự án; mỗi dự án 3 chi tiết, 6 công việc, nhóm 4 người và 24 phân công.
-- Xem kế hoạch bằng sqlcmd -v Apply=0; nạp bằng Apply=1 sau khi sao lưu.
-- Mã do default/sequence của SQL cấp. Chỉ INSERT dữ liệu dự án, không lưu bảng lương.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 60000;
DECLARE @Apply bit=$(Apply), @AsOf date='20261205', @Anchor date='20240108';

SELECT TOP(2000) CONVERT(int,ROW_NUMBER() OVER(ORDER BY a.object_id,b.object_id)) n
INTO #Numbers FROM sys.all_objects a CROSS JOIN sys.all_objects b;
SELECT Department_ID,Name,CONVERT(int,ROW_NUMBER() OVER(ORDER BY Department_ID)) n
INTO #Departments FROM dbo.PhongBan;
DECLARE @DepartmentCount int=(SELECT COUNT(*) FROM #Departments);
IF @DepartmentCount=0 THROW 51240,N'Chưa có phòng ban để phân bổ dự án.',1;
SELECT e.Employee_ID,e.Department_ID,e.HireDate,
    CONVERT(int,ROW_NUMBER() OVER(PARTITION BY e.Department_ID ORDER BY
        CASE p.Name WHEN N'Trưởng phòng' THEN 0 WHEN N'Phó phòng' THEN 1 WHEN N'Trưởng nhóm' THEN 2 ELSE 3 END,e.Employee_ID)) rn,
    COUNT(*) OVER(PARTITION BY e.Department_ID) TeamSize
INTO #Employees FROM dbo.NhanVien e LEFT JOIN dbo.ChucVu p ON p.Position_ID=e.Position_ID
WHERE e.IsActive=1 AND e.HireDate<=@AsOf;
IF EXISTS(SELECT 1 FROM #Departments d LEFT JOIN #Employees e ON e.Department_ID=d.Department_ID
    GROUP BY d.Department_ID HAVING COUNT(e.Employee_ID)<4)
    THROW 51241,N'Mỗi phòng ban cần ít nhất 4 nhân viên đang làm việc để tạo nhóm.',1;

-- Luân phiên thành viên cùng phòng, dùng ngày vào làm để chặn phân công trước khi tuyển dụng.
SELECT n.n,e.Employee_ID,e.HireDate,v.MemberNo INTO #TeamInput
FROM #Numbers n JOIN #Departments d ON d.n=(n.n-1)%@DepartmentCount+1
CROSS JOIN(VALUES(1),(2),(3),(4)) v(MemberNo)
JOIN #Employees e ON e.Department_ID=d.Department_ID
    AND e.rn=((((n.n-1)/@DepartmentCount)*4+v.MemberNo-1)%e.TeamSize)+1;
SELECT n.n,d.Department_ID,
    CONVERT(nvarchar(200),CONCAT(t.Title,N' - ',d.Name,N' - Đợt ',RIGHT('0000'+CONVERT(varchar(4),n.n),4))) Name,
    team.Manager_ID,dates.StartDate,DATEADD(day,89,dates.StartDate) Deadline,
    CONVERT(decimal(18,2),120000000+(n.n%25)*15000000) Budget
INTO #ProjectInput FROM #Numbers n JOIN #Departments d ON d.n=(n.n-1)%@DepartmentCount+1
JOIN(VALUES(0,N'Nâng cấp quy trình'),(1,N'Số hóa hồ sơ nghiệp vụ'),(2,N'Chuẩn hóa dữ liệu'),
    (3,N'Cải tiến chất lượng dịch vụ'),(4,N'Tối ưu vận hành'),(5,N'Triển khai báo cáo quản trị'),
    (6,N'Kiểm soát và đánh giá tuân thủ'),(7,N'Nâng cao năng lực đội ngũ'),
    (8,N'Hoàn thiện hệ thống nội bộ'),(9,N'Tự động hóa nghiệp vụ')) t(n,Title) ON t.n=(n.n-1)%10
CROSS APPLY(SELECT MAX(HireDate) LastHire,MAX(CASE WHEN MemberNo=1 THEN Employee_ID ELSE '' END) Manager_ID
    FROM #TeamInput members WHERE members.n=n.n) team
CROSS APPLY(VALUES(DATEADD(day,((n.n-1)/@DepartmentCount)*30,@Anchor))) plan_dates(StartDate)
CROSS APPLY(VALUES(CASE WHEN team.LastHire>plan_dates.StartDate THEN team.LastHire ELSE plan_dates.StartDate END)) dates(StartDate);
IF (SELECT COUNT(*) FROM #ProjectInput)<>2000 OR (SELECT COUNT(*) FROM #TeamInput)<>8000
    THROW 51242,N'Không đủ 2.000 dự án hoặc 8.000 thành viên dự kiến.',1;
IF EXISTS(SELECT Name FROM #ProjectInput GROUP BY Name HAVING COUNT(*)<>1)
    THROW 51243,N'Tên nhận diện dự án trong đợt bị trùng.',1;
DECLARE @Existing int=(SELECT COUNT(*) FROM dbo.DuAn p JOIN #ProjectInput i ON i.Name=p.Name);
IF @Existing NOT IN(0,2000) THROW 51244,N'Đợt dự án đang thiếu hoặc trùng; cần kiểm tra trước khi nạp.',1;
IF @Apply=0
BEGIN
    SELECT 2000 BatchProjects,2000-@Existing ProjectsToInsert,
        CASE WHEN @Existing=0 THEN 6000 ELSE 0 END DetailsToInsert,
        CASE WHEN @Existing=0 THEN 12000 ELSE 0 END TasksToInsert,
        CASE WHEN @Existing=0 THEN 48000 ELSE 0 END AssignmentsToInsert,
        CASE WHEN @Existing=0 THEN 8000 ELSE 0 END MembersToInsert;
    SELECT YEAR(StartDate) StartYear,COUNT(*) Projects FROM #ProjectInput GROUP BY YEAR(StartDate) ORDER BY StartYear;
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Lock int;
    EXEC @Lock=sys.sp_getapplock @Resource=N'HRM_New2000Projects_20261205',
        @LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
    IF @Lock<0 THROW 51245,N'Không lấy được khóa nạp đợt dự án.',1;
    SET @Existing=(SELECT COUNT(*) FROM dbo.DuAn p WITH(UPDLOCK,HOLDLOCK) JOIN #ProjectInput i ON i.Name=p.Name);
    IF @Existing NOT IN(0,2000) THROW 51244,N'Đợt dự án đang thiếu hoặc trùng; cần kiểm tra trước khi nạp.',1;
    IF @Existing=2000
    BEGIN
        IF EXISTS(SELECT 1 FROM dbo.DuAn p JOIN #ProjectInput i ON i.Name=p.Name
            WHERE (SELECT COUNT(*) FROM dbo.ChiTietDuAn d WHERE d.Project_ID=p.Project_ID)<>3
            OR (SELECT COUNT(*) FROM dbo.ThanhVienDuAn m WHERE m.Project_ID=p.Project_ID)<>4)
            THROW 51246,N'Đợt đã có nhưng số chi tiết/thành viên không còn đúng; không tự ghi đè.',1;
        COMMIT TRANSACTION;
        SELECT 0 NewProjects,0 NewDetails,0 NewTasks,0 NewAssignments,0 NewMembers;
        RETURN;
    END;

    -- Chụp các bản ghi cũ để kiểm tra không bị thay đổi trong đợt nạp.
    SELECT * INTO #BeforeProjects FROM dbo.DuAn;
    SELECT * INTO #BeforeDetails FROM dbo.ChiTietDuAn;
    SELECT * INTO #BeforeTasks FROM dbo.CongViec;
    SELECT * INTO #BeforeAssignments FROM dbo.PhanCong;
    SELECT * INTO #BeforeMembers FROM dbo.ThanhVienDuAn;
    SELECT Payroll_ID,NetSalary,Status,HASHBYTES('SHA2_256',COALESCE(SourceDetailsJson,N'')) SourceHash
    INTO #BeforePayroll FROM dbo.BangLuong;

    CREATE TABLE #NewProjects(Project_ID varchar(25) NOT NULL PRIMARY KEY,Name nvarchar(200) NOT NULL);
    INSERT dbo.DuAn(Name,StartDate,EndDate,Deadline,Description,Budget,Department_ID,Manager_ID,Status)
    OUTPUT inserted.Project_ID,inserted.Name INTO #NewProjects
    SELECT i.Name,i.StartDate,CASE WHEN i.Deadline<=@AsOf THEN i.Deadline END,i.Deadline,
        N'Khảo sát hiện trạng, xây dựng giải pháp, triển khai và nghiệm thu theo kế hoạch của phòng ban.',
        i.Budget,i.Department_ID,i.Manager_ID,
        CASE WHEN i.Deadline<=@AsOf THEN N'Hoàn thành' WHEN i.StartDate>@AsOf THEN N'Chưa bắt đầu' ELSE N'Đang thực hiện' END
    FROM #ProjectInput i;
    DECLARE @NewProjects int=@@ROWCOUNT;
    SELECT p.Project_ID,i.n,i.StartDate,i.Deadline INTO #Batch
    FROM #NewProjects p JOIN #ProjectInput i ON i.Name=p.Name;
    CREATE UNIQUE CLUSTERED INDEX IX_Batch_Project ON #Batch(Project_ID);

    INSERT dbo.ThanhVienDuAn(Employee_ID,Project_ID,JoinedDate)
    SELECT t.Employee_ID,b.Project_ID,b.StartDate FROM #Batch b JOIN #TeamInput t ON t.n=b.n;
    DECLARE @NewMembers int=@@ROWCOUNT;

    -- Ba giai đoạn liên tiếp, mỗi giai đoạn 30 ngày; trạng thái khớp ngày chốt dữ liệu.
    SELECT b.Project_ID,v.PhaseNo,dates.StartDate,dates.Deadline,
        CONVERT(decimal(5,2),CASE WHEN dates.Deadline<=@AsOf THEN 100 WHEN dates.StartDate>@AsOf THEN 0
            ELSE (DATEDIFF(day,dates.StartDate,@AsOf)+1)*100/30 END) Progress
    INTO #PhaseInput FROM #Batch b CROSS JOIN(VALUES(1),(2),(3)) v(PhaseNo)
    CROSS APPLY(VALUES(DATEADD(day,(v.PhaseNo-1)*30,b.StartDate),DATEADD(day,v.PhaseNo*30-1,b.StartDate))) dates(StartDate,Deadline);
    INSERT dbo.ChiTietDuAn(Project_ID,CompletionPercentage,Status,Allowance,Bonus)
    SELECT Project_ID,Progress,CASE WHEN Progress=100 THEN N'Hoàn thành' WHEN Progress=0 THEN N'Chưa bắt đầu' ELSE N'Đang thực hiện' END,
        500000+PhaseNo*250000,1000000+PhaseNo*500000 FROM #PhaseInput;
    DECLARE @NewDetails int=@@ROWCOUNT;
    SELECT d.ProjectDetail_ID,d.Project_ID,CONVERT(int,ROW_NUMBER() OVER(PARTITION BY d.Project_ID
        ORDER BY TRY_CONVERT(bigint,SUBSTRING(d.ProjectDetail_ID,5,21)))) PhaseNo
    INTO #Details FROM dbo.ChiTietDuAn d JOIN #Batch b ON b.Project_ID=d.Project_ID;

    INSERT dbo.CongViec(ProjectDetail_ID,Name,Description,Type,Priority,StartDate,Deadline,CompletedDate,
        EstimatedHours,CompletionPercentage,Status,Notes)
    SELECT d.ProjectDetail_ID,CONCAT(v.Title,N' - Giai đoạn ',d.PhaseNo,N' - ',p.Name),
        CONCAT(v.Description,N'; giai đoạn ',d.PhaseNo,N' của dự án ',p.Project_ID,N'.'),v.Type,
        CASE WHEN v.n=1 THEN N'Cao' ELSE N'Trung bình' END,phase.StartDate,phase.Deadline,
        CASE WHEN phase.Progress=100 THEN phase.Deadline END,v.Hours,phase.Progress,
        CASE WHEN phase.Progress=100 THEN N'Hoàn thành' WHEN phase.Progress=0 THEN N'Chưa bắt đầu' ELSE N'Đang thực hiện' END,
        N'Nhóm phụ trách phối hợp theo phạm vi công việc và thời hạn đã giao.'
    FROM #Details d JOIN #PhaseInput phase ON phase.Project_ID=d.Project_ID AND phase.PhaseNo=d.PhaseNo
    JOIN dbo.DuAn p ON p.Project_ID=d.Project_ID
    CROSS JOIN(VALUES(1,N'Khảo sát và lập phương án',N'Phân tích',16,N'Khảo sát yêu cầu, thống nhất phạm vi và phương án thực hiện'),
        (2,N'Triển khai và kiểm tra kết quả',N'Thực hiện',32,N'Triển khai phương án, kiểm tra chất lượng và bàn giao kết quả')) v(n,Title,Type,Hours,Description);
    DECLARE @NewTasks int=@@ROWCOUNT;
    INSERT dbo.PhanCong(Task_ID,Employee_ID,AssignedDate,StartDate,Deadline,CompletedDate,CompletionPercentage,Status,Notes,ContributionScore)
    SELECT task.Task_ID,team.Employee_ID,task.StartDate,task.StartDate,task.Deadline,task.CompletedDate,
        task.CompletionPercentage,task.Status,N'Phối hợp nhóm 4 người cùng phòng ban; chịu trách nhiệm phần việc đã giao.',
        CASE WHEN task.CompletionPercentage=100 THEN 25 ELSE 0 END
    FROM dbo.CongViec task JOIN #Details d ON d.ProjectDetail_ID=task.ProjectDetail_ID
    JOIN #Batch b ON b.Project_ID=d.Project_ID JOIN #TeamInput team ON team.n=b.n;
    DECLARE @NewAssignments int=@@ROWCOUNT;

    IF @NewProjects<>2000 OR @NewDetails<>6000 OR @NewTasks<>12000 OR @NewAssignments<>48000 OR @NewMembers<>8000
        THROW 51247,N'Số lượng dự án hoặc dữ liệu liên quan không đúng kế hoạch; hủy đợt nạp.',1;
    IF EXISTS(SELECT 1 FROM #Batch b WHERE (SELECT COUNT(*) FROM dbo.ChiTietDuAn d WHERE d.Project_ID=b.Project_ID)<>3
        OR (SELECT COUNT(*) FROM dbo.ThanhVienDuAn m WHERE m.Project_ID=b.Project_ID)<>4)
        OR EXISTS(SELECT 1 FROM #Details d WHERE (SELECT COUNT(*) FROM dbo.CongViec t WHERE t.ProjectDetail_ID=d.ProjectDetail_ID)<>2)
        OR EXISTS(SELECT 1 FROM dbo.CongViec t JOIN #Details d ON d.ProjectDetail_ID=t.ProjectDetail_ID
            WHERE (SELECT COUNT(*) FROM dbo.PhanCong a WHERE a.Task_ID=t.Task_ID)<>4)
        THROW 51248,N'Sai số lượng cha-con trong đợt dự án.',1;
    IF EXISTS(SELECT 1 FROM dbo.PhanCong a JOIN dbo.CongViec t ON t.Task_ID=a.Task_ID
        JOIN #Details d ON d.ProjectDetail_ID=t.ProjectDetail_ID JOIN dbo.DuAn p ON p.Project_ID=d.Project_ID
        JOIN dbo.NhanVien e ON e.Employee_ID=a.Employee_ID
        LEFT JOIN dbo.ThanhVienDuAn m ON m.Employee_ID=a.Employee_ID AND m.Project_ID=p.Project_ID
        WHERE m.Employee_ID IS NULL OR e.Department_ID<>p.Department_ID OR e.HireDate>a.StartDate
            OR a.StartDate<t.StartDate OR a.Deadline>t.Deadline OR a.Deadline<a.StartDate
            OR a.CompletionPercentage<>t.CompletionPercentage OR a.Status<>t.Status
            OR (a.CompletedDate IS NOT NULL AND a.CompletedDate>@AsOf))
        THROW 51249,N'Phân công sai nhân viên, phòng ban, ngày hoặc tiến độ.',1;
    IF EXISTS(SELECT * FROM #BeforeProjects EXCEPT SELECT * FROM dbo.DuAn)
        OR EXISTS(SELECT * FROM #BeforeDetails EXCEPT SELECT * FROM dbo.ChiTietDuAn)
        OR EXISTS(SELECT * FROM #BeforeTasks EXCEPT SELECT * FROM dbo.CongViec)
        OR EXISTS(SELECT * FROM #BeforeAssignments EXCEPT SELECT * FROM dbo.PhanCong)
        OR EXISTS(SELECT * FROM #BeforeMembers EXCEPT SELECT * FROM dbo.ThanhVienDuAn)
        OR EXISTS(SELECT * FROM #BeforePayroll EXCEPT SELECT Payroll_ID,NetSalary,Status,
            HASHBYTES('SHA2_256',COALESCE(SourceDetailsJson,N'')) FROM dbo.BangLuong)
        OR (SELECT COUNT(*) FROM #BeforePayroll)<>(SELECT COUNT(*) FROM dbo.BangLuong)
        THROW 51250,N'Dữ liệu cũ hoặc bảng lương bị thay đổi; hủy đợt nạp.',1;
    COMMIT TRANSACTION;
    SELECT @NewProjects NewProjects,@NewDetails NewDetails,@NewTasks NewTasks,@NewAssignments NewAssignments,@NewMembers NewMembers;
    SELECT MIN(TRY_CONVERT(bigint,SUBSTRING(Project_ID,3,23))) FirstProjectNumber,
        MAX(TRY_CONVERT(bigint,SUBSTRING(Project_ID,3,23))) LastProjectNumber FROM #Batch;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
