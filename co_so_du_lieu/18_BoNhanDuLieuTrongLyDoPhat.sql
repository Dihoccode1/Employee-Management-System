-- Bỏ nhãn kỹ thuật khỏi nội dung người dùng, giữ xuất xứ giả lập trong metadata của DB.
-- Giữ nguyên toàn bộ số tiền, liên kết, ngày công, hồ sơ nguồn và dữ liệu NV501.
USE HumanResourceManagement;
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @dau nvarchar(100)=N'Tình huống thuộc bộ mẫu 120 nhân viên.';
    DECLARE @ds nvarchar(3500)=(SELECT CONVERT(nvarchar(3500),value) FROM sys.extended_properties
        WHERE major_id=OBJECT_ID(N'dbo.Payroll') AND minor_id=0 AND name=N'HRM_PenaltyDemo120');
    IF @ds IS NULL AND EXISTS(SELECT 1 FROM dbo.Payroll WHERE CHARINDEX(@dau,PenaltyReason)>0)
    BEGIN
        IF (SELECT COUNT(DISTINCT Employee_ID) FROM dbo.Payroll WHERE CHARINDEX(@dau,PenaltyReason)>0)<>120
            THROW 51190,N'Không đủ 120 người để chuyển dấu theo dõi; chưa xóa nhãn.',1;
        SELECT @ds=STRING_AGG(CONVERT(nvarchar(max),Employee_ID),N',') FROM
            (SELECT DISTINCT Employee_ID FROM dbo.Payroll WHERE CHARINDEX(@dau,PenaltyReason)>0) d;
        EXEC sys.sp_addextendedproperty @name=N'HRM_PenaltyDemo120',@value=@ds,
            @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'Payroll';
    END;
    DECLARE @nguon nvarchar(1000)=N'Dữ liệu phạt giả lập phục vụ đồ án. Script 16 bổ sung lý do cho bộ mẫu; BL004 là tình huống vi phạm nội quy minh họa được người dùng chọn, không có chứng từ thực tế. Script 17 tạo lỗi/chấm công cho 120 nhân viên. Script 18 chỉ bỏ nhãn trình bày, không xác nhận các lỗi là sự kiện thật. Danh sách đợt 120 người nằm trong HRM_PenaltyDemo120.';
    IF EXISTS(SELECT 1 FROM sys.extended_properties WHERE major_id=OBJECT_ID(N'dbo.Payroll') AND minor_id=0 AND name=N'HRM_PenaltyDataOrigin')
        EXEC sys.sp_updateextendedproperty @name=N'HRM_PenaltyDataOrigin',@value=@nguon,
            @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'Payroll';
    ELSE
        EXEC sys.sp_addextendedproperty @name=N'HRM_PenaltyDataOrigin',@value=@nguon,
            @level0type=N'SCHEMA',@level0name=N'dbo',@level1type=N'TABLE',@level1name=N'Payroll';

    UPDATE p SET PenaltyReason=s.LyDo
    FROM dbo.Payroll p CROSS APPLY(VALUES(
        REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(p.PenaltyReason,
            NCHAR(13)+NCHAR(10)+@dau,N''),NCHAR(10)+@dau,N''),@dau,N''),
            N'vi phạm nội quy theo tình huống mẫu;',N'vi phạm nội quy;'),
            N' (dữ liệu mẫu)',N''),N'áp dụng mức phạt mẫu ',N'áp dụng mức phạt '),
            N' (tình huống minh họa bổ sung, không lấy từ chấm công)',N'')
    )) s(LyDo)
    WHERE p.Employee_ID<>'NV501' AND p.PenaltyReason<>s.LyDo;
    DECLARE @so_luong int=@@ROWCOUNT;
    UPDATE dbo.PenaltyRules SET Description=REPLACE(REPLACE(Description,
        N' Quy định minh họa cho đồ án.',N''),N'Mức minh họa ',N'Mức phạt ')
    WHERE Description LIKE N'%Quy định minh họa cho đồ án.%' OR Description LIKE N'%Mức minh họa %';
    COMMIT TRANSACTION;
    SELECT @so_luong AS LyDoDaRutGon;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
