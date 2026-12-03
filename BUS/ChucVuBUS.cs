using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

public sealed class ChucVuBUS(ChucVuDAO dao)
{
    public Task<List<ChucVu>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default)
        => dao.LayDanhSachAsync(huy_ma_hieu);

    public Task<string> XemMaTiepTheoAsync(CancellationToken huy_ma_hieu = default)
        => dao.XemMaTiepTheoAsync(huy_ma_hieu);

    // Khoảng phụ cấp là một tiêu chí hoàn chỉnh để kết hợp OR vẫn giữ đúng hai cận.
    public ArrayList TimKiemTheoBoLoc(ArrayList nguon, BoLocChucVu loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.PhuCapTu < 0 || loc.PhuCapDen < 0)
            throw new ArgumentException("Phụ cấp cần tìm phải lớn hơn hoặc bằng 0.");
        if (loc.PhuCapTu > loc.PhuCapDen)
            throw new ArgumentException("Phụ cấp từ không được lớn hơn Phụ cấp đến.");
        var cac_tieu_chi = new List<Func<ChucVu, bool>>();
        string ma = loc.Ma.Trim();
        string ten = loc.Ten.Trim();
        string mo_ta = loc.MoTa.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (ten.Length > 0) cac_tieu_chi.Add(muc => muc.Ten.Contains(ten, StringComparison.OrdinalIgnoreCase));
        if (mo_ta.Length > 0) cac_tieu_chi.Add(muc => muc.MoTa.Contains(mo_ta, StringComparison.OrdinalIgnoreCase));
        if (loc.PhuCapTu.HasValue || loc.PhuCapDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.PhuCapTu.HasValue || muc.SoTienPhuCap >= loc.PhuCapTu.Value)
                && (!loc.PhuCapDen.HasValue || muc.SoTienPhuCap <= loc.PhuCapDen.Value));
        if (cac_tieu_chi.Count == 0 && loc.LoaiTruKetQuaKhop)
            throw new ArgumentException("Nhập ít nhất một thông tin trước khi chọn Loại trừ kết quả khớp.");
        var ket_qua = new ArrayList();
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not ChucVu chuc_vu) continue;
            bool da_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(chuc_vu)) : cac_tieu_chi.All(kiem_thu => kiem_thu(chuc_vu)));
            if (loc.LoaiTruKetQuaKhop ? !da_khop : da_khop) ket_qua.Add(chuc_vu);
        }
        return ket_qua;
    }

    public async Task<string> ThemAsync(ChucVu muc, CancellationToken huy_ma_hieu = default)
    {
        KiemTraVaChuanHoa(muc);

        await dao.ThemAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    public async Task<string> SuaAsync(ChucVu muc, CancellationToken huy_ma_hieu = default)
    {
        KiemTraVaChuanHoa(muc);
        if (!await dao.TonTaiAsync(muc.Ma, huy_ma_hieu))
            throw new InvalidOperationException($"Không tìm thấy chức vụ '{muc.Ma}' để cập nhật.");

        await dao.SuaAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    public Task<string> LuuAsync(ChucVu muc, bool la_sua_che_do = false, CancellationToken huy_ma_hieu = default)
        => la_sua_che_do ? SuaAsync(muc, huy_ma_hieu) : ThemAsync(muc, huy_ma_hieu);

    public Task XoaAsync(string ma, CancellationToken huy_ma_hieu = default)
    {
        if (string.IsNullOrWhiteSpace(ma))
            throw new ArgumentException("Vui lòng chọn mã chức vụ cần xóa.");
        return dao.XoaAsync(ma.Trim(), huy_ma_hieu);
    }

    public ArrayList TimKiem(ArrayList nguon, string? tu_khoa_nhap)
    {
        var ket_qua = new ArrayList();
        string tu_khoa = tu_khoa_nhap?.Trim() ?? string.Empty;
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not ChucVu muc)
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

    private static void KiemTraVaChuanHoa(ChucVu muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        muc.Ten = muc.Ten?.Trim() ?? string.Empty;
        muc.MoTa = muc.MoTa?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(muc.Ten) || muc.Ten.Length > 100)
            throw new ArgumentException("Tên chức vụ bắt buộc và tối đa 100 ký tự.");
        if (muc.MoTa.Length > 500)
            throw new ArgumentException("Mô tả chức vụ tối đa 500 ký tự.");
        if (muc.SoTienPhuCap < 0 || muc.SoTienPhuCap != decimal.Round(muc.SoTienPhuCap, 2))
            throw new ArgumentException("Phụ cấp chức vụ phải lớn hơn hoặc bằng 0 và tối đa 2 chữ số thập phân.");
    }
}
