using DAO;
using System.Globalization;

namespace BUS;

// Một quy tắc tổng hợp cho bảng, số tổng, biểu đồ và tệp xuất.
public sealed class ThongKeBUS(ThongKeDAO dao, ThongKeDuAnBUS du_an_dich_vu)
{
    public static IReadOnlyList<DinhNghiaBaoCaoThongKe> CacBaoCao { get; } =
    [
        new("PROJECT", "Ngân sách, phụ cấp, thưởng dự án", "đ", ["Ngân sách", "Phụ cấp", "Thưởng"]),
        new("PAYROLL", "Bảng lương theo kỳ", "đ", ["Lương thực nhận", "Đã chi trả", "Chưa chi trả"], HangThang: true),
        new("PAYROLL_DEPARTMENT", "Bảng lương theo phòng ban", "đ", ["Lương thực nhận", "Tiền thưởng", "Phụ cấp"], HangThang: true, TheoPhongBan: true),
        new("EMPLOYEES", "Nhân viên tuyển mới theo phòng ban", "người", ["Tuyển mới", "Còn hoạt động", "Ngừng hoạt động"], TheoPhongBan: true),
        new("ATTENDANCE", "Chấm công tháng", "ngày công", ["Đi làm", "Nghỉ hưởng lương", "Nghỉ không lương"], HangThang: true)
    ];

    public static DinhNghiaBaoCaoThongKe LayDinhNghia(string bao_cao_loai) => CacBaoCao.FirstOrDefault(muc => muc.Khoa == bao_cao_loai)
        ?? throw new ArgumentException("Chọn loại thống kê hợp lệ.");

    public async Task<BangThongKe> LayBangThongKeAsync(string bao_cao_loai, BoLocBangThongKeDuAn loc,
        CancellationToken huy_ma_hieu = default)
    {
        var dinh_nghia = LayDinhNghia(bao_cao_loai);
        KiemTraLoc(dinh_nghia, loc);
        if (bao_cao_loai == "PROJECT")
            return TuDuAn(await du_an_dich_vu.LayBangThongKeAsync(loc, huy_ma_hieu));
        var nguon = await dao.DocAsync(bao_cao_loai, huy_ma_hieu);
        return TaoBangThongKe(bao_cao_loai, loc, nguon);
    }

    // Hàm thuần giúp kiểm tra nghiệp vụ mà không ghi dữ liệu vào cơ sở dữ liệu.
    public BangThongKe TaoBangThongKe(string bao_cao_loai, BoLocBangThongKeDuAn loc, NguonDuLieuThongKe nguon)
    {
        var dinh_nghia = LayDinhNghia(bao_cao_loai);
        KiemTraLoc(dinh_nghia, loc);
        ArgumentNullException.ThrowIfNull(nguon);
        if (bao_cao_loai == "PROJECT") throw new ArgumentException("Thống kê dự án dùng nguồn ProjectStatisticsService.");
        var cac_nhan_xet = TaoCacNhanXet(bao_cao_loai, nguon).ToList();
        var trong_khoang = cac_nhan_xet.Where(muc => TrongKhoang(muc, loc.TuNgay.Date, loc.DenNgay.Date, dinh_nghia.HangThang)).ToList();
        var trong_nam = cac_nhan_xet.Where(muc => TrongKhoang(muc, new(loc.Nam, 1, 1), new(loc.Nam, 12, 31), dinh_nghia.HangThang)).ToList();
        string khoang = loc.Khoang.Trim().ToUpperInvariant();
        var cac_dong = new List<DongBangThongKe>();
        if (dinh_nghia.TheoPhongBan)
        {
            foreach (var nhom in trong_khoang.GroupBy(muc => (muc.NhomKhoa, muc.NhomTen)).OrderBy(muc => muc.Key.NhomKhoa, StringComparer.Ordinal))
                cac_dong.Add(TongDong(nhom.Key.NhomTen, nhom));
        }
        else
        {
            var cac_ky = trong_khoang.GroupBy(muc => KyBatDau(muc.Ngay, khoang)).ToDictionary(nhom => nhom.Key, nhom => nhom.ToList());
            for (DateTime ky = KyBatDau(loc.TuNgay, khoang); ky <= loc.DenNgay.Date; ky = TiepTheoKy(ky, khoang))
                cac_dong.Add(TongDong(KyNhan(ky, khoang, loc.TuNgay.Year != loc.DenNgay.Year), cac_ky.GetValueOrDefault(ky) ?? []));
        }
        return new BangThongKe
        {
            BaoCaoLoai = bao_cao_loai,
            TieuDe = dinh_nghia.TieuDe,
            DonVi = dinh_nghia.DonVi,
            SoDinhDang = bao_cao_loai is "ATTENDANCE" or "PAYROLL" or "PAYROLL_DEPARTMENT" ? "N2" : "N0",
            CacCot = dinh_nghia.CacCot,
            NhomTieuDe = dinh_nghia.TheoPhongBan ? "Phòng ban" : "Kỳ",
            KhoangTieuDe = dinh_nghia.TheoPhongBan ? "phòng ban" : KhoangTieuDe(khoang),
            NgayCoSo = bao_cao_loai switch
            {
                "PAYROLL" => "Theo kỳ lương; lấy trọn tháng giao khoảng lọc. Chưa chi trả: mọi trạng thái khác Đã chi trả.",
                "PAYROLL_DEPARTMENT" => "Theo kỳ lương, lấy trọn tháng giao khoảng lọc; phòng ban hiện tại. Thưởng gồm lễ/Tết + dự án; phụ cấp gồm cả 3 khoản.",
                "EMPLOYEES" => "Theo ngày vào làm; nhóm theo phòng ban và cờ hoạt động hiện tại, không phải lịch sử biến động nhân sự.",
                "ATTENDANCE" => "Tổng từ Chấm công tháng; lấy trọn tháng giao khoảng lọc, không cộng thêm ngày nghỉ có phép/không phép lần nữa.",
                _ => throw new ArgumentException("Loại thống kê không hợp lệ.")
            },
            Nam = loc.Nam,
            TuNgay = loc.TuNgay.Date,
            DenNgay = loc.DenNgay.Date,
            NamCacTong = CacTong(trong_nam),
            KhoangCacTong = CacTong(trong_khoang),
            CacDong = cac_dong,
            NguonSoLuong = trong_khoang.Count
        };
    }

