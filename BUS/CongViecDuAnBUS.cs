using System.Collections;
using DAO;

namespace BUS;

public sealed class CongViecDuAnBUS
{
    private readonly ICongViecDuAnDAO _dao;

    public CongViecDuAnBUS(ICongViecDuAnDAO dao)
    {
        _dao = dao;
    }

    public Task<List<CongViecDuAn>> LayDanhSachAsync()
    {
        return _dao.LayDanhSachAsync();
    }

    public Task<string> XemMaTiepTheoAsync() => _dao.XemMaTiepTheoAsync();

    public async Task<string> LuuAsync(CongViecDuAn muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        KiemTraDuLieuDuAn.KiemTraMaBanGhi(muc.Ma);
        if(string.IsNullOrEmpty(muc.Ma))
        {
            if(muc.NgayHoanThanh is DateTime hoan_thanh) KiemTraKyThemMoi.Ngay(hoan_thanh,"Ngày hoàn thành công việc");
        }
        muc.TrangThai = KiemTraDuLieuDuAn.BatBuocVanBan(muc.TrangThai, "trạng thái", 50);
        KiemTraDuLieuDuAn.KiemTraMaBatBuoc(muc.MaChiTietDuAn, "chi tiết dự án");
        muc.Ten = KiemTraDuLieuDuAn.BatBuocVanBan(muc.Ten, "tên công việc", 200);
        muc.MoTa = KiemTraDuLieuDuAn.TuyChonVanBan(muc.MoTa, "mô tả", 2000);
        muc.Loai = KiemTraDuLieuDuAn.TuyChonVanBan(muc.Loai, "loại công việc", 100);
        muc.DoUuTien = KiemTraDuLieuDuAn.TuyChonVanBan(muc.DoUuTien, "mức độ ưu tiên", 50);
        muc.GhiChu = KiemTraDuLieuDuAn.TuyChonVanBan(muc.GhiChu, "ghi chú", 2000);
        KiemTraDuLieuDuAn.KiemTraSo(muc.GioDuKien, "Số giờ dự kiến", 99999999.99m);
        KiemTraDuLieuDuAn.KiemTraSo(muc.PhanTramHoanThanh, "Tiến độ", 100);
        KiemTraDuLieuDuAn.CacNgay(muc.NgayBatDau, muc.HanHoanThanh, muc.NgayHoanThanh);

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

    // Mỗi khoảng số/ngày là một tiêu chí, giữ đúng hai cận khi ghép OR.
    public List<CongViecDuAn> TimKiemTheoBoLoc(ArrayList nguon, BoLocCongViecDuAn loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.TienDoTu.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.TienDoTu.Value, "Tiến độ từ", 100);
        if (loc.TienDoDen.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.TienDoDen.Value, "Tiến độ đến", 100);
        if (loc.TienDoTu > loc.TienDoDen) throw new ArgumentException("Tiến độ từ không được lớn hơn Tiến độ đến.");
        if (loc.BatDauTu?.Date > loc.BatDauDen?.Date) throw new ArgumentException("Ngày bắt đầu từ không được sau ngày đến.");
        var cac_tieu_chi = new List<Func<CongViecDuAn, bool>>();
        string ma = loc.Ma.Trim(), ten = loc.Ten.Trim(), chi_tiet_ma = loc.MaChiTietDuAn.Trim();
        string loai = loc.Loai.Trim(), do_uu_tien = loc.DoUuTien.Trim(), trang_thai = loc.TrangThai.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (ten.Length > 0) cac_tieu_chi.Add(muc => muc.Ten.Contains(ten, StringComparison.OrdinalIgnoreCase));
        if (chi_tiet_ma.Length > 0) cac_tieu_chi.Add(muc => muc.MaChiTietDuAn == chi_tiet_ma);
        if (loai.Length > 0) cac_tieu_chi.Add(muc => loc.LuaChonChinhXac?string.Equals(muc.Loai,loai,StringComparison.OrdinalIgnoreCase):muc.Loai.Contains(loai, StringComparison.OrdinalIgnoreCase));
        if (do_uu_tien.Length > 0) cac_tieu_chi.Add(muc => loc.LuaChonChinhXac?string.Equals(muc.DoUuTien,do_uu_tien,StringComparison.OrdinalIgnoreCase):muc.DoUuTien.Contains(do_uu_tien, StringComparison.OrdinalIgnoreCase));
        if (trang_thai.Length > 0) cac_tieu_chi.Add(muc => loc.LuaChonChinhXac?string.Equals(muc.TrangThai,trang_thai,StringComparison.OrdinalIgnoreCase):muc.TrangThai.Contains(trang_thai, StringComparison.OrdinalIgnoreCase));
        if (loc.TienDoTu.HasValue || loc.TienDoDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.TienDoTu.HasValue || muc.PhanTramHoanThanh >= loc.TienDoTu.Value)
                && (!loc.TienDoDen.HasValue || muc.PhanTramHoanThanh <= loc.TienDoDen.Value));
        if (loc.BatDauTu.HasValue || loc.BatDauDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.BatDauTu.HasValue || muc.NgayBatDau.Date >= loc.BatDauTu.Value.Date)
                && (!loc.BatDauDen.HasValue || muc.NgayBatDau.Date <= loc.BatDauDen.Value.Date));
        if (loc.LoaiTruKetQuaKhop && cac_tieu_chi.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return nguon.OfType<CongViecDuAn>().Where(muc =>
        {
            bool cac_ket_qua_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(muc)) : cac_tieu_chi.All(kiem_thu => kiem_thu(muc)));
            return loc.LoaiTruKetQuaKhop ? !cac_ket_qua_khop : cac_ket_qua_khop;
        }).ToList();
    }

    public List<CongViecDuAn> TimKiem(ArrayList nguon, string tu_khoa)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        tu_khoa = tu_khoa.Trim();
        var ket_qua = new List<CongViecDuAn>();
        foreach (CongViecDuAn muc in nguon)
        {
            if (muc.Ma.ToString().Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TrangThai.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.Ten.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenDuAn.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.Loai.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.DoUuTien.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(muc);
        }
        return ket_qua;
    }
}
