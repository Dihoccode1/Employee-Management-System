USE HumanResourceManagement;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH(N'dbo.QuyDinhPhuCap',N'MinimumTenureMonths') IS NULL
    ALTER TABLE dbo.QuyDinhPhuCap ADD MinimumTenureMonths int NULL CHECK(MinimumTenureMonths>=0);
IF COL_LENGTH(N'dbo.QuyDinhPhuCap',N'IsProjectAllowance') IS NULL
    ALTER TABLE dbo.QuyDinhPhuCap ADD IsProjectAllowance bit NOT NULL DEFAULT(0);
IF COL_LENGTH(N'dbo.QuyDinhKhenThuong',N'RewardKind') IS NULL
    ALTER TABLE dbo.QuyDinhKhenThuong ADD RewardKind varchar(20) NOT NULL DEFAULT('MANUAL')
        CHECK(RewardKind IN('MANUAL','HOLIDAY','ATTENDANCE','PROJECT'));
IF COL_LENGTH(N'dbo.QuyDinhKhenThuong',N'RewardMonth') IS NULL
    ALTER TABLE dbo.QuyDinhKhenThuong ADD RewardMonth tinyint NULL CHECK(RewardMonth BETWEEN 1 AND 12);
IF COL_LENGTH(N'dbo.QuyDinhKhenThuong',N'RewardDay') IS NULL
    ALTER TABLE dbo.QuyDinhKhenThuong ADD RewardDay tinyint NULL CHECK(RewardDay BETWEEN 1 AND 31);
IF COL_LENGTH(N'dbo.QuyDinhKhenThuong',N'RepeatAnnually') IS NULL
    ALTER TABLE dbo.QuyDinhKhenThuong ADD RepeatAnnually bit NOT NULL DEFAULT(0);
IF OBJECT_ID(N'dbo.ThanhVienDuAn',N'U') IS NULL
    CREATE TABLE dbo.ThanhVienDuAn(
        Employee_ID varchar(25) NOT NULL REFERENCES dbo.NhanVien(Employee_ID),
        Project_ID varchar(25) NOT NULL REFERENCES dbo.DuAn(Project_ID),
        JoinedDate date NOT NULL,
        PRIMARY KEY(Employee_ID,Project_ID)
    );
COMMIT TRANSACTION;
GO
-- Gán điều kiện có cấu trúc cho các quy định mẫu hiện có; giữ nguyên mức tiền và nội dung.
UPDATE dbo.QuyDinhPhuCap SET MinimumTenureMonths=CASE AllowanceRule_ID WHEN 'QDPC001' THEN 12 WHEN 'QDPC002' THEN 36 ELSE 60 END
WHERE MinimumTenureMonths IS NULL AND
    ((AllowanceRule_ID='QDPC001' AND Name=N'Thâm niên từ 1 năm') OR
     (AllowanceRule_ID='QDPC002' AND Name=N'Thâm niên từ 3 năm') OR
     (AllowanceRule_ID='QDPC003' AND Name=N'Thâm niên từ 5 năm'));
UPDATE dbo.QuyDinhPhuCap SET IsProjectAllowance=1 WHERE AllowanceRule_ID='QDPC004' AND Name=N'Tham gia dự án';
UPDATE dbo.QuyDinhPhuCap SET EligibilityConditions=N'Tham gia dự án và đủ ngày công theo quy định.'
WHERE AllowanceRule_ID='QDPC004' AND Name=N'Tham gia dự án' AND EligibilityConditions=N'Có phân công hợp lệ trong dự án.';
UPDATE dbo.QuyDinhKhenThuong SET RewardKind='HOLIDAY',RewardMonth=9,RewardDay=2,RepeatAnnually=1
WHERE RewardRule_ID='QDT001' AND Name=N'Thưởng Quốc khánh' AND RewardKind='MANUAL';
UPDATE dbo.QuyDinhKhenThuong SET RewardKind='PROJECT' WHERE RewardRule_ID='QDT002' AND Name=N'Thưởng hoàn thành dự án' AND RewardKind='MANUAL';
UPDATE dbo.QuyDinhKhenThuong SET RewardKind='ATTENDANCE' WHERE RewardRule_ID='QDT003' AND Name=N'Thưởng chuyên cần' AND RewardKind='MANUAL';
GO
