using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

/// <summary>
/// Nghiệp vụ thống kê ngân sách, phụ cấp và thưởng dự án theo kỳ [D5, D6].
/// </summary>
// Xử lý nghiệp vụ thống kê dự án cho ManHinhThongKeDuAn.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class ThongKeDuAnBUS
{
    private readonly ThongKeDuAnDAO _du_lieu_truy_cap;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo dịch vụ.
    public ThongKeDuAnBUS(ThongKeDuAnDAO dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _du_lieu_truy_cap = dao;
    }

    // Chỉ đọc Projects và ProjectDetails một lần cho cả số tổng và các biểu đồ.
    public async Task<BangThongKeDuAn> LayBangThongKeAsync(
        BoLocBangThongKeDuAn loc, CancellationToken huy_ma_hieu = default)
    {
        KiemTraBangThongKeLoc(loc);
        var danh_sach_du_an = await _du_lieu_truy_cap.LayDuAnAsync(huy_ma_hieu);
        var cac_chi_tiet = await _du_lieu_truy_cap.LayDuAnCacChiTietChoThongKeAsync(huy_ma_hieu);
        return TaoBangThongKe(loc, danh_sach_du_an, cac_chi_tiet);
    }

    public BangThongKeDuAn TaoBangThongKe(BoLocBangThongKeDuAn loc,
        IReadOnlyList<DuAn> danh_sach_du_an, IReadOnlyList<NguonThongKeChiTietDuAn> cac_chi_tiet)
    {
        KiemTraBangThongKeLoc(loc);
        ArgumentNullException.ThrowIfNull(danh_sach_du_an);
        ArgumentNullException.ThrowIfNull(cac_chi_tiet);
        string khoang = loc.Khoang.Trim().ToUpperInvariant();
        DateTime tu_ngay = loc.TuNgay.Date;
        DateTime den_ngay = loc.DenNgay.Date;
        var bao_cao_loc = new BoLocThongKeDuAn
        {
            KyLoai = "DATE_RANGE",
            TuNgay = tu_ngay,
            DenNgay = den_ngay,
            Nam = loc.Nam,
            NganSachNhomTheo = loc.NganSachNhomTheo
        };
        var khoang_tong_hop = TaoTongHop(bao_cao_loc, danh_sach_du_an, cac_chi_tiet);
        var nam_tong_hop = TaoTongHop(new BoLocThongKeDuAn
        {
            KyLoai = "YEAR",
            Nam = loc.Nam,
            NganSachNhomTheo = loc.NganSachNhomTheo
        }, danh_sach_du_an, cac_chi_tiet);

        // Có cả kỳ bằng 0 để bảng thể hiện đúng các khoảng không phát sinh dự án.
        var cac_ky = new SortedDictionary<DateTime, DongThongKeDuAnTheoKy>();
        for (DateTime ky = KyBatDau(tu_ngay, khoang); ky <= den_ngay;
             ky = TiepTheoKy(ky, khoang))
        {
            cac_ky.Add(ky, new DongThongKeDuAnTheoKy
            {
                KyBatDau = ky,
                KyTen = KyTen(ky, khoang, tu_ngay.Year != den_ngay.Year)
            });
        }
        foreach (DuAn du_an in danh_sach_du_an)
        {
            if (!LaTrongKy(du_an.NgayBatDau, tu_ngay, den_ngay))
                continue;
            var dong = cac_ky[KyBatDau(du_an.NgayBatDau, khoang)];
            dong.NganSach += du_an.NganSach;
            dong.DuAnSoLuong++;
        }
        // Tổng hợp chi tiết riêng, tránh cộng ngân sách nhiều lần khi dự án có nhiều chi tiết.
        foreach (NguonThongKeChiTietDuAn chi_tiet in cac_chi_tiet)
        {
            if (!LaTrongKy(chi_tiet.DuAnBatDauNgay, tu_ngay, den_ngay))
                continue;
            var dong = cac_ky[KyBatDau(chi_tiet.DuAnBatDauNgay, khoang)];
            dong.PhuCap += chi_tiet.PhuCap;
            dong.Thuong += chi_tiet.Thuong;
        }
        return new BangThongKeDuAn
        {
            Nam = loc.Nam,
            TuNgay = tu_ngay,
            DenNgay = den_ngay,
            KhoangTieuDe = khoang switch { "DAY" => "ngày", "MONTH" => "tháng", "QUARTER" => "quý", _ => "năm" },
            NamTongHop = nam_tong_hop,
            KhoangTongHop = khoang_tong_hop,
            CacDong = cac_ky.Values.ToList()
        };
    }

    private static void KiemTraBangThongKeLoc(BoLocBangThongKeDuAn loc)
    {
        ArgumentNullException.ThrowIfNull(loc);
        KiemTraNam(loc.Nam);
        KiemTraNam(loc.TuNgay.Year);
        KiemTraNam(loc.DenNgay.Year);
        if (loc.DenNgay.Date < loc.TuNgay.Date)
            throw new ArgumentException("Đến ngày phải lớn hơn hoặc bằng Từ ngày.");
        if (loc.Khoang?.Trim().ToUpperInvariant() is not ("DAY" or "MONTH" or "QUARTER" or "YEAR"))
            throw new ArgumentException("Chọn thống kê theo ngày, tháng, quý hoặc năm.");
    }

    private static DateTime KyBatDau(DateTime ngay, string khoang) => khoang switch
    {
        "DAY" => ngay.Date,
        "MONTH" => new DateTime(ngay.Year, ngay.Month, 1),
        "QUARTER" => new DateTime(ngay.Year, ((ngay.Month - 1) / 3) * 3 + 1, 1),
        _ => new DateTime(ngay.Year, 1, 1)
    };

    private static DateTime TiepTheoKy(DateTime ngay, string khoang) => khoang switch
    {
        "DAY" => ngay.AddDays(1),
        "MONTH" => ngay.AddMonths(1),
        "QUARTER" => ngay.AddMonths(3),
        _ => ngay.AddYears(1)
    };

    private static string KyTen(DateTime ngay, string khoang, bool nhieu_cac_nam) => khoang switch
    {
        "DAY" => ngay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        "MONTH" => nhieu_cac_nam ? $"Tháng {ngay.Month:00}/{ngay.Year}" : $"Tháng {ngay.Month:00}",
        "QUARTER" => nhieu_cac_nam ? $"Quý {(ngay.Month - 1) / 3 + 1}/{ngay.Year}" : $"Quý {(ngay.Month - 1) / 3 + 1}",
        _ => ngay.Year.ToString(CultureInfo.InvariantCulture)
    };

    // TƯ DUY: Nhận kỳ thống kê và yêu cầu hủy, trả về báo cáo từ dữ liệu SQL.
    public async Task<TongHopThongKeDuAn> LayTongHopAsync(
        BoLocThongKeDuAn loc,
        CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Kiểm tra bộ lọc trước khi xác định ngày tính thống kê.
        ArgumentNullException.ThrowIfNull(loc);

        (DateTime? bat_dau_bao_gom, DateTime? ket_thuc_bao_gom, string ky_tieu_de) = PhanGiaiKyKhoang(loc);

        // Bước 2: Lấy dự án và chi tiết riêng để tránh cộng trùng khi nối dữ liệu.
        List<DuAn> tat_ca_danh_sach_du_an = await _du_lieu_truy_cap.LayDuAnAsync(huy_ma_hieu);
        List<NguonThongKeChiTietDuAn> tat_ca_cac_chi_tiet = await _du_lieu_truy_cap.LayDuAnCacChiTietChoThongKeAsync(huy_ma_hieu);

        return TaoTongHop(loc, tat_ca_danh_sach_du_an, tat_ca_cac_chi_tiet, bat_dau_bao_gom, ket_thuc_bao_gom, ky_tieu_de);
    }

    // TƯ DUY: Nhận bộ lọc, dự án và chi tiết đã tải, trả về ba bảng thống kê.
    public TongHopThongKeDuAn TaoTongHop(
        BoLocThongKeDuAn loc,
        IReadOnlyList<DuAn> danh_sach_du_an,
        IReadOnlyList<NguonThongKeChiTietDuAn> cac_chi_tiet)
    {
        // Bước 1: Kiểm tra bộ lọc trước khi xác định ngày tính thống kê.
        ArgumentNullException.ThrowIfNull(loc);
        (DateTime? bat_dau_bao_gom, DateTime? ket_thuc_bao_gom, string ky_tieu_de) = PhanGiaiKyKhoang(loc);
        return TaoTongHop(loc, danh_sach_du_an, cac_chi_tiet, bat_dau_bao_gom, ket_thuc_bao_gom, ky_tieu_de);
    }

    // TƯ DUY: Nhận dữ liệu và kỳ đã kiểm tra, trả về ba bảng thống kê cùng các tổng.
    private static TongHopThongKeDuAn TaoTongHop(
        BoLocThongKeDuAn loc, IReadOnlyList<DuAn> danh_sach_du_an,
        IReadOnlyList<NguonThongKeChiTietDuAn> cac_chi_tiet, DateTime? bat_dau, DateTime? ket_thuc, string ky_tieu_de)
    {
        // Bước 1: Xác định cột dùng để nhóm ngân sách.
        string nhom_theo = (loc.NganSachNhomTheo ?? "DEPARTMENT").Trim().ToUpperInvariant();
        if (nhom_theo != "DEPARTMENT" && nhom_theo != "MANAGER")
        {
            throw new ArgumentException("Tiêu chí nhóm ngân sách phải là Phòng ban (DEPARTMENT) hoặc Người quản lý (MANAGER).");
        }

        bool nhom_theo_phong_ban = nhom_theo == "DEPARTMENT";
        TongHopThongKeDuAn tong_hop = new TongHopThongKeDuAn
        {
            KyTieuDe = ky_tieu_de,
            NganSachTieuChiTieuDe = nhom_theo_phong_ban ? "Phòng ban" : "Người quản lý",
            TaoLucLuc = DateTime.Now
        };

        // Bước 2: Cộng ngân sách riêng với hai khoản lấy từ chi tiết dự án.
        ThemNganSachCacDong(tong_hop, danh_sach_du_an, bat_dau, ket_thuc, nhom_theo_phong_ban);
        ThemDuAnChiTietCacDong(tong_hop, cac_chi_tiet, bat_dau, ket_thuc);
        return tong_hop;
    }

    // TƯ DUY: Nhận dự án trong kỳ và tiêu chí nhóm, điền bảng ngân sách cùng tổng tiền.
    private static void ThemNganSachCacDong(TongHopThongKeDuAn tong_hop, IReadOnlyList<DuAn> danh_sach_du_an,
        DateTime? bat_dau, DateTime? ket_thuc, bool nhom_theo_phong_ban)
    {
        // Bước 1: Gom theo cả mã và tên như dữ liệu gốc, giữ thứ tự xuất hiện của nhóm.
        Dictionary<(string Key, string Name), DongThongKeDuAn> cac_nhom = new();
        List<DongThongKeDuAn> ngan_sach_cac_dong = new List<DongThongKeDuAn>();
        foreach (DuAn du_an in danh_sach_du_an)
        {
            if (LaTrongKy(du_an.NgayBatDau, bat_dau, ket_thuc))
            {
                ThemDuAnNganSach(du_an, tong_hop, nhom_theo_phong_ban, cac_nhom, ngan_sach_cac_dong);
            }
        }

        // Bước 2: Xếp tiền từ cao xuống thấp, cùng số tiền thì xếp theo tên.
        foreach (DongThongKeDuAn dong in ngan_sach_cac_dong.OrderByDescending(dong => dong.SoTien)
                     .ThenBy(dong => dong.NhomTen, StringComparer.OrdinalIgnoreCase))
        {
            tong_hop.NganSachCacDong.Add(dong);
            tong_hop.TongNganSach += dong.SoTien;
        }
    }

    // TƯ DUY: Nhận một dự án và cộng ngân sách vào nhóm phòng ban hoặc người quản lý.
    private static void ThemDuAnNganSach(DuAn du_an, TongHopThongKeDuAn tong_hop,
        bool nhom_theo_phong_ban, Dictionary<(string Key, string Name), DongThongKeDuAn> cac_nhom,
        List<DongThongKeDuAn> ngan_sach_cac_dong)
    {
        // Bước 1: Tạo mã và tên nhóm phù hợp với tiêu chí đã chọn.
        string nhom_khoa = $"DEPT:{du_an.MaPhongBan}";
        string nhom_ten = string.IsNullOrWhiteSpace(du_an.TenPhongBan) ? $"Phòng #{du_an.MaPhongBan}" : du_an.TenPhongBan;
        if (!nhom_theo_phong_ban)
        {
            nhom_khoa = $"MGR:{du_an.QuanLyMa}";
            nhom_ten = string.IsNullOrWhiteSpace(du_an.TenQuanLy) ? $"NV #{du_an.QuanLyMa}" : du_an.TenQuanLy;
        }

        // Bước 2: Tạo dòng khi gặp nhóm lần đầu, rồi cộng số dự án và tiền.
        if (!cac_nhom.TryGetValue((nhom_khoa, nhom_ten), out DongThongKeDuAn? dong))
        {
            dong = new DongThongKeDuAn
            {
                KyTen = tong_hop.KyTieuDe,
                TieuChiNhan = tong_hop.NganSachTieuChiTieuDe,
                NhomKhoa = nhom_khoa,
                NhomTen = nhom_ten
            };
            cac_nhom.Add((nhom_khoa, nhom_ten), dong);
            ngan_sach_cac_dong.Add(dong);
        }

        dong.MucSoLuong++;
        dong.SoTien += du_an.NganSach;
    }

    // TƯ DUY: Nhận chi tiết dự án và kỳ, điền bảng phụ cấp và thưởng.
    private static void ThemDuAnChiTietCacDong(TongHopThongKeDuAn tong_hop,
        IReadOnlyList<NguonThongKeChiTietDuAn> cac_chi_tiet, DateTime? bat_dau, DateTime? ket_thuc)
    {
        // Bước 1: Lọc theo ngày bắt đầu và gom chi tiết theo cả Ma và tên dự án.
        Dictionary<(string Id, string Name), TongChiTietDuAn> cac_nhom = new();
        List<TongChiTietDuAn> chi_tiet_cac_tong = new List<TongChiTietDuAn>();
        foreach (NguonThongKeChiTietDuAn chi_tiet in cac_chi_tiet)
        {
            if (LaTrongKy(chi_tiet.DuAnBatDauNgay, bat_dau, ket_thuc))
            {
                ThemChiTietSoTien(chi_tiet, cac_nhom, chi_tiet_cac_tong);
            }
        }

        // Bước 2: Hiển thị theo Ma và giữ thứ tự xuất hiện khi các Ma bằng nhau.
        foreach (TongChiTietDuAn nhom in chi_tiet_cac_tong.OrderBy(nhom => nhom.MaDuAn))
        {
            tong_hop.PhuCapCacDong.Add(TaoDuAnChiTietDong(tong_hop.KyTieuDe, nhom, nhom.TongPhuCap));
            tong_hop.TongPhuCap += nhom.TongPhuCap;
            tong_hop.ThuongCacDong.Add(TaoDuAnChiTietDong(tong_hop.KyTieuDe, nhom, nhom.TongThuong));
            tong_hop.TongThuong += nhom.TongThuong;
        }
    }

    // TƯ DUY: Nhận một chi tiết và cộng số tiền vào nhóm dự án của chi tiết đó.
    private static void ThemChiTietSoTien(NguonThongKeChiTietDuAn chi_tiet,
        Dictionary<(string Id, string Name), TongChiTietDuAn> cac_nhom, List<TongChiTietDuAn> chi_tiet_cac_tong)
    {
        // Bước 1: Dùng tên thay thế khi dữ liệu cũ thiếu tên dự án.
        string du_an_ten = string.IsNullOrWhiteSpace(chi_tiet.TenDuAn) ? $"Dự án #{chi_tiet.MaDuAn}" : chi_tiet.TenDuAn;
        if (!cac_nhom.TryGetValue((chi_tiet.MaDuAn, du_an_ten), out TongChiTietDuAn? nhom))
        {
            nhom = new TongChiTietDuAn { MaDuAn = chi_tiet.MaDuAn, TenDuAn = du_an_ten };
            cac_nhom.Add((chi_tiet.MaDuAn, du_an_ten), nhom);
            chi_tiet_cac_tong.Add(nhom);
        }

        // Bước 2: Cộng từng chi tiết đúng một lần vào hai khoản độc lập.
        nhom.MucSoLuong++;
        nhom.TongPhuCap += chi_tiet.PhuCap;
        nhom.TongThuong += chi_tiet.Thuong;
    }

    // TƯ DUY: Nhận kỳ, nhóm dự án và số tiền, trả về một dòng thống kê.
    private static DongThongKeDuAn TaoDuAnChiTietDong(string ky_tieu_de,
        TongChiTietDuAn nhom, decimal so_tien)
    {
        // Bước 1: Định dạng mã và tên dự án theo cách bảng thống kê đang hiển thị.
        return new DongThongKeDuAn
        {
            KyTen = ky_tieu_de,
            TieuChiNhan = "Dự án",
            NhomKhoa = nhom.MaDuAn,
            NhomTen = $"#{nhom.MaDuAn} - {nhom.TenDuAn}",
            MucSoLuong = nhom.MucSoLuong,
            SoTien = so_tien
        };
    }

    // Giữ các tổng chi tiết dùng chung cho hai bảng trong ThemDuAnChiTietCacDong.
    private sealed class TongChiTietDuAn
    {
        public string MaDuAn { get; set; } = string.Empty;
        public string TenDuAn { get; set; } = string.Empty;
        public int MucSoLuong { get; set; }
        public decimal TongPhuCap { get; set; }
        public decimal TongThuong { get; set; }
    }

    // TƯ DUY: Nhận ngày cần xét và các mốc tùy chọn, trả về true nếu ngày thuộc kỳ.
    private static bool LaTrongKy(DateTime dich_ngay, DateTime? bat_dau_bao_gom, DateTime? ket_thuc_bao_gom)
    {
        // Bước 1: So sánh phần ngày với hai mốc đã cung cấp.
        DateTime ngay = dich_ngay.Date;
        if (bat_dau_bao_gom.HasValue && ngay < bat_dau_bao_gom.Value)
            return false;
        if (ket_thuc_bao_gom.HasValue && ngay > ket_thuc_bao_gom.Value)
            return false;
        return true;
    }

    // TƯ DUY: Nhận bộ lọc, trả về ngày đầu, ngày cuối và tên kỳ thống kê.
    private static (DateTime? Start, DateTime? End, string Title) PhanGiaiKyKhoang(BoLocThongKeDuAn loc)
    {
        // Bước 1: Chọn cách tính mốc ngày theo loại kỳ người dùng yêu cầu.
        string ky_loai = (loc.KyLoai ?? "ALL").Trim().ToUpperInvariant();
        switch (ky_loai)
        {
            case "ALL": return (null, null, "Tất cả thời gian");
            case "DATE_RANGE": return DocTuyChinhKy(loc);
            case "MONTH": return DocHangThangKy(loc);
            case "QUARTER": return DocHangQuyKy(loc);
            case "YEAR": return DocHangNamKy(loc);
            default: throw new ArgumentException($"Loại kỳ lọc '{loc.KyLoai}' không hợp lệ.");
        }
    }

    // TƯ DUY: Nhận ngày người dùng chọn, trả về khoảng ngày đã kiểm tra.
    private static (DateTime, DateTime, string) DocTuyChinhKy(BoLocThongKeDuAn loc)
    {
        // Bước 1: Chỉ dùng phần ngày, ngày kết thúc phải từ ngày bắt đầu trở đi.
        DateTime bat_dau = loc.TuNgay.Date;
        DateTime ket_thuc = loc.DenNgay.Date;
        if (ket_thuc < bat_dau)
        {
            throw new ArgumentException("Ngày kết thúc kỳ lọc phải lớn hơn hoặc bằng ngày bắt đầu.");
        }

        return (bat_dau, ket_thuc, $"Từ {bat_dau:dd/MM/yyyy} đến {ket_thuc:dd/MM/yyyy}");
    }

    // TƯ DUY: Nhận tháng và năm trong bộ lọc, trả về khoảng ngày của tháng.
    private static (DateTime, DateTime, string) DocHangThangKy(BoLocThongKeDuAn loc)
    {
        // Bước 1: Kiểm tra năm trước rồi mới kiểm tra tháng.
        KiemTraNam(loc.Nam);
        if (loc.Thang < 1 || loc.Thang > 12)
        {
            throw new ArgumentException("Tháng thống kê phải nằm trong khoảng từ 1 đến 12.");
        }

        // Bước 2: Ngày cuối tháng đứng trước ngày đầu của tháng tiếp theo.
        DateTime bat_dau = new DateTime(loc.Nam, loc.Thang, 1);
        return (bat_dau, bat_dau.AddMonths(1).AddDays(-1), $"Tháng {loc.Thang:00}/{loc.Nam}");
    }

    // TƯ DUY: Nhận quý và năm, trả về khoảng ngày của ba tháng thuộc quý.
    private static (DateTime, DateTime, string) DocHangQuyKy(BoLocThongKeDuAn loc)
    {
        // Bước 1: Kiểm tra năm và quý trước khi tạo ngày.
        KiemTraNam(loc.Nam);
        if (loc.Quy < 1 || loc.Quy > 4)
        {
            throw new ArgumentException("Quý thống kê phải nằm trong khoảng từ 1 đến 4.");
        }

        // Bước 2: Mỗi quý dài ba tháng tính từ tháng đầu của quý.
        int dau_thang = (loc.Quy - 1) * 3 + 1;
        DateTime bat_dau = new DateTime(loc.Nam, dau_thang, 1);
        return (bat_dau, bat_dau.AddMonths(3).AddDays(-1), $"Quý {loc.Quy}/{loc.Nam}");
    }

    // TƯ DUY: Nhận năm trong bộ lọc, trả về khoảng ngày của năm đó.
    private static (DateTime, DateTime, string) DocHangNamKy(BoLocThongKeDuAn loc)
    {
        // Bước 1: Kiểm tra năm rồi dùng mốc 1/1 và 31/12.
        KiemTraNam(loc.Nam);
        return (new DateTime(loc.Nam, 1, 1), new DateTime(loc.Nam, 12, 31), $"Năm {loc.Nam}");
    }

    // TƯ DUY: Nhận năm và báo lỗi nếu vượt khoảng hỗ trợ thống kê.
    private static void KiemTraNam(int nam)
    {
        // Bước 1: Giới hạn năm theo khoảng trên màn hình thống kê.
        if (nam < 1900 || nam > 2200)
            throw new ArgumentException("Năm thống kê phải nằm trong khoảng 1900 - 2200.");
    }
}
