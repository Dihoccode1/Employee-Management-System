USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
-- Mỗi bảng chỉ còn một khóa: Employee_ID=NV001, Contract_ID=HD001...
-- Chạy trên schema cũ sau script 07 (có thể nạp thêm dữ liệu mẫu trước khi chuyển).
-- Database đã có Employee_ID thì script bỏ qua. Giao dịch giữ dữ liệu và liên kết.
IF COL_LENGTH(N'dbo.Employees',N'Employee_ID') IS NOT NULL RETURN;
BEGIN TRY
BEGIN TRANSACTION;
DECLARE @drop_foreign_keys NVARCHAR(MAX);
SELECT @drop_foreign_keys=STRING_AGG(CONVERT(NVARCHAR(MAX),N'ALTER TABLE dbo.'+QUOTENAME(OBJECT_NAME(parent_object_id))+N' DROP CONSTRAINT '+QUOTENAME(name)+N';'),CHAR(10)) FROM sys.foreign_keys WHERE SCHEMA_NAME(schema_id)=N'dbo'
AND OBJECT_NAME(parent_object_id) IN (N'Employees',N'Departments',N'Positions',N'Contracts',N'Projects',N'ProjectDetails',N'ProjectTasks',N'Assignments',N'AttendanceStatuses',N'Attendance',N'MonthlyAttendance',N'Payroll',N'SeniorityAllowanceRules',N'EmployeeSeniorityAllowances',N'RewardRules',N'EmployeeRewards');
IF @drop_foreign_keys IS NOT NULL EXEC sys.sp_executesql @drop_foreign_keys;
DECLARE @next_Assignments BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Assignments]);
DECLARE @sequence_Assignments NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Assignments_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Assignments)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Assignments;
EXEC sys.sp_rename N'dbo.Assignments',N'Assignments_LegacyKeys';
CREATE TABLE dbo.[Assignments] (
    [Assignment_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('PC'+FORMAT(NEXT VALUE FOR dbo.[Assignments_KeySequence],'000')),
    [Task_ID] VARCHAR(25) NOT NULL,
    [Employee_ID] VARCHAR(25) NOT NULL,
    [AssignedDate] date NOT NULL,
    [StartDate] date NOT NULL,
    [Deadline] date NOT NULL,
    [CompletedDate] date NULL,
    [CompletionPercentage] decimal(5,2) NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [Notes] nvarchar(2000) NOT NULL,
    [ContributionScore] decimal(5,2) NOT NULL DEFAULT ((0)),
    CHECK ([ContributionScore]>=(0) AND [ContributionScore]<=(100)),
    CHECK ([CompletionPercentage]>=(0) AND [CompletionPercentage]<=(100)),
    CHECK (len(ltrim(rtrim([Status])))>(0)),
    CHECK ([Deadline]>=[StartDate]),
    CHECK ([CompletedDate] IS NULL OR [CompletedDate]>=[StartDate])
);
INSERT dbo.[Assignments]([Assignment_ID],[Task_ID],[Employee_ID],[AssignedDate],[StartDate],[Deadline],[CompletedDate],[CompletionPercentage],[Status],[Notes],[ContributionScore]) SELECT 'PC'+FORMAT([Id],'000'),CASE WHEN [TaskId] IS NULL THEN NULL ELSE 'CVIEC'+FORMAT([TaskId],'000') END,CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,[AssignedDate],[StartDate],[Deadline],[CompletedDate],[CompletionPercentage],[Status],[Notes],[ContributionScore] FROM dbo.[Assignments_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Assignments])<>(SELECT COUNT_BIG(*) FROM dbo.[Assignments_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Assignments.',1;
DECLARE @next_Attendance BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Attendance]);
DECLARE @sequence_Attendance NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Attendance_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Attendance)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Attendance;
EXEC sys.sp_rename N'dbo.Attendance',N'Attendance_LegacyKeys';
CREATE TABLE dbo.[Attendance] (
    [Attendance_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('CC'+FORMAT(NEXT VALUE FOR dbo.[Attendance_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [AttendanceStatus_ID] VARCHAR(25) NOT NULL,
    [WorkDate] date NOT NULL,
    [CheckIn] time(0) NOT NULL,
    [CheckOut] time(0) NOT NULL,
    [AttendanceStatus] nvarchar(50) NOT NULL,
    UNIQUE ([Employee_ID],[WorkDate])
);
INSERT dbo.[Attendance]([Attendance_ID],[Employee_ID],[AttendanceStatus_ID],[WorkDate],[CheckIn],[CheckOut],[AttendanceStatus]) SELECT 'CC'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [AttendanceStatusId] IS NULL THEN NULL ELSE 'TTCC'+FORMAT([AttendanceStatusId],'000') END,[WorkDate],[CheckIn],[CheckOut],[AttendanceStatus] FROM dbo.[Attendance_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Attendance])<>(SELECT COUNT_BIG(*) FROM dbo.[Attendance_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Attendance.',1;
DECLARE @next_AttendanceStatuses BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[AttendanceStatuses]);
DECLARE @sequence_AttendanceStatuses NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[AttendanceStatuses_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_AttendanceStatuses)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_AttendanceStatuses;
EXEC sys.sp_rename N'dbo.AttendanceStatuses',N'AttendanceStatuses_LegacyKeys';
CREATE TABLE dbo.[AttendanceStatuses] (
    [AttendanceStatus_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('TTCC'+FORMAT(NEXT VALUE FOR dbo.[AttendanceStatuses_KeySequence],'000')),
    [AttendanceStatus] nvarchar(50) NOT NULL,
    [Description] nvarchar(500) NOT NULL
);
INSERT dbo.[AttendanceStatuses]([AttendanceStatus_ID],[AttendanceStatus],[Description]) SELECT 'TTCC'+FORMAT([Id],'000'),[AttendanceStatus],[Description] FROM dbo.[AttendanceStatuses_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[AttendanceStatuses])<>(SELECT COUNT_BIG(*) FROM dbo.[AttendanceStatuses_LegacyKeys]) THROW 50100,N'Sai số lượng bảng AttendanceStatuses.',1;
DECLARE @next_Contracts BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Contracts]);
DECLARE @sequence_Contracts NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Contracts_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Contracts)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Contracts;
EXEC sys.sp_rename N'dbo.Contracts',N'Contracts_LegacyKeys';
CREATE TABLE dbo.[Contracts] (
    [Contract_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('HD'+FORMAT(NEXT VALUE FOR dbo.[Contracts_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [BaseSalary] decimal(18,2) NOT NULL,
    [ContractType] nvarchar(100) NOT NULL DEFAULT (N'Xác định thời hạn'),
    [Status] nvarchar(50) NOT NULL DEFAULT (N'Còn hiệu lực'),
    CHECK ([BaseSalary]>=(0)),
    CHECK ([EndDate] IS NULL OR [EndDate]>=[StartDate])
);
INSERT dbo.[Contracts]([Contract_ID],[Employee_ID],[StartDate],[EndDate],[BaseSalary],[ContractType],[Status]) SELECT 'HD'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,[StartDate],[EndDate],[BaseSalary],[ContractType],[Status] FROM dbo.[Contracts_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Contracts])<>(SELECT COUNT_BIG(*) FROM dbo.[Contracts_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Contracts.',1;
DECLARE @next_Departments BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Departments]);
DECLARE @sequence_Departments NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Departments_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Departments)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Departments;
EXEC sys.sp_rename N'dbo.Departments',N'Departments_LegacyKeys';
CREATE TABLE dbo.[Departments] (
    [Department_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('PB'+FORMAT(NEXT VALUE FOR dbo.[Departments_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL DEFAULT (N'')
);
INSERT dbo.[Departments]([Department_ID],[Name],[Description]) SELECT 'PB'+FORMAT([Id],'000'),[Name],[Description] FROM dbo.[Departments_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Departments])<>(SELECT COUNT_BIG(*) FROM dbo.[Departments_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Departments.',1;
DECLARE @next_EmployeeRewards BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[EmployeeRewards]);
DECLARE @sequence_EmployeeRewards NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[EmployeeRewards_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_EmployeeRewards)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_EmployeeRewards;
EXEC sys.sp_rename N'dbo.EmployeeRewards',N'EmployeeRewards_LegacyKeys';
CREATE TABLE dbo.[EmployeeRewards] (
    [EmployeeReward_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('KT'+FORMAT(NEXT VALUE FOR dbo.[EmployeeRewards_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [RewardRule_ID] VARCHAR(25) NOT NULL,
    [Project_ID] VARCHAR(25) NULL,
    [RewardDate] date NOT NULL,
    [Reason] nvarchar(500) NOT NULL,
    [RewardAmount] decimal(18,2) NOT NULL,
    [PaymentStatus] nvarchar(50) NOT NULL
);
INSERT dbo.[EmployeeRewards]([EmployeeReward_ID],[Employee_ID],[RewardRule_ID],[Project_ID],[RewardDate],[Reason],[RewardAmount],[PaymentStatus]) SELECT 'KT'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [RewardRuleId] IS NULL THEN NULL ELSE 'QDT'+FORMAT([RewardRuleId],'000') END,CASE WHEN [ProjectId] IS NULL THEN NULL ELSE 'DA'+FORMAT([ProjectId],'000') END,[RewardDate],[Reason],[RewardAmount],[PaymentStatus] FROM dbo.[EmployeeRewards_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[EmployeeRewards])<>(SELECT COUNT_BIG(*) FROM dbo.[EmployeeRewards_LegacyKeys]) THROW 50100,N'Sai số lượng bảng EmployeeRewards.',1;
DECLARE @next_Employees BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Employees]);
DECLARE @sequence_Employees NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Employees_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Employees)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Employees;
EXEC sys.sp_rename N'dbo.Employees',N'Employees_LegacyKeys';
CREATE TABLE dbo.[Employees] (
    [Employee_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('NV'+FORMAT(NEXT VALUE FOR dbo.[Employees_KeySequence],'000')),
    [FullName] nvarchar(150) NOT NULL,
    [Email] nvarchar(254) NULL,
    [Department_ID] VARCHAR(25) NULL,
    [Position_ID] VARCHAR(25) NULL,
    [HireDate] date NOT NULL,
    [IsActive] bit NOT NULL DEFAULT ((1)),
    [LastName] nvarchar(100) NOT NULL DEFAULT (N''),
    [FirstName] nvarchar(50) NOT NULL DEFAULT (N''),
    [DateOfBirth] date NOT NULL DEFAULT ('2000-01-01'),
    [Gender] nvarchar(20) NOT NULL DEFAULT (N'Nam'),
    [PhoneNumber] varchar(20) NOT NULL DEFAULT (''),
    [Status] nvarchar(50) NOT NULL DEFAULT (N'Đang làm việc'),
    [CurrentBaseSalary] decimal(18,2) NOT NULL DEFAULT ((0)),
    [Degree] nvarchar(100) NULL,
    [CreatedAt] datetime2(0) NOT NULL DEFAULT (sysutcdatetime()),
    CHECK ([CurrentBaseSalary]>=(0))
);
INSERT dbo.[Employees]([Employee_ID],[FullName],[Email],[Department_ID],[Position_ID],[HireDate],[IsActive],[LastName],[FirstName],[DateOfBirth],[Gender],[PhoneNumber],[Status],[CurrentBaseSalary],[Degree],[CreatedAt]) SELECT 'NV'+FORMAT([Id],'000'),[FullName],[Email],CASE WHEN [DepartmentId] IS NULL THEN NULL ELSE 'PB'+FORMAT([DepartmentId],'000') END,CASE WHEN [PositionId] IS NULL THEN NULL ELSE 'CV'+FORMAT([PositionId],'000') END,[HireDate],[IsActive],[LastName],[FirstName],[DateOfBirth],[Gender],[PhoneNumber],[Status],[CurrentBaseSalary],[Degree],[CreatedAt] FROM dbo.[Employees_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Employees])<>(SELECT COUNT_BIG(*) FROM dbo.[Employees_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Employees.',1;
DECLARE @next_EmployeeSeniorityAllowances BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[EmployeeSeniorityAllowances]);
DECLARE @sequence_EmployeeSeniorityAllowances NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[EmployeeSeniorityAllowances_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_EmployeeSeniorityAllowances)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_EmployeeSeniorityAllowances;
EXEC sys.sp_rename N'dbo.EmployeeSeniorityAllowances',N'EmployeeSeniorityAllowances_LegacyKeys';
CREATE TABLE dbo.[EmployeeSeniorityAllowances] (
    [EmployeeAllowance_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('PCNV'+FORMAT(NEXT VALUE FOR dbo.[EmployeeSeniorityAllowances_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [AllowanceRule_ID] VARCHAR(25) NOT NULL,
    [Project_ID] VARCHAR(25) NULL,
    [AllowanceAmount] decimal(18,2) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [Reason] nvarchar(500) NOT NULL,
    [PaymentStatus] nvarchar(50) NOT NULL
);
INSERT dbo.[EmployeeSeniorityAllowances]([EmployeeAllowance_ID],[Employee_ID],[AllowanceRule_ID],[Project_ID],[AllowanceAmount],[StartDate],[EndDate],[Reason],[PaymentStatus]) SELECT 'PCNV'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [AllowanceRuleId] IS NULL THEN NULL ELSE 'QDPC'+FORMAT([AllowanceRuleId],'000') END,CASE WHEN [ProjectId] IS NULL THEN NULL ELSE 'DA'+FORMAT([ProjectId],'000') END,[AllowanceAmount],[StartDate],[EndDate],[Reason],[PaymentStatus] FROM dbo.[EmployeeSeniorityAllowances_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[EmployeeSeniorityAllowances])<>(SELECT COUNT_BIG(*) FROM dbo.[EmployeeSeniorityAllowances_LegacyKeys]) THROW 50100,N'Sai số lượng bảng EmployeeSeniorityAllowances.',1;
DECLARE @next_MonthlyAttendance BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[MonthlyAttendance]);
DECLARE @sequence_MonthlyAttendance NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[MonthlyAttendance_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_MonthlyAttendance)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_MonthlyAttendance;
EXEC sys.sp_rename N'dbo.MonthlyAttendance',N'MonthlyAttendance_LegacyKeys';
CREATE TABLE dbo.[MonthlyAttendance] (
    [MonthlyAttendance_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('CCT'+FORMAT(NEXT VALUE FOR dbo.[MonthlyAttendance_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [Month] int NOT NULL,
    [Year] int NOT NULL,
    [StandardWorkDays] decimal(5,2) NOT NULL,
    [ActualWorkDays] decimal(5,2) NOT NULL,
    [PaidLeaveDays] decimal(5,2) NOT NULL,
    [UnpaidLeaveDays] decimal(5,2) NOT NULL,
    [ApprovedLeaveDays] decimal(5,2) NOT NULL,
    [UnapprovedLeaveDays] decimal(5,2) NOT NULL,
    [OvertimeHours] decimal(7,2) NOT NULL,
    [PayrollWorkDays] decimal(5,2) NOT NULL,
    UNIQUE ([Employee_ID],[Month],[Year]),
    CHECK ([Month]>=(1) AND [Month]<=(12))
);
INSERT dbo.[MonthlyAttendance]([MonthlyAttendance_ID],[Employee_ID],[Month],[Year],[StandardWorkDays],[ActualWorkDays],[PaidLeaveDays],[UnpaidLeaveDays],[ApprovedLeaveDays],[UnapprovedLeaveDays],[OvertimeHours],[PayrollWorkDays]) SELECT 'CCT'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,[Month],[Year],[StandardWorkDays],[ActualWorkDays],[PaidLeaveDays],[UnpaidLeaveDays],[ApprovedLeaveDays],[UnapprovedLeaveDays],[OvertimeHours],[PayrollWorkDays] FROM dbo.[MonthlyAttendance_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[MonthlyAttendance])<>(SELECT COUNT_BIG(*) FROM dbo.[MonthlyAttendance_LegacyKeys]) THROW 50100,N'Sai số lượng bảng MonthlyAttendance.',1;
DECLARE @next_Payroll BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Payroll]);
DECLARE @sequence_Payroll NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Payroll_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Payroll)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Payroll;
EXEC sys.sp_rename N'dbo.Payroll',N'Payroll_LegacyKeys';
CREATE TABLE dbo.[Payroll] (
    [Payroll_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('BL'+FORMAT(NEXT VALUE FOR dbo.[Payroll_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [EmployeeAllowance_ID] VARCHAR(25) NULL,
    [MonthlyAttendance_ID] VARCHAR(25) NOT NULL,
    [SalaryMonth] int NOT NULL,
    [SalaryYear] int NOT NULL,
    [SalaryQuarter] int NOT NULL,
    [WorkDays] decimal(5,2) NOT NULL,
    [HolidayBonus] decimal(18,2) NOT NULL,
    [ProjectBonus] decimal(18,2) NOT NULL,
    [PositionAllowance] decimal(18,2) NOT NULL,
    [SeniorityAllowance] decimal(18,2) NOT NULL,
    [ProjectAllowance] decimal(18,2) NOT NULL,
    [Penalty] decimal(18,2) NOT NULL,
    [BaseSalary] decimal(18,2) NOT NULL,
    [NetSalary] decimal(18,2) NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    UNIQUE ([Employee_ID],[SalaryMonth],[SalaryYear]),
    UNIQUE ([MonthlyAttendance_ID]),
    CHECK ([SalaryMonth]>=(1) AND [SalaryMonth]<=(12)),
    CHECK ([SalaryQuarter]>=(1) AND [SalaryQuarter]<=(4))
);
INSERT dbo.[Payroll]([Payroll_ID],[Employee_ID],[EmployeeAllowance_ID],[MonthlyAttendance_ID],[SalaryMonth],[SalaryYear],[SalaryQuarter],[WorkDays],[HolidayBonus],[ProjectBonus],[PositionAllowance],[SeniorityAllowance],[ProjectAllowance],[Penalty],[BaseSalary],[NetSalary],[Status]) SELECT 'BL'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [AllowanceId] IS NULL THEN NULL ELSE 'PCNV'+FORMAT([AllowanceId],'000') END,CASE WHEN [MonthlyAttendanceId] IS NULL THEN NULL ELSE 'CCT'+FORMAT([MonthlyAttendanceId],'000') END,[SalaryMonth],[SalaryYear],[SalaryQuarter],[WorkDays],[HolidayBonus],[ProjectBonus],[PositionAllowance],[SeniorityAllowance],[ProjectAllowance],[Penalty],[BaseSalary],[NetSalary],[Status] FROM dbo.[Payroll_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Payroll])<>(SELECT COUNT_BIG(*) FROM dbo.[Payroll_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Payroll.',1;
DECLARE @next_Positions BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Positions]);
DECLARE @sequence_Positions NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Positions_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Positions)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Positions;
EXEC sys.sp_rename N'dbo.Positions',N'Positions_LegacyKeys';
CREATE TABLE dbo.[Positions] (
    [Position_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('CV'+FORMAT(NEXT VALUE FOR dbo.[Positions_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL DEFAULT (N''),
    [AllowanceAmount] decimal(18,2) NOT NULL DEFAULT ((0)),
    CHECK ([AllowanceAmount]>=(0))
);
INSERT dbo.[Positions]([Position_ID],[Name],[Description],[AllowanceAmount]) SELECT 'CV'+FORMAT([Id],'000'),[Name],[Description],[AllowanceAmount] FROM dbo.[Positions_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Positions])<>(SELECT COUNT_BIG(*) FROM dbo.[Positions_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Positions.',1;
DECLARE @next_ProjectDetails BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[ProjectDetails]);
DECLARE @sequence_ProjectDetails NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[ProjectDetails_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_ProjectDetails)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_ProjectDetails;
EXEC sys.sp_rename N'dbo.ProjectDetails',N'ProjectDetails_LegacyKeys';
CREATE TABLE dbo.[ProjectDetails] (
    [ProjectDetail_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('CTDA'+FORMAT(NEXT VALUE FOR dbo.[ProjectDetails_KeySequence],'000')),
    [Project_ID] VARCHAR(25) NOT NULL,
    [CompletionPercentage] decimal(5,2) NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [Allowance] decimal(18,2) NOT NULL,
    [Bonus] decimal(18,2) NOT NULL,
    CHECK ([CompletionPercentage]>=(0) AND [CompletionPercentage]<=(100)),
    CHECK (len(ltrim(rtrim([Status])))>(0)),
    CHECK ([Allowance]>=(0)),
    CHECK ([Bonus]>=(0))
);
INSERT dbo.[ProjectDetails]([ProjectDetail_ID],[Project_ID],[CompletionPercentage],[Status],[Allowance],[Bonus]) SELECT 'CTDA'+FORMAT([Id],'000'),CASE WHEN [ProjectId] IS NULL THEN NULL ELSE 'DA'+FORMAT([ProjectId],'000') END,[CompletionPercentage],[Status],[Allowance],[Bonus] FROM dbo.[ProjectDetails_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[ProjectDetails])<>(SELECT COUNT_BIG(*) FROM dbo.[ProjectDetails_LegacyKeys]) THROW 50100,N'Sai số lượng bảng ProjectDetails.',1;
DECLARE @next_Projects BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[Projects]);
DECLARE @sequence_Projects NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Projects_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Projects)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Projects;
EXEC sys.sp_rename N'dbo.Projects',N'Projects_LegacyKeys';
CREATE TABLE dbo.[Projects] (
    [Project_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('DA'+FORMAT(NEXT VALUE FOR dbo.[Projects_KeySequence],'000')),
    [Name] nvarchar(200) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [Deadline] date NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [Budget] decimal(18,2) NOT NULL,
    [Department_ID] VARCHAR(25) NOT NULL,
    [Manager_ID] VARCHAR(25) NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    CHECK (len(ltrim(rtrim([Name])))>(0)),
    CHECK ([Budget]>=(0)),
    CHECK (len(ltrim(rtrim([Status])))>(0)),
    CHECK ([Deadline]>=[StartDate]),
    CHECK ([EndDate] IS NULL OR [EndDate]>=[StartDate])
);
INSERT dbo.[Projects]([Project_ID],[Name],[StartDate],[EndDate],[Deadline],[Description],[Budget],[Department_ID],[Manager_ID],[Status]) SELECT 'DA'+FORMAT([Id],'000'),[Name],[StartDate],[EndDate],[Deadline],[Description],[Budget],CASE WHEN [DepartmentId] IS NULL THEN NULL ELSE 'PB'+FORMAT([DepartmentId],'000') END,CASE WHEN [ManagerId] IS NULL THEN NULL ELSE 'NV'+FORMAT([ManagerId],'000') END,[Status] FROM dbo.[Projects_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[Projects])<>(SELECT COUNT_BIG(*) FROM dbo.[Projects_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Projects.',1;
DECLARE @next_ProjectTasks BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[ProjectTasks]);
DECLARE @sequence_ProjectTasks NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[ProjectTasks_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_ProjectTasks)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_ProjectTasks;
EXEC sys.sp_rename N'dbo.ProjectTasks',N'ProjectTasks_LegacyKeys';
CREATE TABLE dbo.[ProjectTasks] (
    [Task_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('CVIEC'+FORMAT(NEXT VALUE FOR dbo.[ProjectTasks_KeySequence],'000')),
    [ProjectDetail_ID] VARCHAR(25) NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [Type] nvarchar(100) NOT NULL,
    [Priority] nvarchar(50) NOT NULL,
    [StartDate] date NOT NULL,
    [Deadline] date NOT NULL,
    [CompletedDate] date NULL,
    [EstimatedHours] decimal(10,2) NOT NULL,
    [CompletionPercentage] decimal(5,2) NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [Notes] nvarchar(2000) NOT NULL,
    CHECK (len(ltrim(rtrim([Name])))>(0)),
    CHECK ([EstimatedHours]>=(0)),
    CHECK ([CompletionPercentage]>=(0) AND [CompletionPercentage]<=(100)),
    CHECK (len(ltrim(rtrim([Status])))>(0)),
    CHECK ([Deadline]>=[StartDate]),
    CHECK ([CompletedDate] IS NULL OR [CompletedDate]>=[StartDate])
);
INSERT dbo.[ProjectTasks]([Task_ID],[ProjectDetail_ID],[Name],[Description],[Type],[Priority],[StartDate],[Deadline],[CompletedDate],[EstimatedHours],[CompletionPercentage],[Status],[Notes]) SELECT 'CVIEC'+FORMAT([Id],'000'),CASE WHEN [ProjectDetailId] IS NULL THEN NULL ELSE 'CTDA'+FORMAT([ProjectDetailId],'000') END,[Name],[Description],[Type],[Priority],[StartDate],[Deadline],[CompletedDate],[EstimatedHours],[CompletionPercentage],[Status],[Notes] FROM dbo.[ProjectTasks_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[ProjectTasks])<>(SELECT COUNT_BIG(*) FROM dbo.[ProjectTasks_LegacyKeys]) THROW 50100,N'Sai số lượng bảng ProjectTasks.',1;
DECLARE @next_RewardRules BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[RewardRules]);
DECLARE @sequence_RewardRules NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[RewardRules_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_RewardRules)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_RewardRules;
EXEC sys.sp_rename N'dbo.RewardRules',N'RewardRules_LegacyKeys';
CREATE TABLE dbo.[RewardRules] (
    [RewardRule_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('QDT'+FORMAT(NEXT VALUE FOR dbo.[RewardRules_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [MinimumWorkDays] decimal(5,2) NOT NULL,
    [RewardConditions] nvarchar(500) NOT NULL,
    [RewardAmount] decimal(18,2) NOT NULL,
    [EffectiveDate] date NOT NULL
);
INSERT dbo.[RewardRules]([RewardRule_ID],[Name],[Description],[MinimumWorkDays],[RewardConditions],[RewardAmount],[EffectiveDate]) SELECT 'QDT'+FORMAT([Id],'000'),[Name],[Description],[MinimumWorkDays],[RewardConditions],[RewardAmount],[EffectiveDate] FROM dbo.[RewardRules_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[RewardRules])<>(SELECT COUNT_BIG(*) FROM dbo.[RewardRules_LegacyKeys]) THROW 50100,N'Sai số lượng bảng RewardRules.',1;
DECLARE @next_SeniorityAllowanceRules BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[SeniorityAllowanceRules]);
DECLARE @sequence_SeniorityAllowanceRules NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[SeniorityAllowanceRules_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_SeniorityAllowanceRules)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_SeniorityAllowanceRules;
EXEC sys.sp_rename N'dbo.SeniorityAllowanceRules',N'SeniorityAllowanceRules_LegacyKeys';
CREATE TABLE dbo.[SeniorityAllowanceRules] (
    [AllowanceRule_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('QDPC'+FORMAT(NEXT VALUE FOR dbo.[SeniorityAllowanceRules_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [MinimumWorkDays] decimal(5,2) NOT NULL,
    [EligibilityConditions] nvarchar(500) NOT NULL,
    [AllowanceAmount] decimal(18,2) NOT NULL
);
INSERT dbo.[SeniorityAllowanceRules]([AllowanceRule_ID],[Name],[Description],[MinimumWorkDays],[EligibilityConditions],[AllowanceAmount]) SELECT 'QDPC'+FORMAT([Id],'000'),[Name],[Description],[MinimumWorkDays],[EligibilityConditions],[AllowanceAmount] FROM dbo.[SeniorityAllowanceRules_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[SeniorityAllowanceRules])<>(SELECT COUNT_BIG(*) FROM dbo.[SeniorityAllowanceRules_LegacyKeys]) THROW 50100,N'Sai số lượng bảng SeniorityAllowanceRules.',1;
EXEC sys.sp_rename N'dbo.SystemParameters',N'SystemParameters_LegacyKeys';
CREATE TABLE dbo.[SystemParameters] (
    [Parameter_ID] VARCHAR(50) NOT NULL PRIMARY KEY,
    [Name] nvarchar(150) NOT NULL,
    [Value] nvarchar(200) NOT NULL,
    [ValueType] varchar(20) NOT NULL DEFAULT ('DECIMAL'),
    [MinValue] decimal(18,2) NULL,
    [MaxValue] decimal(18,2) NULL,
    [Description] nvarchar(500) NOT NULL DEFAULT (N''),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT (sysutcdatetime())
);
INSERT dbo.[SystemParameters]([Parameter_ID],[Name],[Value],[ValueType],[MinValue],[MaxValue],[Description],[UpdatedAt]) SELECT [Code],[Name],[Value],[ValueType],[MinValue],[MaxValue],[Description],[UpdatedAt] FROM dbo.[SystemParameters_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[SystemParameters])<>(SELECT COUNT_BIG(*) FROM dbo.[SystemParameters_LegacyKeys]) THROW 50100,N'Sai số lượng bảng SystemParameters.',1;
ALTER TABLE dbo.[Assignments] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
ALTER TABLE dbo.[Assignments] WITH CHECK ADD FOREIGN KEY ([Task_ID]) REFERENCES dbo.[ProjectTasks]([Task_ID]);
CREATE INDEX [IX_Key_Assignments_1] ON dbo.[Assignments] ([Task_ID]);
CREATE INDEX [IX_Key_Assignments_2] ON dbo.[Assignments] ([Employee_ID]);
ALTER TABLE dbo.[Attendance] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
ALTER TABLE dbo.[Attendance] WITH CHECK ADD FOREIGN KEY ([AttendanceStatus_ID]) REFERENCES dbo.[AttendanceStatuses]([AttendanceStatus_ID]);
ALTER TABLE dbo.[Contracts] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
ALTER TABLE dbo.[EmployeeRewards] WITH CHECK ADD FOREIGN KEY ([RewardRule_ID]) REFERENCES dbo.[RewardRules]([RewardRule_ID]);
ALTER TABLE dbo.[EmployeeRewards] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
ALTER TABLE dbo.[EmployeeRewards] WITH CHECK ADD FOREIGN KEY ([Project_ID]) REFERENCES dbo.[Projects]([Project_ID]);
ALTER TABLE dbo.[Employees] WITH CHECK ADD FOREIGN KEY ([Department_ID]) REFERENCES dbo.[Departments]([Department_ID]);
ALTER TABLE dbo.[Employees] WITH CHECK ADD FOREIGN KEY ([Position_ID]) REFERENCES dbo.[Positions]([Position_ID]);
ALTER TABLE dbo.[EmployeeSeniorityAllowances] WITH CHECK ADD FOREIGN KEY ([AllowanceRule_ID]) REFERENCES dbo.[SeniorityAllowanceRules]([AllowanceRule_ID]);
ALTER TABLE dbo.[EmployeeSeniorityAllowances] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
ALTER TABLE dbo.[EmployeeSeniorityAllowances] WITH CHECK ADD FOREIGN KEY ([Project_ID]) REFERENCES dbo.[Projects]([Project_ID]);
ALTER TABLE dbo.[MonthlyAttendance] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
ALTER TABLE dbo.[Payroll] WITH CHECK ADD FOREIGN KEY ([MonthlyAttendance_ID]) REFERENCES dbo.[MonthlyAttendance]([MonthlyAttendance_ID]);
ALTER TABLE dbo.[Payroll] WITH CHECK ADD FOREIGN KEY ([EmployeeAllowance_ID]) REFERENCES dbo.[EmployeeSeniorityAllowances]([EmployeeAllowance_ID]);
ALTER TABLE dbo.[Payroll] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
ALTER TABLE dbo.[ProjectDetails] WITH CHECK ADD FOREIGN KEY ([Project_ID]) REFERENCES dbo.[Projects]([Project_ID]);
CREATE INDEX [IX_Key_ProjectDetails_1] ON dbo.[ProjectDetails] ([Project_ID]);
ALTER TABLE dbo.[Projects] WITH CHECK ADD FOREIGN KEY ([Department_ID]) REFERENCES dbo.[Departments]([Department_ID]);
ALTER TABLE dbo.[Projects] WITH CHECK ADD FOREIGN KEY ([Manager_ID]) REFERENCES dbo.[Employees]([Employee_ID]);
CREATE INDEX [IX_Key_Projects_1] ON dbo.[Projects] ([Department_ID]);
CREATE INDEX [IX_Key_Projects_2] ON dbo.[Projects] ([Manager_ID]);
ALTER TABLE dbo.[ProjectTasks] WITH CHECK ADD FOREIGN KEY ([ProjectDetail_ID]) REFERENCES dbo.[ProjectDetails]([ProjectDetail_ID]);
CREATE INDEX [IX_Key_ProjectTasks_1] ON dbo.[ProjectTasks] ([ProjectDetail_ID]);
DROP TABLE dbo.[Assignments_LegacyKeys];
DROP TABLE dbo.[Attendance_LegacyKeys];
DROP TABLE dbo.[AttendanceStatuses_LegacyKeys];
DROP TABLE dbo.[Contracts_LegacyKeys];
DROP TABLE dbo.[Departments_LegacyKeys];
DROP TABLE dbo.[EmployeeRewards_LegacyKeys];
DROP TABLE dbo.[Employees_LegacyKeys];
DROP TABLE dbo.[EmployeeSeniorityAllowances_LegacyKeys];
DROP TABLE dbo.[MonthlyAttendance_LegacyKeys];
DROP TABLE dbo.[Payroll_LegacyKeys];
DROP TABLE dbo.[Positions_LegacyKeys];
DROP TABLE dbo.[ProjectDetails_LegacyKeys];
DROP TABLE dbo.[Projects_LegacyKeys];
DROP TABLE dbo.[ProjectTasks_LegacyKeys];
DROP TABLE dbo.[RewardRules_LegacyKeys];
DROP TABLE dbo.[SeniorityAllowanceRules_LegacyKeys];
DROP TABLE dbo.[SystemParameters_LegacyKeys];
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
THROW;
END CATCH;
GO
