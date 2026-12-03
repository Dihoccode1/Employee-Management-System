using System.Data;

namespace DAO;

public sealed class DuLieuTinhLuongDAO(MyConnection ket_noi_bo_tao)
{
    public Task<List<QuyDinhPhat>> LayQuyDinhPhatAsync() => new QuyDinhPhatDAO(ket_noi_bo_tao).LayDanhSachAsync();
    public Task<QuyDinhPhat?> LayQuyDinhPhatTheoMaAsync(string ma) => new QuyDinhPhatDAO(ket_noi_bo_tao).LayTheoMaAsync(ma);
    private readonly TruyVanLuong _sql = new(ket_noi_bo_tao);

    public Task<List<ChamCong>> LayChamCongNgayAsync(string nhan_vien_ma, DateTime bat_dau_ngay, DateTime ket_thuc_ngay) =>
        _sql.DocAsync("""
            SELECT WorkDate, CheckIn, CheckOut, AttendanceStatus
            FROM dbo.Attendance
            WHERE Employee_ID = @EmployeeId AND WorkDate >= @StartDate AND WorkDate <= @EndDate
            ORDER BY WorkDate;
            """, bo_doc => new ChamCong
        {
            NgayLamViec = bo_doc.GetDateTime(0),
            GioVao = bo_doc.GetTimeSpan(1),
            GioRa = bo_doc.GetTimeSpan(2),
            ChamCongTrangThai = bo_doc.GetString(3)
        }, lenh =>
        {
            lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = nhan_vien_ma;
            lenh.Parameters.Add("@StartDate", SqlDbType.Date).Value = bat_dau_ngay.Date;
            lenh.Parameters.Add("@EndDate", SqlDbType.Date).Value = ket_thuc_ngay.Date;
        });

    // Lương hiện hành được quản lý tại hồ sơ nhân viên; không cần lập hợp đồng.
    public async Task<decimal?> LayLuongCoBanAsync(string nhan_vien_ma)
    {
        var danh_sach_luong = await _sql.DocAsync("""
            SELECT CurrentBaseSalary
            FROM dbo.Employees
            WHERE Employee_ID = @EmployeeId;
            """, bo_doc => bo_doc.GetDecimal(0), lenh =>
        {
            lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = nhan_vien_ma;
        });

        return danh_sach_luong.Count == 0 ? null : danh_sach_luong[0];
    }

    public Task<List<PhuCapNhanVien>> LayPhuCapAsync(string nhan_vien_ma, DateTime bat_dau_ngay, DateTime ket_thuc_ngay) =>
        _sql.DocAsync("""
            SELECT a.EmployeeAllowance_ID, a.Project_ID, a.AllowanceAmount, a.Employee_ID,
                a.AllowanceRule_ID, a.StartDate, a.EndDate, a.Reason, a.PaymentStatus,
                COALESCE(r.Name,N''), COALESCE(p.Name,N'')
            FROM dbo.EmployeeSeniorityAllowances a
            LEFT JOIN dbo.SeniorityAllowanceRules r ON r.AllowanceRule_ID=a.AllowanceRule_ID
            LEFT JOIN dbo.Projects p ON p.Project_ID=a.Project_ID
            WHERE a.Employee_ID = @EmployeeId AND a.StartDate <= @EndDate
                AND (a.EndDate IS NULL OR a.EndDate >= @StartDate)
            ORDER BY a.EmployeeAllowance_ID;
            """, bo_doc => new PhuCapNhanVien
        {
            Ma = bo_doc.GetString(0),
            MaDuAn = bo_doc.IsDBNull(1) ? null : bo_doc.GetString(1),
            SoTienPhuCap = bo_doc.GetDecimal(2), MaNhanVien = bo_doc.GetString(3),
            MaQuyDinhPhuCap = bo_doc.GetString(4), NgayBatDau = bo_doc.GetDateTime(5),
            NgayKetThuc = bo_doc.IsDBNull(6) ? null : bo_doc.GetDateTime(6),
            LyDo = bo_doc.GetString(7), TrangThaiChiTra = bo_doc.GetString(8),
            QuyDinhTen = bo_doc.GetString(9), TenDuAn = bo_doc.GetString(10)
        }, lenh =>
        {
            lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = nhan_vien_ma;
            lenh.Parameters.Add("@StartDate", SqlDbType.Date).Value = bat_dau_ngay.Date;
            lenh.Parameters.Add("@EndDate", SqlDbType.Date).Value = ket_thuc_ngay.Date;
        });

