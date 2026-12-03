using System.Collections;
using DAO;

namespace BUS;

// Tìm kiếm trên ArrayList dùng chung cho các màn hình thông tin lương.
public static class TimKiemLuong
{
    public static List<T> TimKiem<T>(ArrayList nguon, BoLocTimKiemLuong loc,
        Func<T, string> van_ban, Func<T, decimal> so_tien)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (!Enum.IsDefined(loc.Ghep) || !Enum.IsDefined(loc.SoSanh))
            throw new ArgumentException("Cách ghép hoặc phép so sánh không hợp lệ.");
        if (loc.GiaTri.HasValue) KiemTraDuLieuLuong.KiemTraSo(loc.GiaTri.Value, "Giá trị cần tìm", KiemTraDuLieuLuong.ToiDaTien);
        if (loc.PhuDinh && string.IsNullOrWhiteSpace(loc.TuKhoa) && !loc.GiaTri.HasValue)
            throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        string tu_khoa = loc.TuKhoa.Trim();
        return nguon.OfType<T>().Where(muc =>
        {
            bool cac_ket_qua_khop_van_ban = van_ban(muc).Contains(tu_khoa, StringComparison.OrdinalIgnoreCase);
            if (loc.GiaTri is not decimal gia_tri)
                return loc.PhuDinh ? !cac_ket_qua_khop_van_ban : cac_ket_qua_khop_van_ban;

            decimal muc_gia_tri = so_tien(muc);
            bool cac_ket_qua_khop_so = loc.SoSanh switch
            {
                ToanTuTimKiemLuong.Bang => muc_gia_tri == gia_tri,
                ToanTuTimKiemLuong.KhongBang => muc_gia_tri != gia_tri,
                ToanTuTimKiemLuong.LonHon => muc_gia_tri > gia_tri,
                ToanTuTimKiemLuong.LonHonHoacBang => muc_gia_tri >= gia_tri,
                ToanTuTimKiemLuong.NhoHon => muc_gia_tri < gia_tri,
                ToanTuTimKiemLuong.NhoHonHoacBang => muc_gia_tri <= gia_tri,
                _ => throw new ArgumentException("Toán tử tìm kiếm không hợp lệ.")
            };
            bool cac_ket_qua_khop = tu_khoa.Length == 0 ? cac_ket_qua_khop_so : loc.Ghep == CachGhepTimKiemLuong.TatCa
                ? cac_ket_qua_khop_van_ban && cac_ket_qua_khop_so
                : cac_ket_qua_khop_van_ban || cac_ket_qua_khop_so;
            return loc.PhuDinh ? !cac_ket_qua_khop : cac_ket_qua_khop;
        }).ToList();
    }
}
