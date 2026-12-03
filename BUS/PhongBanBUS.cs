using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

public sealed class PhongBanBUS(PhongBanDAO dao)
{
    public Task<List<PhongBan>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default)
        => dao.LayDanhSachAsync(huy_ma_hieu);

    public Task<string> XemMaTiepTheoAsync(CancellationToken huy_ma_hieu = default)
        => dao.XemMaTiepTheoAsync(huy_ma_hieu);

    // Lọc ArrayList theo các ô riêng, hỗ trợ AND/OR và loại trừ toàn bộ kết quả khớp (NOT).
    public ArrayList TimKiemTheoBoLoc(ArrayList nguon, BoLocPhongBan loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        var cac_tieu_chi = new List<Func<PhongBan, bool>>();
        string ma = loc.Ma.Trim();
        string ten = loc.Ten.Trim();
        string mo_ta = loc.MoTa.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (ten.Length > 0) cac_tieu_chi.Add(muc => muc.Ten.Contains(ten, StringComparison.OrdinalIgnoreCase));
        if (mo_ta.Length > 0) cac_tieu_chi.Add(muc => muc.MoTa.Contains(mo_ta, StringComparison.OrdinalIgnoreCase));
        if (cac_tieu_chi.Count == 0 && loc.LoaiTruKetQuaKhop)
            throw new ArgumentException("Nhập ít nhất một thông tin trước khi chọn Loại trừ kết quả khớp.");
        var ket_qua = new ArrayList();
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not PhongBan phong_ban) continue;
            bool da_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(phong_ban)) : cac_tieu_chi.All(kiem_thu => kiem_thu(phong_ban)));
            if (loc.LoaiTruKetQuaKhop ? !da_khop : da_khop) ket_qua.Add(phong_ban);
        }
        return ket_qua;
    }

    public async Task<string> ThemAsync(PhongBan muc, CancellationToken huy_ma_hieu = default)
    {
        KiemTraVaChuanHoa(muc);

        await dao.ThemAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    public async Task<string> SuaAsync(PhongBan muc, CancellationToken huy_ma_hieu = default)
    {
        KiemTraVaChuanHoa(muc);
        if (!await dao.TonTaiAsync(muc.Ma, huy_ma_hieu))
            throw new InvalidOperationException($"Không tìm thấy phòng ban '{muc.Ma}' để cập nhật.");

        await dao.SuaAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    public Task<string> LuuAsync(PhongBan muc, bool la_sua_che_do = false, CancellationToken huy_ma_hieu = default)
        => la_sua_che_do ? SuaAsync(muc, huy_ma_hieu) : ThemAsync(muc, huy_ma_hieu);

    public Task XoaAsync(string ma, CancellationToken huy_ma_hieu = default)
    {
        if (string.IsNullOrWhiteSpace(ma))
            throw new ArgumentException("Vui lòng chọn mã phòng ban cần xóa.");
        return dao.XoaAsync(ma.Trim(), huy_ma_hieu);
    }

    public ArrayList TimKiem(ArrayList nguon, string? tu_khoa_nhap)
    {
        var ket_qua = new ArrayList();
        string tu_khoa = tu_khoa_nhap?.Trim() ?? string.Empty;
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not PhongBan muc)
                continue;

            if (tu_khoa.Length == 0
                || muc.Ma.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || muc.Ten.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || muc.MoTa.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
            {
                ket_qua.Add(muc);
            }
        }
        return ket_qua;
    }

    private static void KiemTraVaChuanHoa(PhongBan muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        muc.Ten = muc.Ten?.Trim() ?? string.Empty;
        muc.MoTa = muc.MoTa?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(muc.Ten) || muc.Ten.Length > 100)
            throw new ArgumentException("Tên phòng ban bắt buộc và tối đa 100 ký tự.");
        if (muc.MoTa.Length > 500)
            throw new ArgumentException("Mô tả phòng ban tối đa 500 ký tự.");
    }
}
