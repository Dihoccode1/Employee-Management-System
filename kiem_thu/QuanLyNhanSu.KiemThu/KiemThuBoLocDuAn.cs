using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuBoLocDuAn
{
    public static async Task ThucHienAsync()
    {
        var dich_vu = new DuAnBUS(new DuAnDAOGiaLap());
        var nguon = new ArrayList
        {
            new DuAn { Ma = "DA001", Ten = "Nhân sự", MaPhongBan = "PB001", QuanLyMa = "NV001", TrangThai = "Mới", NganSach = 100, NgayBatDau = new DateTime(2026, 1, 1) },
            new DuAn { Ma = "DA002", Ten = "Website", MaPhongBan = "PB002", QuanLyMa = "NV002", TrangThai = "Đang làm", MoTa = "Cổng nhân sự", NganSach = 200.25m, NgayBatDau = new DateTime(2026, 2, 1) },
            new DuAn { Ma = "DA003", Ten = "Website bán hàng", MaPhongBan = "PB002", QuanLyMa = "NV003", TrangThai = "Đã xong", NganSach = 500, NgayBatDau = new DateTime(2026, 3, 1) },
            "ignore"
        };
        string[] CacMa(BoLocDuAn loc) => dich_vu.TimKiemTheoBoLoc(nguon, loc).Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).Length == 3, "Blank criteria return all projects.");
        ChuongTrinh.XacNhan(CacMa(new() { Ten = " WEBSITE ", MaPhongBan = "PB002", QuanLyMa = "NV002" }).SequenceEqual(new[] { "DA002" }), "Text and exact lookup IDs combine with AND.");
        var mot_trong_hai = new BoLocDuAn { Ma = "DA001", NganSachTu = 200, NganSachDen = 300, KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai).SequenceEqual(new[] { "DA001", "DA002" }), "OR keeps both budget bounds together.");
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "DA003" }), "NOT excludes the matching set.");
        var cac_ngay = new BoLocDuAn { Ma = "DA003", BatDauTu = new DateTime(2026, 1, 15), BatDauDen = new DateTime(2026, 2, 1), KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(cac_ngay).SequenceEqual(new[] { "DA002", "DA003" }), "OR keeps inclusive date bounds together.");
        ChuongTrinh.XacNhan(CacMa(new() { NganSachTu = 200.25m, NganSachDen = 200.25m, BatDauTu = new DateTime(2026, 2, 1, 15, 0, 0) }).SequenceEqual(new[] { "DA002" }), "Decimal money and calendar-day boundaries remain exact.");
        ChuongTrinh.XacNhan(CacMa(new() { MoTa = "nhân sự", TrangThai = "đang" }).SequenceEqual(new[] { "DA002" }), "Description and status filters work.");
        foreach (var loc in new BoLocDuAn[]
        {
            new() { NganSachTu = -1 }, new() { NganSachTu = 20, NganSachDen = 10 },
            new() { BatDauTu = new DateTime(2026, 2, 1), BatDauDen = new DateTime(2026, 1, 1) },
            new() { LoaiTruKetQuaKhop = true }
        })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), loc)));
        ChuongTrinh.XacNhan(nguon.Count == 4 && ((DuAn)nguon[1]!).NganSach == 200.25m, "Filtering does not mutate source data.");
    }
}
