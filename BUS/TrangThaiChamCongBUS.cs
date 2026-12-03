using System.Collections;
using DAO;

namespace BUS;

// BUS kiểm tra dữ liệu trạng thái trước khi gọi DAO.
public sealed class TrangThaiChamCongBUS(TrangThaiChamCongDAO trang_thai_dao)
{
    public Task<List<TrangThaiChamCong>> LayDanhSachAsync() => trang_thai_dao.LayDanhSachAsync();

    public Task<string> XemMaTiepTheoAsync() => trang_thai_dao.XemMaTiepTheoAsync();

    public Task<string> LuuAsync(TrangThaiChamCong trang_thai)
    {
        if (trang_thai.Ma is null)
            throw new ArgumentException("Mã trạng thái không hợp lệ.");

        string trang_thai_ten = trang_thai.ChamCongTrangThai.Trim();
        string mo_ta = trang_thai.MoTa.Trim();
        if (trang_thai_ten.Length is 0 or > 50)
            throw new ArgumentException("Tên trạng thái phải có từ 1 đến 50 ký tự.");
        if (mo_ta.Length > 500)
            throw new ArgumentException("Mô tả tối đa 500 ký tự.");

        return trang_thai_dao.LuuAsync(trang_thai.Ma, trang_thai_ten, mo_ta);
    }

    public Task XoaAsync(string trang_thai_ma)
    {
        if (string.IsNullOrWhiteSpace(trang_thai_ma))
            throw new ArgumentException("Hãy chọn trạng thái cần xóa.");

        return trang_thai_dao.XoaAsync(trang_thai_ma);
    }

    public List<TrangThaiChamCong> TimKiemTheoBoLoc(ArrayList nguon, BoLocTrangThaiChamCong loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        var cac_tieu_chi = new List<Func<TrangThaiChamCong, bool>>();
        string ma = loc.Ma.Trim(), ten = loc.Ten.Trim(), mo_ta = loc.MoTa.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (ten.Length > 0) cac_tieu_chi.Add(muc => loc.LuaChonChinhXac?string.Equals(muc.ChamCongTrangThai,ten,StringComparison.OrdinalIgnoreCase):muc.ChamCongTrangThai.Contains(ten, StringComparison.OrdinalIgnoreCase));
        if (mo_ta.Length > 0) cac_tieu_chi.Add(muc => muc.MoTa.Contains(mo_ta, StringComparison.OrdinalIgnoreCase));
        if (loc.LoaiTruKetQuaKhop && cac_tieu_chi.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return nguon.OfType<TrangThaiChamCong>().Where(muc =>
        {
            bool cac_ket_qua_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(muc)) : cac_tieu_chi.All(kiem_thu => kiem_thu(muc)));
            return loc.LoaiTruKetQuaKhop ? !cac_ket_qua_khop : cac_ket_qua_khop;
        }).ToList();
    }

    public List<TrangThaiChamCong> TimKiem(ArrayList nguon, string tu_khoa_nhap)
    {
        string tu_khoa = tu_khoa_nhap.Trim();
        return nguon.Cast<TrangThaiChamCong>()
            .Where(trang_thai => trang_thai.Ma.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                             trang_thai.ChamCongTrangThai.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                             trang_thai.MoTa.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
