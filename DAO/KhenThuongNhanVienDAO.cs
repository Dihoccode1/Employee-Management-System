using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO khen thưởng nhân viên: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/bo_doc/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class KhenThuongNhanVienDAO
{
    private readonly MyConnection ket_noi;
    private readonly SalarySql sql_dung_chung;

    public KhenThuongNhanVienDAO(MyConnection ket_noi)
    {
        this.ket_noi = ket_noi;
        sql_dung_chung = new SalarySql(ket_noi);
    }

    private const string CauLenhDoc = """
        SELECT s.EmployeeReward_ID, s.Employee_ID, s.RewardRule_ID, s.Project_ID,
               s.RewardDate, s.Reason, s.RewardAmount, s.PaymentStatus,
               e.Employee_ID + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.KhenThuongNhanVien AS s
        JOIN dbo.NhanVien AS e ON e.Employee_ID = s.Employee_ID
        JOIN dbo.QuyDinhKhenThuong AS r ON r.RewardRule_ID = s.RewardRule_ID
        LEFT JOIN dbo.DuAn AS p ON p.Project_ID = s.Project_ID
        ORDER BY s.EmployeeReward_ID DESC;
        """;

    private const string CauLenhThem = """
        INSERT dbo.KhenThuongNhanVien (Employee_ID, RewardRule_ID, Project_ID, RewardDate,
            Reason, RewardAmount, PaymentStatus)
        OUTPUT INSERTED.EmployeeReward_ID
        VALUES (@EmployeeId, @RewardRuleId, @ProjectId, @RewardDate,
            @Reason, @RewardAmount, @PaymentStatus);
        """;

    private const string CauLenhSua = """
        UPDATE dbo.KhenThuongNhanVien
        SET Employee_ID = @EmployeeId, RewardRule_ID = @RewardRuleId, Project_ID = @ProjectId,
            RewardDate = @RewardDate, Reason = @Reason, RewardAmount = @RewardAmount,
            PaymentStatus = @PaymentStatus
        OUTPUT INSERTED.EmployeeReward_ID
        WHERE EmployeeReward_ID = @Id;
        """;

    // Bản đọc đơn giản cho DocDanhSach() của BUS, giống doc_dssv() trong mẫu.
    public List<EmployeeReward> DocDanhSach()
    {
        List<EmployeeReward> danh_sach = new List<EmployeeReward>();
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = lenh.ExecuteReader();
        while (bo_doc.Read())
            danh_sach.Add(DocBanGhi(bo_doc));
        return danh_sach;
    }

    // Đọc danh sách: mở kết nối, chạy SELECT, duyệt từng dòng rồi trả danh sách về BUS.
    public async Task<List<EmployeeReward>> DocDanhSachAsync()
    {
        List<EmployeeReward> danh_sach = new List<EmployeeReward>();
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            EmployeeReward khen_thuong = DocBanGhi(bo_doc);
            danh_sach.Add(khen_thuong);
        }
        return danh_sach;
    }

    // Xem mã KT kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> XemMaKeTiepAsync()
    {
        return sql_dung_chung.GetNextIdPreviewAsync("dbo.EmployeeRewards_KeySequence", "KT");
    }

    // Lấy ngày áp dụng để BUS kiểm tra ngày thưởng bằng if.
    public DateTime LayNgayApDungQuyDinh(string ma)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand("SELECT EffectiveDate FROM dbo.QuyDinhKhenThuong WHERE RewardRule_ID = @Id;", ket_noi);
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = ma;
        object? ket_qua = lenh.ExecuteScalar();
        if (ket_qua is DateTime ngay)
            return ngay;
        throw new InvalidOperationException("Quy định thưởng không còn tồn tại.");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public string Them(EmployeeReward khen_thuong)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhThem, ket_noi);
        GanThamSo(lenh, khen_thuong);
        return ThucHienLenhLuu(lenh);
    }

    internal async Task<string> InsertInTransactionAsync(EmployeeReward item, SqlConnection connection, SqlTransaction transaction)
    {
        using var command = new SqlCommand(CauLenhThem, connection, transaction);
        GanThamSo(command, item);
        return await command.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không lưu được khen thưởng.");
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public string Sua(EmployeeReward khen_thuong)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhSua, ket_noi);
        GanThamSo(lenh, khen_thuong);
        return ThucHienLenhLuu(lenh);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public void Xoa(string ma)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand("DELETE FROM dbo.KhenThuongNhanVien WHERE EmployeeReward_ID = @Id;", ket_noi);
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = ma;
        ThucHienLenhXoa(lenh);
    }

    // OUTPUT INSERTED trả về mã của bản ghi vừa thêm/sửa; không có mã nghĩa là không cập nhật được.
    private static string ThucHienLenhLuu(SqlCommand lenh)
    {
        try
        {
            object? ket_qua = lenh.ExecuteScalar();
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
    private static void ThucHienLenhXoa(SqlCommand lenh)
    {
        try
        {
            int so_dong = lenh.ExecuteNonQuery();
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
    private static EmployeeReward DocBanGhi(SqlDataReader bo_doc)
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
    // DBNull.GiaTri biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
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
