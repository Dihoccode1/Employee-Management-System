using System.Data;
using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace DAO;

// DAO bảng lương: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/bo_doc/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class BangLuongDAO
{
    private readonly MyConnection ket_noi;
    private readonly TruyVanLuong du_lieu_chung;

    public BangLuongDAO(MyConnection ket_noi)
    {
        this.ket_noi = ket_noi;
        du_lieu_chung = new TruyVanLuong(ket_noi);
    }

    private const string CauLenhDoc = """
        SELECT s.Payroll_ID, s.Employee_ID, s.EmployeeAllowance_ID, s.MonthlyAttendance_ID,
               s.SalaryMonth, s.SalaryYear, s.SalaryQuarter, s.WorkDays,
               s.HolidayBonus, s.ProjectBonus, s.PositionAllowance, s.SeniorityAllowance,
               s.ProjectAllowance, s.Penalty, s.BaseSalary, s.NetSalary,
               s.Status, e.Employee_ID + N' - ' + e.FullName AS EmployeeName,
               COALESCE(s.PenaltyReason,N''), COALESCE(s.PositionAllowanceReason,N''), s.SourceDetailsJson,
               s.PenaltyRule_ID, r.Name, r.Description, r.PenaltyAmount, r.EffectiveDate
        FROM dbo.Payroll AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        LEFT JOIN dbo.PenaltyRules AS r ON r.PenaltyRule_ID = s.PenaltyRule_ID
        ORDER BY s.Payroll_ID DESC;
        """;

    private const string CauLenhThem = """
        INSERT dbo.Payroll (Employee_ID, EmployeeAllowance_ID, MonthlyAttendance_ID, SalaryMonth,
            SalaryYear, SalaryQuarter, WorkDays, HolidayBonus,
            ProjectBonus, PositionAllowance, SeniorityAllowance, ProjectAllowance,
            Penalty, BaseSalary, NetSalary, Status, PenaltyReason, PositionAllowanceReason, SourceDetailsJson, PenaltyRule_ID)
        OUTPUT INSERTED.Payroll_ID
        VALUES (@EmployeeId, @AllowanceId, @MonthlyAttendanceId, @SalaryMonth,
            @SalaryYear, @SalaryQuarter, @WorkDays, @HolidayBonus,
            @ProjectBonus, @PositionAllowance, @SeniorityAllowance, @ProjectAllowance,
            @Penalty, @BaseSalary, @NetSalary, @Status, @PenaltyReason, @PositionAllowanceReason, @SourceDetailsJson, @PenaltyRuleId);
        """;

    private const string CauLenhSua = """
        UPDATE dbo.Payroll
        SET Employee_ID = @EmployeeId, EmployeeAllowance_ID = @AllowanceId, MonthlyAttendance_ID = @MonthlyAttendanceId,
            SalaryMonth = @SalaryMonth, SalaryYear = @SalaryYear, SalaryQuarter = @SalaryQuarter,
            WorkDays = @WorkDays, HolidayBonus = @HolidayBonus, ProjectBonus = @ProjectBonus,
            PositionAllowance = @PositionAllowance, SeniorityAllowance = @SeniorityAllowance, ProjectAllowance = @ProjectAllowance,
            Penalty = @Penalty, BaseSalary = @BaseSalary, NetSalary = @NetSalary,
            Status = @Status, PenaltyReason=@PenaltyReason, PositionAllowanceReason=@PositionAllowanceReason,
            SourceDetailsJson=@SourceDetailsJson, PenaltyRule_ID=@PenaltyRuleId
        OUTPUT INSERTED.Payroll_ID
        WHERE Payroll_ID = @Id;
        """;

    // Bản đọc đơn giản cho DocDanhSach() trong BUS, giống doc_dssv() của mẫu.
    public List<BangLuong> DocDanhSach()
    {
        List<BangLuong> danh_sach = new List<BangLuong>();
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = lenh.ExecuteReader();
        while (bo_doc.Read())
            danh_sach.Add(DocMotDong(bo_doc));
        return danh_sach;
    }

    // Đọc bất đồng bộ cho các màn hình và báo cáo hiện có.
    public async Task<List<BangLuong>> DocDanhSachAsync()
    {
        List<BangLuong> danh_sach = new List<BangLuong>();
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            BangLuong bl = DocMotDong(bo_doc);
            danh_sach.Add(bl);
        }
        return danh_sach;
    }

    // Xem mã BL kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return du_lieu_chung.XemMaTiepTheoAsync("dbo.Payroll_KeySequence", "BL");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public string Them(BangLuong bl)
    {
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhThem, ket_noi);
        GanThamSo(lenh, bl);
        return ThucHienLenhLuu(lenh);
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public string Sua(BangLuong bl)
    {
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhSua, ket_noi);
        GanThamSo(lenh, bl);
        return ThucHienLenhLuu(lenh);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public void Xoa(string ma)
    {
        using SqlConnection ket_noi = this.ket_noi.TaoKetNoi();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand("DELETE FROM dbo.Payroll WHERE Payroll_ID = @Ma;", ket_noi);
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
    private static BangLuong DocMotDong(SqlDataReader bo_doc)
    {
        return new BangLuong
        {
            Ma = bo_doc.GetString(0),
            MaNhanVien = bo_doc.GetString(1),
            PhuCapMa = bo_doc.IsDBNull(2) ? null : bo_doc.GetString(2),
            MaChamCongThang = bo_doc.GetString(3),
            ThangLuong = bo_doc.GetInt32(4),
            NamLuong = bo_doc.GetInt32(5),
            QuyLuong = bo_doc.GetInt32(6),
            NgayCong = bo_doc.GetDecimal(7),
            ThuongLeTet = bo_doc.GetDecimal(8),
            ThuongDuAn = bo_doc.GetDecimal(9),
            PhuCapChucVu = bo_doc.GetDecimal(10),
            PhuCapThamNien = bo_doc.GetDecimal(11),
            PhuCapDuAn = bo_doc.GetDecimal(12),
            TienPhat = bo_doc.GetDecimal(13),
            LuongCoBan = bo_doc.GetDecimal(14),
            LuongThucNhan = bo_doc.GetDecimal(15),
            TrangThai = bo_doc.GetString(16),
            TenNhanVien = bo_doc.GetString(17), LyDoPhat = bo_doc.GetString(18),
            LyDoPhuCapChucVu = bo_doc.GetString(19),
            NguonChiTiet = bo_doc.IsDBNull(20) ? null : JsonSerializer.Deserialize<NguonChiTietBangLuong>(bo_doc.GetString(20)),
            MaQuyDinhPhat = bo_doc.IsDBNull(21) ? null : bo_doc.GetString(21),
            QuyDinhPhat = bo_doc.IsDBNull(21) ? null : new QuyDinhPhat
            {
                Ma = bo_doc.GetString(21), Ten = bo_doc.GetString(22), MoTa = bo_doc.GetString(23),
                SoTienPhat = bo_doc.GetDecimal(24), NgayHieuLuc = bo_doc.GetDateTime(25)
            }
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.GiaTri biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
    private static void GanThamSo(SqlCommand lenh, BangLuong bl)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = bl.Ma;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = bl.MaNhanVien;
        lenh.Parameters.Add("@AllowanceId", SqlDbType.VarChar, 25).Value = (object?)bl.PhuCapMa ?? DBNull.Value;
        lenh.Parameters.Add("@MonthlyAttendanceId", SqlDbType.VarChar, 25).Value = bl.MaChamCongThang;
        lenh.Parameters.Add("@SalaryMonth", SqlDbType.Int).Value = bl.ThangLuong;
        lenh.Parameters.Add("@SalaryYear", SqlDbType.Int).Value = bl.NamLuong;
        lenh.Parameters.Add("@SalaryQuarter", SqlDbType.Int).Value = bl.QuyLuong;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@WorkDays", bl.NgayCong, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@HolidayBonus", bl.ThuongLeTet, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@ProjectBonus", bl.ThuongDuAn, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@PositionAllowance", bl.PhuCapChucVu, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@SeniorityAllowance", bl.PhuCapThamNien, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@ProjectAllowance", bl.PhuCapDuAn, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@Penalty", bl.TienPhat, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@BaseSalary", bl.LuongCoBan, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@NetSalary", bl.LuongThucNhan, 18);
        lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = bl.TrangThai;
        lenh.Parameters.Add("@PenaltyReason", SqlDbType.NVarChar, 500).Value = bl.LyDoPhat;
        lenh.Parameters.Add("@PenaltyRuleId", SqlDbType.VarChar, 25).Value = (object?)bl.MaQuyDinhPhat ?? DBNull.Value;
        lenh.Parameters.Add("@PositionAllowanceReason", SqlDbType.NVarChar, 500).Value = bl.LyDoPhuCapChucVu;
        lenh.Parameters.Add("@SourceDetailsJson", SqlDbType.NVarChar, -1).Value = bl.NguonChiTiet is null
            ? DBNull.Value : JsonSerializer.Serialize(bl.NguonChiTiet);
    }
}
