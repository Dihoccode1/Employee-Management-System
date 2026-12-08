-- Theo xác nhận: các bản nghỉ không lương 00:00–00:00 hiện có là nghỉ nửa ngày.
-- Ghi nhận ca sáng 08:00–12:00, giữ nguyên trạng thái, mã nhân viên và ngày chấm công.
-- Không sửa giờ Đi làm, các loại nghỉ khác, công tháng nhập tay hoặc bảng lương đã lưu.
USE HumanResourceManagement;
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    UPDATE a SET CheckIn = '08:00:00', CheckOut = '12:00:00'
    FROM dbo.ChamCongNgay a
    JOIN dbo.TrangThaiChamCong s ON s.AttendanceStatus_ID = a.AttendanceStatus_ID
    WHERE s.AttendanceStatus = N'Nghỉ không lương'
      AND a.AttendanceStatus = N'Nghỉ không lương'
      AND a.CheckIn = '00:00:00' AND a.CheckOut = '00:00:00';
    DECLARE @updated int = @@ROWCOUNT;
    COMMIT TRANSACTION;
    SELECT @updated AS UpdatedHalfDays;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
