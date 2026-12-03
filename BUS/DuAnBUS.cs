using System.Collections;
using System.Globalization;
using DAO;

namespace BUS;

public sealed class DuAnBUS
{
    private static readonly string[] _ngay_cac_dinh_dang =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "M/d/yyyy"
    ];

    private readonly IDuAnDAO _dao;

    public DuAnBUS(IDuAnDAO dao)
    {
        _dao = dao;
    }

    public Task<List<DuAn>> LayDanhSachAsync()
    {
        return _dao.LayDanhSachAsync();
    }

    public Task<string> XemMaTiepTheoAsync() => _dao.XemMaTiepTheoAsync();

    public List<DuAn> TimKiemTheoBoLoc(ArrayList nguon, BoLocDuAn loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.NganSachTu.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.NganSachTu.Value, "Ngân sách từ", KiemTraDuLieuDuAn.ToiDaTien);
        if (loc.NganSachDen.HasValue) KiemTraDuLieuDuAn.KiemTraSo(loc.NganSachDen.Value, "Ngân sách đến", KiemTraDuLieuDuAn.ToiDaTien);
        if (loc.NganSachTu > loc.NganSachDen)
            throw new ArgumentException("Ngân sách từ không được lớn hơn Ngân sách đến.");
        if (loc.BatDauTu?.Date > loc.BatDauDen?.Date)
            throw new ArgumentException("Ngày bắt đầu từ không được sau ngày đến.");
        var cac_tieu_chi = new List<Func<DuAn, bool>>();
        string ma = loc.Ma.Trim(), ten = loc.Ten.Trim(), trang_thai = loc.TrangThai.Trim();
        string phong_ban_ma = loc.MaPhongBan.Trim(), quan_ly_ma = loc.QuanLyMa.Trim();
        string mo_ta = loc.MoTa.Trim();
        if (ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(ma, StringComparison.OrdinalIgnoreCase));
        if (ten.Length > 0) cac_tieu_chi.Add(muc => muc.Ten.Contains(ten, StringComparison.OrdinalIgnoreCase));
        if (trang_thai.Length > 0) cac_tieu_chi.Add(muc => loc.LuaChonChinhXac?string.Equals(muc.TrangThai,trang_thai,StringComparison.OrdinalIgnoreCase):muc.TrangThai.Contains(trang_thai, StringComparison.OrdinalIgnoreCase));
        if (mo_ta.Length > 0) cac_tieu_chi.Add(muc => muc.MoTa.Contains(mo_ta, StringComparison.OrdinalIgnoreCase));
        if (phong_ban_ma.Length > 0) cac_tieu_chi.Add(muc => muc.MaPhongBan == phong_ban_ma);
        if (quan_ly_ma.Length > 0) cac_tieu_chi.Add(muc => muc.QuanLyMa == quan_ly_ma);
        // Hai cận của cùng một khoảng luôn được xét cùng nhau, kể cả khi chọn OR.
        if (loc.NganSachTu.HasValue || loc.NganSachDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.NganSachTu.HasValue || muc.NganSach >= loc.NganSachTu.Value)
                && (!loc.NganSachDen.HasValue || muc.NganSach <= loc.NganSachDen.Value));
        if (loc.BatDauTu.HasValue || loc.BatDauDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.BatDauTu.HasValue || muc.NgayBatDau.Date >= loc.BatDauTu.Value.Date)
                && (!loc.BatDauDen.HasValue || muc.NgayBatDau.Date <= loc.BatDauDen.Value.Date));
        if (loc.LoaiTruKetQuaKhop && cac_tieu_chi.Count == 0)
            throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return nguon.OfType<DuAn>().Where(muc =>
        {
            bool cac_ket_qua_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(muc)) : cac_tieu_chi.All(kiem_thu => kiem_thu(muc)));
            return loc.LoaiTruKetQuaKhop ? !cac_ket_qua_khop : cac_ket_qua_khop;
        }).ToList();
    }

    public async Task<string> LuuAsync(DuAn muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        KiemTraDuLieuDuAn.KiemTraMaBanGhi(muc.Ma);
        if(string.IsNullOrEmpty(muc.Ma))
        {
            if(muc.NgayKetThuc is DateTime ket_thuc) KiemTraKyThemMoi.Ngay(ket_thuc,"Ngày kết thúc dự án");
        }
        muc.TrangThai = KiemTraDuLieuDuAn.BatBuocVanBan(muc.TrangThai, "trạng thái", 50);
        muc.Ten = KiemTraDuLieuDuAn.BatBuocVanBan(muc.Ten, "tên dự án", 200);
        muc.MoTa = KiemTraDuLieuDuAn.TuyChonVanBan(muc.MoTa, "mô tả", 2000);
        KiemTraDuLieuDuAn.KiemTraMaBatBuoc(muc.MaPhongBan, "phòng ban");
        KiemTraDuLieuDuAn.KiemTraMaBatBuoc(muc.QuanLyMa, "người quản lý");
        KiemTraDuLieuDuAn.KiemTraSo(muc.NganSach, "Ngân sách", KiemTraDuLieuDuAn.ToiDaTien);
        KiemTraDuLieuDuAn.CacNgay(muc.NgayBatDau, muc.HanHoanThanh, muc.NgayKetThuc);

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

    public List<DuAn> TimKiem(ArrayList nguon, string tu_khoa)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        tu_khoa = tu_khoa.Trim();
        var ket_qua = new List<DuAn>();
        foreach (DuAn muc in nguon)
        {
            if (muc.Ma.ToString().Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TrangThai.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.Ten.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenPhongBan.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase) ||
                muc.TenQuanLy.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(muc);
        }
        return ket_qua;
    }

    /// <summary>Tìm kiếm nâng cao trên ArrayList với các điều kiện AND, OR, NOT và toán tử ngày/số.</summary>
    public List<DuAn> TimKiemNangCao(ArrayList nguon, IReadOnlyList<DieuKienTimDuAn> cac_dieu_kien)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        if (cac_dieu_kien is null || cac_dieu_kien.Count == 0)
            return nguon.Cast<DuAn>().ToList();

        // Kiểm tra định dạng toàn bộ điều kiện trước khi lọc.
        var da_phan_tich_cac_dieu_kien = new List<Func<DuAn, bool>>(cac_dieu_kien.Count);
        foreach (DieuKienTimDuAn dieu_kien in cac_dieu_kien)
            da_phan_tich_cac_dieu_kien.Add(TaoDieuKienDieuKien(dieu_kien));

        var ket_qua = new List<DuAn>();
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not DuAn muc)
                continue;

            bool da_khop = true;
            for (int i = 0; i < cac_dieu_kien.Count; i++)
            {
                bool hien_tai = da_phan_tich_cac_dieu_kien[i](muc);
                string logic = (cac_dieu_kien[i].ToanTuLogic ?? "AND").Trim().ToUpperInvariant();
                if (i == 0)
                {
                    da_khop = logic == "NOT" ? !hien_tai : hien_tai;
                }
                else
                {
                    da_khop = logic switch
                    {
                        "OR" => da_khop || hien_tai,
                        "NOT" => da_khop && !hien_tai,
                        _ => da_khop && hien_tai
                    };
                }
            }

            if (da_khop)
                ket_qua.Add(muc);
        }
        return ket_qua;
    }

    private static Func<DuAn, bool> TaoDieuKienDieuKien(DieuKienTimDuAn dieu_kien)
    {
        string truong = (dieu_kien.TenTruong ?? string.Empty).Trim();
        string op = (dieu_kien.ToanTuSoSanh ?? "=").Trim().ToUpperInvariant();
        string goc_gia_tri = (dieu_kien.GiaTri ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(goc_gia_tri))
            throw new ArgumentException($"Giá trị tìm kiếm cho trường '{truong}' không được để trống.");

        if (truong is "NganSach")
        {
            string da_chuan_hoa = goc_gia_tri.Replace(",", string.Empty).Replace(" ", string.Empty);
            if (!decimal.TryParse(da_chuan_hoa, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal dich_tien))
                throw new ArgumentException($"Giá trị '{goc_gia_tri}' không phải số hợp lệ cho trường Ngân sách.");

            KiemTraSoSanhToanTu(op, la_khoang_truong: true, truong);
            return muc => SoSanhThapPhan(muc.NganSach, dich_tien, op);
        }

        if (truong is "NgayBatDau" or "HanHoanThanh" or "NgayKetThuc")
        {
            if (!DateTime.TryParseExact(goc_gia_tri, _ngay_cac_dinh_dang, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dich_ngay) &&
                !DateTime.TryParse(goc_gia_tri, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out dich_ngay))
                throw new ArgumentException($"Giá trị '{goc_gia_tri}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");

            KiemTraSoSanhToanTu(op, la_khoang_truong: true, truong);
            return muc =>
            {
                DateTime? thuc_te = truong switch
                {
                    "NgayBatDau" => muc.NgayBatDau.Date,
                    "HanHoanThanh" => muc.HanHoanThanh.Date,
                    _ => muc.NgayKetThuc?.Date
                };
                if (!thuc_te.HasValue)
                    return op == "<>";
                return SoSanhNgay(thuc_te.Value, dich_ngay.Date, op);
            };
        }

        KiemTraSoSanhToanTu(op, la_khoang_truong: false, truong);
        return muc =>
        {
            string thuc_te_van_ban = truong switch
            {
                "Ten" => muc.Ten,
                "TrangThai" => muc.TrangThai,
                "TenPhongBan" => muc.TenPhongBan,
                "TenQuanLy" => muc.TenQuanLy,
                "MoTa" => muc.MoTa,
                _ => throw new ArgumentException($"Trường tìm kiếm '{truong}' không được hỗ trợ.")
            };
            return SoSanhVanBan(thuc_te_van_ban, goc_gia_tri, op);
        };
    }

    private static void KiemTraSoSanhToanTu(string op, bool la_khoang_truong, string truong)
    {
        if (la_khoang_truong)
        {
            if (op is not ("=" or "<>" or ">" or ">=" or "<" or "<="))
                throw new ArgumentException($"Toán tử '{op}' không hợp lệ cho trường '{truong}'. Dùng =, <>, >, >=, < hoặc <=.");
            return;
        }

        if (op is not ("=" or "<>" or "LIKE"))
            throw new ArgumentException($"Toán tử '{op}' không hợp lệ cho trường chữ '{truong}'. Dùng LIKE, = hoặc <>.");
    }

    private static bool SoSanhThapPhan(decimal thuc_te, decimal dich, string op) => op switch
    {
        "=" => thuc_te == dich,
        "<>" => thuc_te != dich,
        ">" => thuc_te > dich,
        ">=" => thuc_te >= dich,
        "<" => thuc_te < dich,
        "<=" => thuc_te <= dich,
        _ => false
    };

    private static bool SoSanhNgay(DateTime thuc_te, DateTime dich, string op) => op switch
    {
        "=" => thuc_te == dich,
        "<>" => thuc_te != dich,
        ">" => thuc_te > dich,
        ">=" => thuc_te >= dich,
        "<" => thuc_te < dich,
        "<=" => thuc_te <= dich,
        _ => false
    };

    private static bool SoSanhVanBan(string thuc_te, string dich, string op) => op switch
    {
        "=" => thuc_te.Equals(dich, StringComparison.OrdinalIgnoreCase),
        "<>" => !thuc_te.Equals(dich, StringComparison.OrdinalIgnoreCase),
        _ => thuc_te.Contains(dich, StringComparison.OrdinalIgnoreCase)
    };
}
