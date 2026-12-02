using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO khen thưởng nhân viên: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/reader/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class KhenThuongNhanVienDAO
{
    private readonly MyConnection _ket_noi;
    private readonly SalarySql _du_lieu_chung;

    public KhenThuongNhanVienDAO(MyConnection ket_noi)
    {
        _ket_noi = ket_noi;
        _du_lieu_chung = new SalarySql(ket_noi);
    }

    private const string CauLenhDoc = """
        SELECT s.EmployeeReward_ID, s.Employee_ID, s.RewardRule_ID, s.Project_ID,
               s.RewardDate, s.Reason, s.RewardAmount, s.PaymentStatus,
               e.Employee_ID + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.EmployeeRewards AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        JOIN dbo.RewardRules AS r ON r.RewardRule_ID = s.RewardRule_ID
        LEFT JOIN dbo.Projects AS p ON p.Project_ID = s.Project_ID
        ORDER BY s.EmployeeReward_ID DESC;
        """;

    private const string CauLenhThem = """
        INSERT dbo.EmployeeRewards (Employee_ID, RewardRule_ID, Project_ID, RewardDate,
            Reason, RewardAmount, PaymentStatus)
        OUTPUT INSERTED.EmployeeReward_ID
        VALUES (@EmployeeId, @RewardRuleId, @ProjectId, @RewardDate,
            @Reason, @RewardAmount, @PaymentStatus);
        """;

    private const string CauLenhSua = """
        UPDATE dbo.EmployeeRewards
        SET Employee_ID = @EmployeeId, RewardRule_ID = @RewardRuleId, Project_ID = @ProjectId,
            RewardDate = @RewardDate, Reason = @Reason, RewardAmount = @RewardAmount,
            PaymentStatus = @PaymentStatus
        OUTPUT INSERTED.EmployeeReward_ID
        WHERE EmployeeReward_ID = @Id;
        """;

    // Đọc danh sách: mở kết nối, chạy SELECT, duyệt từng dòng rồi trả danh sách về BUS.
    public async Task<List<EmployeeReward>> DocDanhSachAsync()
    {
        List<EmployeeReward> danh_sach = new List<EmployeeReward>();
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            EmployeeReward khen_thuong = DocMotDong(bo_doc);
            danh_sach.Add(khen_thuong);
        }
        return danh_sach;
    }

    // Xem mã KT kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _du_lieu_chung.GetNextIdPreviewAsync("dbo.EmployeeRewards_KeySequence", "KT");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public async Task<string> ThemAsync(EmployeeReward khen_thuong)
    {
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhThem, ket_noi);
        GanThamSo(lenh, khen_thuong);
        return await ThucHienLenhLuuAsync(lenh);
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public async Task<string> SuaAsync(EmployeeReward khen_thuong)
    {
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhSua, ket_noi);
        GanThamSo(lenh, khen_thuong);
        return await ThucHienLenhLuuAsync(lenh);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public async Task XoaAsync(string ma)
    {
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand("DELETE FROM dbo.EmployeeRewards WHERE EmployeeReward_ID = @Ma;", ket_noi);
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25).Value = ma;
        await ThucHienLenhXoaAsync(lenh);
    }

    // OUTPUT INSERTED trả về mã của bản ghi vừa thêm/sửa; không có mã nghĩa là không cập nhật được.
    private static async Task<string> ThucHienLenhLuuAsync(SqlCommand lenh)
    {
        try
        {
            object? ket_qua = await lenh.ExecuteScalarAsync();
            if (ket_qua is string)
                return (string)ket_qua;
            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException loi)
        {
            throw SqlParameterHelper.CreateWriteException(loi);
        }
    }

    // ExecuteNonQuery trả số dòng bị xóa; lỗi 547 là còn dữ liệu liên quan qua khóa ngoại.
    private static async Task ThucHienLenhXoaAsync(SqlCommand lenh)
    {
        try
        {
            int so_dong = await lenh.ExecuteNonQueryAsync();
            if (so_dong == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException loi)
        {
            if (loi.Number == 547)
                throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", loi);
            throw;
        }
    }

    // Gán các cột của một dòng SELECT vào model, đúng thứ tự cột trong CauLenhDoc.
    private static EmployeeReward DocMotDong(SqlDataReader bo_doc)
    {
        return new EmployeeReward
        {
            Id = bo_doc.GetString(0),
            EmployeeId = bo_doc.GetString(1),
            RewardRuleId = bo_doc.GetString(2),
            ProjectId = bo_doc.IsDBNull(3) ? null : bo_doc.GetString(3),
            RewardDate = bo_doc.GetDateTime(4),
            Reason = bo_doc.GetString(5),
            RewardAmount = bo_doc.GetDecimal(6),
            PaymentStatus = bo_doc.GetString(7),
            EmployeeName = bo_doc.GetString(8),
            RuleName = bo_doc.GetString(9),
            ProjectName = bo_doc.GetString(10)
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.Value biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
    private static void GanThamSo(SqlCommand lenh, EmployeeReward khen_thuong)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = khen_thuong.Id;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = khen_thuong.EmployeeId;
        lenh.Parameters.Add("@RewardRuleId", SqlDbType.VarChar, 25).Value = khen_thuong.RewardRuleId;
        lenh.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = (object?)khen_thuong.ProjectId ?? DBNull.Value;
        lenh.Parameters.Add("@RewardDate", SqlDbType.Date).Value = khen_thuong.RewardDate.Date;
        lenh.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = khen_thuong.Reason;
        SqlParameterHelper.AddDecimal(lenh, "@RewardAmount", khen_thuong.RewardAmount, 18);
        lenh.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = khen_thuong.PaymentStatus;
    }
}
