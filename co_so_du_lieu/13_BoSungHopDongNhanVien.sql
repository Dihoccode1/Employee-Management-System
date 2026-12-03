-- Chạy sau script 09 trên database đang cần bổ sung hợp đồng.
-- Chỉ tạo cho nhân viên chưa có hợp đồng; chạy lại không sinh trùng.
-- Quy tắc giống bộ dữ liệu mẫu: ngày vào làm, lương hồ sơ, không xác định thời hạn.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @HopDongMoi TABLE (MaHopDong varchar(25), MaNhanVien varchar(25));
BEGIN TRY
    BEGIN TRANSACTION;

    INSERT dbo.Contracts (Employee_ID, StartDate, EndDate, BaseSalary, ContractType, Status)
    OUTPUT INSERTED.Contract_ID, INSERTED.Employee_ID INTO @HopDongMoi
    SELECT e.Employee_ID, e.HireDate, NULL, e.CurrentBaseSalary,
        N'Không xác định thời hạn',
        CASE WHEN e.IsActive=1 THEN N'Còn hiệu lực' ELSE N'Đã chấm dứt' END
    FROM dbo.Employees AS e WITH (UPDLOCK, HOLDLOCK)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Contracts AS c WITH (UPDLOCK, HOLDLOCK)
        WHERE c.Employee_ID=e.Employee_ID
    );

    IF EXISTS (SELECT 1 FROM dbo.Employees AS e
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Contracts AS c WHERE c.Employee_ID=e.Employee_ID))
        THROW 51010, N'Vẫn còn nhân viên chưa có hợp đồng.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT h.MaHopDong, h.MaNhanVien, c.StartDate AS NgayBatDau,
    c.BaseSalary AS LuongCoBan, c.ContractType AS LoaiHopDong, c.Status AS TrangThai
FROM @HopDongMoi AS h JOIN dbo.Contracts AS c ON c.Contract_ID=h.MaHopDong;

SELECT (SELECT COUNT_BIG(*) FROM dbo.Employees) AS NhanVien,
    (SELECT COUNT_BIG(*) FROM dbo.Contracts) AS HopDong,
    (SELECT COUNT_BIG(*) FROM dbo.Employees AS e
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Contracts AS c WHERE c.Employee_ID=e.Employee_ID)) AS NhanVienThieuHopDong;
GO