    private static IEnumerable<NhanXet> TaoCacNhanXet(string bao_cao_loai, NguonDuLieuThongKe nguon)
    {
        if (bao_cao_loai is "PAYROLL" or "PAYROLL_DEPARTMENT")
        {
            var danh_sach_nhan_vien = nguon.DanhSachNhanVien.ToDictionary(muc => muc.Ma);
            foreach (var muc in nguon.BangLuong)
            {
                DateTime ngay = ThangNgay(muc.NamLuong, muc.ThangLuong, muc.Ma);
                danh_sach_nhan_vien.TryGetValue(muc.MaNhanVien, out var nhan_vien);
                var (khoa, ten) = PhongBan(nhan_vien);
                bool huong_luong = string.Equals(muc.TrangThai.Trim(), "Đã chi trả", StringComparison.OrdinalIgnoreCase);
                yield return bao_cao_loai == "PAYROLL"
                    ? new(ngay, khoa, ten, muc.LuongThucNhan, huong_luong ? muc.LuongThucNhan : 0, huong_luong ? 0 : muc.LuongThucNhan)
                    : new(ngay, khoa, ten, muc.LuongThucNhan, muc.ThuongLeTet + muc.ThuongDuAn,
                        muc.PhuCapChucVu + muc.PhuCapThamNien + muc.PhuCapDuAn);
            }
        }
        else if (bao_cao_loai == "EMPLOYEES")
        {
            foreach (var muc in nguon.DanhSachNhanVien)
            {
                var (khoa, ten) = PhongBan(muc);
                yield return new(muc.NgayVaoLam, khoa, ten, 1, muc.DangHoatDong ? 1 : 0, muc.DangHoatDong ? 0 : 1);
            }
        }
        else if (bao_cao_loai == "ATTENDANCE")
        {
            foreach (var muc in nguon.ChamCong)
                yield return new(ThangNgay(muc.Nam, muc.Thang, muc.Ma), "", "", muc.NgayDiLam, muc.NgayNghiHuongLuong, muc.NgayNghiKhongLuong);
        }
    }

    private static (string Key, string Name) PhongBan(NhanVien? nhan_vien) => string.IsNullOrWhiteSpace(nhan_vien?.MaPhongBan)
        ? ("", "Chưa phân phòng") : (nhan_vien.MaPhongBan, $"{nhan_vien.MaPhongBan} - {nhan_vien.TenPhongBan}");

    private static DateTime ThangNgay(int nam, int thang, string id)
    {
        if (nam is < 1900 or > 2200 || thang is < 1 or > 12)
            throw new InvalidOperationException($"Bản ghi {id} có tháng/năm không hợp lệ. Hãy sửa dữ liệu trước khi thống kê.");
        return new DateTime(nam, thang, 1);
    }

    private static bool TrongKhoang(NhanXet muc, DateTime tu_ngay, DateTime den_ngay, bool hang_thang) =>
        muc.Ngay.Date <= den_ngay && (hang_thang ? muc.Ngay.AddMonths(1).AddDays(-1).Date : muc.Ngay.Date) >= tu_ngay;

