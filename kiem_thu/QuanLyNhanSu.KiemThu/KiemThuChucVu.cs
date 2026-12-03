using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuChucVu
{
    public static async Task ThucHienAsync()
    {
        var dich_vu = new ChucVuBUS(new ChucVuDAO(new MyConnection("")));
        var nguon = new ArrayList
        {
            new ChucVu { Ma = "CV001", Ten = "Nhân viên", MoTa = "Nhân sự", SoTienPhuCap = 500000 },
            new ChucVu { Ma = "CV002", Ten = "Chuyên viên", MoTa = "Chuyên môn", SoTienPhuCap = 1200000.25m },
            new ChucVu { Ma = "CV003", Ten = "Trưởng phòng", MoTa = "Quản lý", SoTienPhuCap = 3500000 },
            "ignore"
        };
        string[] CacMa(BoLocChucVu loc) => dich_vu.TimKiemTheoBoLoc(nguon, loc).Cast<ChucVu>().Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).SequenceEqual(new[] { "CV001", "CV002", "CV003" }), "Blank filters return all positions in source order.");
        ChuongTrinh.XacNhan(CacMa(new() { Ten = " VIÊN ", PhuCapTu = 1000000, PhuCapDen = 1500000 }).SequenceEqual(new[] { "CV002" }), "AND, case-insensitive names and allowance range.");
        var mot_trong_hai = new BoLocChucVu { Ma = "CV001", PhuCapTu = 1000000, PhuCapDen = 1500000, KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai).SequenceEqual(new[] { "CV001", "CV002" }), "OR treats the allowance range as one complete criterion.");
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "CV003" }), "NOT excludes the complete matching set.");
        ChuongTrinh.XacNhan(CacMa(new() { PhuCapTu = 1200000.25m, PhuCapDen = 1200000.25m }).SequenceEqual(new[] { "CV002" }), "Keep exact decimal allowance boundaries.");
        ChuongTrinh.XacNhan(CacMa(new() { MoTa = "quản lý" }).SequenceEqual(new[] { "CV003" }), "Description filter works independently.");
        foreach (var loc in new BoLocChucVu[] { new() { PhuCapTu = -1 }, new() { PhuCapTu = 20, PhuCapDen = 10 }, new() { LoaiTruKetQuaKhop = true } })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), loc)));
        ChuongTrinh.XacNhan(nguon.Count == 4 && ((ChucVu)nguon[1]!).SoTienPhuCap == 1200000.25m, "Search must not change records or source collections.");
    }
}
