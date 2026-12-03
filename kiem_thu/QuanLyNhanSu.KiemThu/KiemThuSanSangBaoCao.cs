using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

// Kiểm tra demo: các lệnh ghi chỉ được gọi từ KiemThuTichHopSQL với co_so_du_lieu GUID riêng.
internal static class KiemThuSanSangBaoCao
{
    private static string KetQuaThuMuc => Path.Combine(AppContext.BaseDirectory, "DemoAuditFiles");

    public static async Task XacMinhSqlAsync(string chuoi_ket_noi)
    {
        Directory.CreateDirectory(KetQuaThuMuc);
        var danh_sach_nhan_vien = BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi);
        var danh_sach_phong_ban = BoTaoDichVu.TaoPhongBanDichVu(chuoi_ket_noi);
        var danh_sach_chuc_vu = BoTaoDichVu.TaoChucVuDichVu(chuoi_ket_noi);
        var cac_tham_so = BoTaoDichVu.TaoHeThongThamSoDichVu(chuoi_ket_noi);
        string phong_ban_ma = await danh_sach_phong_ban.ThemAsync(new PhongBan { Ten = "Phòng kiểm tra demo", MoTa = "Tiếng Việt" });
        var phong_ban = (await danh_sach_phong_ban.LayDanhSachAsync()).Single(muc => muc.Ma == phong_ban_ma);
        phong_ban.MoTa = "Đã cập nhật";
        await danh_sach_phong_ban.SuaAsync(phong_ban);
        ChuongTrinh.XacNhan((await danh_sach_phong_ban.LayDanhSachAsync()).Single(muc => muc.Ma == phong_ban_ma).MoTa == "Đã cập nhật", "Department update persists.");
        string chuc_vu_ma = await danh_sach_chuc_vu.ThemAsync(new ChucVu { Ten = "Vị trí demo", SoTienPhuCap = 500000.25m });
        var nhan_vien = new NhanVien
        {
            Ho = "Kiểm thử",
            TenRieng = "Demo",
            NgaySinh = new(1990, 1, 1),
            NgayVaoLam = new(2026, 1, 1),
            SoDienThoai = "0909876543",
            Email = "audit@gmail.com",
            MaPhongBan = phong_ban_ma,
            MaChucVu = chuc_vu_ma,
            LuongCoBanHienHanh = 7800000,
            GioiTinh = "Nam",
            TrangThai = "Đang làm việc",
            DangHoatDong = true,
            BangCap = "Đại học"
        };
        string nhan_vien_ma = await danh_sach_nhan_vien.ThemAsync(nhan_vien);
        nhan_vien.SoDienThoai = "0901234567";
        await danh_sach_nhan_vien.SuaAsync(nhan_vien);
        var da_luu_nhan_vien = (await danh_sach_nhan_vien.LayDanhSachAsync()).Single(muc => muc.Ma == nhan_vien_ma);
        ChuongTrinh.XacNhan(da_luu_nhan_vien.SoDienThoai == "0901234567" && da_luu_nhan_vien.TenPhongBan == phong_ban.Ten
            && da_luu_nhan_vien.TenChucVu == "Vị trí demo" && da_luu_nhan_vien.Email == "audit@gmail.com", "Employee update and joined display names persist.");
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_phong_ban.XoaAsync(phong_ban_ma));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_chuc_vu.XoaAsync(chuc_vu_ma));
        var tham_so = new ThamSoHeThong { Ma = "DEMO_AUDIT", Ten = "Tham số demo", GiaTri = "1.25", ToiThieuGiaTri = 0, ToiDaGiaTri = 10 };
        await cac_tham_so.ThemAsync(tham_so);
        tham_so.GiaTri = "2.50";
        await cac_tham_so.SuaAsync(tham_so);
        ChuongTrinh.XacNhan(await cac_tham_so.LayGiaTriThapPhanAsync(tham_so.Ma, -1) == 2.50m, "Parameter add/update/read use database.");
        tham_so.GiaTri = "11";
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => cac_tham_so.SuaAsync(tham_so));
        await cac_tham_so.XoaAsync(tham_so.Ma);
        ChuongTrinh.XacNhan(await cac_tham_so.LayTheoMaAsync(tham_so.Ma) is null, "Parameter delete persists.");
        Console.WriteLine("PASS DEMO: employee, department, position and business parameter CRUD/FKs");

        var cac_trang_thai = BoTaoDichVu.TaoChamCongTrangThaiDichVu(chuoi_ket_noi);
        string tuy_chinh_trang_thai = await cac_trang_thai.LuuAsync(new TrangThaiChamCong { ChamCongTrangThai = "Trạng thái kiểm tra", MoTa = "Ban đầu" });
        await cac_trang_thai.LuuAsync(new TrangThaiChamCong { Ma = tuy_chinh_trang_thai, ChamCongTrangThai = "Trạng thái kiểm tra", MoTa = "Đã sửa" });
        ChuongTrinh.XacNhan((await cac_trang_thai.LayDanhSachAsync()).Single(muc => muc.Ma == tuy_chinh_trang_thai).MoTa == "Đã sửa", "Status update persists.");
        await cac_trang_thai.XoaAsync(tuy_chinh_trang_thai);
        var trang_thai_cac_ban_ghi = await cac_trang_thai.LayDanhSachAsync();
        string co_mat_ma = trang_thai_cac_ban_ghi.FirstOrDefault(muc => muc.ChamCongTrangThai.Equals("Có mặt", StringComparison.OrdinalIgnoreCase)
            || muc.ChamCongTrangThai.Equals("Đi làm", StringComparison.OrdinalIgnoreCase))?.Ma
            ?? await cac_trang_thai.LuuAsync(new TrangThaiChamCong { ChamCongTrangThai = "Có mặt" });
        string huong_luong_ma = trang_thai_cac_ban_ghi.FirstOrDefault(muc => muc.ChamCongTrangThai.Equals("Nghỉ hưởng lương", StringComparison.OrdinalIgnoreCase))?.Ma
            ?? await cac_trang_thai.LuuAsync(new TrangThaiChamCong { ChamCongTrangThai = "Nghỉ hưởng lương" });
        var cham_cong = BoTaoDichVu.TaoChamCongDichVu(chuoi_ket_noi);
        string ngay_ma = await cham_cong.LuuAsync(new ChamCong
        {
            MaNhanVien = nhan_vien_ma,
            MaTrangThaiChamCong = co_mat_ma,
            NgayLamViec = new(2026, 11, 1),
            GioVao = new(8, 0, 0),
            GioRa = new(16, 0, 0)
        });
        await cham_cong.LuuAsync(new ChamCong
        {
            Ma = ngay_ma,
            MaNhanVien = nhan_vien_ma,
            MaTrangThaiChamCong = co_mat_ma,
            NgayLamViec = new(2026, 11, 1),
            GioVao = new(8, 0, 0),
            GioRa = new(17, 0, 0)
        });
        string huong_luong_ngay_ma = await cham_cong.LuuAsync(new ChamCong
        {
            MaNhanVien = nhan_vien_ma,
            MaTrangThaiChamCong = huong_luong_ma,
            NgayLamViec = new(2026, 11, 2),
            GioVao = TimeSpan.Zero,
            GioRa = TimeSpan.Zero
        });
        ChuongTrinh.XacNhan((await cham_cong.LayDanhSachAsync()).Single(muc => muc.Ma == ngay_ma).GioRa == new TimeSpan(17, 0, 0), "Daily attendance update persists.");
        var hang_thang = BoTaoDichVu.TaoHangThangChamCongDichVu(chuoi_ket_noi);
        ChamCongThang da_tinh = await hang_thang.TinhToanAsync(nhan_vien_ma, 11, 2026, 26);
        ChuongTrinh.XacNhan(da_tinh.NgayDiLam == 1 && da_tinh.NgayNghiHuongLuong == 1 && da_tinh.NgayCongTinhLuong == 2
            && da_tinh.GioTangCa == 1 && da_tinh.NgayNghiCoPhep == 1, "Monthly calculation includes paid leave and exact overtime.");
        var chuan_gio = (await cac_tham_so.LayTheoMaAsync("STANDARD_WORK_HOURS"))!;
        string ban_dau_gio = chuan_gio.GiaTri;
        chuan_gio.GiaTri = "7";
        await cac_tham_so.SuaAsync(chuan_gio);
        ChuongTrinh.XacNhan((await hang_thang.TinhToanAsync(nhan_vien_ma, 11, 2026, 26)).GioTangCa == 2,
            "Monthly calculation uses the configured standard daily hours from SQL Server.");
        chuan_gio.GiaTri = ban_dau_gio;
        await cac_tham_so.SuaAsync(chuan_gio);
        string hang_thang_ma = await hang_thang.LuuAsync("", nhan_vien_ma, 11, 2026, 26);
        await hang_thang.LuuAsync(hang_thang_ma, nhan_vien_ma, 11, 2026, 25);
        ChuongTrinh.XacNhan((await hang_thang.LayDanhSachAsync()).Single(muc => muc.Ma == hang_thang_ma).NgayCongChuan == 25, "Monthly update persists.");
        await hang_thang.LuuAsync(hang_thang_ma, nhan_vien_ma, 11, 2026, 26);
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => hang_thang.LuuAsync("", nhan_vien_ma, 11, 2026, 26));
        Console.WriteLine("PASS DEMO: daily/status CRUD and monthly calculation, add/update, duplicate period rejection");

        var phu_cap_cac_quy_dinh = BoTaoDichVu.TaoThamNienPhuCapQuyDinhDichVu(chuoi_ket_noi);
        var khen_thuong_cac_quy_dinh = BoTaoDichVu.TaoKhenThuongQuyDinhDichVu(chuoi_ket_noi);
        string phu_cap_quy_dinh_ma = await phu_cap_cac_quy_dinh.LuuAsync(new QuyDinhPhuCapThamNien { Ten = "Phụ cấp demo", NgayCongToiThieu = 1, SoTienPhuCap = 100000 });
        var phu_cap_quy_dinh = (await phu_cap_cac_quy_dinh.LayDanhSachAsync()).Single(muc => muc.Ma == phu_cap_quy_dinh_ma);
        await phu_cap_cac_quy_dinh.LuuAsync(phu_cap_quy_dinh with { SoTienPhuCap = 100000.25m, MoTa = "Đã cập nhật" });
        ChuongTrinh.XacNhan((await phu_cap_cac_quy_dinh.LayDanhSachAsync()).Single(muc => muc.Ma == phu_cap_quy_dinh_ma).SoTienPhuCap == 100000.25m, "Allowance rule update persists.");
        string khen_thuong_quy_dinh_ma = await khen_thuong_cac_quy_dinh.LuuAsync(new QuyDinhThuong { Ten = "Thưởng demo", NgayCongToiThieu = 1, SoTienThuong = 500000, NgayHieuLuc = new(2026, 1, 1) });
        var khen_thuong_quy_dinh = (await khen_thuong_cac_quy_dinh.LayDanhSachAsync()).Single(muc => muc.Ma == khen_thuong_quy_dinh_ma);
        await khen_thuong_cac_quy_dinh.LuuAsync(khen_thuong_quy_dinh with { SoTienThuong = 500000.75m, MoTa = "Đã cập nhật" });
        ChuongTrinh.XacNhan((await khen_thuong_cac_quy_dinh.LayDanhSachAsync()).Single(muc => muc.Ma == khen_thuong_quy_dinh_ma).SoTienThuong == 500000.75m, "Reward rule update persists.");
        var danh_sach_phu_cap = BoTaoDichVu.TaoNhanVienThamNienPhuCapDichVu(chuoi_ket_noi);
        var danh_sach_khen_thuong = BoTaoDichVu.TaoNhanVienKhenThuongDichVu(chuoi_ket_noi);
        string phu_cap_ma = await danh_sach_phu_cap.ThemAsync(new PhuCapNhanVien
        {
            MaNhanVien = nhan_vien_ma,
            MaQuyDinhPhuCap = phu_cap_quy_dinh_ma,
            SoTienPhuCap = 100000.25m,
            NgayBatDau = new(2026, 11, 1),
            NgayKetThuc = new(2026, 11, 30),
            LyDo = "Ban đầu",
            TrangThaiChiTra = "Chờ chi trả"
        });
        ChuongTrinh.XacNhan(danh_sach_phu_cap.TonTaiMa(phu_cap_ma), "Allowance add updates the BUS ArrayList after SQL succeeds.");
        danh_sach_phu_cap.DocDanhSach();
        ChuongTrinh.XacNhan(danh_sach_phu_cap.DanhSach.Cast<PhuCapNhanVien>().Any(muc => muc.Ma == phu_cap_ma),
            "Đọc phụ cấp theo mẫu nạp đủ dữ liệu SQL vào ArrayList.");
        var phu_cap = (await danh_sach_phu_cap.LayDanhSachAsync()).Single(muc => muc.Ma == phu_cap_ma);
        await danh_sach_phu_cap.SuaAsync(phu_cap with { SoTienPhuCap = 120000.50m, LyDo = "Đã sửa" });
        ChuongTrinh.XacNhan((await danh_sach_phu_cap.LayDanhSachAsync()).Single(muc => muc.Ma == phu_cap_ma).LyDo == "Đã sửa", "Employee allowance update persists.");
        int phu_cap_so_luong = (await danh_sach_phu_cap.LayDanhSachAsync()).Count;
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => danh_sach_phu_cap.ThemAsync(phu_cap));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => danh_sach_phu_cap.SuaAsync(phu_cap with { Ma = "" }));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_phu_cap.SuaAsync(phu_cap with { Ma = "PCNV_KHONG_TON_TAI" }));
        ChuongTrinh.XacNhan(!danh_sach_phu_cap.TonTaiMa("PCNV_KHONG_TON_TAI"), "Failed allowance edit does not add a phantom cached record.");
        ChuongTrinh.XacNhan((await danh_sach_phu_cap.LayDanhSachAsync()).Count == phu_cap_so_luong,
            "Allowance add rejects existing IDs; edit rejects empty/missing IDs without inserting.");
        string khen_thuong_ma = await danh_sach_khen_thuong.ThemAsync(new KhenThuongNhanVien
        {
            MaNhanVien = nhan_vien_ma,
            MaQuyDinhThuong = khen_thuong_quy_dinh_ma,
            SoTienThuong = 500000.75m,
            NgayThuong = new(2026, 11, 1),
            LyDo = "Ban đầu",
            TrangThaiChiTra = "Chờ chi trả"
        });
        ChuongTrinh.XacNhan(danh_sach_khen_thuong.TonTaiMa(khen_thuong_ma), "Reward add updates the BUS ArrayList after SQL succeeds.");
        danh_sach_khen_thuong.DocDanhSach();
        ChuongTrinh.XacNhan(danh_sach_khen_thuong.DanhSach.Cast<KhenThuongNhanVien>().Any(muc => muc.Ma == khen_thuong_ma),
            "Đọc khen thưởng theo mẫu nạp đủ dữ liệu SQL vào ArrayList.");
        var khen_thuong = (await danh_sach_khen_thuong.LayDanhSachAsync()).Single(muc => muc.Ma == khen_thuong_ma);
        await danh_sach_khen_thuong.SuaAsync(khen_thuong with { SoTienThuong = 520000.25m, LyDo = "Đã sửa" });
        ChuongTrinh.XacNhan((await danh_sach_khen_thuong.LayDanhSachAsync()).Single(muc => muc.Ma == khen_thuong_ma).LyDo == "Đã sửa", "Employee reward update persists.");
        int khen_thuong_so_luong = (await danh_sach_khen_thuong.LayDanhSachAsync()).Count;
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => danh_sach_khen_thuong.ThemAsync(khen_thuong));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => danh_sach_khen_thuong.SuaAsync(khen_thuong with { Ma = "" }));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_khen_thuong.SuaAsync(khen_thuong with { Ma = "KT_KHONG_TON_TAI" }));
        ChuongTrinh.XacNhan(!danh_sach_khen_thuong.TonTaiMa("KT_KHONG_TON_TAI"), "Failed reward edit does not add a phantom cached record.");
        ChuongTrinh.XacNhan((await danh_sach_khen_thuong.LayDanhSachAsync()).Count == khen_thuong_so_luong,
            "Reward add rejects existing IDs; edit rejects empty/missing IDs without inserting.");
        var danh_sach_bang_luong = BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi);
        BangLuong bang_luong = await danh_sach_bang_luong.TinhLuongAsync(hang_thang_ma, 200000.50m, 100000.25m, "Chờ chi trả");
        ChuongTrinh.XacNhan(bang_luong.LuongCoBan == 7800000 && bang_luong.PhuCapThamNien == 120000.50m && bang_luong.ThuongLeTet == 520000.25m
            && bang_luong.LuongThucNhan == 1340001.00m, "Net salary agrees with independently calculated days, rewards, allowances and penalty.");
        string bang_luong_ma = await danh_sach_bang_luong.ThemAsync(hang_thang_ma, 200000.50m, 100000.25m, "Chờ chi trả",
            "Đi muộn theo biên bản kiểm thử", "Phụ cấp kiêm nhiệm");
        var luong_da_luu_nguon = (await danh_sach_bang_luong.LayDanhSachAsync()).Single(muc => muc.Ma == bang_luong_ma);
        ChuongTrinh.XacNhan(luong_da_luu_nguon.NguonChiTiet is not null && luong_da_luu_nguon.LyDoPhat == "Đi muộn theo biên bản kiểm thử"
            && luong_da_luu_nguon.LyDoPhuCapChucVu == "Phụ cấp kiêm nhiệm", "Lý do và nguồn tính lương lưu/đọc lại đầy đủ từ SQL.");
        await danh_sach_khen_thuong.SuaAsync(khen_thuong with { SoTienThuong = 620000.25m });
        var nguon_lich_su = await danh_sach_bang_luong.LayGiaiThichAsync(luong_da_luu_nguon, nameof(BangLuong.ThuongLeTet));
        var nguon_hien_tai = await danh_sach_bang_luong.LayGiaiThichAsync(luong_da_luu_nguon with { NguonChiTiet = null }, nameof(BangLuong.ThuongLeTet));
        ChuongTrinh.XacNhan(nguon_lich_su.NguonDaLuu && nguon_lich_su.TongNguon == 520000.25m
            && !nguon_hien_tai.NguonDaLuu && nguon_hien_tai.TongNguon == 620000.25m
            && nguon_hien_tai.GhiChuNguon.Contains("khác số đã lưu"),
            "Sửa chứng từ không đổi nguồn lịch sử; bản cũ thiếu nguồn cảnh báo khi đối chiếu lệch.");
        await danh_sach_khen_thuong.SuaAsync(khen_thuong with { SoTienThuong = 520000.25m });
        ChuongTrinh.XacNhan(danh_sach_bang_luong.TonTaiMa(bang_luong_ma), "Payroll add updates the BUS ArrayList with the SQL-generated ID.");
        await danh_sach_bang_luong.SuaAsync(bang_luong_ma, hang_thang_ma, 200000.50m, 0, "Đã chi trả");
        BangLuong da_luu_bang_luong = (await danh_sach_bang_luong.LayDanhSachAsync()).Single(muc => muc.Ma == bang_luong_ma);
        ChuongTrinh.XacNhan(da_luu_bang_luong.LuongThucNhan == 1440001.25m && da_luu_bang_luong.TrangThai == "Đã chi trả", "Payroll update recalculates and persists.");
        danh_sach_bang_luong.DocDanhSach();
        BangLuong ban_ghi_dang_chon = danh_sach_bang_luong.DanhSach.Cast<BangLuong>().Single(muc => muc.Ma == bang_luong_ma);
        int vi_tri_bang_luong = danh_sach_bang_luong.DanhSach.IndexOf(ban_ghi_dang_chon);
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.Run(() => danh_sach_bang_luong.Sua(-1, da_luu_bang_luong)));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.Run(() =>
            danh_sach_bang_luong.Sua(vi_tri_bang_luong, da_luu_bang_luong with { Ma = "BL_KHONG_TON_TAI" })));
        ChuongTrinh.XacNhan(ReferenceEquals(danh_sach_bang_luong.DanhSach[vi_tri_bang_luong], ban_ghi_dang_chon),
            "Sửa sai vị trí hoặc đổi mã bị từ chối trước khi thay danh sách hay ghi SQL.");
        int bang_luong_so_luong = (await danh_sach_bang_luong.LayDanhSachAsync()).Count;
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => danh_sach_bang_luong.SuaAsync("", hang_thang_ma, 200000.50m, 0, "Đã chi trả"));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_bang_luong.SuaAsync("BL_KHONG_TON_TAI", hang_thang_ma, 200000.50m, 0, "Đã chi trả"));
        ChuongTrinh.XacNhan(!danh_sach_bang_luong.TonTaiMa("BL_KHONG_TON_TAI"), "Failed payroll edit does not add a phantom cached record.");
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_bang_luong.ThemAsync(hang_thang_ma, 200000.50m, 0, "Đã chi trả"));
        ChuongTrinh.XacNhan((await danh_sach_bang_luong.LayDanhSachAsync()).Count == bang_luong_so_luong,
            "Payroll edit never inserts, and add cannot duplicate an existing monthly payroll.");
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => hang_thang.XoaAsync(hang_thang_ma));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => phu_cap_cac_quy_dinh.XoaAsync(phu_cap_quy_dinh_ma));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => khen_thuong_cac_quy_dinh.XoaAsync(khen_thuong_quy_dinh_ma));
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_phu_cap.XoaAsync(phu_cap_ma));
        ChuongTrinh.XacNhan(danh_sach_phu_cap.TonTaiMa(phu_cap_ma), "FK-blocked deletion keeps the cached allowance.");
        await danh_sach_bang_luong.XoaAsync(bang_luong_ma);
        ChuongTrinh.XacNhan(!danh_sach_bang_luong.TonTaiMa(bang_luong_ma), "Successful payroll deletion removes its cached record.");
        await hang_thang.XoaAsync(hang_thang_ma);
        await cham_cong.XoaAsync(ngay_ma);
        await cham_cong.XoaAsync(huong_luong_ngay_ma);
        await danh_sach_phu_cap.XoaAsync(phu_cap_ma);
        await danh_sach_khen_thuong.XoaAsync(khen_thuong_ma);
        ChuongTrinh.XacNhan(!danh_sach_phu_cap.TonTaiMa(phu_cap_ma) && !danh_sach_khen_thuong.TonTaiMa(khen_thuong_ma),
            "Successful allowance/reward deletions remove their cached records.");
        await phu_cap_cac_quy_dinh.XoaAsync(phu_cap_quy_dinh_ma);
        await khen_thuong_cac_quy_dinh.XoaAsync(khen_thuong_quy_dinh_ma);
        Console.WriteLine("PASS DEMO: all salary CRUD, exact money, payroll update and FK delete protection");

        var excel = BoTaoDichVu.TaoNhanVienExcelDichVu(chuoi_ket_noi);
        NhanVien NhapNhanVien(string dau_ten, decimal luong) => new()
        {
            Ho = "Nhập Excel",
            TenRieng = dau_ten,
            NgaySinh = new(1991, 3, 4),
            NgayVaoLam = new(2026, 1, 1),
            GioiTinh = "Nữ",
            SoDienThoai = "0909876543",
            Email = "excel.audit@gmail.com",
            MaPhongBan = phong_ban_ma,
            MaChucVu = chuc_vu_ma,
            LuongCoBanHienHanh = luong,
            TrangThai = "Đang làm việc",
            BangCap = "Đại học"
        };
        string nhap_duong_dan = Path.Combine(KetQuaThuMuc, "employee-import.xls");
        excel.XuatXLS(nhap_duong_dan, new ArrayList { NhapNhanVien("Hợp lệ", 7800000), NhapNhanVien("Sai lương", -1) });
        int truoc_nhap = (await danh_sach_nhan_vien.LayDanhSachAsync()).Count;
        KetQuaNhapNhanVien khong_hop_le_nhap = await excel.NhapXLSAsync(nhap_duong_dan);
        ChuongTrinh.XacNhan(khong_hop_le_nhap.CoCacLoi && khong_hop_le_nhap.DaNhapSoLuong == 0 && (await danh_sach_nhan_vien.LayDanhSachAsync()).Count == truoc_nhap,
            "Invalid XLS rows do not partially import preceding valid rows.");
        // Lỗi lương tối thiểu chỉ được BUS phát hiện sau khi parse tep: phải bảo đảm cả tep không ghi dở dang.
        excel.XuatXLS(nhap_duong_dan, new ArrayList { NhapNhanVien("Đầu hợp lệ", 7800000), NhapNhanVien("Dưới tối thiểu", 1) });
        try { await excel.NhapXLSAsync(nhap_duong_dan); }
        catch (ArgumentException) { }
        ChuongTrinh.XacNhan((await danh_sach_nhan_vien.LayDanhSachAsync()).Count == truoc_nhap,
            "A later BUS validation error must not leave earlier Excel rows in SQL.");
        var sql_that_bai_dau = NhapNhanVien("Lô hợp lệ", 7800000);
        var sql_that_bai_cuoi = NhapNhanVien("Sai khóa ngoại", 7800000);
        sql_that_bai_cuoi.MaPhongBan = "PB_MISSING_AUDIT";
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => danh_sach_nhan_vien.ThemLoAsync([sql_that_bai_dau, sql_that_bai_cuoi]));
        ChuongTrinh.XacNhan((await danh_sach_nhan_vien.LayDanhSachAsync()).Count == truoc_nhap && sql_that_bai_dau.Ma.Length == 0,
            "A later SQL FK error rolls back earlier batch rows and leaves model IDs unchanged.");
        excel.XuatXLS(nhap_duong_dan, new ArrayList { NhapNhanVien("Hợp lệ", 7800000) });
        KetQuaNhapNhanVien hop_le_nhap = await excel.NhapXLSAsync(nhap_duong_dan);
        ChuongTrinh.XacNhan(!hop_le_nhap.CoCacLoi && hop_le_nhap.DaNhapSoLuong == 1 && (await danh_sach_nhan_vien.LayDanhSachAsync()).Count == truoc_nhap + 1,
            "Excel import with empty ID generates a new employee in SQL.");
        NhanVien da_nhap = (await danh_sach_nhan_vien.LayDanhSachAsync()).Single(muc => muc.Email == "excel.audit@gmail.com");
        await KiemThuHopDong.XacNhanHopDongAsync(chuoi_ket_noi, da_nhap.Ma, da_nhap.NgayVaoLam, da_nhap.LuongCoBanHienHanh);
        ChuongTrinh.XacNhan(da_nhap.MaPhongBan == phong_ban_ma && da_nhap.MaChucVu == chuc_vu_ma && da_nhap.TenRieng == "Hợp lệ", "Excel round trip preserves Unicode, FKs and amounts.");
        await KiemThuHopDong.XoaHopDongAsync(chuoi_ket_noi, da_nhap.Ma, nhan_vien_ma);
        await danh_sach_nhan_vien.XoaAsync(da_nhap.Ma);
        await danh_sach_nhan_vien.XoaAsync(nhan_vien_ma);
        await danh_sach_chuc_vu.XoaAsync(chuc_vu_ma);
        await danh_sach_phong_ban.XoaAsync(phong_ban_ma);
        Console.WriteLine("PASS DEMO: employee XLS export/import, generated IDs, validation and cleanup");
    }

    // Đọc từng dich_vu đúng như các man_hinh đang gọi; không chạy XacMinhSqlAsync trên co_so_du_lieu người dùng.
    public static async Task DocTrucTiepAsync(string chuoi_ket_noi)
    {
        Directory.CreateDirectory(KetQuaThuMuc);
        async Task<List<T>> Doc<T>(string ten, Func<Task<List<T>>> thao_tac)
        {
            var bo_dem_gio = Stopwatch.StartNew();
            var cac_ban_ghi = await thao_tac();
            Console.WriteLine($"PASS LIVE: {ten}: {cac_ban_ghi.Count} records ({bo_dem_gio.ElapsedMilliseconds} ms)");
            return cac_ban_ghi;
        }
        var danh_sach_nhan_vien = await Doc("DanhSachNhanVien", () => BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("Departments", () => BoTaoDichVu.TaoPhongBanDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("Positions", () => BoTaoDichVu.TaoChucVuDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("Projects", () => BoTaoDichVu.TaoDuAnDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("ProjectDetails", () => BoTaoDichVu.TaoDuAnChiTietDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("ProjectTasks", () => BoTaoDichVu.TaoDuAnCongViecDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("Assignments", () => BoTaoDichVu.TaoPhanCongDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("ChamCong", () => BoTaoDichVu.TaoChamCongDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("AttendanceStatuses", () => BoTaoDichVu.TaoChamCongTrangThaiDichVu(chuoi_ket_noi).LayDanhSachAsync());
        var hang_thang = await Doc("ChamCongThang", () => BoTaoDichVu.TaoHangThangChamCongDichVu(chuoi_ket_noi).LayDanhSachAsync());
        var bang_luong = await Doc("BangLuong", () => BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("SeniorityAllowanceRules", () => BoTaoDichVu.TaoThamNienPhuCapQuyDinhDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("EmployeeSeniorityAllowances", () => BoTaoDichVu.TaoNhanVienThamNienPhuCapDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("RewardRules", () => BoTaoDichVu.TaoKhenThuongQuyDinhDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("EmployeeRewards", () => BoTaoDichVu.TaoNhanVienKhenThuongDichVu(chuoi_ket_noi).LayDanhSachAsync());
        await Doc("SystemParameters", () => BoTaoDichVu.TaoHeThongThamSoDichVu(chuoi_ket_noi).LayDanhSachAsync());
        var hang_thang_dich_vu = BoTaoDichVu.TaoHangThangChamCongDichVu(chuoi_ket_noi);
        ChamCongThang mau_thang = hang_thang.First();
        var hang_thang_ket_qua = await hang_thang_dich_vu.TinhToanAsync(mau_thang.MaNhanVien, mau_thang.Thang, mau_thang.Nam, mau_thang.NgayCongChuan);
        ChuongTrinh.XacNhan(hang_thang_ket_qua.NgayCongTinhLuong >= 0, "Live monthly calculation works without saving.");
        var mau_bang_luong = bang_luong.First();
        var bang_luong_ket_qua = await BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi).TinhLuongAsync(mau_bang_luong.MaChamCongThang,
            mau_bang_luong.PhuCapChucVu, mau_bang_luong.TienPhat, mau_bang_luong.TrangThai);
        ChuongTrinh.XacNhan(bang_luong_ket_qua.LuongThucNhan >= 0, "Live payroll preview works without saving.");
        Console.WriteLine("PASS LIVE: monthly/payroll calculation previews without writes");
        string nhan_vien_duong_dan = Path.Combine(KetQuaThuMuc, "live-employees.xls");
        BoTaoDichVu.TaoNhanVienExcelDichVu(chuoi_ket_noi).XuatXLS(nhan_vien_duong_dan, new ArrayList(danh_sach_nhan_vien));
        ChuongTrinh.XacNhan(DocXls(nhan_vien_duong_dan).Count == danh_sach_nhan_vien.Count + 1, "Live employee Excel preserves all rows.");
        var thong_ke = BoTaoDichVu.TaoThongKeDichVu(chuoi_ket_noi);
        foreach (var dinh_nghia in ThongKeBUS.CacBaoCao)
        {
            var bang_thong_ke = await thong_ke.LayBangThongKeAsync(dinh_nghia.Khoa, new BoLocBangThongKeDuAn
            {
                Nam = 2026,
                TuNgay = new(2026, 1, 1),
                DenNgay = new(2026, 12, 31),
                Khoang = "QUARTER"
            });
            ChuongTrinh.XacNhan(bang_thong_ke.CacDong.Sum(muc => muc.Dau) == bang_thong_ke.KhoangCacTong[0]
                && bang_thong_ke.CacDong.Sum(muc => muc.ThuHai) == bang_thong_ke.KhoangCacTong[1]
                && bang_thong_ke.CacDong.Sum(muc => muc.ThuBa) == bang_thong_ke.KhoangCacTong[2], "Statistics grid/chart/export totals agree.");
            string xls_duong_dan = Path.Combine(KetQuaThuMuc, dinh_nghia.Khoa + ".xls");
            string pdf_duong_dan = Path.Combine(KetQuaThuMuc, dinh_nghia.Khoa + ".pdf");
            new XuatThongKeDuAnExcelBUS().XuatXLS(xls_duong_dan, bang_thong_ke);
            ChuongTrinh.XacNhan(DocXls(xls_duong_dan).Count == bang_thong_ke.CacDong.Count + 6, "Exported report Excel includes all data rows and totals.");
            var pdf = new XuatBaoCaoDuAnPDFBUS();
            if (bang_thong_ke.DuAnTongHop is { } tong_hop) pdf.XuatTongHopDenPdf(pdf_duong_dan, tong_hop);
            else pdf.XuatBangThongKeDenPdf(pdf_duong_dan, bang_thong_ke);
            string pdf_tieu_de = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(pdf_duong_dan).AsSpan(0, 8));
            ChuongTrinh.XacNhan(pdf_tieu_de.StartsWith("%PDF-") && new FileInfo(pdf_duong_dan).Length > 1000, "PDF exports a nonempty PDF document.");
            Console.WriteLine($"PASS LIVE: {dinh_nghia.Khoa}: statistics + Excel round trip + PDF ({bang_thong_ke.CacDong.Count} rows)");
        }
        Console.WriteLine($"Demo audit artifacts: {KetQuaThuMuc}");
    }

    private static List<List<string>> DocXls(string tep_duong_dan)
    {
        var bo_ma_hoa = typeof(NhapXuatNhanVienExcelBUS).Assembly.GetType("BUS.BoMaHoaSoTinhXLS")!;
        return (List<List<string>>)bo_ma_hoa.GetMethod("DocCacDongXLS", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [tep_duong_dan])!;
    }
}