    public Task<List<KhenThuongNhanVien>> LayThuongAsync(string nhan_vien_ma, DateTime bat_dau_ngay, DateTime ket_thuc_ngay) =>
        _sql.DocAsync("""
            SELECT t.Project_ID, t.RewardAmount, t.EmployeeReward_ID, t.Employee_ID,
                t.RewardRule_ID, t.RewardDate, t.Reason, t.PaymentStatus,
                COALESCE(r.Name,N''), COALESCE(p.Name,N'')
            FROM dbo.EmployeeRewards t
            LEFT JOIN dbo.RewardRules r ON r.RewardRule_ID=t.RewardRule_ID
            LEFT JOIN dbo.Projects p ON p.Project_ID=t.Project_ID
            WHERE t.Employee_ID = @EmployeeId AND t.RewardDate >= @StartDate AND t.RewardDate <= @EndDate
            ORDER BY t.RewardDate, t.EmployeeReward_ID;
            """, bo_doc => new KhenThuongNhanVien
        {
            MaDuAn = bo_doc.IsDBNull(0) ? null : bo_doc.GetString(0),
            SoTienThuong = bo_doc.GetDecimal(1), Ma = bo_doc.GetString(2), MaNhanVien = bo_doc.GetString(3),
            MaQuyDinhThuong = bo_doc.GetString(4), NgayThuong = bo_doc.GetDateTime(5),
            LyDo = bo_doc.GetString(6), TrangThaiChiTra = bo_doc.GetString(7),
            QuyDinhTen = bo_doc.GetString(8), TenDuAn = bo_doc.GetString(9)
        }, lenh =>
        {
            lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = nhan_vien_ma;
            lenh.Parameters.Add("@StartDate", SqlDbType.Date).Value = bat_dau_ngay.Date;
            lenh.Parameters.Add("@EndDate", SqlDbType.Date).Value = ket_thuc_ngay.Date;
        });

    public async Task<HoSoTinhLuong?> LayHoSoTinhLuongAsync(string ma_nhan_vien)
    {
        var cac_muc = await _sql.DocAsync("""
            SELECT e.Employee_ID, e.FullName, e.HireDate, e.CurrentBaseSalary,
                COALESCE(e.Position_ID,''), COALESCE(p.Name,N''), COALESCE(p.AllowanceAmount,0)
            FROM dbo.Employees e LEFT JOIN dbo.Positions p ON p.Position_ID=e.Position_ID
            WHERE e.Employee_ID=@Ma;
            """, doc => new HoSoTinhLuong
        {
            MaNhanVien = doc.GetString(0), TenNhanVien = doc.GetString(1), NgayVaoLam = doc.GetDateTime(2),
            LuongCoBan = doc.GetDecimal(3), MaChucVu = doc.GetString(4), TenChucVu = doc.GetString(5),
            PhuCapChucVuQuyDinh = doc.GetDecimal(6)
        }, lenh => lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25).Value = ma_nhan_vien);
        return cac_muc.SingleOrDefault();
    }

    public Task<List<MucTraCuu>> LayDuAnAsync() =>
        _sql.DocAsync("SELECT Project_ID, Name FROM dbo.Projects ORDER BY Name;",
            bo_doc => new MucTraCuu { Ma = bo_doc.GetString(0), Ten = bo_doc.GetString(1) });
}
