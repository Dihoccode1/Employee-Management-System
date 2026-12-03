using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuPhongBan
{
    public static async Task ThucHienAsync()
    {
        var dich_vu = new PhongBanBUS(new PhongBanDAO(new MyConnection("")));
        var nguon = new ArrayList
        {
            new PhongBan { Ma = "PB001", Ten = "Nhân sự", MoTa = "Quản lý hồ sơ" },
            new PhongBan { Ma = "PB002", Ten = "Công nghệ thông tin", MoTa = "Phát triển phần mềm" },
            new PhongBan { Ma = "PB003", Ten = "Nhân sự chi nhánh", MoTa = "Chi nhánh" },
            "ignore"
        };
        string[] CacMa(BoLocPhongBan loc) => dich_vu.TimKiemTheoBoLoc(nguon, loc).Cast<PhongBan>().Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).SequenceEqual(new[] { "PB001", "PB002", "PB003" }), "Blank department filters preserve all records and order.");
        ChuongTrinh.XacNhan(CacMa(new() { Ten = " NHÂN SỰ ", MoTa = "hồ sơ" }).SequenceEqual(new[] { "PB001" }), "AND, trimming and case-insensitive matching.");
        var mot_trong_hai = new BoLocPhongBan { Ma = "PB002", MoTa = "hồ sơ", KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai).SequenceEqual(new[] { "PB001", "PB002" }), "OR across code/name/description fields.");
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "PB003" }), "NOT excludes the combined matched set.");
        ChuongTrinh.XacNhan(CacMa(new() { Ten = "Không tồn tại" }).Length == 0, "No matching departments returns an empty result.");
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), new() { LoaiTruKetQuaKhop = true })));
        ChuongTrinh.XacNhan(nguon.Count == 4 && ((PhongBan)nguon[0]!).Ten == "Nhân sự", "Department search must not mutate source records.");
    }
}
