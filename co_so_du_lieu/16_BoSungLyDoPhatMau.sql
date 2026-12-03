-- Chạy sau script 15, sau khi đã nạp bộ dữ liệu minh họa 10/11.
-- Bộ mẫu tính phạt nghỉ không phép = số ngày * 100.000đ.
-- Chỉ bổ sung khi khớp nhân viên/kỳ/công tháng/công ngày và còn trống lý do/quy định.
-- BL004 là trường hợp minh họa nhập tay được bổ sung theo yêu cầu; không suy ra từ chấm công.
USE HumanResourceManagement;
GO
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF NOT EXISTS (SELECT 1 FROM dbo.PenaltyRules WHERE Name=N'Nghỉ không phép')
        INSERT dbo.PenaltyRules (Name,Description,PenaltyAmount,EffectiveDate)
        VALUES (N'Nghỉ không phép',N'Mức minh họa 100.000đ/ngày nghỉ không phép; đối chiếu chấm công ngày và công tháng.',100000,'20260101');

    DECLARE @ma_nghi varchar(25) = (SELECT TOP (1) PenaltyRule_ID FROM dbo.PenaltyRules
        WHERE Name=N'Nghỉ không phép' AND PenaltyAmount=100000 ORDER BY PenaltyRule_ID);
    UPDATE p
    SET PenaltyRule_ID=@ma_nghi,
        PenaltyReason=CONCAT(N'Nghỉ không phép ',a.SoNgay,N' ngày: ',a.CacNgay,
            N'. Phạt 100.000đ/ngày (dữ liệu mẫu).')
    FROM dbo.Payroll p
    JOIN dbo.MonthlyAttendance m ON m.MonthlyAttendance_ID=p.MonthlyAttendance_ID
        AND m.Employee_ID=p.Employee_ID AND m.[Month]=p.SalaryMonth AND m.[Year]=p.SalaryYear
    CROSS APPLY (
        SELECT COUNT(*) AS SoNgay,
            STRING_AGG(CONVERT(nvarchar(max),CONVERT(nvarchar(10),cc.WorkDate,103)),N', ')
                WITHIN GROUP (ORDER BY cc.WorkDate) AS CacNgay
        FROM dbo.Attendance cc
        JOIN dbo.AttendanceStatuses s ON s.AttendanceStatus_ID=cc.AttendanceStatus_ID
        WHERE cc.Employee_ID=p.Employee_ID AND cc.WorkDate>=DATEFROMPARTS(p.SalaryYear,p.SalaryMonth,1)
            AND cc.WorkDate<=EOMONTH(DATEFROMPARTS(p.SalaryYear,p.SalaryMonth,1))
            AND cc.AttendanceStatus=N'Nghỉ không phép' AND s.AttendanceStatus=N'Nghỉ không phép'
    ) a
    JOIN dbo.PenaltyRules r ON r.PenaltyRule_ID=@ma_nghi
        AND r.EffectiveDate<=EOMONTH(DATEFROMPARTS(p.SalaryYear,p.SalaryMonth,1))
    WHERE p.SalaryYear=2026 AND p.SalaryMonth BETWEEN 9 AND 11
        AND p.Penalty>0 AND p.Penalty=m.UnapprovedLeaveDays*100000
        AND m.UnapprovedLeaveDays=a.SoNgay AND a.SoNgay>0
        AND NULLIF(LTRIM(RTRIM(p.PenaltyReason)),N'') IS NULL
        AND p.PenaltyRule_ID IS NULL AND p.SourceDetailsJson IS NULL;
    DECLARE @so_nghi int=@@ROWCOUNT;

    -- Trường hợp mẫu còn lại không có ngày nghỉ/đi trễ làm căn cứ.
    -- Giữ mức đã nhập 100.000đ và ghi rõ tình huống minh họa được bổ sung.
    DECLARE @ma_noi_quy varchar(25) = (SELECT TOP (1) PenaltyRule_ID FROM dbo.PenaltyRules
        WHERE Name=N'Không tuân thủ nội quy' ORDER BY PenaltyRule_ID);
    UPDATE dbo.Payroll
    SET PenaltyRule_ID=@ma_noi_quy,
        PenaltyReason=N'Vi phạm nội quy mức nhắc nhở; áp dụng mức phạt mẫu 100.000đ (tình huống minh họa bổ sung, không lấy từ chấm công).'
    WHERE Payroll_ID='BL004' AND Employee_ID='NV002' AND SalaryMonth=11 AND SalaryYear=2026
        AND Penalty=100000 AND @ma_noi_quy IS NOT NULL
        AND NULLIF(LTRIM(RTRIM(PenaltyReason)),N'') IS NULL
        AND PenaltyRule_ID IS NULL AND SourceDetailsJson IS NULL;
    DECLARE @so_noi_quy int=@@ROWCOUNT;
    COMMIT TRANSACTION;
    SELECT @so_nghi AS BoSungNghiKhongPhep,@so_noi_quy AS BoSungTinhHuongMau;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
