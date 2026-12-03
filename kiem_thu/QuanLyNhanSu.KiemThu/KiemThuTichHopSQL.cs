using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuTichHopSQL
{
    public static async Task ThucHienAsync(bool day_du_kiem_tra = false)
    {
        // Tạo co_so_du_lieu kiểm thử riêng theo GUID; không dùng co_so_du_lieu trong HRM_CONNECTION_STRING.
        string co_so_du_lieu_ten = "EMS_ProjectTests_" + Guid.NewGuid().ToString("N");
        var chu_bo_tao = new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("HRM_TEST_SQL_SERVER") ?? @"(localdb)\CodexEMSProjectTests",
            InitialCatalog = "master",
            IntegratedSecurity = true,
            Encrypt = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15
        };
        string chu_ket_noi = chu_bo_tao.ConnectionString;
        var bo_tao = new SqlConnectionStringBuilder(chu_ket_noi) { InitialCatalog = co_so_du_lieu_ten };
        string kiem_thu_ket_noi = bo_tao.ConnectionString;
        bool da_tao = false;
        bool thanh_cong = false;
        try
        {
            await ThucThiAsync(chu_ket_noi, $"CREATE DATABASE [{co_so_du_lieu_ten}];");
            da_tao = true;
            string goc = TimKhoMaGoc();
            foreach (string tep in new[] { "01_TaoCoSoDuLieu.sql", "02_DuLieuMau.sql",
                "03_QuanLyDuAn.sql", "04_DuLieuMauDuAn.sql",
                "03_QuanLyDuAn.sql", "04_DuLieuMauDuAn.sql",
                "05_ThongTinLuong.sql", "07_CapNhatNhanSuVaThamSo.sql",
                "09_KhoaNghiepVuDuyNhat.sql", "14_ChiTietNguonBangLuong.sql", "15_QuyDinhPhat.sql", "15_QuyDinhPhat.sql" })
            {
                string kich_ban = await File.ReadAllTextAsync(Path.Combine(goc, "co_so_du_lieu", tep));
                kich_ban = kich_ban.Replace("HumanResourceManagement", co_so_du_lieu_ten);
                using var ket_noi = new SqlConnection(kiem_thu_ket_noi);
                await ket_noi.OpenAsync();
                foreach (string lo in Regex.Split(kich_ban, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(lo)) continue;
                    using var lenh = new SqlCommand(lo, ket_noi);
                    await lenh.ExecuteNonQueryAsync();
                }
            }
            await XacMinhThemSuaXoaAsync(kiem_thu_ket_noi);
            await XacMinhNhanVienMaXemTruocAsync(kiem_thu_ket_noi);
            await XacMinhPhongBanMaXemTruocAsync(kiem_thu_ket_noi);
            await XacMinhChucVuMaXemTruocAsync(kiem_thu_ket_noi);
            await XacMinhBangLuongKhongCoHopDongAsync(kiem_thu_ket_noi);
            await KiemThuNhapCongThang.ThucHienSqlAsync(kiem_thu_ket_noi);
            await KiemThuKyThemMoi.ThucHienSqlAsync(kiem_thu_ket_noi);
            await KiemThuQuyDinhPhat.ThucHienSqlAsync(kiem_thu_ket_noi);
            await KiemThuThongTinPhat.ThucHienSqlAsync(kiem_thu_ket_noi);
            await KiemThuBoSungLyDoPhat.ThucHienAsync(kiem_thu_ket_noi, goc);
            await KiemThuThem120NguoiBiPhat.ThucHienAsync(kiem_thu_ket_noi, goc);
            await KiemThuHopDong.ThucHienAsync(kiem_thu_ket_noi, goc);
            if (day_du_kiem_tra) await KiemThuSanSangBaoCao.XacMinhSqlAsync(kiem_thu_ket_noi);
            thanh_cong = true;
        }
        finally
        {
            if (da_tao)
            {
                SqlConnection.ClearAllPools();
                if (thanh_cong && Environment.GetEnvironmentVariable("HRM_KEEP_TEST_DATABASE") == "1")
                {
                    // Giữ dữ liệu tạm khi cần mở GUI để kiểm tra trực quan.
                    Console.WriteLine($"UI test database: {co_so_du_lieu_ten}");
                    await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "test-database.txt"), co_so_du_lieu_ten);
                }
                else
                {
                    // Tên chỉ được sinh từ GUID phía trên, không nhận đầu vào người dùng.
                    await ThucThiAsync(chu_ket_noi,
                        $"ALTER DATABASE [{co_so_du_lieu_ten}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{co_so_du_lieu_ten}];");
                }
            }
        }
    }

    private static async Task XacMinhThemSuaXoaAsync(string chuoi_ket_noi)
    {
        var danh_sach_du_an = BoTaoDichVu.TaoDuAnDichVu(chuoi_ket_noi);
        var cac_chi_tiet = BoTaoDichVu.TaoDuAnChiTietDichVu(chuoi_ket_noi);
        var cac_cong_viec = BoTaoDichVu.TaoDuAnCongViecDichVu(chuoi_ket_noi);
        var danh_sach_phan_cong = BoTaoDichVu.TaoPhanCongDichVu(chuoi_ket_noi);
        var cac_muc_tra_cuu = BoTaoDichVu.TaoDuAnTraCuuDichVu(chuoi_ket_noi);
        string phong_ban_ma = (await cac_muc_tra_cuu.LayPhongBanAsync()).First().Ma;
        string nhan_vien_ma = (await cac_muc_tra_cuu.LayNhanVienAsync()).First().Ma;
        ChuongTrinh.XacNhan((await danh_sach_du_an.LayDanhSachAsync()).Count == 1, "Seed scripts must be repeatable.");
        string du_an_xem_truoc = await danh_sach_du_an.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(Regex.IsMatch(du_an_xem_truoc, @"^DA\d{3,}$") && du_an_xem_truoc == await danh_sach_du_an.XemMaTiepTheoAsync(),
            "Project preview uses DA and repeated reads do not consume sequence values.");
        var du_an = new DuAn
        {
            Ten = "Dự án '); DROP TABLE dbo.Projects;--",
            MoTa = "Kiểm thử tiếng Việt",
            MaPhongBan = phong_ban_ma,
            QuanLyMa = nhan_vien_ma,
            NganSach = 123456789.12m,
            NgayBatDau = new DateTime(2026, 11, 1),
            HanHoanThanh = new DateTime(2026, 12, 1),
            TrangThai = "Đang làm"
        };
        du_an.Ma = await danh_sach_du_an.LuuAsync(du_an);
        ChuongTrinh.XacNhan(du_an.Ma == du_an_xem_truoc, "SQL generates the project ID shown in the preview.");
        string tiep_theo_du_an_xem_truoc = await danh_sach_du_an.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(tiep_theo_du_an_xem_truoc != du_an.Ma, "Project preview advances after inserting.");
        var da_luu_du_an = (await danh_sach_du_an.LayDanhSachAsync()).Single(x => x.Ma == du_an.Ma);
        ChuongTrinh.XacNhan(da_luu_du_an.Ten == du_an.Ten && da_luu_du_an.NganSach == du_an.NganSach &&
            da_luu_du_an.NgayKetThuc == null && da_luu_du_an.TenPhongBan.Length > 0 &&
            da_luu_du_an.TenQuanLy.Length > 0, "Project mapping, Unicode and SQL parameters.");
        du_an.MoTa = "Đã sửa";
        du_an.NgayKetThuc = du_an.HanHoanThanh.AddDays(1);
        await danh_sach_du_an.LuuAsync(du_an);
        da_luu_du_an = (await danh_sach_du_an.LayDanhSachAsync()).Single(x => x.Ma == du_an.Ma);
        ChuongTrinh.XacNhan(da_luu_du_an.MoTa == "Đã sửa" && da_luu_du_an.NgayKetThuc == du_an.NgayKetThuc, "Update project.");
        ChuongTrinh.XacNhan(tiep_theo_du_an_xem_truoc == await danh_sach_du_an.XemMaTiepTheoAsync(), "Updating a project does not consume its next ID.");

        var chi_tiet = new ChiTietDuAn
        {
            MaDuAn = du_an.Ma,
            PhanTramHoanThanh = 12.34m,
            TrangThai = "Nhập tay",
            PhuCap = 123456.78m,
            Thuong = 987654.32m
        };
        string chi_tiet_xem_truoc = await cac_chi_tiet.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(Regex.IsMatch(chi_tiet_xem_truoc, @"^CTDA\d{3,}$") && chi_tiet_xem_truoc == await cac_chi_tiet.XemMaTiepTheoAsync(),
            "Detail preview uses CTDA without consuming sequence values.");
        chi_tiet.Ma = await cac_chi_tiet.LuuAsync(chi_tiet);
        ChuongTrinh.XacNhan(chi_tiet.Ma == chi_tiet_xem_truoc, "SQL generates the displayed detail ID on insert.");
        string tiep_theo_chi_tiet_xem_truoc = await cac_chi_tiet.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(tiep_theo_chi_tiet_xem_truoc != chi_tiet.Ma, "Detail preview advances after inserting.");
        chi_tiet.Thuong = 765432.10m;
        await cac_chi_tiet.LuuAsync(chi_tiet);
        ChuongTrinh.XacNhan(tiep_theo_chi_tiet_xem_truoc == await cac_chi_tiet.XemMaTiepTheoAsync(), "Updating a detail does not consume its next ID.");
        var da_luu_chi_tiet = (await cac_chi_tiet.LayDanhSachAsync()).Single(x => x.Ma == chi_tiet.Ma);
        ChuongTrinh.XacNhan(da_luu_chi_tiet.PhuCap == chi_tiet.PhuCap && da_luu_chi_tiet.Thuong == chi_tiet.Thuong &&
            da_luu_chi_tiet.TenDuAn == du_an.Ten, "Manual money and detail joins.");

        var cong_viec = new CongViecDuAn
        {
            MaChiTietDuAn = chi_tiet.Ma,
            Ten = "Công việc A",
            MoTa = "Mô tả A",
            Loai = "Lập trình",
            DoUuTien = "Cao",
            GioDuKien = 15.25m,
            NgayBatDau = du_an.NgayBatDau,
            HanHoanThanh = du_an.HanHoanThanh,
            TrangThai = "Chờ",
            GhiChu = "Ghi chú",
            PhanTramHoanThanh = 23.45m
        };
        string cong_viec_xem_truoc = await cac_cong_viec.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(Regex.IsMatch(cong_viec_xem_truoc, @"^CVIEC\d{3,}$") && cong_viec_xem_truoc == await cac_cong_viec.XemMaTiepTheoAsync(),
            "Task preview uses CVIEC without consuming codes on repeated reads.");
        cong_viec.Ma = await cac_cong_viec.LuuAsync(cong_viec);
        ChuongTrinh.XacNhan(cong_viec.Ma == cong_viec_xem_truoc, "Task insert uses the previewed SQL-generated ID.");
        string tiep_theo_cong_viec_xem_truoc = await cac_cong_viec.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(tiep_theo_cong_viec_xem_truoc != cong_viec.Ma, "Task preview advances after inserting.");
        cong_viec.NgayHoanThanh = cong_viec.HanHoanThanh.AddDays(1);
        cong_viec.GhiChu = "Ghi chú mới";
        await cac_cong_viec.LuuAsync(cong_viec);
        ChuongTrinh.XacNhan(tiep_theo_cong_viec_xem_truoc == await cac_cong_viec.XemMaTiepTheoAsync(), "Task updates retain the current code sequence.");
        var da_luu_cong_viec = (await cac_cong_viec.LayDanhSachAsync()).Single(x => x.Ma == cong_viec.Ma);
        ChuongTrinh.XacNhan(da_luu_cong_viec.NgayHoanThanh == cong_viec.NgayHoanThanh && da_luu_cong_viec.GhiChu == cong_viec.GhiChu &&
            da_luu_cong_viec.GioDuKien == cong_viec.GioDuKien && da_luu_cong_viec.TenDuAn == du_an.Ten, "Task mapping.");

        var phan_cong = new PhanCong
        {
            CongViecMa = cong_viec.Ma,
            MaNhanVien = nhan_vien_ma,
            NgayPhanCong = du_an.NgayBatDau,
            NgayBatDau = du_an.NgayBatDau,
            HanHoanThanh = du_an.HanHoanThanh,
            PhanTramHoanThanh = 34.56m,
            TrangThai = "Tạm dừng",
            GhiChu = "Không tự tính tiến độ"
        };
        string phan_cong_xem_truoc = await danh_sach_phan_cong.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(Regex.IsMatch(phan_cong_xem_truoc, @"^PC\d{3,}$") && phan_cong_xem_truoc == await danh_sach_phan_cong.XemMaTiepTheoAsync(),
            "Assignment preview uses PC without consuming codes on repeated reads.");
        phan_cong.Ma = await danh_sach_phan_cong.LuuAsync(phan_cong);
        ChuongTrinh.XacNhan(phan_cong.Ma == phan_cong_xem_truoc, "Assignment insert uses the previewed SQL-generated ID.");
        string tiep_theo_phan_cong_xem_truoc = await danh_sach_phan_cong.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(tiep_theo_phan_cong_xem_truoc != phan_cong.Ma, "Assignment preview advances after inserting.");
        phan_cong.NgayHoanThanh = phan_cong.HanHoanThanh.AddDays(3);
        await danh_sach_phan_cong.LuuAsync(phan_cong);
        ChuongTrinh.XacNhan(tiep_theo_phan_cong_xem_truoc == await danh_sach_phan_cong.XemMaTiepTheoAsync(), "Assignment updates retain the current code sequence.");
        var da_luu_phan_cong = (await danh_sach_phan_cong.LayDanhSachAsync()).Single(x => x.Ma == phan_cong.Ma);
        ChuongTrinh.XacNhan(da_luu_phan_cong.PhanTramHoanThanh == 34.56m && da_luu_phan_cong.TrangThai == "Tạm dừng" &&
            da_luu_phan_cong.NgayHoanThanh == phan_cong.NgayHoanThanh && da_luu_phan_cong.TenCongViec == cong_viec.Ten &&
            da_luu_phan_cong.TenDuAn == du_an.Ten && da_luu_phan_cong.TenNhanVien.Length > 0, "Assignment mapping.");
        da_luu_chi_tiet = (await cac_chi_tiet.LayDanhSachAsync()).Single(x => x.Ma == chi_tiet.Ma);
        da_luu_cong_viec = (await cac_cong_viec.LayDanhSachAsync()).Single(x => x.Ma == cong_viec.Ma);
        ChuongTrinh.XacNhan(da_luu_chi_tiet.PhanTramHoanThanh == 12.34m && da_luu_cong_viec.PhanTramHoanThanh == 23.45m &&
            da_luu_chi_tiet.Thuong == 765432.10m && da_luu_chi_tiet.TrangThai == "Nhập tay", "Children must not recalculate parents.");

        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_du_an.XoaAsync(du_an.Ma));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => cac_chi_tiet.XoaAsync(chi_tiet.Ma));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => cac_cong_viec.XoaAsync(cong_viec.Ma));
        await danh_sach_phan_cong.XoaAsync(phan_cong.Ma);
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_phan_cong.XoaAsync(phan_cong.Ma));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_phan_cong.LuuAsync(phan_cong));
        await cac_cong_viec.XoaAsync(cong_viec.Ma);
        await cac_chi_tiet.XoaAsync(chi_tiet.Ma);
        await danh_sach_du_an.XoaAsync(du_an.Ma);
        ChuongTrinh.XacNhan((await danh_sach_du_an.LayDanhSachAsync()).All(x => x.Ma != du_an.Ma), "Delete child to parent.");
        chi_tiet.Ma = "";
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => cac_chi_tiet.LuuAsync(chi_tiet));
        await ChuongTrinh.KiemTraBaoLoi<SqlException>(() => ThucThiAsync(chuoi_ket_noi,
            $"UPDATE dbo.ProjectDetails SET CompletionPercentage = 101 WHERE ProjectDetail_ID = (SELECT MIN(ProjectDetail_ID) FROM dbo.ProjectDetails);"));
        await ChuongTrinh.KiemTraBaoLoi<SqlException>(() => ThucThiAsync(chuoi_ket_noi,
            $"UPDATE dbo.ProjectDetails SET Allowance = -1 WHERE ProjectDetail_ID = (SELECT MIN(ProjectDetail_ID) FROM dbo.ProjectDetails);"));
        await ChuongTrinh.KiemTraBaoLoi<SqlException>(() => ThucThiAsync(chuoi_ket_noi,
            $"UPDATE dbo.ProjectTasks SET Deadline = DATEADD(day, -1, StartDate);"));
    }

    private static async Task XacMinhNhanVienMaXemTruocAsync(string chuoi_ket_noi)
    {
        // Chỉ ghi trong co_so_du_lieu kiểm thử GUID; không tiêu thụ mã ở co_so_du_lieu người dùng.
        var dich_vu = BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi);
        string xem_truoc = await dich_vu.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(Regex.IsMatch(xem_truoc, @"^NV\d{3,}$"), "Employee preview must use the NV prefix.");
        ChuongTrinh.XacNhan(await dich_vu.XemMaTiepTheoAsync() == xem_truoc, "Reading the next code must not consume the sequence.");
        NhanVien MoiNhanVien() => new()
        {
            Ma = "NV999999",
            Ho = "Kiểm thử",
            TenRieng = "Tự sinh",
            NgaySinh = new DateTime(1990, 1, 1),
            NgayVaoLam = new DateTime(2026, 1, 1),
            LuongCoBanHienHanh = 6000000,
            SoDienThoai = "0909876543"
        };
        string dau_ma = await dich_vu.ThemAsync(MoiNhanVien());
        ChuongTrinh.XacNhan(dau_ma == xem_truoc, "SQL generates the displayed code and ignores caller-supplied IDs on insert.");
        string tiep_theo_xem_truoc = await dich_vu.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(tiep_theo_xem_truoc != dau_ma && tiep_theo_xem_truoc == await dich_vu.XemMaTiepTheoAsync(),
            "After saving, preview advances once and remains stable across repeated reads.");
        string[] dong_thoi_cac_ma = await Task.WhenAll(dich_vu.ThemAsync(MoiNhanVien()), dich_vu.ThemAsync(MoiNhanVien()));
        ChuongTrinh.XacNhan(dong_thoi_cac_ma.Distinct().Count() == 2 && dong_thoi_cac_ma.All(id => id != dau_ma),
            "Concurrent inserts must receive different SQL-generated codes.");
        await KiemThuHopDong.XoaHopDongAsync(chuoi_ket_noi, dong_thoi_cac_ma.Append(dau_ma).ToArray());
        await dich_vu.XoaAsync(dau_ma);
        foreach (string id in dong_thoi_cac_ma) await dich_vu.XoaAsync(id);
    }

    private static async Task XacMinhPhongBanMaXemTruocAsync(string chuoi_ket_noi)
    {
        var dich_vu = BoTaoDichVu.TaoPhongBanDichVu(chuoi_ket_noi);
        string xem_truoc = await dich_vu.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(Regex.IsMatch(xem_truoc, @"^PB\d{3,}$") && xem_truoc == await dich_vu.XemMaTiepTheoAsync(),
            "Department code preview uses PB and does not consume the sequence.");
        PhongBan MoiPhongBan(string ten) => new() { Ma = "PB999999", Ten = ten, MoTa = "Kiểm thử mã tự động" };
        string dau_ma = await dich_vu.ThemAsync(MoiPhongBan("Phòng kiểm thử tự sinh"));
        ChuongTrinh.XacNhan(dau_ma == xem_truoc, "SQL generates the department code and ignores a caller-supplied ID.");
        string tiep_theo_xem_truoc = await dich_vu.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(tiep_theo_xem_truoc != dau_ma && tiep_theo_xem_truoc == await dich_vu.XemMaTiepTheoAsync(), "Department preview advances only on save.");
        string[] dong_thoi_cac_ma = await Task.WhenAll(dich_vu.ThemAsync(MoiPhongBan("Phòng đồng thời 1")), dich_vu.ThemAsync(MoiPhongBan("Phòng đồng thời 2")));
        ChuongTrinh.XacNhan(dong_thoi_cac_ma.Distinct().Count() == 2 && dong_thoi_cac_ma.All(id => id != dau_ma), "Concurrent department inserts receive unique codes.");
        string duoc_lien_ket_ma = (await BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi).LayDanhSachAsync()).First(muc => muc.MaPhongBan is not null).MaPhongBan!;
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => dich_vu.XoaAsync(duoc_lien_ket_ma));
        await dich_vu.XoaAsync(dau_ma);
        foreach (string id in dong_thoi_cac_ma) await dich_vu.XoaAsync(id);
    }

    private static async Task XacMinhChucVuMaXemTruocAsync(string chuoi_ket_noi)
    {
        var dich_vu = BoTaoDichVu.TaoChucVuDichVu(chuoi_ket_noi);
        string xem_truoc = await dich_vu.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(Regex.IsMatch(xem_truoc, @"^CV\d{3,}$") && xem_truoc == await dich_vu.XemMaTiepTheoAsync(),
            "Position preview uses CV without consuming sequence values.");
        ChucVu MoiChucVu(string ten) => new() { Ma = "CV999999", Ten = ten, MoTa = "Kiểm thử chức vụ", SoTienPhuCap = 1500000.25m };
        string dau_ma = await dich_vu.ThemAsync(MoiChucVu("Chức vụ tự sinh"));
        ChuongTrinh.XacNhan(dau_ma == xem_truoc, "SQL generates position IDs, ignoring caller-supplied IDs on insert.");
        var da_luu = (await dich_vu.LayDanhSachAsync()).Single(muc => muc.Ma == dau_ma);
        ChuongTrinh.XacNhan(da_luu.SoTienPhuCap == 1500000.25m && da_luu.MoTa == "Kiểm thử chức vụ", "Save complete position fields and decimal allowance.");
        da_luu.SoTienPhuCap = 1600000.75m;
        await dich_vu.SuaAsync(da_luu);
        ChuongTrinh.XacNhan((await dich_vu.LayDanhSachAsync()).Single(muc => muc.Ma == dau_ma).SoTienPhuCap == 1600000.75m, "Update allowance while retaining the generated ID.");
        string tiep_theo_xem_truoc = await dich_vu.XemMaTiepTheoAsync();
        string mong_doi_tiep_theo = "CV" + (long.Parse(dau_ma[2..]) + 1).ToString("000", System.Globalization.CultureInfo.InvariantCulture);
        ChuongTrinh.XacNhan(tiep_theo_xem_truoc == mong_doi_tiep_theo && tiep_theo_xem_truoc == await dich_vu.XemMaTiepTheoAsync(), "Updates and preview reads do not advance position codes.");
        string[] dong_thoi_cac_ma = await Task.WhenAll(dich_vu.ThemAsync(MoiChucVu("Chức vụ đồng thời 1")), dich_vu.ThemAsync(MoiChucVu("Chức vụ đồng thời 2")));
        ChuongTrinh.XacNhan(dong_thoi_cac_ma.Distinct().Count() == 2 && dong_thoi_cac_ma.All(id => id != dau_ma), "Concurrent inserts receive different position IDs.");
        string duoc_lien_ket_ma = (await BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi).LayDanhSachAsync()).First(muc => muc.MaChucVu is not null).MaChucVu!;
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => dich_vu.XoaAsync(duoc_lien_ket_ma));
        await dich_vu.XoaAsync(dau_ma);
        foreach (string id in dong_thoi_cac_ma) await dich_vu.XoaAsync(id);
    }

    private static async Task XacMinhBangLuongKhongCoHopDongAsync(string chuoi_ket_noi)
    {
        // Mô phỏng hồ sơ cũ thiếu hợp đồng, vẫn tính lương từ hồ sơ được.
        var danh_sach_nhan_vien = BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi);
        string nhan_vien_ma = await danh_sach_nhan_vien.ThemAsync(new NhanVien
        {
            Ho = "Kiểm thử",
            TenRieng = "Lương",
            NgaySinh = new DateTime(1990, 1, 1),
            NgayVaoLam = new DateTime(2026, 1, 1),
            LuongCoBanHienHanh = 6000000,
            SoDienThoai = "0909876543"
        });
        await KiemThuHopDong.XoaHopDongAsync(chuoi_ket_noi, nhan_vien_ma);
        var ket_noi_bo_tao = new MyConnection(chuoi_ket_noi);
        var cac_trang_thai = BoTaoDichVu.TaoChamCongTrangThaiDichVu(chuoi_ket_noi);
        string trang_thai_ma = await LuuVoiXemTruocAsync("TTCC", cac_trang_thai.XemMaTiepTheoAsync,
            () => cac_trang_thai.LuuAsync(new TrangThaiChamCong { ChamCongTrangThai = "Kiểm thử chế độ", MoTa = "Đủ thông tin Unicode" }));
        var cham_cong = BoTaoDichVu.TaoChamCongDichVu(chuoi_ket_noi);
        string cham_cong_ma = await LuuVoiXemTruocAsync("CC", cham_cong.XemMaTiepTheoAsync,
            () => cham_cong.LuuAsync(new ChamCong
            {
                MaNhanVien = nhan_vien_ma,
                MaTrangThaiChamCong = trang_thai_ma,
                NgayLamViec = new DateTime(2026, 1, 14),
                GioVao = new TimeSpan(8, 0, 0),
                GioRa = new TimeSpan(17, 0, 0)
            }));
        ChuongTrinh.XacNhan((await cham_cong.LayDanhSachAsync()).Single(muc => muc.Ma == cham_cong_ma).GioRa == new TimeSpan(17, 0, 0), "Daily attendance fields round-trip.");
        var phu_cap_cac_quy_dinh = BoTaoDichVu.TaoThamNienPhuCapQuyDinhDichVu(chuoi_ket_noi);
        string phu_cap_quy_dinh_ma = await LuuVoiXemTruocAsync("QDPC", phu_cap_cac_quy_dinh.XemMaTiepTheoAsync,
            () => phu_cap_cac_quy_dinh.LuuAsync(new QuyDinhPhuCapThamNien
            {
                Ten = "Quy định phụ cấp kiểm thử",
                MoTa = "Ghi chú",
                NgayCongToiThieu = 10.25m,
                DieuKienHuong = "Điều kiện",
                SoTienPhuCap = 200000.25m
            }));
        var khen_thuong_cac_quy_dinh = BoTaoDichVu.TaoKhenThuongQuyDinhDichVu(chuoi_ket_noi);
        string khen_thuong_quy_dinh_ma = await LuuVoiXemTruocAsync("QDT", khen_thuong_cac_quy_dinh.XemMaTiepTheoAsync,
            () => khen_thuong_cac_quy_dinh.LuuAsync(new QuyDinhThuong
            {
                Ten = "Quy định thưởng kiểm thử",
                MoTa = "Ghi chú",
                NgayCongToiThieu = 10.25m,
                DieuKienThuong = "Điều kiện",
                SoTienThuong = 500000.25m,
                NgayHieuLuc = new DateTime(2026, 1, 1)
            }));
        var danh_sach_phu_cap = BoTaoDichVu.TaoNhanVienThamNienPhuCapDichVu(chuoi_ket_noi);
        string phu_cap_ma = await LuuVoiXemTruocAsync("PCNV", danh_sach_phu_cap.XemMaTiepTheoAsync,
            () => danh_sach_phu_cap.ThemAsync(new PhuCapNhanVien
            {
                MaNhanVien = nhan_vien_ma,
                MaQuyDinhPhuCap = phu_cap_quy_dinh_ma,
                SoTienPhuCap = 200000.25m,
                NgayBatDau = new DateTime(2026, 1, 1),
                NgayKetThuc = new DateTime(2026, 1, 31),
                LyDo = "Kiểm thử",
                TrangThaiChiTra = "Chờ chi trả"
            }));
        var danh_sach_khen_thuong = BoTaoDichVu.TaoNhanVienKhenThuongDichVu(chuoi_ket_noi);
        string khen_thuong_ma = await LuuVoiXemTruocAsync("KT", danh_sach_khen_thuong.XemMaTiepTheoAsync,
            () => danh_sach_khen_thuong.ThemAsync(new KhenThuongNhanVien
            {
                MaNhanVien = nhan_vien_ma,
                MaQuyDinhThuong = khen_thuong_quy_dinh_ma,
                SoTienThuong = 500000.25m,
                NgayThuong = new DateTime(2026, 1, 14),
                LyDo = "Kiểm thử",
                TrangThaiChiTra = "Chờ chi trả"
            }));
        ChuongTrinh.XacNhan((await danh_sach_phu_cap.LayDanhSachAsync()).Single(muc => muc.Ma == phu_cap_ma).SoTienPhuCap == 200000.25m
            && (await danh_sach_khen_thuong.LayDanhSachAsync()).Single(muc => muc.Ma == khen_thuong_ma).SoTienThuong == 500000.25m, "Employee allowance/reward preserve decimal amounts.");
        var hang_thang_dao = new ChamCongThangDAO(ket_noi_bo_tao);
        string hang_thang_ma = await LuuVoiXemTruocAsync("CCT", hang_thang_dao.XemMaTiepTheoAsync, () => hang_thang_dao.LuuAsync(new ChamCongThang
        {
            MaNhanVien = nhan_vien_ma,
            Thang = 11,
            Nam = 2026,
            NgayCongChuan = 26,
            NgayDiLam = 13,
            NgayCongTinhLuong = 13
        }));
        var danh_sach_bang_luong = BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi);
        BangLuong da_tinh = await danh_sach_bang_luong.TinhLuongAsync(hang_thang_ma, 500000, 100000, "Chờ chi trả");
        ChuongTrinh.XacNhan(da_tinh.LuongCoBan == 6000000 && da_tinh.LuongThucNhan == 3400000,
            "Payroll uses the employee's current salary without requiring a contract.");
        string bang_luong_ma = await LuuVoiXemTruocAsync("BL", danh_sach_bang_luong.XemMaTiepTheoAsync,
            () => danh_sach_bang_luong.ThemAsync(hang_thang_ma, 500000, 100000, "Chờ chi trả"));
        ChuongTrinh.XacNhan((await danh_sach_bang_luong.LayDanhSachAsync()).Single(muc => muc.Ma == bang_luong_ma).LuongThucNhan == 3400000,
            "Payroll without a contract can be saved and reloaded.");
        await danh_sach_bang_luong.XoaAsync(bang_luong_ma);
        await hang_thang_dao.XoaAsync(hang_thang_ma);
        await cham_cong.XoaAsync(cham_cong_ma);
        await danh_sach_phu_cap.XoaAsync(phu_cap_ma);
        await danh_sach_khen_thuong.XoaAsync(khen_thuong_ma);
        await phu_cap_cac_quy_dinh.XoaAsync(phu_cap_quy_dinh_ma);
        await khen_thuong_cac_quy_dinh.XoaAsync(khen_thuong_quy_dinh_ma);
        await cac_trang_thai.XoaAsync(trang_thai_ma);
        await danh_sach_nhan_vien.XoaAsync(nhan_vien_ma);
    }

    private static async Task<string> LuuVoiXemTruocAsync(string tien_to, Func<Task<string>> xem_truoc, Func<Task<string>> luu)
    {
        string ma_tiep_theo = await xem_truoc();
        ChuongTrinh.XacNhan(Regex.IsMatch(ma_tiep_theo, "^" + tien_to + @"\d{3,}$") && ma_tiep_theo == await xem_truoc(),
            tien_to + " preview is formatted and does not consume sequence values.");
        string da_luu_ma = await luu();
        ChuongTrinh.XacNhan(da_luu_ma == ma_tiep_theo && await xem_truoc() != da_luu_ma, tien_to + " SQL default matches its preview and advances only on insert.");
        return da_luu_ma;
    }

    private static async Task ThucThiAsync(string chuoi_ket_noi, string sql)
    {
        using var ket_noi = new SqlConnection(chuoi_ket_noi);
        await ket_noi.OpenAsync();
        using var lenh = new SqlCommand(sql, ket_noi);
        await lenh.ExecuteNonQueryAsync();
    }

    private static string TimKhoMaGoc()
    {
        DirectoryInfo? thu_muc = new(AppContext.BaseDirectory);
        while (thu_muc != null)
        {
            if (File.Exists(Path.Combine(thu_muc.FullName, "QuanLyNhanSu.sln")))
                return thu_muc.FullName;
            thu_muc = thu_muc.Parent;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục solution.");
    }
}
