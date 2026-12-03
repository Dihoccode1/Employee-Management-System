using System.Collections;
using System.Text.RegularExpressions;
using DAO;

namespace BUS;

public static class TimKiemBangLuongBUS
{
    private static readonly Regex ma_quy_dinh_trong_ly_do = new(@"\bQDP[0-9]+\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    public static List<BangLuong> TimKiem(ArrayList nguon, BoLocBangLuong loc, string tu_khoa_nhanh = "")
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (!Enum.IsDefined(loc.Ghep)) throw new ArgumentException("Cách ghép điều kiện không hợp lệ.");
        if (!Enum.IsDefined(loc.LyDoPhat)) throw new ArgumentException("Lựa chọn lý do phạt không hợp lệ.");
        string ma_quy_dinh = (loc.MaQuyDinhPhat ?? "").Trim();
        if (loc.LyDoPhat == CachLocLyDoPhat.TheoQuyDinh && (ma_quy_dinh.Length > 25 || !Regex.IsMatch(ma_quy_dinh,@"^QDP[0-9]+$",RegexOptions.IgnoreCase)))
            throw new ArgumentException("Hãy chọn quy định phạt hợp lệ.");
        if (loc.Thang is < 1 or > 12) throw new ArgumentException("Tháng phải từ 1 đến 12.");
        if (loc.Nam is < 1753 or > 9999) throw new ArgumentException("Năm phải từ 1753 đến 9999.");
        if (loc.Quy is < 1 or > 4) throw new ArgumentException("Quý phải từ 1 đến 4.");
        if (loc.Thang is int thang && loc.Quy is int quy && (thang - 1) / 3 + 1 != quy)
            throw new ArgumentException("Tháng đã chọn không thuộc quý đã chọn.");
        foreach (var (so, nhan) in new[] { (loc.PhatTu, "Tiền phạt từ"), (loc.PhatDen, "Tiền phạt đến"),
            (loc.ThucNhanTu, "Lương thực nhận từ"), (loc.ThucNhanDen, "Lương thực nhận đến") })
            if (so is decimal gia_tri) KiemTraDuLieuLuong.KiemTraSo(gia_tri, nhan, KiemTraDuLieuLuong.ToiDaTien);
        if (loc.PhatTu > loc.PhatDen) throw new ArgumentException("Tiền phạt từ không được lớn hơn tiền phạt đến.");
        if (loc.ThucNhanTu > loc.ThucNhanDen) throw new ArgumentException("Lương thực nhận từ không được lớn hơn lương thực nhận đến.");

        string tu_khoa = (loc.TuKhoa ?? "").Trim(), ma_nv = (loc.MaNhanVien ?? "").Trim();
        string trang_thai = (loc.TrangThai ?? "").Trim();
        string nhanh = (tu_khoa_nhanh ?? "").Trim();
        var cac_dieu_kien = new List<Func<BangLuong, bool>>();
        if (tu_khoa.Length > 0) cac_dieu_kien.Add(bl => Chua(VanBan(bl), tu_khoa));
        if (ma_nv.Length > 0) cac_dieu_kien.Add(bl => Chua(bl.MaNhanVien, ma_nv));
        if (trang_thai.Length > 0) cac_dieu_kien.Add(bl => string.Equals(bl.TrangThai.Trim(), trang_thai, StringComparison.OrdinalIgnoreCase));
        if (loc.LyDoPhat != CachLocLyDoPhat.TatCa)
            cac_dieu_kien.Add(bl => KhopLyDoPhat(bl,loc.LyDoPhat,ma_quy_dinh));
        // Tháng/năm/quý là một kỳ; mỗi cặp cận tiền là một khoảng, kể cả khi chọn OR.
        if (loc.Thang.HasValue || loc.Nam.HasValue || loc.Quy.HasValue)
            cac_dieu_kien.Add(bl => (!loc.Thang.HasValue || bl.ThangLuong == loc.Thang)
                && (!loc.Nam.HasValue || bl.NamLuong == loc.Nam) && (!loc.Quy.HasValue || bl.QuyLuong == loc.Quy));
        if (loc.CoPhat is bool co_phat) cac_dieu_kien.Add(bl => co_phat ? bl.TienPhat > 0 : bl.TienPhat == 0);
        if (loc.PhatTu.HasValue || loc.PhatDen.HasValue)
            cac_dieu_kien.Add(bl => (!loc.PhatTu.HasValue || bl.TienPhat >= loc.PhatTu)
                && (!loc.PhatDen.HasValue || bl.TienPhat <= loc.PhatDen));
        if (loc.ThucNhanTu.HasValue || loc.ThucNhanDen.HasValue)
            cac_dieu_kien.Add(bl => (!loc.ThucNhanTu.HasValue || bl.LuongThucNhan >= loc.ThucNhanTu)
                && (!loc.ThucNhanDen.HasValue || bl.LuongThucNhan <= loc.ThucNhanDen));
        if (loc.PhuDinh && cac_dieu_kien.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");

        return nguon.OfType<BangLuong>().Where(bl =>
        {
            bool khop = cac_dieu_kien.Count == 0 || (loc.Ghep == CachGhepTimKiemLuong.TatCa
                ? cac_dieu_kien.All(dk => dk(bl)) : cac_dieu_kien.Any(dk => dk(bl)));
            if (loc.PhuDinh) khop = !khop;
            return khop && (nhanh.Length == 0 || Chua(VanBan(bl), nhanh));
        }).ToList();
    }

    private static bool Chua(string van_ban, string tu) => van_ban.Contains(tu, StringComparison.OrdinalIgnoreCase);
    private static bool KhopLyDoPhat(BangLuong bl, CachLocLyDoPhat kieu, string ma)
    {
        if (bl.TienPhat <= 0) return false;
        var cac_ma = ma_quy_dinh_trong_ly_do.Matches(bl.LyDoPhat);
        return kieu switch
        {
            CachLocLyDoPhat.TheoQuyDinh => string.Equals(bl.MaQuyDinhPhat,ma,StringComparison.OrdinalIgnoreCase)
                || cac_ma.Any(m => string.Equals(m.Value,ma,StringComparison.OrdinalIgnoreCase)),
            CachLocLyDoPhat.NhieuLoi => cac_ma.Count >= 2,
            CachLocLyDoPhat.Khac => string.IsNullOrWhiteSpace(bl.MaQuyDinhPhat) && cac_ma.Count == 0,
            _ => true
        };
    }
    private static string VanBan(BangLuong bl) => $"{bl.Ma} {bl.MaNhanVien} {bl.TenNhanVien} {bl.TrangThai} {bl.MaChamCongThang} {bl.ThangLuong:00}/{bl.NamLuong} {bl.MaQuyDinhPhat} {bl.LyDoPhat}";
}
