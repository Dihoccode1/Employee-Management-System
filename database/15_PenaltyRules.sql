-- Chạy sau script 14. Quy định mẫu phục vụ đồ án, không tự gán vào khoản phạt cũ.
USE HumanResourceManagement;
GO
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.PenaltyRules_KeySequence', N'SO') IS NULL
        EXEC(N'CREATE SEQUENCE dbo.PenaltyRules_KeySequence AS bigint START WITH 1 INCREMENT BY 1;');
    IF OBJECT_ID(N'dbo.QuyDinhPhat', N'U') IS NULL
        CREATE TABLE dbo.QuyDinhPhat (
            PenaltyRule_ID varchar(25) NOT NULL CONSTRAINT PK_PenaltyRules PRIMARY KEY
                DEFAULT ('QDP'+FORMAT(NEXT VALUE FOR dbo.PenaltyRules_KeySequence,'000')),
            Name nvarchar(100) NOT NULL,
            Description nvarchar(500) NOT NULL DEFAULT N'',
            PenaltyAmount decimal(18,2) NOT NULL CONSTRAINT CK_PenaltyRules_Amount CHECK (PenaltyAmount >= 0),
            EffectiveDate date NOT NULL
        );
    IF COL_LENGTH(N'dbo.BangLuong', N'PenaltyRule_ID') IS NULL
        ALTER TABLE dbo.BangLuong ADD PenaltyRule_ID varchar(25) NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Payroll_PenaltyRules' AND parent_object_id=OBJECT_ID(N'dbo.BangLuong'))
        EXEC(N'ALTER TABLE dbo.BangLuong WITH CHECK ADD CONSTRAINT FK_Payroll_PenaltyRules
            FOREIGN KEY (PenaltyRule_ID) REFERENCES dbo.QuyDinhPhat(PenaltyRule_ID);');

    INSERT dbo.QuyDinhPhat (Name,Description,PenaltyAmount,EffectiveDate)
    SELECT s.Name,s.Description,s.Amount,CONVERT(date,'20260101',112)
    FROM (VALUES
        (N'Đi trễ dưới 30 phút',N'Đi trễ dưới 30 phút theo ghi nhận chấm công. Quy định minh họa cho đồ án.',CAST(100000 AS decimal(18,2))),
        (N'Đi trễ từ 30 phút',N'Đi trễ từ 30 phút theo ghi nhận chấm công. Quy định minh họa cho đồ án.',CAST(200000 AS decimal(18,2))),
        (N'Về sớm không có phép',N'Về sớm chưa có xác nhận cho phép. Quy định minh họa cho đồ án.',CAST(150000 AS decimal(18,2))),
        (N'Không tuân thủ nội quy',N'Vi phạm nội quy theo biên bản được ghi nhận. Quy định minh họa cho đồ án.',CAST(300000 AS decimal(18,2)))
    ) s(Name,Description,Amount)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.QuyDinhPhat r WHERE r.Name=s.Name);
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
