-- Dữ liệu giả lập SAU migration 09; không chạy lại seed theo schema khóa số.
-- Mục tiêu: 500 nhân viên/hợp đồng, 55 phòng ban, 8 chức vụ, 90 dự án.
-- Chạy sau script 10; bổ sung 335 nhân viên và 35 phòng ban.
-- Giữ bản ghi cũ, bổ sung phần thiếu; tính lại công/lương kỳ 09-11/2026.
-- Lịch mẫu: thứ Hai-thứ Bảy; không tính tiền tăng ca, giống BUS hiện tại.
-- Sao lưu database trước khi chạy. Chạy lại không sinh trùng bản ghi.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET DATEFIRST 1;
IF COL_LENGTH(N'dbo.Employees', N'Employee_ID') IS NULL
    THROW 51000, N'Cần chạy migration 09 trước.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @lock_result int;
    EXEC @lock_result = sys.sp_getapplock @Resource=N'HRM_ExpandedDemoSeed',
        @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
    IF @lock_result < 0 THROW 51001, N'Không lấy được khóa nạp dữ liệu.', 1;
    -- Tránh thêm/xóa qua app trong khi tổng hợp và kiểm tra dữ liệu.
    DECLARE @employee_count int=(SELECT COUNT(*) FROM dbo.Employees WITH(TABLOCKX,HOLDLOCK));
    DECLARE @department_count int=(SELECT COUNT(*) FROM dbo.Departments WITH(TABLOCKX,HOLDLOCK));
    DECLARE @position_count int=(SELECT COUNT(*) FROM dbo.Positions WITH(TABLOCKX,HOLDLOCK));
    DECLARE @project_count int=(SELECT COUNT(*) FROM dbo.Projects WITH(TABLOCKX,HOLDLOCK));
    IF @employee_count > 500 OR @department_count > 55 OR @position_count > 8 OR @project_count > 90
        THROW 51002, N'Số lượng hiện tại vượt mục tiêu; cần rà soát trước khi chạy.', 1;

    INSERT dbo.Departments(Name,Description)
    SELECT TOP (55-@department_count) v.Name,CONCAT(N'Phụ trách nghiệp vụ ',LOWER(v.Name),N' của công ty.')
    FROM (VALUES (1,N'Kế toán'),(2,N'Kiểm toán'),(3,N'Quan hệ lao động'),(4,N'Tuyển dụng'),
        (5,N'Phúc lợi'),(6,N'Phát triển nhân tài'),(7,N'Văn hóa doanh nghiệp'),(8,N'Chiến lược'),
        (9,N'Quản lý rủi ro'),(10,N'Quản lý tuân thủ'),(11,N'Phát triển kinh doanh'),(12,N'Kinh doanh quốc tế'),
        (13,N'Kinh doanh trực tuyến'),(14,N'Quản lý đại lý'),(15,N'Truyền thông nội bộ'),(16,N'Quan hệ công chúng'),
        (17,N'Thiết kế sáng tạo'),(18,N'Nội dung số'),(19,N'Thương mại điện tử'),(20,N'Trải nghiệm khách hàng'),
        (21,N'Hỗ trợ kỹ thuật'),(22,N'Hạ tầng hệ thống'),(23,N'Phát triển phần mềm'),(24,N'Kiểm thử phần mềm'),
        (25,N'Vận hành ứng dụng'),(26,N'Quản trị cơ sở dữ liệu'),(27,N'Trí tuệ nhân tạo'),(28,N'Chuyển đổi số'),
        (29,N'Quản lý chuỗi cung ứng'),(30,N'Quản lý kho'),(31,N'Vận tải'),(32,N'Xuất nhập khẩu'),
        (33,N'Kế hoạch sản xuất'),(34,N'Bảo trì thiết bị'),(35,N'An toàn lao động')) v(n,Name)
    WHERE NOT EXISTS(SELECT 1 FROM dbo.Departments d WHERE d.Name=v.Name) ORDER BY v.n;

    INSERT dbo.Positions(Name,Description,AllowanceAmount)
    SELECT TOP (8-@position_count) v.Name,CONCAT(N'Chức danh ',v.Name,N' theo cơ cấu tổ chức công ty.'),v.Amount
    FROM (VALUES (1,N'Phó phòng',2500000),(2,N'Chuyên viên cao cấp',1800000),
        (3,N'Phó giám đốc',5000000),(4,N'Giám đốc',7000000)) v(n,Name,Amount)
    WHERE NOT EXISTS(SELECT 1 FROM dbo.Positions p WHERE p.Name=v.Name) ORDER BY v.n;

    SELECT ROW_NUMBER() OVER(ORDER BY Department_ID) n,Department_ID INTO #Departments FROM dbo.Departments;
    SELECT ROW_NUMBER() OVER(ORDER BY Position_ID) n,Position_ID INTO #Positions FROM dbo.Positions;
    ;WITH numbers AS (SELECT TOP(500) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) n
        FROM sys.all_objects)
    SELECT CONVERT(int,n) n INTO #Numbers FROM numbers;
    -- 35 người đầu phụ trách 35 phòng ban mới; phần còn lại phân bổ khắp 55 phòng ban.
    INSERT dbo.Employees(LastName,FirstName,FullName,Email,Department_ID,Position_ID,HireDate,
        DateOfBirth,Gender,PhoneNumber,IsActive,Status,CurrentBaseSalary,Degree)
    SELECT f.Name,g.Name,CONCAT(f.Name,N' ',g.Name),CONCAT('expanded500.',n.n,'@hrm-demo.example'),
        d.Department_ID,p.Position_ID,DATEFROMPARTS(2020+(n.n%6),1+(n.n%8),1+(n.n%20)),
        DATEFROMPARTS(1980+(n.n%22),1+(n.n%12),1+(n.n%27)),
        CASE WHEN n.n%2=0 THEN N'Nữ' ELSE N'Nam' END,CONCAT('090',RIGHT('0000000'+CONVERT(varchar(7),n.n+3000000),7)),
        1,N'Đang làm việc',CASE r.PositionNumber WHEN 8 THEN 45000000 WHEN 7 THEN 35000000
            WHEN 4 THEN 25000000 WHEN 5 THEN 21000000 WHEN 3 THEN 18000000 WHEN 6 THEN 17000000
            WHEN 2 THEN 14000000 ELSE 10000000+(n.n%5)*500000 END,
        CASE WHEN r.PositionNumber IN(4,7,8) THEN N'Thạc sĩ' ELSE N'Đại học' END
    FROM #Numbers n
    JOIN (VALUES(1,N'Nguyễn Hoàng'),(2,N'Trần Quốc'),(3,N'Lê Nhật'),(4,N'Phạm Ngọc'),(5,N'Võ Thanh'),
        (6,N'Đặng Hải'),(7,N'Bùi Khánh'),(8,N'Đỗ Gia'),(9,N'Hồ Minh'),(10,N'Ngô Anh'),
        (11,N'Dương Hoài'),(12,N'Lý Quang'),(13,N'Mai Bảo'),(14,N'Đinh Thiên'),(15,N'Tạ Xuân'),
        (16,N'Trương Ngọc'),(17,N'Vũ Thanh'),(18,N'Đoàn Minh'),(19,N'Phan Hoàng'),(20,N'Cao Gia'),
        (21,N'Tô Nhật'),(22,N'Lâm Khánh'),(23,N'Lưu Bảo'),(24,N'Châu Hải'),(25,N'Tống Quang'),
        (26,N'La Minh'),(27,N'Thái Ngọc'),(28,N'Trịnh Hoài'),(29,N'Huỳnh Anh'),(30,N'Hà Thiên'),
        (31,N'Kiều Xuân'),(32,N'Quách Hoàng'),(33,N'Đào Thanh'),(34,N'Phùng Gia'),(35,N'Triệu Nhật')) f(n,Name)
        ON f.n=(n.n-1)/10+1
    JOIN (VALUES(1,N'An'),(2,N'Anh'),(3,N'Bình'),(4,N'Châu'),(5,N'Duy'),(6,N'Hà'),
        (7,N'Hân'),(8,N'Khang'),(9,N'Linh'),(10,N'Phúc')) g(n,Name) ON g.n=(n.n-1)%10+1
    CROSS APPLY(VALUES(CASE WHEN n.n<=35 THEN 4 WHEN n.n=36 THEN 8 WHEN n.n=37 THEN 7
        WHEN n.n%15=0 THEN 5 WHEN n.n%9=0 THEN 3 WHEN n.n%5=0 THEN 6
        WHEN n.n%3=0 THEN 2 ELSE 1 END)) r(PositionNumber)
    JOIN #Positions p ON p.n=r.PositionNumber
    JOIN #Departments d ON d.n=CASE WHEN n.n<=35 THEN n.n+20 ELSE (n.n-36)%55+1 END
    WHERE n.n<=335 AND NOT EXISTS(SELECT 1 FROM dbo.Employees e
        WHERE e.Email=CONCAT('expanded500.',n.n,'@hrm-demo.example'));

    INSERT dbo.Contracts(Employee_ID,StartDate,EndDate,BaseSalary,ContractType,Status)
    SELECT e.Employee_ID,e.HireDate,NULL,e.CurrentBaseSalary,N'Không xác định thời hạn',N'Còn hiệu lực'
    FROM dbo.Employees e WHERE NOT EXISTS(SELECT 1 FROM dbo.Contracts c WHERE c.Employee_ID=e.Employee_ID);

    -- 35 phòng đầu có hai dự án, 20 phòng còn lại có một: tổng 90 dự án.
    INSERT dbo.Projects(Name,StartDate,EndDate,Deadline,Description,Budget,Department_ID,Manager_ID,Status)
    SELECT CONCAT(v.Title,N' - ',d.Name),v.StartDate,v.EndDate,v.Deadline,
        CONCAT(N'Dự án mẫu mở rộng nghiệp vụ phòng ',d.Name,N'; khảo sát, triển khai và bàn giao.'),
        80000000+dn.n*5000000+v.n*20000000,d.Department_ID,manager.Employee_ID,v.Status
    FROM dbo.Departments d JOIN #Departments dn ON dn.Department_ID=d.Department_ID
    CROSS JOIN(VALUES(1,N'Chuẩn hóa quy trình',CONVERT(date,'20260901'),CONVERT(date,'20261115'),
        CONVERT(date,'20261115'),N'Hoàn thành'),(2,N'Số hóa vận hành',CONVERT(date,'20261001'),
        CONVERT(date,NULL),CONVERT(date,'20261231'),N'Đang thực hiện')) v(n,Title,StartDate,EndDate,Deadline,Status)
    CROSS APPLY(SELECT TOP(1) e.Employee_ID FROM dbo.Employees e
        JOIN dbo.Positions p ON p.Position_ID=e.Position_ID
        WHERE e.Department_ID=d.Department_ID AND e.IsActive=1
        ORDER BY CASE p.Name WHEN N'Trưởng phòng' THEN 0 WHEN N'Phó phòng' THEN 1
            WHEN N'Trưởng nhóm' THEN 2 ELSE 3 END,e.Employee_ID) manager
    WHERE v.n<=CASE WHEN dn.n<=35 THEN 2 ELSE 1 END
        AND v.n>(SELECT COUNT(*) FROM dbo.Projects existing WHERE existing.Department_ID=d.Department_ID);

    INSERT dbo.ProjectDetails(Project_ID,CompletionPercentage,Status,Allowance,Bonus)
    SELECT p.Project_ID,CASE WHEN p.Status=N'Hoàn thành' OR v.n=1 THEN 100 WHEN v.n=2 THEN 60 ELSE 0 END,
        CASE WHEN p.Status=N'Hoàn thành' OR v.n=1 THEN N'Hoàn thành' WHEN v.n=2 THEN N'Đang thực hiện' ELSE N'Kế hoạch' END,
        500000+v.n*250000,1000000+v.n*500000
    FROM dbo.Projects p CROSS JOIN(VALUES(1),(2),(3)) v(n)
    WHERE v.n>(SELECT COUNT(*) FROM dbo.ProjectDetails pd WHERE pd.Project_ID=p.Project_ID);

    ;WITH detail_order AS(SELECT pd.*,ROW_NUMBER() OVER(PARTITION BY Project_ID ORDER BY ProjectDetail_ID) Phase
        FROM dbo.ProjectDetails pd)
    INSERT dbo.ProjectTasks(ProjectDetail_ID,Name,Description,Type,Priority,StartDate,Deadline,CompletedDate,
        EstimatedHours,CompletionPercentage,Status,Notes)
    SELECT pd.ProjectDetail_ID,CONCAT(v.Title,N' - ',p.Name,N' - Giai đoạn ',pd.Phase),
        CONCAT(v.Title,N' và bàn giao kết quả giai đoạn ',pd.Phase),v.Type,
        CASE WHEN v.n=1 THEN N'Cao' ELSE N'Trung bình' END,dates.StartDate,dates.Deadline,
        CASE WHEN pd.CompletionPercentage=100 THEN dates.Deadline END,
        CASE WHEN v.n=1 THEN 16 ELSE 32 END,pd.CompletionPercentage,pd.Status,N'Dữ liệu mẫu mở rộng theo kế hoạch dự án.'
    FROM detail_order pd JOIN dbo.Projects p ON p.Project_ID=pd.Project_ID
    CROSS JOIN(VALUES(1,N'Khảo sát và chuẩn bị',N'Phân tích'),(2,N'Triển khai và nghiệm thu',N'Thực hiện')) v(n,Title,Type)
    CROSS APPLY(VALUES(DATEADD(day,CONVERT(int,(pd.Phase-1)*(DATEDIFF(day,p.StartDate,p.Deadline)+1)/3),p.StartDate),
        CASE WHEN pd.Phase=3 THEN p.Deadline ELSE DATEADD(day,CONVERT(int,pd.Phase*(DATEDIFF(day,p.StartDate,p.Deadline)+1)/3)-1,p.StartDate) END)) dates(StartDate,Deadline)
    WHERE v.n>(SELECT COUNT(*) FROM dbo.ProjectTasks t WHERE t.ProjectDetail_ID=pd.ProjectDetail_ID);

    -- Bổ sung cho đủ bốn người/công việc, ưu tiên người cùng phòng có ít phân công nhất.
    DECLARE @task varchar(25),@department varchar(25),@task_start date,@task_end date,
        @task_completed date,@progress decimal(5,2),@status nvarchar(50),@person varchar(25);
    DECLARE task_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT t.Task_ID,p.Department_ID,t.StartDate,t.Deadline,t.CompletedDate,t.CompletionPercentage,t.Status
        FROM dbo.ProjectTasks t JOIN dbo.ProjectDetails pd ON pd.ProjectDetail_ID=t.ProjectDetail_ID
        JOIN dbo.Projects p ON p.Project_ID=pd.Project_ID ORDER BY t.Task_ID;
    OPEN task_cursor;
    FETCH NEXT FROM task_cursor INTO @task,@department,@task_start,@task_end,@task_completed,@progress,@status;
    WHILE @@FETCH_STATUS=0
    BEGIN
        WHILE (SELECT COUNT(*) FROM dbo.Assignments WHERE Task_ID=@task)<4
        BEGIN
            SET @person=NULL;
            SELECT TOP(1) @person=e.Employee_ID FROM dbo.Employees e
            WHERE e.Department_ID=@department AND e.IsActive=1 AND e.HireDate<=@task_start
                AND NOT EXISTS(SELECT 1 FROM dbo.Assignments a WHERE a.Task_ID=@task AND a.Employee_ID=e.Employee_ID)
            ORDER BY (SELECT COUNT(*) FROM dbo.Assignments a WHERE a.Employee_ID=e.Employee_ID),e.Employee_ID;
            IF @person IS NULL THROW 51003,N'Không đủ nhân viên hợp lệ để phân công.',1;
            INSERT dbo.Assignments(Task_ID,Employee_ID,AssignedDate,StartDate,Deadline,CompletedDate,
                CompletionPercentage,Status,Notes,ContributionScore)
            VALUES(@task,@person,@task_start,@task_start,@task_end,@task_completed,@progress,@status,
                N'Phân công theo phòng ban, cân đối khối lượng công việc.',0);
        END;
        FETCH NEXT FROM task_cursor INTO @task,@department,@task_start,@task_end,@task_completed,@progress,@status;
    END;
    CLOSE task_cursor;
    DEALLOCATE task_cursor;

    SELECT DATEADD(day,n-1,CONVERT(date,'20260901')) WorkDate INTO #Calendar
    FROM #Numbers WHERE n<=DATEDIFF(day,'20260901','20261130')+1
        AND DATEPART(weekday,DATEADD(day,n-1,CONVERT(date,'20260901')))<>7;
    SELECT e.Employee_ID,c.WorkDate,CONVERT(int,SUBSTRING(e.Employee_ID,3,20)) EmployeeNumber INTO #EligibleDays
    FROM dbo.Employees e CROSS JOIN #Calendar c
    WHERE e.HireDate<=c.WorkDate AND EXISTS(SELECT 1 FROM dbo.Contracts contract
        WHERE contract.Employee_ID=e.Employee_ID AND contract.StartDate<=c.WorkDate
            AND (contract.EndDate IS NULL OR contract.EndDate>=c.WorkDate));
    INSERT dbo.Attendance(Employee_ID,AttendanceStatus_ID,WorkDate,CheckIn,CheckOut,AttendanceStatus)
    SELECT e.Employee_ID,s.AttendanceStatus_ID,e.WorkDate,
        CASE WHEN pattern.Status=N'Đi làm' THEN '08:00' ELSE '00:00' END,
        CASE WHEN pattern.Status<>N'Đi làm' THEN '00:00' WHEN (e.EmployeeNumber+DAY(e.WorkDate))%9=0 THEN '18:00' ELSE '16:00' END,
        pattern.Status
    FROM #EligibleDays e
    CROSS APPLY(VALUES(CASE WHEN e.WorkDate='20260902' THEN N'Nghỉ hưởng lương'
        WHEN DAY(e.WorkDate)=12 AND e.EmployeeNumber%11=0 THEN N'Nghỉ có phép'
        WHEN DAY(e.WorkDate)=19 AND e.EmployeeNumber%17=0 THEN N'Nghỉ không phép'
        WHEN DAY(e.WorkDate)=23 AND e.EmployeeNumber%7=0 THEN N'Nghỉ hưởng lương'
        WHEN DAY(e.WorkDate)=26 AND e.EmployeeNumber%13=0 THEN N'Nghỉ không lương' ELSE N'Đi làm' END)) pattern(Status)
    JOIN dbo.AttendanceStatuses s ON s.AttendanceStatus=pattern.Status
    WHERE NOT EXISTS(SELECT 1 FROM dbo.Attendance a WHERE a.Employee_ID=e.Employee_ID AND a.WorkDate=e.WorkDate);

    -- Các tổng và cách phân loại nghỉ khớp MonthlyAttendanceService.CalculateAsync.
    SELECT a.Employee_ID,YEAR(a.WorkDate) [Year],MONTH(a.WorkDate) [Month],
        CONVERT(decimal(5,2),(SELECT COUNT(*) FROM #Calendar c WHERE MONTH(c.WorkDate)=MONTH(a.WorkDate))) StandardWorkDays,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Đi làm',N'Có mặt') THEN 1 ELSE 0 END) ActualWorkDays,
        SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ hưởng lương' THEN 1 ELSE 0 END) PaidLeaveDays,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Nghỉ không lương',N'Nghỉ có phép',N'Nghỉ không phép') THEN 1 ELSE 0 END) UnpaidLeaveDays,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Nghỉ hưởng lương',N'Nghỉ có phép') THEN 1 ELSE 0 END) ApprovedLeaveDays,
        SUM(CASE WHEN a.AttendanceStatus=N'Nghỉ không phép' THEN 1 ELSE 0 END) UnapprovedLeaveDays,
        SUM(CASE WHEN a.AttendanceStatus IN(N'Đi làm',N'Có mặt') AND hours.WorkHours>8 THEN hours.WorkHours-8 ELSE 0 END) OvertimeHours
    INTO #Monthly FROM dbo.Attendance a
    CROSS APPLY(VALUES((DATEDIFF(minute,a.CheckIn,a.CheckOut)+CASE WHEN a.CheckOut<a.CheckIn THEN 1440 ELSE 0 END)/60.0)) hours(WorkHours)
    WHERE a.WorkDate BETWEEN '20260901' AND '20261130'
    GROUP BY a.Employee_ID,YEAR(a.WorkDate),MONTH(a.WorkDate);
    UPDATE m SET StandardWorkDays=s.StandardWorkDays,ActualWorkDays=s.ActualWorkDays,PaidLeaveDays=s.PaidLeaveDays,
        UnpaidLeaveDays=s.UnpaidLeaveDays,ApprovedLeaveDays=s.ApprovedLeaveDays,UnapprovedLeaveDays=s.UnapprovedLeaveDays,
        OvertimeHours=ROUND(s.OvertimeHours,2),PayrollWorkDays=s.ActualWorkDays+s.PaidLeaveDays
    FROM dbo.MonthlyAttendance m JOIN #Monthly s ON s.Employee_ID=m.Employee_ID AND s.[Year]=m.[Year] AND s.[Month]=m.[Month];
    INSERT dbo.MonthlyAttendance(Employee_ID,[Month],[Year],StandardWorkDays,ActualWorkDays,PaidLeaveDays,UnpaidLeaveDays,
        ApprovedLeaveDays,UnapprovedLeaveDays,OvertimeHours,PayrollWorkDays)
    SELECT s.Employee_ID,s.[Month],s.[Year],s.StandardWorkDays,s.ActualWorkDays,s.PaidLeaveDays,s.UnpaidLeaveDays,
        s.ApprovedLeaveDays,s.UnapprovedLeaveDays,ROUND(s.OvertimeHours,2),s.ActualWorkDays+s.PaidLeaveDays FROM #Monthly s
    WHERE NOT EXISTS(SELECT 1 FROM dbo.MonthlyAttendance m WHERE m.Employee_ID=s.Employee_ID AND m.[Year]=s.[Year] AND m.[Month]=s.[Month]);

    INSERT dbo.EmployeeSeniorityAllowances(Employee_ID,AllowanceRule_ID,Project_ID,AllowanceAmount,StartDate,EndDate,Reason,PaymentStatus)
    SELECT e.Employee_ID,r.AllowanceRule_ID,NULL,r.AllowanceAmount,'20260901',NULL,
        N'Phụ cấp thâm niên theo thời gian công tác.',N'Chờ chi trả'
    FROM dbo.Employees e
    JOIN dbo.SeniorityAllowanceRules r ON r.Name=CASE WHEN e.HireDate<='20210901' THEN N'Thâm niên từ 5 năm'
        WHEN e.HireDate<='20230901' THEN N'Thâm niên từ 3 năm' WHEN e.HireDate<='20250901' THEN N'Thâm niên từ 1 năm' END
    WHERE e.IsActive=1 AND NOT EXISTS(SELECT 1 FROM dbo.EmployeeSeniorityAllowances a WHERE a.Employee_ID=e.Employee_ID AND a.Project_ID IS NULL);

    ;WITH participation AS(SELECT a.Employee_ID,p.Project_ID,MIN(a.StartDate) StartDate,MAX(a.Deadline) EndDate
        FROM dbo.Assignments a JOIN dbo.ProjectTasks t ON t.Task_ID=a.Task_ID
        JOIN dbo.ProjectDetails pd ON pd.ProjectDetail_ID=t.ProjectDetail_ID
        JOIN dbo.Projects p ON p.Project_ID=pd.Project_ID
        GROUP BY a.Employee_ID,p.Project_ID)
    INSERT dbo.EmployeeSeniorityAllowances(Employee_ID,AllowanceRule_ID,Project_ID,AllowanceAmount,StartDate,EndDate,Reason,PaymentStatus)
    SELECT p.Employee_ID,r.AllowanceRule_ID,p.Project_ID,r.AllowanceAmount,p.StartDate,p.EndDate,
        N'Phụ cấp tham gia dự án theo phân công.',N'Chờ chi trả'
    FROM participation p CROSS JOIN dbo.SeniorityAllowanceRules r
    WHERE r.Name=N'Tham gia dự án' AND EXISTS(SELECT 1 FROM #Monthly m WHERE m.Employee_ID=p.Employee_ID
        AND m.ActualWorkDays>=r.MinimumWorkDays AND DATEFROMPARTS(m.[Year],m.[Month],1)<=p.EndDate
        AND EOMONTH(DATEFROMPARTS(m.[Year],m.[Month],1))>=p.StartDate)
    AND NOT EXISTS(SELECT 1 FROM dbo.EmployeeSeniorityAllowances a WHERE a.Employee_ID=p.Employee_ID AND a.Project_ID=p.Project_ID);

    INSERT dbo.EmployeeRewards(Employee_ID,RewardRule_ID,Project_ID,RewardDate,Reason,RewardAmount,PaymentStatus)
    SELECT e.Employee_ID,r.RewardRule_ID,NULL,'20260902',N'Thưởng Quốc khánh cho nhân viên có công trong tháng.',r.RewardAmount,N'Đã chi trả'
    FROM dbo.Employees e CROSS JOIN dbo.RewardRules r
    WHERE r.Name=N'Thưởng Quốc khánh' AND e.HireDate<='20260902'
        AND EXISTS(SELECT 1 FROM #Monthly m WHERE m.Employee_ID=e.Employee_ID AND m.[Month]=9 AND m.ActualWorkDays>=r.MinimumWorkDays)
        AND NOT EXISTS(SELECT 1 FROM dbo.EmployeeRewards existing WHERE existing.Employee_ID=e.Employee_ID
            AND existing.RewardRule_ID=r.RewardRule_ID AND existing.RewardDate='20260902' AND existing.Project_ID IS NULL);
    INSERT dbo.EmployeeRewards(Employee_ID,RewardRule_ID,Project_ID,RewardDate,Reason,RewardAmount,PaymentStatus)
    SELECT m.Employee_ID,r.RewardRule_ID,NULL,'20261130',N'Thưởng chuyên cần tháng 11/2026.',r.RewardAmount,N'Chờ chi trả'
    FROM #Monthly m CROSS JOIN dbo.RewardRules r
    WHERE m.[Month]=11 AND r.Name=N'Thưởng chuyên cần' AND m.ActualWorkDays>=r.MinimumWorkDays AND m.UnapprovedLeaveDays=0
        AND NOT EXISTS(SELECT 1 FROM dbo.EmployeeRewards existing WHERE existing.Employee_ID=m.Employee_ID
            AND existing.RewardRule_ID=r.RewardRule_ID AND existing.RewardDate='20261130' AND existing.Project_ID IS NULL);
    INSERT dbo.EmployeeRewards(Employee_ID,RewardRule_ID,Project_ID,RewardDate,Reason,RewardAmount,PaymentStatus)
    SELECT DISTINCT a.Employee_ID,r.RewardRule_ID,p.Project_ID,p.EndDate,
        N'Thưởng hoàn thành dự án theo phân công đã nghiệm thu.',r.RewardAmount,N'Chờ chi trả'
    FROM dbo.Assignments a JOIN dbo.ProjectTasks t ON t.Task_ID=a.Task_ID
    JOIN dbo.ProjectDetails pd ON pd.ProjectDetail_ID=t.ProjectDetail_ID JOIN dbo.Projects p ON p.Project_ID=pd.Project_ID
    CROSS JOIN dbo.RewardRules r
    WHERE p.Status=N'Hoàn thành' AND a.CompletionPercentage=100 AND r.Name=N'Thưởng hoàn thành dự án'
        AND p.EndDate BETWEEN '20260901' AND '20261130'
        AND EXISTS(SELECT 1 FROM #Monthly m WHERE m.Employee_ID=a.Employee_ID AND m.[Month]=MONTH(p.EndDate) AND m.ActualWorkDays>=r.MinimumWorkDays)
        AND NOT EXISTS(SELECT 1 FROM dbo.EmployeeRewards existing WHERE existing.Employee_ID=a.Employee_ID
            AND existing.Project_ID=p.Project_ID AND existing.RewardRule_ID=r.RewardRule_ID);

    -- Dùng CurrentBaseSalary, cộng tất cả khoản giao kỳ, giống PayrollService.
    SELECT m.MonthlyAttendance_ID,m.Employee_ID,m.[Month],m.[Year],m.PayrollWorkDays,m.StandardWorkDays,
        e.CurrentBaseSalary BaseSalary,pos.AllowanceAmount PositionAllowance,
        CONVERT(decimal(18,2),m.UnapprovedLeaveDays*100000) Penalty,
        ISNULL(al.Seniority,0) SeniorityAllowance,ISNULL(al.Project,0) ProjectAllowance,
        CASE WHEN al.AllowanceCount=1 THEN al.Allowance_ID END EmployeeAllowance_ID,
        ISNULL(re.Holiday,0) HolidayBonus,ISNULL(re.Project,0) ProjectBonus
    INTO #Payroll FROM dbo.MonthlyAttendance m JOIN dbo.Employees e ON e.Employee_ID=m.Employee_ID
    JOIN dbo.Positions pos ON pos.Position_ID=e.Position_ID
    OUTER APPLY(SELECT COUNT(*) AllowanceCount,MIN(a.EmployeeAllowance_ID) Allowance_ID,
        SUM(CASE WHEN a.Project_ID IS NULL THEN a.AllowanceAmount ELSE 0 END) Seniority,
        SUM(CASE WHEN a.Project_ID IS NOT NULL THEN a.AllowanceAmount ELSE 0 END) Project
        FROM dbo.EmployeeSeniorityAllowances a WHERE a.Employee_ID=m.Employee_ID
            AND a.StartDate<=EOMONTH(DATEFROMPARTS(m.[Year],m.[Month],1))
            AND (a.EndDate IS NULL OR a.EndDate>=DATEFROMPARTS(m.[Year],m.[Month],1))) al
    OUTER APPLY(SELECT SUM(CASE WHEN r.Project_ID IS NULL THEN r.RewardAmount ELSE 0 END) Holiday,
        SUM(CASE WHEN r.Project_ID IS NOT NULL THEN r.RewardAmount ELSE 0 END) Project
        FROM dbo.EmployeeRewards r WHERE r.Employee_ID=m.Employee_ID
            AND r.RewardDate BETWEEN DATEFROMPARTS(m.[Year],m.[Month],1) AND EOMONTH(DATEFROMPARTS(m.[Year],m.[Month],1))) re
    WHERE m.[Year]=2026 AND m.[Month] BETWEEN 9 AND 11;
    -- Giữ mức phụ cấp chức vụ, tiền phạt và trạng thái đã nhập ở bảng lương cũ.
    UPDATE p SET EmployeeAllowance_ID=s.EmployeeAllowance_ID,WorkDays=s.PayrollWorkDays,BaseSalary=s.BaseSalary,
        HolidayBonus=s.HolidayBonus,ProjectBonus=s.ProjectBonus,SeniorityAllowance=s.SeniorityAllowance,
        ProjectAllowance=s.ProjectAllowance,NetSalary=ROUND(s.BaseSalary*s.PayrollWorkDays/s.StandardWorkDays,2)
            +s.HolidayBonus+s.ProjectBonus+p.PositionAllowance+s.SeniorityAllowance+s.ProjectAllowance-p.Penalty
    FROM dbo.Payroll p JOIN #Payroll s ON s.MonthlyAttendance_ID=p.MonthlyAttendance_ID;
    INSERT dbo.Payroll(Employee_ID,EmployeeAllowance_ID,MonthlyAttendance_ID,SalaryMonth,SalaryYear,SalaryQuarter,
        WorkDays,HolidayBonus,ProjectBonus,PositionAllowance,SeniorityAllowance,ProjectAllowance,Penalty,BaseSalary,NetSalary,Status)
    SELECT s.Employee_ID,s.EmployeeAllowance_ID,s.MonthlyAttendance_ID,s.[Month],s.[Year],(s.[Month]-1)/3+1,
        s.PayrollWorkDays,s.HolidayBonus,s.ProjectBonus,s.PositionAllowance,s.SeniorityAllowance,s.ProjectAllowance,s.Penalty,s.BaseSalary,
        ROUND(s.BaseSalary*s.PayrollWorkDays/s.StandardWorkDays,2)+s.HolidayBonus+s.ProjectBonus+s.PositionAllowance
            +s.SeniorityAllowance+s.ProjectAllowance-s.Penalty,CASE WHEN s.[Month]<11 THEN N'Đã chi trả' ELSE N'Chờ chi trả' END
    FROM #Payroll s WHERE NOT EXISTS(SELECT 1 FROM dbo.Payroll p WHERE p.MonthlyAttendance_ID=s.MonthlyAttendance_ID);

    IF (SELECT COUNT(*) FROM dbo.Employees)<>500 OR (SELECT COUNT(*) FROM dbo.Contracts)<>500
        OR (SELECT COUNT(*) FROM dbo.Departments)<>55 OR (SELECT COUNT(*) FROM dbo.Positions)<>8
        OR (SELECT COUNT(*) FROM dbo.Projects)<>90 THROW 51004,N'Số lượng dữ liệu không khớp mục tiêu.',1;
    IF EXISTS(SELECT 1 FROM dbo.Projects p WHERE (SELECT COUNT(*) FROM dbo.ProjectDetails d WHERE d.Project_ID=p.Project_ID)<>3)
        OR EXISTS(SELECT 1 FROM dbo.ProjectDetails d WHERE (SELECT COUNT(*) FROM dbo.ProjectTasks t WHERE t.ProjectDetail_ID=d.ProjectDetail_ID)<>2)
        OR EXISTS(SELECT 1 FROM dbo.ProjectTasks t WHERE (SELECT COUNT(*) FROM dbo.Assignments a WHERE a.Task_ID=t.Task_ID)<>4)
        THROW 51005,N'Chi tiết, công việc hoặc phân công không khớp.',1;
    IF EXISTS(SELECT Task_ID,Employee_ID FROM dbo.Assignments GROUP BY Task_ID,Employee_ID HAVING COUNT(*)>1)
        THROW 51006,N'Trùng người trong cùng công việc.',1;
    IF EXISTS(SELECT 1 FROM dbo.Employees e WHERE e.Email LIKE 'expanded500.%@hrm-demo.example'
        AND NOT EXISTS(SELECT 1 FROM dbo.Assignments a WHERE a.Employee_ID=e.Employee_ID))
        THROW 51007,N'Có nhân viên mới chưa được phân công.',1;
    IF EXISTS(SELECT 1 FROM dbo.Payroll p JOIN dbo.MonthlyAttendance m ON m.MonthlyAttendance_ID=p.MonthlyAttendance_ID
        WHERE p.SalaryYear=2026 AND p.SalaryMonth BETWEEN 9 AND 11 AND
            (p.Employee_ID<>m.Employee_ID OR p.WorkDays<>m.PayrollWorkDays OR p.NetSalary<0
            OR p.NetSalary<>ROUND(p.BaseSalary*m.PayrollWorkDays/m.StandardWorkDays,2)+p.HolidayBonus+p.ProjectBonus
                +p.PositionAllowance+p.SeniorityAllowance+p.ProjectAllowance-p.Penalty))
        THROW 51008,N'Bảng lương không khớp công thức.',1;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT 'Employees' TableName,COUNT(*) Records FROM dbo.Employees UNION ALL
SELECT 'Contracts',COUNT(*) FROM dbo.Contracts UNION ALL SELECT 'Departments',COUNT(*) FROM dbo.Departments UNION ALL
SELECT 'Positions',COUNT(*) FROM dbo.Positions UNION ALL SELECT 'Projects',COUNT(*) FROM dbo.Projects UNION ALL
SELECT 'ProjectDetails',COUNT(*) FROM dbo.ProjectDetails UNION ALL SELECT 'ProjectTasks',COUNT(*) FROM dbo.ProjectTasks UNION ALL
SELECT 'Assignments',COUNT(*) FROM dbo.Assignments UNION ALL SELECT 'Attendance',COUNT(*) FROM dbo.Attendance UNION ALL
SELECT 'MonthlyAttendance',COUNT(*) FROM dbo.MonthlyAttendance UNION ALL SELECT 'Payroll',COUNT(*) FROM dbo.Payroll UNION ALL
SELECT 'EmployeeSeniorityAllowances',COUNT(*) FROM dbo.EmployeeSeniorityAllowances UNION ALL
SELECT 'EmployeeRewards',COUNT(*) FROM dbo.EmployeeRewards;
GO
