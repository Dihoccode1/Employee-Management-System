-- Chỉ đổi tên bảng tại chỗ; giữ nguyên cột, dữ liệu, khóa, index, default và sequence.
-- Database đang có dữ liệu: chỉ chạy script này, không chạy lại schema/seed.
USE HumanResourceManagement;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @names TABLE (OldName sysname NOT NULL, NewName sysname NOT NULL);
INSERT INTO @names (OldName, NewName) VALUES
    (N'Departments', N'PhongBan'),
    (N'Positions', N'ChucVu'),
    (N'Employees', N'NhanVien'),
    (N'Contracts', N'HopDong'),
    (N'SystemParameters', N'ThamSoHeThong'),
    (N'Projects', N'DuAn'),
    (N'ProjectDetails', N'ChiTietDuAn'),
    (N'ProjectTasks', N'CongViec'),
    (N'Assignments', N'PhanCong'),
    (N'AttendanceStatuses', N'TrangThaiChamCong'),
    (N'Attendance', N'ChamCongNgay'),
    (N'MonthlyAttendance', N'ChamCongThang'),
    (N'SeniorityAllowanceRules', N'QuyDinhPhuCap'),
    (N'EmployeeSeniorityAllowances', N'PhuCapNhanVien'),
    (N'RewardRules', N'QuyDinhKhenThuong'),
    (N'EmployeeRewards', N'KhenThuongNhanVien'),
    (N'Payroll', N'BangLuong'),
    (N'PenaltyRules', N'QuyDinhPhat');

BEGIN TRY
    BEGIN TRANSACTION;

    -- Dừng nếu tên đích bị chiếm; không gộp, xóa hay chép dữ liệu giữa hai bảng.
    IF EXISTS (
        SELECT 1 FROM @names
        WHERE (OBJECT_ID(N'dbo.' + QUOTENAME(OldName)) IS NOT NULL
               AND OBJECT_ID(N'dbo.' + QUOTENAME(NewName)) IS NOT NULL)
           OR (OBJECT_ID(N'dbo.' + QUOTENAME(OldName)) IS NOT NULL
               AND OBJECT_ID(N'dbo.' + QUOTENAME(OldName), N'U') IS NULL)
           OR (OBJECT_ID(N'dbo.' + QUOTENAME(NewName)) IS NOT NULL
               AND OBJECT_ID(N'dbo.' + QUOTENAME(NewName), N'U') IS NULL)
    )
        THROW 51200, N'Tên bảng nguồn/đích bị trùng hoặc không phải bảng. Chưa đổi tên bảng nào.', 1;

    DECLARE @old_name sysname, @new_name sysname, @qualified_name nvarchar(517), @object_id int;
    DECLARE table_names CURSOR LOCAL FAST_FORWARD FOR SELECT OldName, NewName FROM @names;
    OPEN table_names;
    FETCH NEXT FROM table_names INTO @old_name, @new_name;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @qualified_name = N'dbo.' + QUOTENAME(@old_name);
        SET @object_id = OBJECT_ID(@qualified_name, N'U');
        -- Bảng đã đổi tên hoặc module chưa được cài đặt thì bỏ qua; chạy lại an toàn.
        IF @object_id IS NOT NULL
        BEGIN
            EXEC sys.sp_rename @objname = @qualified_name, @newname = @new_name, @objtype = N'OBJECT';
            IF ISNULL(OBJECT_ID(N'dbo.' + QUOTENAME(@new_name), N'U'), -1) <> @object_id
                THROW 51201, N'Không xác nhận được bảng sau đổi tên. Hoàn tác toàn bộ giao dịch.', 1;
        END;
        FETCH NEXT FROM table_names INTO @old_name, @new_name;
    END;
    CLOSE table_names;
    DEALLOCATE table_names;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
