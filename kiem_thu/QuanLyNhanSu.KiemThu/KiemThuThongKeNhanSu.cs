using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuThongKeNhanSu
{
    public static async Task ThucHienAsync()
    {
        var ket_noi = new MyConnection("");
        var dich_vu = new ThongKeBUS(new ThongKeDAO(ket_noi), new ThongKeDuAnBUS(new ThongKeDuAnDAO(ket_noi)));
        var loc = new BoLocBangThongKeDuAn { Nam = 2026, Khoang = "MONTH", TuNgay = new(2026, 10, 15), DenNgay = new(2026, 11, 5) };
        var nguon = new NguonDuLieuThongKe
        {
            BangLuong =
            [
                new() { Ma = "BL001", MaNhanVien = "NV001", NamLuong = 2026, ThangLuong = 10, LuongThucNhan = 100, TrangThai = " Đã chi trả ", ThuongLeTet = 3, ThuongDuAn = 7, PhuCapChucVu = 1, PhuCapThamNien = 2, PhuCapDuAn = 3 },
                new() { Ma = "BL002", MaNhanVien = "NV002", NamLuong = 2026, ThangLuong = 11, LuongThucNhan = 200, TrangThai = "Chờ chi trả", ThuongLeTet = 10, ThuongDuAn = 20, PhuCapChucVu = 4, PhuCapThamNien = 5, PhuCapDuAn = 6 },
                new() { Ma = "BL003", MaNhanVien = "NV001", NamLuong = 2026, ThangLuong = 12, LuongThucNhan = 300, TrangThai = "Đã chi trả" },
                new() { Ma = "BL004", MaNhanVien = "NV001", NamLuong = 2025, ThangLuong = 12, LuongThucNhan = 500 }
            ],
            DanhSachNhanVien =
            [
                new() { Ma = "NV001", NgayVaoLam = new(2026, 10, 15), MaPhongBan = "PB001", TenPhongBan = "Cùng tên", DangHoatDong = true },
                new() { Ma = "NV002", NgayVaoLam = new(2024, 1, 1), MaPhongBan = "PB002", TenPhongBan = "Cùng tên", DangHoatDong = true },
                new() { Ma = "NV003", NgayVaoLam = new(2026, 10, 31), DangHoatDong = false }
            ],
            ChamCong =
            [
                new() { Ma = "CCT001", Nam = 2026, Thang = 10, NgayDiLam = 20.5m, NgayNghiHuongLuong = 1.5m, NgayNghiKhongLuong = 2.25m, NgayNghiCoPhep = 2, NgayNghiKhongPhep = .25m },
                new() { Ma = "CCT002", Nam = 2026, Thang = 11, NgayDiLam = 21, NgayNghiHuongLuong = 2 }
            ]
        };
        var bang_luong = dich_vu.TaoBangThongKe("PAYROLL", loc, nguon);
        ChuongTrinh.XacNhan(bang_luong.CacDong.Count == 2 && bang_luong.KhoangCacTong.SequenceEqual(new decimal[] { 300, 100, 200 }),
            "Payroll includes the whole intersecting months and partitions paid/unpaid values.");
        ChuongTrinh.XacNhan(bang_luong.NamCacTong.SequenceEqual(new decimal[] { 600, 400, 200 }), "Year totals are independent of selected dates.");
        var danh_sach_phong_ban = dich_vu.TaoBangThongKe("PAYROLL_DEPARTMENT", loc, nguon);
        ChuongTrinh.XacNhan(danh_sach_phong_ban.CacDong.Count == 2 && danh_sach_phong_ban.KhoangCacTong.SequenceEqual(new decimal[] { 300, 40, 21 }),
            "Do not merge departments with identical names; sum both bonus types and all three allowances.");
        var danh_sach_nhan_vien = dich_vu.TaoBangThongKe("EMPLOYEES", loc, nguon);
        ChuongTrinh.XacNhan(danh_sach_nhan_vien.KhoangCacTong.SequenceEqual(new decimal[] { 2, 1, 1 }) && danh_sach_nhan_vien.CacDong.Any(dong => dong.Nhan == "Chưa phân phòng"),
            "New hires use hire date, include unassigned employees and current activity flags.");
        var cham_cong = dich_vu.TaoBangThongKe("ATTENDANCE", loc, nguon);
        ChuongTrinh.XacNhan(cham_cong.KhoangCacTong.SequenceEqual(new decimal[] { 41.5m, 3.5m, 2.25m }) && cham_cong.SoDinhDang == "N2",
            "Preserve fractional days; approved/unapproved leave must not duplicate unpaid leave.");
        foreach (string loai in ThongKeBUS.CacBaoCao.Skip(1).Select(muc => muc.Khoa))
        {
            var ket_qua = dich_vu.TaoBangThongKe(loai, loc, nguon);
            ChuongTrinh.XacNhan(ket_qua.KhoangCacTong[0] == ket_qua.CacDong.Sum(dong => dong.Dau) && ket_qua.KhoangCacTong[1] == ket_qua.CacDong.Sum(dong => dong.ThuHai) &&
                ket_qua.KhoangCacTong[2] == ket_qua.CacDong.Sum(dong => dong.ThuBa), $"Grid/chart/export totals agree for {loai}.");
        }
        loc.Khoang = "DAY";
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TaoBangThongKe("PAYROLL", loc, nguon)));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TaoBangThongKe("ATTENDANCE", loc, nguon)));
        loc.Khoang = "MONTH";
        var rong = dich_vu.TaoBangThongKe("PAYROLL", loc, new NguonDuLieuThongKe());
        ChuongTrinh.XacNhan(rong.CacDong.Count == 2 && rong.KhoangCacTong.All(gia_tri => gia_tri == 0), "Keep empty month rows without fake data.");
        var tep_duong_dan = Path.Combine(Path.GetTempPath(), $"HrStatistics_{Guid.NewGuid():N}.xls");
        try
        {
            new XuatThongKeDuAnExcelBUS().XuatXLS(tep_duong_dan, cham_cong);
            var bo_ma_hoa = typeof(XuatThongKeDuAnExcelBUS).Assembly.GetType("BUS.BoMaHoaSoTinhXLS")!;
            var cac_dong = (List<List<string>>)bo_ma_hoa.GetMethod("DocCacDongXLS")!.Invoke(null, [tep_duong_dan])!;
            ChuongTrinh.XacNhan(cac_dong[0][0] == "Chấm công tháng" && cac_dong[3][1] == "ngày công" &&
                decimal.Parse(cac_dong[^1][1], System.Globalization.CultureInfo.InvariantCulture) == 41.5m, "Excel exports correct type, unit and decimals.");
        }
        finally { if (File.Exists(tep_duong_dan)) File.Delete(tep_duong_dan); }
    }
}
