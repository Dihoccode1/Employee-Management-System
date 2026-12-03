using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class ChamCongThangDAO(MyConnection ket_noi_bo_tao)
{
    public Task<string> XemMaTiepTheoAsync() => _sql.XemMaTiepTheoAsync("dbo.MonthlyAttendance_KeySequence", "CCT");

    private readonly TruyVanLuong _sql = new(ket_noi_bo_tao);

    private const string ChonSql = """
        SELECT s.MonthlyAttendance_ID, s.Employee_ID, s.[Month], s.[Year],
               s.StandardWorkDays, s.ActualWorkDays, s.PaidLeaveDays, s.UnpaidLeaveDays,
               s.ApprovedLeaveDays, s.UnapprovedLeaveDays, s.OvertimeHours, s.PayrollWorkDays,
               e.Employee_ID + N' - ' + e.FullName AS EmployeeName
        FROM dbo.MonthlyAttendance AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        """;

    public Task<List<ChamCongThang>> LayDanhSachAsync() =>
        _sql.DocAsync(ChonSql + " ORDER BY s.MonthlyAttendance_ID DESC;", DocMotDong);

    public async Task<bool> TonTaiKyAsync(string ma_nv, int thang, int nam, string tru_ma)
    {
        var cac_ma = await _sql.DocAsync("""
            SELECT MonthlyAttendance_ID FROM dbo.MonthlyAttendance
            WHERE Employee_ID=@NhanVien AND [Month]=@Thang AND [Year]=@Nam AND MonthlyAttendance_ID<>@TruMa;
            """, doc => doc.GetString(0), lenh =>
        {
            lenh.Parameters.Add("@NhanVien",SqlDbType.VarChar,25).Value=ma_nv;
            lenh.Parameters.Add("@Thang",SqlDbType.Int).Value=thang;
            lenh.Parameters.Add("@Nam",SqlDbType.Int).Value=nam;
            lenh.Parameters.Add("@TruMa",SqlDbType.VarChar,25).Value=tru_ma;
        });
        return cac_ma.Count > 0;
    }

    public async Task<ChamCongThang?> LayTheoMaAsync(string id)
    {
        var cac_muc = await _sql.DocAsync(ChonSql + " WHERE s.MonthlyAttendance_ID = @Id;", DocMotDong,
            lenh => lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id);
        return cac_muc.SingleOrDefault();
    }

    public Task<string> LuuAsync(ChamCongThang muc) => _sql.LuuAsync(
        string.IsNullOrEmpty(muc.Ma)
            ? """
            INSERT dbo.MonthlyAttendance (Employee_ID, [Month], [Year], StandardWorkDays,
                ActualWorkDays, PaidLeaveDays, UnpaidLeaveDays, ApprovedLeaveDays,
                UnapprovedLeaveDays, OvertimeHours, PayrollWorkDays)
            OUTPUT INSERTED.MonthlyAttendance_ID
            VALUES (@EmployeeId, @Month, @Year, @StandardWorkDays,
                @ActualWorkDays, @PaidLeaveDays, @UnpaidLeaveDays, @ApprovedLeaveDays,
                @UnapprovedLeaveDays, @OvertimeHours, @PayrollWorkDays);
            """
            : """
            UPDATE dbo.MonthlyAttendance
            SET Employee_ID = @EmployeeId, [Month] = @Month, [Year] = @Year,
                StandardWorkDays = @StandardWorkDays, ActualWorkDays = @ActualWorkDays, PaidLeaveDays = @PaidLeaveDays,
                UnpaidLeaveDays = @UnpaidLeaveDays, ApprovedLeaveDays = @ApprovedLeaveDays, UnapprovedLeaveDays = @UnapprovedLeaveDays,
                OvertimeHours = @OvertimeHours, PayrollWorkDays = @PayrollWorkDays
            OUTPUT INSERTED.MonthlyAttendance_ID
            WHERE MonthlyAttendance_ID = @Id;
            """,
        lenh => GanThamSo(lenh, muc));

    public Task XoaAsync(string id) => _sql.XoaAsync("DELETE dbo.MonthlyAttendance WHERE MonthlyAttendance_ID = @Id;", id);

    private static ChamCongThang DocMotDong(SqlDataReader bo_doc) => new()
    {
        Ma = bo_doc.GetString(0),
        MaNhanVien = bo_doc.GetString(1),
        Thang = bo_doc.GetInt32(2),
        Nam = bo_doc.GetInt32(3),
        NgayCongChuan = bo_doc.GetDecimal(4),
        NgayDiLam = bo_doc.GetDecimal(5),
        NgayNghiHuongLuong = bo_doc.GetDecimal(6),
        NgayNghiKhongLuong = bo_doc.GetDecimal(7),
        NgayNghiCoPhep = bo_doc.GetDecimal(8),
        NgayNghiKhongPhep = bo_doc.GetDecimal(9),
        GioTangCa = bo_doc.GetDecimal(10),
        NgayCongTinhLuong = bo_doc.GetDecimal(11),
        TenNhanVien = bo_doc.GetString(12)
    };

    private static void GanThamSo(SqlCommand lenh, ChamCongThang muc)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = muc.Ma;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = muc.MaNhanVien;
        lenh.Parameters.Add("@Month", SqlDbType.Int).Value = muc.Thang;
        lenh.Parameters.Add("@Year", SqlDbType.Int).Value = muc.Nam;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@StandardWorkDays", muc.NgayCongChuan, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@ActualWorkDays", muc.NgayDiLam, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@PaidLeaveDays", muc.NgayNghiHuongLuong, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@UnpaidLeaveDays", muc.NgayNghiKhongLuong, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@ApprovedLeaveDays", muc.NgayNghiCoPhep, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@UnapprovedLeaveDays", muc.NgayNghiKhongPhep, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@OvertimeHours", muc.GioTangCa, 7);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@PayrollWorkDays", muc.NgayCongTinhLuong, 5);
    }
}
