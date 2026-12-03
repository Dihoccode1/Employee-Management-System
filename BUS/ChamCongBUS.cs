using System.Collections;
using DAO;

namespace BUS;

public sealed class ChamCongBUS(ChamCongDAO cham_cong_dao)
{
    public Task<List<ChamCong>> LayDanhSachAsync() => cham_cong_dao.LayDanhSachAsync();

    public Task<string> XemMaTiepTheoAsync() => cham_cong_dao.XemMaTiepTheoAsync();

    public Task<string> LuuAsync(ChamCong ban_ghi)
    {
        if (ban_ghi.Ma is null || string.IsNullOrWhiteSpace(ban_ghi.MaNhanVien) || string.IsNullOrWhiteSpace(ban_ghi.MaTrangThaiChamCong))
            throw new ArgumentException("Hãy chọn nhân viên và trạng thái chấm công.");
        if (ban_ghi.NgayLamViec == default)
            throw new ArgumentException("Ngày chấm công không hợp lệ.");
        if(string.IsNullOrEmpty(ban_ghi.Ma)) KiemTraKyThemMoi.Ngay(ban_ghi.NgayLamViec,"Ngày chấm công");

        // Kiểu TIME của SQL Server chỉ lưu thời điểm trong một ngày.
        if (ban_ghi.GioVao < TimeSpan.Zero || ban_ghi.GioVao >= TimeSpan.FromDays(1) ||
            ban_ghi.GioRa < TimeSpan.Zero || ban_ghi.GioRa >= TimeSpan.FromDays(1))
            throw new ArgumentException("Giờ vào và giờ ra phải nằm trong ngày.");

        return cham_cong_dao.LuuAsync(ban_ghi);
    }

    public Task XoaAsync(string ban_ghi_ma)
    {
        if (string.IsNullOrWhiteSpace(ban_ghi_ma))
            throw new ArgumentException("Hãy chọn bản ghi chấm công cần xóa.");

        return cham_cong_dao.XoaAsync(ban_ghi_ma);
    }

    // Lọc danh sách đã tải theo yêu cầu tìm kiếm trên ArrayList của môn học.
    public List<ChamCong> TimKiemTheoBoLoc(ArrayList nguon, string trang_thai_ma, BoLocChamCong loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.LamViecTu?.Date > loc.LamViecDen?.Date)
            throw new ArgumentException("Từ ngày không được sau Đến ngày.");
        var cac_tieu_chi = new List<Func<ChamCong, bool>>();
        string ma = loc.Ma.Trim(), nhan_vien = loc.NhanVien.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (nhan_vien.Length > 0) cac_tieu_chi.Add(muc => muc.MaNhanVien.Contains(nhan_vien, StringComparison.OrdinalIgnoreCase)
            || muc.TenNhanVien.Contains(nhan_vien, StringComparison.OrdinalIgnoreCase));
        if (loc.LamViecTu.HasValue || loc.LamViecDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.LamViecTu.HasValue || muc.NgayLamViec.Date >= loc.LamViecTu.Value.Date)
                && (!loc.LamViecDen.HasValue || muc.NgayLamViec.Date <= loc.LamViecDen.Value.Date));
        if (loc.LoaiTruKetQuaKhop && cac_tieu_chi.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        // Trạng thái của bảng chính luôn giới hạn kết quả, kể cả OR/NOT.
        return nguon.OfType<ChamCong>().Where(muc => muc.MaTrangThaiChamCong == trang_thai_ma).Where(muc =>
        {
            bool cac_ket_qua_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(muc)) : cac_tieu_chi.All(kiem_thu => kiem_thu(muc)));
            return loc.LoaiTruKetQuaKhop ? !cac_ket_qua_khop : cac_ket_qua_khop;
        }).ToList();
    }

    public List<ChamCong> TimKiem(ArrayList nguon, string trang_thai_ma, string tu_khoa_nhap)
    {
        string tu_khoa = tu_khoa_nhap.Trim();
        return nguon.Cast<ChamCong>()
            .Where(ban_ghi => ban_ghi.MaTrangThaiChamCong == trang_thai_ma)
            .Where(ban_ghi => ban_ghi.Ma.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                             ban_ghi.MaNhanVien.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                             ban_ghi.TenNhanVien.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                             ban_ghi.NgayLamViec.ToString("dd/MM/yyyy").Contains(tu_khoa, StringComparison.Ordinal))
            .ToList();
    }
}
