using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuTimKiemCongViec
{
    public static async Task CacCongViecAsync()
    {
        var dich_vu = new CongViecDuAnBUS(new CongViecDuAnDAOGiaLap());
        var nguon = new ArrayList
        {
            new CongViecDuAn { Ma = "CVIEC001", Ten = "Thiết kế", MaChiTietDuAn = "CTDA001", PhanTramHoanThanh = 0, NgayBatDau = new DateTime(2026, 1, 1) },
            new CongViecDuAn { Ma = "CVIEC002", Ten = "Thiết kế API", Loai = "Lập trình", DoUuTien = "Cao", TrangThai = "Đang làm", MaChiTietDuAn = "CTDA002", PhanTramHoanThanh = 50.25m, NgayBatDau = new DateTime(2026, 2, 1) },
            new CongViecDuAn { Ma = "CVIEC003", Ten = "Bàn giao", MaChiTietDuAn = "CTDA0020", PhanTramHoanThanh = 100, NgayBatDau = new DateTime(2026, 3, 1) },
            "ignore"
        };
        string[] CacMa(BoLocCongViecDuAn loc) => dich_vu.TimKiemTheoBoLoc(nguon, loc).Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).Length == 3, "Empty task filters include all typed records.");
        ChuongTrinh.XacNhan(CacMa(new() { Ten = " API ", Loai = "LẬP", DoUuTien = "cao", TrangThai = "đang", MaChiTietDuAn = "CTDA002" }).SequenceEqual(new[] { "CVIEC002" }), "Combine text and exact detail lookup with AND.");
        var mot_trong_hai = new BoLocCongViecDuAn { Ma = "CVIEC001", TienDoTu = 30, TienDoDen = 70, KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai).SequenceEqual(new[] { "CVIEC001", "CVIEC002" }), "OR retains both progress bounds together.");
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "CVIEC003" }), "NOT excludes the combined matching set.");
        ChuongTrinh.XacNhan(CacMa(new() { BatDauTu = new DateTime(2026, 2, 1, 15, 0, 0), BatDauDen = new DateTime(2026, 2, 1), TienDoTu = 50.25m, TienDoDen = 50.25m }).SequenceEqual(new[] { "CVIEC002" }), "Task date bounds use calendar dates and preserve exact decimal progress.");
        foreach (var loc in new BoLocCongViecDuAn[] { new() { TienDoTu = -1 }, new() { TienDoDen = 101 }, new() { TienDoTu = 80, TienDoDen = 10 }, new() { BatDauTu = new DateTime(2026, 3, 1), BatDauDen = new DateTime(2026, 2, 1) }, new() { LoaiTruKetQuaKhop = true } })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), loc)));
        ChuongTrinh.XacNhan(nguon.Count == 4 && ((CongViecDuAn)nguon[1]!).PhanTramHoanThanh == 50.25m, "Task search leaves its source unchanged.");
    }

    public static async Task DanhSachPhanCongAsync()
    {
        var dich_vu = new PhanCongBUS(new PhanCongDAOGiaLap());
        var nguon = new ArrayList
        {
            new PhanCong { Ma = "PC001", MaNhanVien = "NV001", CongViecMa = "CVIEC001", PhanTramHoanThanh = 10, DiemDongGop = 10, NgayPhanCong = new DateTime(2026, 1, 1) },
            new PhanCong { Ma = "PC002", MaNhanVien = "NV002", CongViecMa = "CVIEC002", TrangThai = "Đang làm", PhanTramHoanThanh = 50, DiemDongGop = 50.25m, NgayPhanCong = new DateTime(2026, 2, 1) },
            new PhanCong { Ma = "PC003", MaNhanVien = "NV0010", CongViecMa = "CVIEC0010", PhanTramHoanThanh = 90, DiemDongGop = 90, NgayPhanCong = new DateTime(2026, 3, 1) }
        };
        string[] CacMa(BoLocPhanCong loc) => dich_vu.TimKiemTheoBoLoc(nguon, loc).Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).Length == 3, "Empty assignment filters return all records.");
        ChuongTrinh.XacNhan(CacMa(new() { MaNhanVien = "NV001", CongViecMa = "CVIEC001" }).SequenceEqual(new[] { "PC001" }), "Employee/task lookups match whole foreign keys.");
        var mot_trong_hai = new BoLocPhanCong { Ma = "PC001", DiemTu = 40, DiemDen = 60, KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai).SequenceEqual(new[] { "PC001", "PC002" }), "OR keeps score bounds together.");
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "PC003" }), "Assignment NOT excludes the complete matching set.");
        ChuongTrinh.XacNhan(CacMa(new() { TrangThai = " ĐANG ", TienDoTu = 50, TienDoDen = 50, DiemTu = 50.25m, DiemDen = 50.25m, DuocGiaoTu = new DateTime(2026, 2, 1, 20, 0, 0), DuocGiaoDen = new DateTime(2026, 2, 1) }).SequenceEqual(new[] { "PC002" }), "Assignment text, percentages, score and calendar date combine with AND.");
        ChuongTrinh.XacNhan(CacMa(new() { Ma = "PC003", DuocGiaoTu = new DateTime(2026, 1, 15), DuocGiaoDen = new DateTime(2026, 2, 15), KhopBatKy = true }).SequenceEqual(new[] { "PC002", "PC003" }), "OR keeps assignment date bounds together.");
        foreach (var loc in new BoLocPhanCong[] { new() { DiemTu = -1 }, new() { DiemDen = 101 }, new() { TienDoTu = 101 }, new() { TienDoTu = 90, TienDoDen = 20 }, new() { DiemTu = 80, DiemDen = 10 }, new() { DuocGiaoTu = new DateTime(2026, 3, 1), DuocGiaoDen = new DateTime(2026, 2, 1) }, new() { LoaiTruKetQuaKhop = true } })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), loc)));
        ChuongTrinh.XacNhan(nguon.Count == 3 && ((PhanCong)nguon[1]!).DiemDongGop == 50.25m, "Assignment search leaves its source unchanged.");
    }

    public static async Task CacChiTietAsync()
    {
        var dich_vu = new ChiTietDuAnBUS(new ChiTietDuAnDAOGiaLap());
        var nguon = new ArrayList
        {
            new ChiTietDuAn { Ma = "CTDA001", MaDuAn = "DA001", PhuCap = 100, PhanTramHoanThanh = 0, Thuong = 0 },
            new ChiTietDuAn { Ma = "CTDA002", MaDuAn = "DA001", PhuCap = 200.25m, PhanTramHoanThanh = 50.25m, Thuong = 1000.25m, TrangThai = "Đang làm" },
            new ChiTietDuAn { Ma = "CTDA003", MaDuAn = "DA001", PhuCap = 500, PhanTramHoanThanh = 100, Thuong = 3000 },
            new ChiTietDuAn { Ma = "CTDA004", MaDuAn = "DA002", PhuCap = 200, PhanTramHoanThanh = 50, Thuong = 1000 },
            "ignore"
        };
        string[] CacMa(BoLocChiTietDuAn loc) => dich_vu.TimKiemTheoBoLoc(nguon, "DA001", loc).Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).Length == 3 && dich_vu.TimKiemTheoBoLoc(nguon, "", new()).Count == 0, "Main–Sub search requires a selected project.");
        var mot_trong_hai = new BoLocChiTietDuAn { Ma = "CTDA001", PhuCapTu = 150, PhuCapDen = 300, KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai).SequenceEqual(new[] { "CTDA001", "CTDA002" }), "OR ranges never include details belonging to another project.");
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "CTDA003" }), "NOT remains within the selected project.");
        ChuongTrinh.XacNhan(CacMa(new() { TrangThai = " ĐANG ", TienDoTu = 50.25m, TienDoDen = 50.25m, ThuongTu = 1000.25m, ThuongDen = 1000.25m }).SequenceEqual(new[] { "CTDA002" }), "Detail text and exact decimal bounds combine with AND.");
        ChuongTrinh.XacNhan(CacMa(new() { Ma = "CTDA001", ThuongTu = 1000, ThuongDen = 2000, KhopBatKy = true }).SequenceEqual(new[] { "CTDA001", "CTDA002" }), "OR keeps bonus bounds together.");
        foreach (var loc in new BoLocChiTietDuAn[] { new() { TienDoTu = -1 }, new() { TienDoDen = 101 }, new() { TienDoTu = 90, TienDoDen = 10 }, new() { PhuCapTu = -1 }, new() { PhuCapTu = 2, PhuCapDen = 1 }, new() { ThuongTu = 2, ThuongDen = 1 }, new() { LoaiTruKetQuaKhop = true } })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), "DA001", loc)));
        ChuongTrinh.XacNhan(nguon.Count == 5 && ((ChiTietDuAn)nguon[1]!).Thuong == 1000.25m, "Detail search leaves its source unchanged.");
    }
}
