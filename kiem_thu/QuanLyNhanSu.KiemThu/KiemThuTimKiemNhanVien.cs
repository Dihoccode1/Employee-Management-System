using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuTimKiemNhanVien
{
    public static async Task ThucHienAsync()
    {
        var dich_vu = new NhanVienBUS(new NhanVienDAO(new MyConnection("")));
        var dau = new NhanVien { Ma = "NV001", HoTen = "Nguyễn Châu", MaPhongBan = "PB001", MaChucVu = "CV001", TrangThai = "Đang làm việc", LuongCoBanHienHanh = 10_000_000.25m, NgayVaoLam = new(2026, 1, 1) };
        var thu_hai = new NhanVien { Ma = "NV002", HoTen = "Trần An", MaPhongBan = "PB002", MaChucVu = "CV002", TrangThai = "Đang làm việc", LuongCoBanHienHanh = 15_000_000, NgayVaoLam = new(2026, 12, 31) };
        var thu_ba = new NhanVien { Ma = "NV003", HoTen = "Lê Châu", MaPhongBan = "PB001", MaChucVu = "CV002", TrangThai = "Đã nghỉ việc", LuongCoBanHienHanh = 22_000_000, NgayVaoLam = new(2025, 12, 31) };
        var nguon = new ArrayList { dau, thu_hai, thu_ba, "ignore" };
        string[] CacMa(BoLocNhanVien loc) => dich_vu.TimKiemTheoBoLoc(nguon, loc).Cast<NhanVien>().Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).SequenceEqual(new[] { "NV001", "NV002", "NV003" }), "Blank filters show all employee records in source order.");
        ChuongTrinh.XacNhan(CacMa(new() { Ten = " CHÂU ", LuongTu = 9_000_000, LuongDen = 16_000_000 }).SequenceEqual(new[] { "NV001" }), "All criteria use AND, trimming and case-insensitive names.");
        var bat_ky_loc = new BoLocNhanVien { MaNhanVien = "NV002", LuongTu = 9_000_000, LuongDen = 16_000_000, KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(bat_ky_loc).SequenceEqual(new[] { "NV001", "NV002" }), "OR treats the entire salary range as one criterion.");
        ChuongTrinh.XacNhan(CacMa(bat_ky_loc with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "NV003" }), "NOT inverts the complete set of matched criteria.");
        ChuongTrinh.XacNhan(CacMa(new() { VaoLamTu = new(2026, 1, 1), VaoLamDen = new(2026, 12, 31) }).SequenceEqual(new[] { "NV001", "NV002" }), "Date range includes both boundaries.");
        ChuongTrinh.XacNhan(CacMa(new() { MaPhongBan = "PB002", MaChucVu = "CV002", TrangThai = "đang làm việc" }).SequenceEqual(new[] { "NV002" }), "Dropdowns match business IDs and status.");
        ChuongTrinh.XacNhan(CacMa(new() { LuongTu = 10_000_000.25m, LuongDen = 10_000_000.25m }).SequenceEqual(new[] { "NV001" }), "Salary boundaries preserve decimal values.");
        var tuong_tu_cac_ten = new ArrayList
        {
            new NhanVien { Ma = "AN", HoTen = "Nguyễn Văn An" },
            new NhanVien { Ma = "ANH", HoTen = "Nguyễn Minh Anh" },
            new NhanVien { Ma = "KHANG", HoTen = "Nguyễn Minh Khang" },
            new NhanVien { Ma = "TRANG", HoTen = "Nguyễn Minh Trang" },
            new NhanVien { Ma = "THANH", HoTen = "Trần Thanh Châu" },
            new NhanVien { Ma = "AN_SPACE", HoTen = "Lê  Văn   An" },
            new NhanVien { Ma = "CHAU", HoTen = "Nguyễn Châu".Normalize(System.Text.NormalizationForm.FormD) }
        };
        string[] TenCacMa(string ten) => dich_vu.TimKiemTheoBoLoc(tuong_tu_cac_ten, new() { Ten = ten }).Cast<NhanVien>().Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(TenCacMa("An").SequenceEqual(new[] { "AN", "AN_SPACE" }), "An must not match Anh, Khang, Trang or surname Thanh.");
        ChuongTrinh.XacNhan(TenCacMa(" văn  an ").SequenceEqual(new[] { "AN", "AN_SPACE" }), "Full name phrases use word boundaries and tolerate whitespace/case.");
        ChuongTrinh.XacNhan(TenCacMa("Châu").SequenceEqual(new[] { "THANH", "CHAU" }), "Equivalent Vietnamese Unicode sequences must match.");
        ChuongTrinh.XacNhan(TenCacMa("An.*").Length == 0, "Search text must be treated literally, not as a regular expression.");
        var nhanh_nguon = new ArrayList(tuong_tu_cac_ten.Cast<NhanVien>().Select((muc, chi_so) => new NhanVien { Ma = $"NV{chi_so + 1:000}", HoTen = muc.HoTen }).ToList());
        ChuongTrinh.XacNhan(dich_vu.TimKiem(nhanh_nguon, "An").Cast<NhanVien>().Select(muc => muc.Ma).SequenceEqual(new[] { "NV001", "NV006" }),
            "Quick search must use the same name word boundaries.");
        foreach (var loc in new BoLocNhanVien[]
        {
            new() { LuongTu = -1 }, new() { LuongTu = 20, LuongDen = 10 },
            new() { VaoLamTu = new(2026, 12, 1), VaoLamDen = new(2026, 1, 1) }, new() { LoaiTruKetQuaKhop = true }
        })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), loc)));
        ChuongTrinh.XacNhan(nguon.Count == 4 && ReferenceEquals(nguon[0], dau) && dau.LuongCoBanHienHanh == 10_000_000.25m,
            "Search must not mutate input collections or employee records.");
    }
}
