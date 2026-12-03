using System.Collections;
using DAO;

namespace BUS;

public sealed class ChiTietDuAnBUS
{
    private readonly IChiTietDuAnDAO _dao;

    public ChiTietDuAnBUS(IChiTietDuAnDAO dao)
    {
        _dao = dao;
    }

    public Task<List<ChiTietDuAn>> LayDanhSachAsync()
    {
        return _dao.LayDanhSachAsync();
    }

    public Task<string> XemMaTiepTheoAsync() => _dao.XemMaTiepTheoAsync();

    public async Task<string> LuuAsync(ChiTietDuAn muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        KiemTraDuLieuDuAn.KiemTraMaBanGhi(muc.Ma);
        muc.TrangThai = KiemTraDuLieuDuAn.BatBuocVanBan(muc.TrangThai, "trạng thái", 50);
        KiemTraDuLieuDuAn.KiemTraMaBatBuoc(muc.MaDuAn, "dự án");
        KiemTraDuLieuDuAn.KiemTraSo(muc.PhanTramHoanThanh, "Tiến độ", 100);
        KiemTraDuLieuDuAn.KiemTraSo(muc.PhuCap, "Phụ cấp", KiemTraDuLieuDuAn.ToiDaTien);
        KiemTraDuLieuDuAn.KiemTraSo(muc.Thuong, "Tiền thưởng", KiemTraDuLieuDuAn.ToiDaTien);

        // Mã rỗng là thêm mới; mã đã có xác định bản ghi cần cập nhật.
        if (string.IsNullOrEmpty(muc.Ma))
            return await _dao.ThemAsync(muc);

        await _dao.SuaAsync(muc);
        return muc.Ma;
    }

    public Task XoaAsync(string id)
    {
        KiemTraDuLieuDuAn.KiemTraMaBatBuoc(id, "bản ghi cần xóa");
        return _dao.XoaAsync(id);
    }

    // Phạm vi dự án luôn bắt buộc, kể cả khi người dùng chọn OR hoặc NOT.
    public List<ChiTietDuAn> TimKiemTheoBoLoc(ArrayList nguon, string du_an_ma, BoLocChiTietDuAn loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.TienDoTu.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.TienDoTu.Value, "Tiến độ từ", 100);
        if (loc.TienDoDen.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.TienDoDen.Value, "Tiến độ đến", 100);
        if (loc.PhuCapTu.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.PhuCapTu.Value, "Phụ cấp từ", KiemTraDuLieuDuAn.ToiDaTien);
        if (loc.PhuCapDen.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.PhuCapDen.Value, "Phụ cấp đến", KiemTraDuLieuDuAn.ToiDaTien);
        if (loc.ThuongTu.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.ThuongTu.Value, "Thưởng từ", KiemTraDuLieuDuAn.ToiDaTien);
        if (loc.ThuongDen.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.ThuongDen.Value, "Thưởng đến", KiemTraDuLieuDuAn.ToiDaTien);
        if (loc.TienDoTu > loc.TienDoDen) throw new ArgumentException("Tiến độ từ không được lớn hơn Tiến độ đến.");
        if (loc.PhuCapTu > loc.PhuCapDen) throw new ArgumentException("Phụ cấp từ không được lớn hơn Phụ cấp đến.");
        if (loc.ThuongTu > loc.ThuongDen) throw new ArgumentException("Thưởng từ không được lớn hơn Thưởng đến.");
        var cac_tieu_chi = new List<Func<ChiTietDuAn, bool>>();
        string ma = loc.Ma.Trim(), trang_thai = loc.TrangThai.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (trang_thai.Length > 0) cac_tieu_chi.Add(muc => loc.LuaChonChinhXac?string.Equals(muc.TrangThai,trang_thai,StringComparison.OrdinalIgnoreCase):muc.TrangThai.Contains(trang_thai, StringComparison.OrdinalIgnoreCase));
        if (loc.TienDoTu.HasValue || loc.TienDoDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.TienDoTu.HasValue || muc.PhanTramHoanThanh >= loc.TienDoTu.Value)
                && (!loc.TienDoDen.HasValue || muc.PhanTramHoanThanh <= loc.TienDoDen.Value));
        if (loc.PhuCapTu.HasValue || loc.PhuCapDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.PhuCapTu.HasValue || muc.PhuCap >= loc.PhuCapTu.Value)
                && (!loc.PhuCapDen.HasValue || muc.PhuCap <= loc.PhuCapDen.Value));
        if (loc.ThuongTu.HasValue || loc.ThuongDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.ThuongTu.HasValue || muc.Thuong >= loc.ThuongTu.Value)
                && (!loc.ThuongDen.HasValue || muc.Thuong <= loc.ThuongDen.Value));
        if (loc.LoaiTruKetQuaKhop && cac_tieu_chi.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        if (string.IsNullOrWhiteSpace(du_an_ma)) return new List<ChiTietDuAn>();
        return nguon.OfType<ChiTietDuAn>().Where(muc => muc.MaDuAn == du_an_ma).Where(muc =>
        {
            bool cac_ket_qua_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(muc)) : cac_tieu_chi.All(kiem_thu => kiem_thu(muc)));
            return loc.LoaiTruKetQuaKhop ? !cac_ket_qua_khop : cac_ket_qua_khop;
        }).ToList();
    }

    public List<ChiTietDuAn> TimKiem(ArrayList nguon, string tu_khoa)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        tu_khoa = tu_khoa.Trim();
        var ket_qua = new List<ChiTietDuAn>();
        foreach (ChiTietDuAn muc in nguon)
        {
            if (muc.Ma.ToString().Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TrangThai.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenDuAn.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(muc);
        }
        return ket_qua;
    }

    /// <summary>Lọc các chi tiết thuộc một dự án trên ArrayList (phục vụ màn hình Main–Sub).</summary>
    public List<ChiTietDuAn> TimTheoDuAn(ArrayList nguon, string du_an_ma, string? tu_khoa = null)
    {
        var ket_qua = new List<ChiTietDuAn>();
        if (string.IsNullOrWhiteSpace(du_an_ma))
            return ket_qua;

        string da_cat_tu_khoa = tu_khoa?.Trim() ?? string.Empty;
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not ChiTietDuAn muc || muc.MaDuAn != du_an_ma)
                continue;

            if (string.IsNullOrEmpty(da_cat_tu_khoa) ||
                muc.Ma.ToString().Contains(da_cat_tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TrangThai.Contains(da_cat_tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenDuAn.Contains(da_cat_tu_khoa, StringComparison.OrdinalIgnoreCase))
            {
                ket_qua.Add(muc);
            }
        }
        return ket_qua;
    }
}
