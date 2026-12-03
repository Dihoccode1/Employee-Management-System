using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuThongKe
{
    public static async Task ThucHienAsync()
    {
        // Hai chi tiết của một dự án phải cộng phụ cấp/thưởng, không nhân đôi ngân sách.
        var dich_vu = new ThongKeDuAnBUS(new ThongKeDuAnDAO(new MyConnection("")));
        DuAn[] danh_sach_du_an =
        [
            new() { Ma = "DA001", Ten = "A", NgayBatDau = new(2026, 1, 1), NganSach = 100, MaPhongBan = "PB001" },
            new() { Ma = "DA002", Ten = "B", NgayBatDau = new(2026, 4, 1), NganSach = 200, MaPhongBan = "PB002" },
            new() { Ma = "DA003", Ten = "C", NgayBatDau = new(2025, 12, 31), NganSach = 500, MaPhongBan = "PB001" }
        ];
        NguonThongKeChiTietDuAn[] cac_chi_tiet =
        [
            new() { MaDuAn = "DA001", TenDuAn = "A", DuAnBatDauNgay = new(2026, 1, 1), PhuCap = 10, Thuong = 3 },
            new() { MaDuAn = "DA001", TenDuAn = "A", DuAnBatDauNgay = new(2026, 1, 1), PhuCap = 20, Thuong = 7 },
            new() { MaDuAn = "DA002", TenDuAn = "B", DuAnBatDauNgay = new(2026, 4, 1), PhuCap = 40, Thuong = 11 }
        ];
        var loc = new BoLocBangThongKeDuAn { Nam = 2026, TuNgay = new(2026, 1, 1), DenNgay = new(2026, 12, 31) };
        var quy = dich_vu.TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet);
        ChuongTrinh.XacNhan(quy.CacDong.Count == 4 && quy.CacDong[2].NganSach == 0 && quy.CacDong[3].DuAnSoLuong == 0,
            "Keep empty quarters and exclude projects from the previous year.");
        ChuongTrinh.XacNhan(quy.CacDong[0].NganSach == 100 && quy.CacDong[0].PhuCap == 30 && quy.CacDong[0].Thuong == 10,
            "Aggregate detail amounts without duplicating project budget.");
        ChuongTrinh.XacNhan(quy.KhoangTongHop.TongNganSach == 300 && quy.KhoangTongHop.TongPhuCap == 70 && quy.KhoangTongHop.TongThuong == 21,
            "Summary/PDF totals must match source values.");
        ChuongTrinh.XacNhan(quy.CacDong.Sum(dong => dong.NganSach) == quy.KhoangTongHop.TongNganSach &&
            quy.CacDong.Sum(dong => dong.PhuCap) == quy.KhoangTongHop.TongPhuCap &&
            quy.CacDong.Sum(dong => dong.Thuong) == quy.KhoangTongHop.TongThuong, "Charts, grid and report must agree.");

        loc.Khoang = "MONTH";
        ChuongTrinh.XacNhan(dich_vu.TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet).CacDong.Count == 12, "Include all months.");
        loc.Khoang = "DAY";
        loc.TuNgay = new(2026, 3, 31);
        loc.DenNgay = new(2026, 4, 1);
        var ngay = dich_vu.TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet);
        ChuongTrinh.XacNhan(ngay.CacDong.Count == 2 && ngay.CacDong[0].NganSach == 0 && ngay.CacDong[1].NganSach == 200 && ngay.NamTongHop.TongNganSach == 300,
            "Date range is inclusive, while year totals remain independent.");
        loc.TuNgay = new(2025, 12, 31);
        loc.DenNgay = new(2026, 1, 1);
        loc.Khoang = "QUARTER";
        var ranh_gioi = dich_vu.TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet);
        ChuongTrinh.XacNhan(ranh_gioi.CacDong.Count == 2 && ranh_gioi.CacDong[0].KyTen == "Quý 4/2025" && ranh_gioi.CacDong[1].KyTen == "Quý 1/2026" &&
            ranh_gioi.KhoangTongHop.TongNganSach == 600, "Distinguish years and include exact boundary days.");
        loc.Khoang = "DAY";
        loc.TuNgay = new(2024, 2, 28);
        loc.DenNgay = new(2024, 3, 1);
        ChuongTrinh.XacNhan(dich_vu.TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet).CacDong.Count == 3, "Include leap day.");
        loc.DenNgay = loc.TuNgay.AddDays(-1);
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet)));
        loc.DenNgay = loc.TuNgay;
        loc.Khoang = "INVALID";
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet)));

        // XLS giữ số tiền dạng số: đối chiếu qua bộ đọc BIFF8 có sẵn, không chỉ kiểm tra tồn tại tệp.
        string tep_duong_dan = Path.Combine(Path.GetTempPath(), $"ProjectStatistics_{Guid.NewGuid():N}.xls");
        try
        {
            new XuatThongKeDuAnExcelBUS().XuatXLS(tep_duong_dan, quy);
            var bo_ma_hoa = typeof(XuatThongKeDuAnExcelBUS).Assembly.GetType("BUS.BoMaHoaSoTinhXLS")!;
            var doc = bo_ma_hoa.GetMethod("DocCacDongXLS", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
            var cac_dong = (List<List<string>>)doc.Invoke(null, [tep_duong_dan])!;
            ChuongTrinh.XacNhan(cac_dong[3][0] == "Quý 1" && decimal.Parse(cac_dong[3][1]) == 100 &&
                cac_dong[^1][0] == "TỔNG CỘNG" && decimal.Parse(cac_dong[^1][1]) == 300, "Excel round trip must preserve period values and totals.");
        }
        finally { if (File.Exists(tep_duong_dan)) File.Delete(tep_duong_dan); }
    }
}
