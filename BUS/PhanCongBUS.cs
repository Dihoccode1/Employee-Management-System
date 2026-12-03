using System.Collections;
using DAO;

namespace BUS;

public sealed class PhanCongBUS
{
    private readonly IPhanCongDAO _dao;

    public PhanCongBUS(IPhanCongDAO dao)
    {
        _dao = dao;
    }

    public Task<List<PhanCong>> LayDanhSachAsync()
    {
        return _dao.LayDanhSachAsync();
    }

    public Task<string> XemMaTiepTheoAsync() => _dao.XemMaTiepTheoAsync();

    public async Task<string> LuuAsync(PhanCong muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        KiemTraDuLieuDuAn.KiemTraMaBanGhi(muc.Ma);
        if(string.IsNullOrEmpty(muc.Ma))
        {
            KiemTraKyThemMoi.Ngay(muc.NgayPhanCong,"Ngày phân công");
            if(muc.NgayHoanThanh is DateTime hoan_thanh) KiemTraKyThemMoi.Ngay(hoan_thanh,"Ngày hoàn thành phân công");
        }
        muc.TrangThai = KiemTraDuLieuDuAn.BatBuocVanBan(muc.TrangThai, "trạng thái", 50);
        KiemTraDuLieuDuAn.KiemTraMaBatBuoc(muc.CongViecMa, "công việc");
        KiemTraDuLieuDuAn.KiemTraMaBatBuoc(muc.MaNhanVien, "nhân viên");
        muc.GhiChu = KiemTraDuLieuDuAn.TuyChonVanBan(muc.GhiChu, "ghi chú", 2000);
        KiemTraDuLieuDuAn.KiemTraSo(muc.PhanTramHoanThanh, "Tiến độ", 100);
        KiemTraDuLieuDuAn.KiemTraSo(muc.DiemDongGop, "Điểm đóng góp", 100);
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

    // Lọc ArrayList tại BUS; không dựng câu SQL từ giá trị trên giao diện.
    public List<PhanCong> TimKiemTheoBoLoc(ArrayList nguon, BoLocPhanCong loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.TienDoTu.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.TienDoTu.Value, "Tiến độ từ", 100);
        if (loc.TienDoDen.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.TienDoDen.Value, "Tiến độ đến", 100);
        if (loc.DiemTu.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.DiemTu.Value, "Điểm từ", 100);
        if (loc.DiemDen.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.DiemDen.Value, "Điểm đến", 100);
        if (loc.TienDoTu > loc.TienDoDen) throw new ArgumentException("Tiến độ từ không được lớn hơn Tiến độ đến.");
        if (loc.DiemTu > loc.DiemDen) throw new ArgumentException("Điểm từ không được lớn hơn Điểm đến.");
        if (loc.DuocGiaoTu?.Date > loc.DuocGiaoDen?.Date) throw new ArgumentException("Ngày phân công từ không được sau ngày đến.");
        var cac_tieu_chi = new List<Func<PhanCong, bool>>();
        string ma = loc.Ma.Trim(), cong_viec_ma = loc.CongViecMa.Trim(), nhan_vien_ma = loc.MaNhanVien.Trim(), trang_thai = loc.TrangThai.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (cong_viec_ma.Length > 0) cac_tieu_chi.Add(muc => muc.CongViecMa == cong_viec_ma);
        if (nhan_vien_ma.Length > 0) cac_tieu_chi.Add(muc => muc.MaNhanVien == nhan_vien_ma);
        if (trang_thai.Length > 0) cac_tieu_chi.Add(muc => loc.LuaChonChinhXac?string.Equals(muc.TrangThai,trang_thai,StringComparison.OrdinalIgnoreCase):muc.TrangThai.Contains(trang_thai, StringComparison.OrdinalIgnoreCase));
        if (loc.TienDoTu.HasValue || loc.TienDoDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.TienDoTu.HasValue || muc.PhanTramHoanThanh >= loc.TienDoTu.Value)
                && (!loc.TienDoDen.HasValue || muc.PhanTramHoanThanh <= loc.TienDoDen.Value));
        if (loc.DiemTu.HasValue || loc.DiemDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.DiemTu.HasValue || muc.DiemDongGop >= loc.DiemTu.Value)
                && (!loc.DiemDen.HasValue || muc.DiemDongGop <= loc.DiemDen.Value));
        if (loc.DuocGiaoTu.HasValue || loc.DuocGiaoDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.DuocGiaoTu.HasValue || muc.NgayPhanCong.Date >= loc.DuocGiaoTu.Value.Date)
                && (!loc.DuocGiaoDen.HasValue || muc.NgayPhanCong.Date <= loc.DuocGiaoDen.Value.Date));
        if (loc.LoaiTruKetQuaKhop && cac_tieu_chi.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return nguon.OfType<PhanCong>().Where(muc =>
        {
            bool cac_ket_qua_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(muc)) : cac_tieu_chi.All(kiem_thu => kiem_thu(muc)));
            return loc.LoaiTruKetQuaKhop ? !cac_ket_qua_khop : cac_ket_qua_khop;
        }).ToList();
    }

    public List<PhanCong> TimKiem(ArrayList nguon, string tu_khoa)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        tu_khoa = tu_khoa.Trim();
        var ket_qua = new List<PhanCong>();
        foreach (PhanCong muc in nguon)
        {
            if (muc.Ma.ToString().Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TrangThai.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenCongViec.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenNhanVien.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenDuAn.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(muc);
        }
        return ket_qua;
    }
}
