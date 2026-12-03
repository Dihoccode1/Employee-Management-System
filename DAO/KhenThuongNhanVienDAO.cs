using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO khen thưởng nhân viên: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/bo_doc/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class KhenThuongNhanVienDAO
{
    private readonly MyConnection ket_noi;
    private readonly TruyVanLuong du_lieu_chung;

    public KhenThuongNhanVienDAO(MyConnection ket_noi)
    {
        this.ket_noi = ket_noi;
        du_lieu_chung = new TruyVanLuong(ket_noi);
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

    // Bản đọc đơn giản cho DocDanhSach() của BUS, giống doc_dssv() trong mẫu.
    public List<KhenThuongNhanVien> DocDanhSach()
    {
        List<KhenThuongNhanVien> danh_sach = new List<KhenThuongNhanVien>();
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = lenh.ExecuteReader();
        while (bo_doc.Read())
            danh_sach.Add(DocMotDong(bo_doc));
        return danh_sach;
    }

    // Đọc danh sách: mở kết nối, chạy SELECT, duyệt từng dòng rồi trả danh sách về BUS.
    public async Task<List<KhenThuongNhanVien>> DocDanhSachAsync()
    {
        List<KhenThuongNhanVien> danh_sach = new List<KhenThuongNhanVien>();
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            KhenThuongNhanVien khen_thuong = DocMotDong(bo_doc);
            danh_sach.Add(khen_thuong);
        }
        return danh_sach;
    }

    // Xem mã KT kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return du_lieu_chung.XemMaTiepTheoAsync("dbo.EmployeeRewards_KeySequence", "KT");
    }

    // Lấy ngày áp dụng để BUS kiểm tra ngày thưởng bằng if.
    public DateTime LayNgayHieuLucQuyDinh(string ma)
    {
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand("SELECT EffectiveDate FROM dbo.RewardRules WHERE RewardRule_ID = @Ma;", ket_noi);
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25).Value = ma;
        object? ket_qua = lenh.ExecuteScalar();
        if (ket_qua is DateTime ngay)
            return ngay;
        throw new InvalidOperationException("Quy định thưởng không còn tồn tại.");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public string Them(KhenThuongNhanVien khen_thuong)
    {
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhThem, ket_noi);
        GanThamSo(lenh, khen_thuong);
        return ThucHienLenhLuu(lenh);
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public string Sua(KhenThuongNhanVien khen_thuong)
    {
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhSua, ket_noi);
        GanThamSo(lenh, khen_thuong);
        return ThucHienLenhLuu(lenh);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public void Xoa(string ma)
    {
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand("DELETE FROM dbo.EmployeeRewards WHERE EmployeeReward_ID = @Ma;", ket_noi);
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25).Value = ma;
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
            throw HoTroThamSoSQL.TaoLoiGhiDuLieu(loi);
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
    private static KhenThuongNhanVien DocMotDong(SqlDataReader bo_doc)
    {
        return new KhenThuongNhanVien
        {
            Ma = bo_doc.GetString(0),
            MaNhanVien = bo_doc.GetString(1),
            MaQuyDinhThuong = bo_doc.GetString(2),
            MaDuAn = bo_doc.IsDBNull(3) ? null : bo_doc.GetString(3),
            NgayThuong = bo_doc.GetDateTime(4),
            LyDo = bo_doc.GetString(5),
            SoTienThuong = bo_doc.GetDecimal(6),
            TrangThaiChiTra = bo_doc.GetString(7),
            TenNhanVien = bo_doc.GetString(8),
            QuyDinhTen = bo_doc.GetString(9),
            TenDuAn = bo_doc.GetString(10)
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.GiaTri biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
    private static void GanThamSo(SqlCommand lenh, KhenThuongNhanVien khen_thuong)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = khen_thuong.Ma;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = khen_thuong.MaNhanVien;
        lenh.Parameters.Add("@RewardRuleId", SqlDbType.VarChar, 25).Value = khen_thuong.MaQuyDinhThuong;
        lenh.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = (object?)khen_thuong.MaDuAn ?? DBNull.Value;
        lenh.Parameters.Add("@RewardDate", SqlDbType.Date).Value = khen_thuong.NgayThuong.Date;
        lenh.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = khen_thuong.LyDo;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@RewardAmount", khen_thuong.SoTienThuong, 18);
        lenh.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = khen_thuong.TrangThaiChiTra;
    }
}