    private static DongBangThongKe TongDong(string nhan, IEnumerable<NhanXet> cac_muc)
    {
        var cac_tong = CacTong(cac_muc);
        return new() { Nhan = nhan, Dau = cac_tong[0], ThuHai = cac_tong[1], ThuBa = cac_tong[2] };
    }
    private static decimal[] CacTong(IEnumerable<NhanXet> cac_muc)
    {
        decimal[] cac_tong = new decimal[3];
        foreach (var muc in cac_muc) { cac_tong[0] += muc.Dau; cac_tong[1] += muc.ThuHai; cac_tong[2] += muc.ThuBa; }
        return cac_tong;
    }

    private static void KiemTraLoc(DinhNghiaBaoCaoThongKe dinh_nghia, BoLocBangThongKeDuAn loc)
    {
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.Nam is < 1900 or > 2200 || loc.TuNgay.Year is < 1900 or > 2200 || loc.DenNgay.Year is < 1900 or > 2200)
            throw new ArgumentException("Năm thống kê phải từ 1900 đến 2200.");
        if (loc.DenNgay.Date < loc.TuNgay.Date) throw new ArgumentException("Đến ngày phải lớn hơn hoặc bằng Từ ngày.");
        string khoang = loc.Khoang?.Trim().ToUpperInvariant() ?? "";
        if (khoang is not ("DAY" or "MONTH" or "QUARTER" or "YEAR")) throw new ArgumentException("Chọn kỳ thống kê hợp lệ.");
        if (dinh_nghia.HangThang && khoang == "DAY") throw new ArgumentException("Dữ liệu lưu theo tháng. Hãy chọn tháng, quý hoặc năm.");
    }

    private static BangThongKe TuDuAn(BangThongKeDuAn du_an) => new()
    {
        BaoCaoLoai = "PROJECT",
        TieuDe = CacBaoCao[0].TieuDe,
        CacCot = CacBaoCao[0].CacCot,
        NgayCoSo = "Theo ngày bắt đầu dự án; phụ cấp/thưởng lấy từ chi tiết dự án.",
        KhoangTieuDe = du_an.KhoangTieuDe,
        Nam = du_an.Nam,
        TuNgay = du_an.TuNgay,
        DenNgay = du_an.DenNgay,
        NamCacTong = [du_an.NamTongHop.TongNganSach, du_an.NamTongHop.TongPhuCap, du_an.NamTongHop.TongThuong],
        KhoangCacTong = [du_an.KhoangTongHop.TongNganSach, du_an.KhoangTongHop.TongPhuCap, du_an.KhoangTongHop.TongThuong],
        NguonSoLuong = du_an.CacDong.Sum(dong => dong.DuAnSoLuong),
        DuAnTongHop = du_an.KhoangTongHop,
        CacDong = du_an.CacDong.Select(dong => new DongBangThongKe { Nhan = dong.KyTen, Dau = dong.NganSach, ThuHai = dong.PhuCap, ThuBa = dong.Thuong }).ToList()
    };

    private static DateTime KyBatDau(DateTime ngay, string khoang) => khoang switch
    {
        "DAY" => ngay.Date,
        "MONTH" => new(ngay.Year, ngay.Month, 1),
        "QUARTER" => new(ngay.Year, (ngay.Month - 1) / 3 * 3 + 1, 1),
        _ => new(ngay.Year, 1, 1)
    };
    private static DateTime TiepTheoKy(DateTime ngay, string khoang) => khoang switch
    {
        "DAY" => ngay.AddDays(1),
        "MONTH" => ngay.AddMonths(1),
        "QUARTER" => ngay.AddMonths(3),
        _ => ngay.AddYears(1)
    };
    private static string KyNhan(DateTime ngay, string khoang, bool nhieu_cac_nam) => khoang switch
    {
        "DAY" => ngay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        "MONTH" => $"Tháng {ngay.Month:00}" + (nhieu_cac_nam ? $"/{ngay.Year}" : ""),
        "QUARTER" => $"Quý {(ngay.Month - 1) / 3 + 1}" + (nhieu_cac_nam ? $"/{ngay.Year}" : ""),
        _ => ngay.Year.ToString(CultureInfo.InvariantCulture)
    };
    private static string KhoangTieuDe(string khoang) => khoang switch { "DAY" => "ngày", "MONTH" => "tháng", "QUARTER" => "quý", _ => "năm" };
    private sealed record NhanXet(DateTime Ngay, string NhomKhoa, string NhomTen, decimal Dau, decimal ThuHai, decimal ThuBa);
}
