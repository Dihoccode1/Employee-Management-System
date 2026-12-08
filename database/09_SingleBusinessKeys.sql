USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
-- Mỗi bảng chỉ còn một khóa: Employee_ID=NV001, Contract_ID=HD001...
-- Chạy trên schema cũ sau script 07 (có thể nạp thêm dữ liệu mẫu trước khi chuyển).
-- Database đã có Employee_ID thì script bỏ qua. Giao dịch giữ dữ liệu và liên kết.
IF COL_LENGTH(N'dbo.NhanVien',N'Employee_ID') IS NOT NULL RETURN;
BEGIN TRY
BEGIN TRANSACTION;
DECLARE @drop_foreign_keys NVARCHAR(MAX);
SELECT @drop_foreign_keys=STRING_AGG(CONVERT(NVARCHAR(MAX),N'ALTER TABLE dbo.'+QUOTENAME(OBJECT_NAME(parent_object_id))+N' DROP CONSTRAINT '+QUOTENAME(name)+N';'),CHAR(10)) FROM sys.foreign_keys WHERE SCHEMA_NAME(schema_id)=N'dbo'
AND OBJECT_NAME(parent_object_id) IN (N'NhanVien',N'PhongBan',N'ChucVu',N'HopDong',N'DuAn',N'ChiTietDuAn',N'CongViec',N'PhanCong',N'TrangThaiChamCong',N'ChamCongNgay',N'ChamCongThang',N'BangLuong',N'QuyDinhPhuCap',N'PhuCapNhanVien',N'QuyDinhKhenThuong',N'KhenThuongNhanVien');
IF @drop_foreign_keys IS NOT NULL EXEC sys.sp_executesql @drop_foreign_keys;
DECLARE @next_Assignments BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[PhanCong]);
DECLARE @sequence_Assignments NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Assignments_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Assignments)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Assignments;
EXEC sys.sp_rename N'dbo.PhanCong',N'PhanCong_LegacyKeys';
CREATE TABLE dbo.[PhanCong] (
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
INSERT dbo.[PhanCong]([Assignment_ID],[Task_ID],[Employee_ID],[AssignedDate],[StartDate],[Deadline],[CompletedDate],[CompletionPercentage],[Status],[Notes],[ContributionScore]) SELECT 'PC'+FORMAT([Id],'000'),CASE WHEN [TaskId] IS NULL THEN NULL ELSE 'CVIEC'+FORMAT([TaskId],'000') END,CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,[AssignedDate],[StartDate],[Deadline],[CompletedDate],[CompletionPercentage],[Status],[Notes],[ContributionScore] FROM dbo.[PhanCong_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[PhanCong])<>(SELECT COUNT_BIG(*) FROM dbo.[PhanCong_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Assignments.',1;
DECLARE @next_Attendance BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[ChamCongNgay]);
DECLARE @sequence_Attendance NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Attendance_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Attendance)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Attendance;
EXEC sys.sp_rename N'dbo.ChamCongNgay',N'ChamCongNgay_LegacyKeys';
CREATE TABLE dbo.[ChamCongNgay] (
    [Attendance_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('CC'+FORMAT(NEXT VALUE FOR dbo.[Attendance_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [AttendanceStatus_ID] VARCHAR(25) NOT NULL,
    [WorkDate] date NOT NULL,
    [CheckIn] time(0) NOT NULL,
    [CheckOut] time(0) NOT NULL,
    [AttendanceStatus] nvarchar(50) NOT NULL,
    UNIQUE ([Employee_ID],[WorkDate])
);
INSERT dbo.[ChamCongNgay]([Attendance_ID],[Employee_ID],[AttendanceStatus_ID],[WorkDate],[CheckIn],[CheckOut],[AttendanceStatus]) SELECT 'CC'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [AttendanceStatusId] IS NULL THEN NULL ELSE 'TTCC'+FORMAT([AttendanceStatusId],'000') END,[WorkDate],[CheckIn],[CheckOut],[AttendanceStatus] FROM dbo.[ChamCongNgay_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[ChamCongNgay])<>(SELECT COUNT_BIG(*) FROM dbo.[ChamCongNgay_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Attendance.',1;
DECLARE @next_AttendanceStatuses BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[TrangThaiChamCong]);
DECLARE @sequence_AttendanceStatuses NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[AttendanceStatuses_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_AttendanceStatuses)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_AttendanceStatuses;
EXEC sys.sp_rename N'dbo.TrangThaiChamCong',N'TrangThaiChamCong_LegacyKeys';
CREATE TABLE dbo.[TrangThaiChamCong] (
    [AttendanceStatus_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('TTCC'+FORMAT(NEXT VALUE FOR dbo.[AttendanceStatuses_KeySequence],'000')),
    [AttendanceStatus] nvarchar(50) NOT NULL,
    [Description] nvarchar(500) NOT NULL
);
INSERT dbo.[TrangThaiChamCong]([AttendanceStatus_ID],[AttendanceStatus],[Description]) SELECT 'TTCC'+FORMAT([Id],'000'),[AttendanceStatus],[Description] FROM dbo.[TrangThaiChamCong_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[TrangThaiChamCong])<>(SELECT COUNT_BIG(*) FROM dbo.[TrangThaiChamCong_LegacyKeys]) THROW 50100,N'Sai số lượng bảng AttendanceStatuses.',1;
DECLARE @next_Contracts BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[HopDong]);
DECLARE @sequence_Contracts NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Contracts_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Contracts)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Contracts;
EXEC sys.sp_rename N'dbo.HopDong',N'HopDong_LegacyKeys';
CREATE TABLE dbo.[HopDong] (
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
INSERT dbo.[HopDong]([Contract_ID],[Employee_ID],[StartDate],[EndDate],[BaseSalary],[ContractType],[Status]) SELECT 'HD'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,[StartDate],[EndDate],[BaseSalary],[ContractType],[Status] FROM dbo.[HopDong_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[HopDong])<>(SELECT COUNT_BIG(*) FROM dbo.[HopDong_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Contracts.',1;
DECLARE @next_Departments BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[PhongBan]);
DECLARE @sequence_Departments NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Departments_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Departments)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Departments;
EXEC sys.sp_rename N'dbo.PhongBan',N'PhongBan_LegacyKeys';
CREATE TABLE dbo.[PhongBan] (
    [Department_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('PB'+FORMAT(NEXT VALUE FOR dbo.[Departments_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL DEFAULT (N'')
);
INSERT dbo.[PhongBan]([Department_ID],[Name],[Description]) SELECT 'PB'+FORMAT([Id],'000'),[Name],[Description] FROM dbo.[PhongBan_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[PhongBan])<>(SELECT COUNT_BIG(*) FROM dbo.[PhongBan_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Departments.',1;
DECLARE @next_EmployeeRewards BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[KhenThuongNhanVien]);
DECLARE @sequence_EmployeeRewards NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[EmployeeRewards_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_EmployeeRewards)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_EmployeeRewards;
EXEC sys.sp_rename N'dbo.KhenThuongNhanVien',N'KhenThuongNhanVien_LegacyKeys';
CREATE TABLE dbo.[KhenThuongNhanVien] (
    [EmployeeReward_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('KT'+FORMAT(NEXT VALUE FOR dbo.[EmployeeRewards_KeySequence],'000')),
    [Employee_ID] VARCHAR(25) NOT NULL,
    [RewardRule_ID] VARCHAR(25) NOT NULL,
    [Project_ID] VARCHAR(25) NULL,
    [RewardDate] date NOT NULL,
    [Reason] nvarchar(500) NOT NULL,
    [RewardAmount] decimal(18,2) NOT NULL,
    [PaymentStatus] nvarchar(50) NOT NULL
);
INSERT dbo.[KhenThuongNhanVien]([EmployeeReward_ID],[Employee_ID],[RewardRule_ID],[Project_ID],[RewardDate],[Reason],[RewardAmount],[PaymentStatus]) SELECT 'KT'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [RewardRuleId] IS NULL THEN NULL ELSE 'QDT'+FORMAT([RewardRuleId],'000') END,CASE WHEN [ProjectId] IS NULL THEN NULL ELSE 'DA'+FORMAT([ProjectId],'000') END,[RewardDate],[Reason],[RewardAmount],[PaymentStatus] FROM dbo.[KhenThuongNhanVien_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[KhenThuongNhanVien])<>(SELECT COUNT_BIG(*) FROM dbo.[KhenThuongNhanVien_LegacyKeys]) THROW 50100,N'Sai số lượng bảng EmployeeRewards.',1;
DECLARE @next_Employees BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[NhanVien]);
DECLARE @sequence_Employees NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Employees_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Employees)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Employees;
EXEC sys.sp_rename N'dbo.NhanVien',N'NhanVien_LegacyKeys';
CREATE TABLE dbo.[NhanVien] (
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
INSERT dbo.[NhanVien]([Employee_ID],[FullName],[Email],[Department_ID],[Position_ID],[HireDate],[IsActive],[LastName],[FirstName],[DateOfBirth],[Gender],[PhoneNumber],[Status],[CurrentBaseSalary],[Degree],[CreatedAt]) SELECT 'NV'+FORMAT([Id],'000'),[FullName],[Email],CASE WHEN [DepartmentId] IS NULL THEN NULL ELSE 'PB'+FORMAT([DepartmentId],'000') END,CASE WHEN [PositionId] IS NULL THEN NULL ELSE 'CV'+FORMAT([PositionId],'000') END,[HireDate],[IsActive],[LastName],[FirstName],[DateOfBirth],[Gender],[PhoneNumber],[Status],[CurrentBaseSalary],[Degree],[CreatedAt] FROM dbo.[NhanVien_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[NhanVien])<>(SELECT COUNT_BIG(*) FROM dbo.[NhanVien_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Employees.',1;
DECLARE @next_EmployeeSeniorityAllowances BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[PhuCapNhanVien]);
DECLARE @sequence_EmployeeSeniorityAllowances NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[EmployeeSeniorityAllowances_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_EmployeeSeniorityAllowances)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_EmployeeSeniorityAllowances;
EXEC sys.sp_rename N'dbo.PhuCapNhanVien',N'PhuCapNhanVien_LegacyKeys';
CREATE TABLE dbo.[PhuCapNhanVien] (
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
INSERT dbo.[PhuCapNhanVien]([EmployeeAllowance_ID],[Employee_ID],[AllowanceRule_ID],[Project_ID],[AllowanceAmount],[StartDate],[EndDate],[Reason],[PaymentStatus]) SELECT 'PCNV'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [AllowanceRuleId] IS NULL THEN NULL ELSE 'QDPC'+FORMAT([AllowanceRuleId],'000') END,CASE WHEN [ProjectId] IS NULL THEN NULL ELSE 'DA'+FORMAT([ProjectId],'000') END,[AllowanceAmount],[StartDate],[EndDate],[Reason],[PaymentStatus] FROM dbo.[PhuCapNhanVien_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[PhuCapNhanVien])<>(SELECT COUNT_BIG(*) FROM dbo.[PhuCapNhanVien_LegacyKeys]) THROW 50100,N'Sai số lượng bảng EmployeeSeniorityAllowances.',1;
DECLARE @next_MonthlyAttendance BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[ChamCongThang]);
DECLARE @sequence_MonthlyAttendance NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[MonthlyAttendance_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_MonthlyAttendance)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_MonthlyAttendance;
EXEC sys.sp_rename N'dbo.ChamCongThang',N'ChamCongThang_LegacyKeys';
CREATE TABLE dbo.[ChamCongThang] (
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
INSERT dbo.[ChamCongThang]([MonthlyAttendance_ID],[Employee_ID],[Month],[Year],[StandardWorkDays],[ActualWorkDays],[PaidLeaveDays],[UnpaidLeaveDays],[ApprovedLeaveDays],[UnapprovedLeaveDays],[OvertimeHours],[PayrollWorkDays]) SELECT 'CCT'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,[Month],[Year],[StandardWorkDays],[ActualWorkDays],[PaidLeaveDays],[UnpaidLeaveDays],[ApprovedLeaveDays],[UnapprovedLeaveDays],[OvertimeHours],[PayrollWorkDays] FROM dbo.[ChamCongThang_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[ChamCongThang])<>(SELECT COUNT_BIG(*) FROM dbo.[ChamCongThang_LegacyKeys]) THROW 50100,N'Sai số lượng bảng MonthlyAttendance.',1;
DECLARE @next_Payroll BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[BangLuong]);
DECLARE @sequence_Payroll NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Payroll_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Payroll)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Payroll;
EXEC sys.sp_rename N'dbo.BangLuong',N'BangLuong_LegacyKeys';
CREATE TABLE dbo.[BangLuong] (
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
INSERT dbo.[BangLuong]([Payroll_ID],[Employee_ID],[EmployeeAllowance_ID],[MonthlyAttendance_ID],[SalaryMonth],[SalaryYear],[SalaryQuarter],[WorkDays],[HolidayBonus],[ProjectBonus],[PositionAllowance],[SeniorityAllowance],[ProjectAllowance],[Penalty],[BaseSalary],[NetSalary],[Status]) SELECT 'BL'+FORMAT([Id],'000'),CASE WHEN [EmployeeId] IS NULL THEN NULL ELSE 'NV'+FORMAT([EmployeeId],'000') END,CASE WHEN [AllowanceId] IS NULL THEN NULL ELSE 'PCNV'+FORMAT([AllowanceId],'000') END,CASE WHEN [MonthlyAttendanceId] IS NULL THEN NULL ELSE 'CCT'+FORMAT([MonthlyAttendanceId],'000') END,[SalaryMonth],[SalaryYear],[SalaryQuarter],[WorkDays],[HolidayBonus],[ProjectBonus],[PositionAllowance],[SeniorityAllowance],[ProjectAllowance],[Penalty],[BaseSalary],[NetSalary],[Status] FROM dbo.[BangLuong_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[BangLuong])<>(SELECT COUNT_BIG(*) FROM dbo.[BangLuong_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Payroll.',1;
DECLARE @next_Positions BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[ChucVu]);
DECLARE @sequence_Positions NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Positions_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Positions)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Positions;
EXEC sys.sp_rename N'dbo.ChucVu',N'ChucVu_LegacyKeys';
CREATE TABLE dbo.[ChucVu] (
    [Position_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('CV'+FORMAT(NEXT VALUE FOR dbo.[Positions_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL DEFAULT (N''),
    [AllowanceAmount] decimal(18,2) NOT NULL DEFAULT ((0)),
    CHECK ([AllowanceAmount]>=(0))
);
INSERT dbo.[ChucVu]([Position_ID],[Name],[Description],[AllowanceAmount]) SELECT 'CV'+FORMAT([Id],'000'),[Name],[Description],[AllowanceAmount] FROM dbo.[ChucVu_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[ChucVu])<>(SELECT COUNT_BIG(*) FROM dbo.[ChucVu_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Positions.',1;
DECLARE @next_ProjectDetails BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[ChiTietDuAn]);
DECLARE @sequence_ProjectDetails NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[ProjectDetails_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_ProjectDetails)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_ProjectDetails;
EXEC sys.sp_rename N'dbo.ChiTietDuAn',N'ChiTietDuAn_LegacyKeys';
CREATE TABLE dbo.[ChiTietDuAn] (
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
INSERT dbo.[ChiTietDuAn]([ProjectDetail_ID],[Project_ID],[CompletionPercentage],[Status],[Allowance],[Bonus]) SELECT 'CTDA'+FORMAT([Id],'000'),CASE WHEN [ProjectId] IS NULL THEN NULL ELSE 'DA'+FORMAT([ProjectId],'000') END,[CompletionPercentage],[Status],[Allowance],[Bonus] FROM dbo.[ChiTietDuAn_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[ChiTietDuAn])<>(SELECT COUNT_BIG(*) FROM dbo.[ChiTietDuAn_LegacyKeys]) THROW 50100,N'Sai số lượng bảng ProjectDetails.',1;
DECLARE @next_Projects BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[DuAn]);
DECLARE @sequence_Projects NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[Projects_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_Projects)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_Projects;
EXEC sys.sp_rename N'dbo.DuAn',N'DuAn_LegacyKeys';
CREATE TABLE dbo.[DuAn] (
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
INSERT dbo.[DuAn]([Project_ID],[Name],[StartDate],[EndDate],[Deadline],[Description],[Budget],[Department_ID],[Manager_ID],[Status]) SELECT 'DA'+FORMAT([Id],'000'),[Name],[StartDate],[EndDate],[Deadline],[Description],[Budget],CASE WHEN [DepartmentId] IS NULL THEN NULL ELSE 'PB'+FORMAT([DepartmentId],'000') END,CASE WHEN [ManagerId] IS NULL THEN NULL ELSE 'NV'+FORMAT([ManagerId],'000') END,[Status] FROM dbo.[DuAn_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[DuAn])<>(SELECT COUNT_BIG(*) FROM dbo.[DuAn_LegacyKeys]) THROW 50100,N'Sai số lượng bảng Projects.',1;
DECLARE @next_ProjectTasks BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[CongViec]);
DECLARE @sequence_ProjectTasks NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[ProjectTasks_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_ProjectTasks)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_ProjectTasks;
EXEC sys.sp_rename N'dbo.CongViec',N'CongViec_LegacyKeys';
CREATE TABLE dbo.[CongViec] (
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
INSERT dbo.[CongViec]([Task_ID],[ProjectDetail_ID],[Name],[Description],[Type],[Priority],[StartDate],[Deadline],[CompletedDate],[EstimatedHours],[CompletionPercentage],[Status],[Notes]) SELECT 'CVIEC'+FORMAT([Id],'000'),CASE WHEN [ProjectDetailId] IS NULL THEN NULL ELSE 'CTDA'+FORMAT([ProjectDetailId],'000') END,[Name],[Description],[Type],[Priority],[StartDate],[Deadline],[CompletedDate],[EstimatedHours],[CompletionPercentage],[Status],[Notes] FROM dbo.[CongViec_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[CongViec])<>(SELECT COUNT_BIG(*) FROM dbo.[CongViec_LegacyKeys]) THROW 50100,N'Sai số lượng bảng ProjectTasks.',1;
DECLARE @next_RewardRules BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[QuyDinhKhenThuong]);
DECLARE @sequence_RewardRules NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[RewardRules_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_RewardRules)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_RewardRules;
EXEC sys.sp_rename N'dbo.QuyDinhKhenThuong',N'QuyDinhKhenThuong_LegacyKeys';
CREATE TABLE dbo.[QuyDinhKhenThuong] (
    [RewardRule_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('QDT'+FORMAT(NEXT VALUE FOR dbo.[RewardRules_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [MinimumWorkDays] decimal(5,2) NOT NULL,
    [RewardConditions] nvarchar(500) NOT NULL,
    [RewardAmount] decimal(18,2) NOT NULL,
    [EffectiveDate] date NOT NULL
);
INSERT dbo.[QuyDinhKhenThuong]([RewardRule_ID],[Name],[Description],[MinimumWorkDays],[RewardConditions],[RewardAmount],[EffectiveDate]) SELECT 'QDT'+FORMAT([Id],'000'),[Name],[Description],[MinimumWorkDays],[RewardConditions],[RewardAmount],[EffectiveDate] FROM dbo.[QuyDinhKhenThuong_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[QuyDinhKhenThuong])<>(SELECT COUNT_BIG(*) FROM dbo.[QuyDinhKhenThuong_LegacyKeys]) THROW 50100,N'Sai số lượng bảng RewardRules.',1;
DECLARE @next_SeniorityAllowanceRules BIGINT=(SELECT ISNULL(MAX(Id),0)+1 FROM dbo.[QuyDinhPhuCap]);
DECLARE @sequence_SeniorityAllowanceRules NVARCHAR(MAX)=N'CREATE SEQUENCE dbo.[SeniorityAllowanceRules_KeySequence] AS BIGINT START WITH '+CONVERT(NVARCHAR(20),@next_SeniorityAllowanceRules)+N' INCREMENT BY 1;';
EXEC sys.sp_executesql @sequence_SeniorityAllowanceRules;
EXEC sys.sp_rename N'dbo.QuyDinhPhuCap',N'QuyDinhPhuCap_LegacyKeys';
CREATE TABLE dbo.[QuyDinhPhuCap] (
    [AllowanceRule_ID] VARCHAR(25) NOT NULL PRIMARY KEY DEFAULT ('QDPC'+FORMAT(NEXT VALUE FOR dbo.[SeniorityAllowanceRules_KeySequence],'000')),
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [MinimumWorkDays] decimal(5,2) NOT NULL,
    [EligibilityConditions] nvarchar(500) NOT NULL,
    [AllowanceAmount] decimal(18,2) NOT NULL
);
INSERT dbo.[QuyDinhPhuCap]([AllowanceRule_ID],[Name],[Description],[MinimumWorkDays],[EligibilityConditions],[AllowanceAmount]) SELECT 'QDPC'+FORMAT([Id],'000'),[Name],[Description],[MinimumWorkDays],[EligibilityConditions],[AllowanceAmount] FROM dbo.[QuyDinhPhuCap_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[QuyDinhPhuCap])<>(SELECT COUNT_BIG(*) FROM dbo.[QuyDinhPhuCap_LegacyKeys]) THROW 50100,N'Sai số lượng bảng SeniorityAllowanceRules.',1;
EXEC sys.sp_rename N'dbo.ThamSoHeThong',N'ThamSoHeThong_LegacyKeys';
CREATE TABLE dbo.[ThamSoHeThong] (
    [Parameter_ID] VARCHAR(50) NOT NULL PRIMARY KEY,
    [Name] nvarchar(150) NOT NULL,
    [Value] nvarchar(200) NOT NULL,
    [ValueType] varchar(20) NOT NULL DEFAULT ('DECIMAL'),
    [MinValue] decimal(18,2) NULL,
    [MaxValue] decimal(18,2) NULL,
    [Description] nvarchar(500) NOT NULL DEFAULT (N''),
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT (sysutcdatetime())
);
INSERT dbo.[ThamSoHeThong]([Parameter_ID],[Name],[Value],[ValueType],[MinValue],[MaxValue],[Description],[UpdatedAt]) SELECT [Code],[Name],[Value],[ValueType],[MinValue],[MaxValue],[Description],[UpdatedAt] FROM dbo.[ThamSoHeThong_LegacyKeys];
IF (SELECT COUNT_BIG(*) FROM dbo.[ThamSoHeThong])<>(SELECT COUNT_BIG(*) FROM dbo.[ThamSoHeThong_LegacyKeys]) THROW 50100,N'Sai số lượng bảng SystemParameters.',1;
ALTER TABLE dbo.[PhanCong] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
ALTER TABLE dbo.[PhanCong] WITH CHECK ADD FOREIGN KEY ([Task_ID]) REFERENCES dbo.[CongViec]([Task_ID]);
CREATE INDEX [IX_Key_Assignments_1] ON dbo.[PhanCong] ([Task_ID]);
CREATE INDEX [IX_Key_Assignments_2] ON dbo.[PhanCong] ([Employee_ID]);
ALTER TABLE dbo.[ChamCongNgay] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
ALTER TABLE dbo.[ChamCongNgay] WITH CHECK ADD FOREIGN KEY ([AttendanceStatus_ID]) REFERENCES dbo.[TrangThaiChamCong]([AttendanceStatus_ID]);
ALTER TABLE dbo.[HopDong] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
ALTER TABLE dbo.[KhenThuongNhanVien] WITH CHECK ADD FOREIGN KEY ([RewardRule_ID]) REFERENCES dbo.[QuyDinhKhenThuong]([RewardRule_ID]);
ALTER TABLE dbo.[KhenThuongNhanVien] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
ALTER TABLE dbo.[KhenThuongNhanVien] WITH CHECK ADD FOREIGN KEY ([Project_ID]) REFERENCES dbo.[DuAn]([Project_ID]);
ALTER TABLE dbo.[NhanVien] WITH CHECK ADD FOREIGN KEY ([Department_ID]) REFERENCES dbo.[PhongBan]([Department_ID]);
ALTER TABLE dbo.[NhanVien] WITH CHECK ADD FOREIGN KEY ([Position_ID]) REFERENCES dbo.[ChucVu]([Position_ID]);
ALTER TABLE dbo.[PhuCapNhanVien] WITH CHECK ADD FOREIGN KEY ([AllowanceRule_ID]) REFERENCES dbo.[QuyDinhPhuCap]([AllowanceRule_ID]);
ALTER TABLE dbo.[PhuCapNhanVien] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
ALTER TABLE dbo.[PhuCapNhanVien] WITH CHECK ADD FOREIGN KEY ([Project_ID]) REFERENCES dbo.[DuAn]([Project_ID]);
ALTER TABLE dbo.[ChamCongThang] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
ALTER TABLE dbo.[BangLuong] WITH CHECK ADD FOREIGN KEY ([MonthlyAttendance_ID]) REFERENCES dbo.[ChamCongThang]([MonthlyAttendance_ID]);
ALTER TABLE dbo.[BangLuong] WITH CHECK ADD FOREIGN KEY ([EmployeeAllowance_ID]) REFERENCES dbo.[PhuCapNhanVien]([EmployeeAllowance_ID]);
ALTER TABLE dbo.[BangLuong] WITH CHECK ADD FOREIGN KEY ([Employee_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
ALTER TABLE dbo.[ChiTietDuAn] WITH CHECK ADD FOREIGN KEY ([Project_ID]) REFERENCES dbo.[DuAn]([Project_ID]);
CREATE INDEX [IX_Key_ProjectDetails_1] ON dbo.[ChiTietDuAn] ([Project_ID]);
ALTER TABLE dbo.[DuAn] WITH CHECK ADD FOREIGN KEY ([Department_ID]) REFERENCES dbo.[PhongBan]([Department_ID]);
ALTER TABLE dbo.[DuAn] WITH CHECK ADD FOREIGN KEY ([Manager_ID]) REFERENCES dbo.[NhanVien]([Employee_ID]);
CREATE INDEX [IX_Key_Projects_1] ON dbo.[DuAn] ([Department_ID]);
CREATE INDEX [IX_Key_Projects_2] ON dbo.[DuAn] ([Manager_ID]);
ALTER TABLE dbo.[CongViec] WITH CHECK ADD FOREIGN KEY ([ProjectDetail_ID]) REFERENCES dbo.[ChiTietDuAn]([ProjectDetail_ID]);
CREATE INDEX [IX_Key_ProjectTasks_1] ON dbo.[CongViec] ([ProjectDetail_ID]);
DROP TABLE dbo.[PhanCong_LegacyKeys];
DROP TABLE dbo.[ChamCongNgay_LegacyKeys];
DROP TABLE dbo.[TrangThaiChamCong_LegacyKeys];
DROP TABLE dbo.[HopDong_LegacyKeys];
DROP TABLE dbo.[PhongBan_LegacyKeys];
DROP TABLE dbo.[KhenThuongNhanVien_LegacyKeys];
DROP TABLE dbo.[NhanVien_LegacyKeys];
DROP TABLE dbo.[PhuCapNhanVien_LegacyKeys];
DROP TABLE dbo.[ChamCongThang_LegacyKeys];
DROP TABLE dbo.[BangLuong_LegacyKeys];
DROP TABLE dbo.[ChucVu_LegacyKeys];
DROP TABLE dbo.[ChiTietDuAn_LegacyKeys];
DROP TABLE dbo.[DuAn_LegacyKeys];
DROP TABLE dbo.[CongViec_LegacyKeys];
DROP TABLE dbo.[QuyDinhKhenThuong_LegacyKeys];
DROP TABLE dbo.[QuyDinhPhuCap_LegacyKeys];
DROP TABLE dbo.[ThamSoHeThong_LegacyKeys];
COMMIT TRANSACTION;
END TRY
BEGIN CATCH
IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
THROW;
END CATCH;
GO
