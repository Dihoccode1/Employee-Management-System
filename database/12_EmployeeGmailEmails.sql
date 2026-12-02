-- Chạy sau các script nạp dữ liệu để đổi email theo mã nhân viên: NV001 -> nv001@gmail.com.
-- Chỉ cập nhật Email; giữ nguyên mã nhân viên, phòng ban, chức vụ và các khóa liên kết.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF COL_LENGTH(N'dbo.Employees', N'Employee_ID') IS NULL
    THROW 51012, N'Cần schema khóa chuỗi Employee_ID trước khi đổi email.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- So sánh phân biệt hoa/thường để cả email viết hoa cũng về đúng dạng chữ thường.
    UPDATE dbo.Employees
    SET Email = LOWER(Employee_ID) + N'@gmail.com'
    WHERE Email IS NULL
       OR Email COLLATE Latin1_General_100_BIN2
          <> (LOWER(Employee_ID) + N'@gmail.com') COLLATE Latin1_General_100_BIN2;

    DECLARE @updated_count int = @@ROWCOUNT;
    COMMIT TRANSACTION;

    SELECT @updated_count AS UpdatedEmployees,
           COUNT(*) AS TotalEmployees
    FROM dbo.Employees;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
