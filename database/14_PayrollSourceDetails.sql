-- Chạy sau script 09. Bổ sung lý do và bản chụp nguồn của bảng lương.
-- Không suy đoán lý do phạt hay sửa số tiền của các bản ghi cũ.
USE HumanResourceManagement;
GO
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF COL_LENGTH(N'dbo.BangLuong', N'PenaltyReason') IS NULL
        ALTER TABLE dbo.BangLuong ADD PenaltyReason nvarchar(500) NULL;
    IF COL_LENGTH(N'dbo.BangLuong', N'PositionAllowanceReason') IS NULL
        ALTER TABLE dbo.BangLuong ADD PositionAllowanceReason nvarchar(500) NULL;
    IF COL_LENGTH(N'dbo.BangLuong', N'SourceDetailsJson') IS NULL
        ALTER TABLE dbo.BangLuong ADD SourceDetailsJson nvarchar(max) NULL;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
