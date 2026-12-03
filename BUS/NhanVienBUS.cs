using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using DAO;

namespace BUS;

/// <summary>Nghiệp vụ Nhân viên: tách thêm/sửa, kiểm tra tham số lương tối thiểu, tìm kiếm cơ bản & nâng cao trên ArrayList.</summary>
public sealed class NhanVienBUS(NhanVienDAO dao, IThamSoHeThongDAO? tham_so_dao = null)
{
    private static readonly string[] _ngay_cac_dinh_dang =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy"
    ];

    public Task<List<NhanVien>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default)
        => dao.LayDanhSachAsync(huy_ma_hieu);

    public Task<string> XemMaTiepTheoAsync(CancellationToken huy_ma_hieu = default)
        => dao.XemMaTiepTheoAsync(huy_ma_hieu);

    public async Task<string> ThemAsync(NhanVien muc, CancellationToken huy_ma_hieu = default)
    {
        KiemTraVaChuanHoa(muc);
        KiemTraKyThemMoi.Ngay(muc.NgayVaoLam,"Ngày vào làm");

        await KiemTraToiThieuCoBanLuongAsync(muc.LuongCoBanHienHanh, huy_ma_hieu);
        await dao.ThemAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    // Kiểm tra toàn bộ lô trước khi gọi DAO, bao gồm mức lương tối thiểu trong cơ sở dữ liệu.
    public async Task ThemLoAsync(IReadOnlyList<NhanVien> cac_muc, CancellationToken huy_ma_hieu = default)
    {
        ArgumentNullException.ThrowIfNull(cac_muc);
        foreach (NhanVien muc in cac_muc)
        {
            KiemTraVaChuanHoa(muc);
            KiemTraKyThemMoi.Ngay(muc.NgayVaoLam,"Ngày vào làm");
            await KiemTraToiThieuCoBanLuongAsync(muc.LuongCoBanHienHanh, huy_ma_hieu);
        }
        if (cac_muc.Count > 0) await dao.ThemLoAsync(cac_muc, huy_ma_hieu);
    }

    public async Task<string> SuaAsync(NhanVien muc, CancellationToken huy_ma_hieu = default)
    {
        KiemTraVaChuanHoa(muc);
        if (!await dao.TonTaiAsync(muc.Ma, huy_ma_hieu))
            throw new InvalidOperationException($"Không tìm thấy hồ sơ nhân viên '{muc.Ma}' để cập nhật.");

        await KiemTraToiThieuCoBanLuongAsync(muc.LuongCoBanHienHanh, huy_ma_hieu);
        await dao.SuaAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    public Task<string> LuuAsync(NhanVien muc, bool la_sua_che_do = false, CancellationToken huy_ma_hieu = default)
        => la_sua_che_do ? SuaAsync(muc, huy_ma_hieu) : ThemAsync(muc, huy_ma_hieu);

    public Task XoaAsync(string nhan_vien_ma, CancellationToken huy_ma_hieu = default)
    {
        if (string.IsNullOrWhiteSpace(nhan_vien_ma))
            throw new ArgumentException("Vui lòng chọn mã nhân viên cần xóa.");
        return dao.XoaAsync(nhan_vien_ma.Trim(), huy_ma_hieu);
    }

    public ArrayList TimKiem(ArrayList nguon, string? tu_khoa_nhap)
    {
        var ket_qua = new ArrayList();
        string tu_khoa = tu_khoa_nhap?.Trim() ?? string.Empty;
        var cac_ket_qua_khop_ten = TaoTenBoSoKhop(tu_khoa);
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not NhanVien muc)
                continue;

            if (tu_khoa.Length == 0
                || muc.Ma.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || cac_ket_qua_khop_ten(muc.HoTen)
                || muc.TenPhongBan.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || muc.TenChucVu.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || muc.SoDienThoai.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
            {
                ket_qua.Add(muc);
            }
        }
        return ket_qua;
    }

    // Tìm theo các ô có nhãn trên GUI. Khoảng lương/ngày là một tiêu chí để OR không làm sai khoảng.
    public ArrayList TimKiemTheoBoLoc(ArrayList nguon, BoLocNhanVien loc)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        ArgumentNullException.ThrowIfNull(loc);
        if (loc.LuongTu < 0 || loc.LuongDen < 0)
            throw new ArgumentException("Lương cần tìm phải lớn hơn hoặc bằng 0.");
        if (loc.LuongTu > loc.LuongDen)
            throw new ArgumentException("Lương từ không được lớn hơn Lương đến.");
        if (loc.VaoLamTu?.Date > loc.VaoLamDen?.Date)
            throw new ArgumentException("Ngày vào làm từ không được sau Đến ngày.");

        var cac_tieu_chi = new List<Func<NhanVien, bool>>();
        string ten = loc.Ten.Trim();
        string nhan_vien_ma = loc.MaNhanVien.Trim();
        if (ten.Length > 0)
        {
            var cac_ket_qua_khop_ten = TaoTenBoSoKhop(ten);
            cac_tieu_chi.Add(muc => cac_ket_qua_khop_ten(muc.HoTen));
        }
        if (nhan_vien_ma.Length > 0) cac_tieu_chi.Add(muc => muc.Ma.Contains(nhan_vien_ma, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(loc.MaPhongBan)) cac_tieu_chi.Add(muc => string.Equals(muc.MaPhongBan, loc.MaPhongBan, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(loc.MaChucVu)) cac_tieu_chi.Add(muc => string.Equals(muc.MaChucVu, loc.MaChucVu, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(loc.TrangThai)) cac_tieu_chi.Add(muc => string.Equals(muc.TrangThai, loc.TrangThai, StringComparison.OrdinalIgnoreCase));
        if (loc.LuongTu.HasValue || loc.LuongDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.LuongTu.HasValue || muc.LuongCoBanHienHanh >= loc.LuongTu.Value)
                && (!loc.LuongDen.HasValue || muc.LuongCoBanHienHanh <= loc.LuongDen.Value));
        if (loc.VaoLamTu.HasValue || loc.VaoLamDen.HasValue)
            cac_tieu_chi.Add(muc => (!loc.VaoLamTu.HasValue || muc.NgayVaoLam.Date >= loc.VaoLamTu.Value.Date)
                && (!loc.VaoLamDen.HasValue || muc.NgayVaoLam.Date <= loc.VaoLamDen.Value.Date));
        if (cac_tieu_chi.Count == 0 && loc.LoaiTruKetQuaKhop)
            throw new ArgumentException("Nhập ít nhất một thông tin trước khi chọn Loại trừ kết quả khớp.");

        var ket_qua = new ArrayList();
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not NhanVien nhan_vien) continue;
            bool da_khop = cac_tieu_chi.Count == 0 || (loc.KhopBatKy ? cac_tieu_chi.Any(kiem_thu => kiem_thu(nhan_vien)) : cac_tieu_chi.All(kiem_thu => kiem_thu(nhan_vien)));
            if (loc.LoaiTruKetQuaKhop ? !da_khop : da_khop) ket_qua.Add(nhan_vien);
        }
        return ket_qua;
    }

    // Khớp nguyên từ/cụm từ, không để "An" khớp "Anh", "Khang", "Trang" hoặc "Thanh".
    private static Func<string, bool> TaoTenBoSoKhop(string tu_khoa)
    {
        var cac_tu = tu_khoa.Normalize().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (cac_tu.Length == 0) return _ => true;
        string mau = @"(?<![\p{L}\p{M}\p{N}_])" + string.Join(@"\s+", cac_tu.Select(Regex.Escape)) + @"(?![\p{L}\p{M}\p{N}_])";
        var bo_so_khop = new Regex(mau, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return ten => bo_so_khop.IsMatch(ten.Normalize());
    }

    /// <summary>Tìm kiếm nâng cao trên ArrayList với tổ hợp điều kiện AND, OR, NOT và kiểm tra kiểu dữ liệu từng trường.</summary>
    public ArrayList TimKiemNangCao(ArrayList nguon, IReadOnlyList<DieuKienTimNhanVien> cac_dieu_kien)
    {
        ArgumentNullException.ThrowIfNull(nguon);
        if (cac_dieu_kien is null || cac_dieu_kien.Count == 0)
            return new ArrayList(nguon);

        // Kiểm tra định dạng giá trị và toán tử cho toàn bộ điều kiện trước khi lọc.
        var da_phan_tich_cac_dieu_kien = new List<(string logic, Func<NhanVien, bool> matcher)>(cac_dieu_kien.Count);
        foreach (DieuKienTimNhanVien dieu_kien in cac_dieu_kien)
        {
            string logic = (dieu_kien.ToanTuLogic?.Trim() ?? "AND").ToUpperInvariant();
            if (logic is not ("AND" or "OR" or "NOT"))
                throw new ArgumentException($"Phép kết hợp '{dieu_kien.ToanTuLogic}' không hợp lệ (chỉ dùng AND, OR hoặc NOT).");

            Func<NhanVien, bool> bo_so_khop = TaoTruongBoSoKhop(dieu_kien);
            da_phan_tich_cac_dieu_kien.Add((logic, bo_so_khop));
        }

        var ket_qua = new ArrayList();
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not NhanVien nhan_vien)
                continue;

            bool da_ghep = false;
            for (int chi_so = 0; chi_so < da_phan_tich_cac_dieu_kien.Count; chi_so++)
            {
                (string logic, Func<NhanVien, bool> bo_so_khop) = da_phan_tich_cac_dieu_kien[chi_so];
                bool da_khop = bo_so_khop(nhan_vien);

                if (chi_so == 0)
                {
                    da_ghep = logic == "NOT" ? !da_khop : da_khop;
                    continue;
                }

                da_ghep = logic switch
                {
                    "AND" => da_ghep && da_khop,
                    "OR" => da_ghep || da_khop,
                    "NOT" => da_ghep && !da_khop,
                    _ => da_ghep
                };
            }

            if (da_ghep)
                ket_qua.Add(nhan_vien);
        }

        return ket_qua;
    }

    private async Task KiemTraToiThieuCoBanLuongAsync(decimal hien_tai_co_ban_luong, CancellationToken huy_ma_hieu)
    {
        if (tham_so_dao is null || hien_tai_co_ban_luong <= 0)
            return;

        ThamSoHeThong? toi_thieu_luong_tham_so = await tham_so_dao.LayTheoMaAsync("MIN_BASE_SALARY", huy_ma_hieu);
        if (toi_thieu_luong_tham_so is null)
            return;

        if (decimal.TryParse(toi_thieu_luong_tham_so.GiaTri.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal toi_thieu_luong)
            && hien_tai_co_ban_luong < toi_thieu_luong)
        {
            throw new ArgumentException(
                $"Lương cơ bản hiện hành ({hien_tai_co_ban_luong:N0}) không được nhỏ hơn mức lương cơ bản tối thiểu theo tham số hệ thống ({toi_thieu_luong:N0}).");
        }
    }

    private static void KiemTraVaChuanHoa(NhanVien muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        muc.DongBoHoTen();
        muc.GioiTinh = string.IsNullOrWhiteSpace(muc.GioiTinh) ? "Nam" : muc.GioiTinh.Trim();
        muc.SoDienThoai = muc.SoDienThoai?.Trim() ?? string.Empty;
        muc.Email = string.IsNullOrWhiteSpace(muc.Email) ? null : muc.Email.Trim();
        muc.TrangThai = string.IsNullOrWhiteSpace(muc.TrangThai)
            ? (muc.DangHoatDong ? "Đang làm việc" : "Đã nghỉ việc")
            : muc.TrangThai.Trim();
        muc.DangHoatDong = !muc.TrangThai.Equals("Đã nghỉ việc", StringComparison.OrdinalIgnoreCase);
        muc.BangCap = string.IsNullOrWhiteSpace(muc.BangCap) ? null : muc.BangCap.Trim();

        if (string.IsNullOrWhiteSpace(muc.HoTen) || muc.HoTen.Length > 150)
            throw new ArgumentException("Họ và tên nhân viên bắt buộc và tối đa 150 ký tự.");
        if (muc.Ho.Length > 100 || muc.TenRieng.Length > 50)
            throw new ArgumentException("Họ tối đa 100 ký tự, Tên tối đa 50 ký tự.");
        if (muc.NgaySinh == default || muc.NgaySinh.Date > DateTime.Today.AddYears(-15))
            throw new ArgumentException("Ngày sinh không hợp lệ (nhân viên phải từ 15 tuổi trở lên).");
        if (muc.NgayVaoLam == default)
            throw new ArgumentException("Ngày vào làm không hợp lệ.");
        if (muc.NgayVaoLam.Date < muc.NgaySinh.Date)
            throw new ArgumentException("Ngày vào làm không được nhỏ hơn ngày sinh.");
        if (muc.SoDienThoai.Length > 20)
            throw new ArgumentException("Số điện thoại tối đa 20 ký tự.");
        if (muc.Email is not null && (muc.Email.Length > 254 || !muc.Email.Contains('@')))
            throw new ArgumentException("Địa chỉ email không hợp lệ.");
        if (muc.LuongCoBanHienHanh < 0 || muc.LuongCoBanHienHanh != decimal.Round(muc.LuongCoBanHienHanh, 2))
            throw new ArgumentException("Lương cơ bản hiện hành phải >= 0 và tối đa 2 chữ số thập phân.");
        if (muc.BangCap is not null && muc.BangCap.Length > 100)
            throw new ArgumentException("Bằng cấp tối đa 100 ký tự.");
    }

    private static Func<NhanVien, bool> TaoTruongBoSoKhop(DieuKienTimNhanVien dieu_kien)
    {
        string truong = dieu_kien.TenTruong?.Trim() ?? string.Empty;
        string op = (dieu_kien.ToanTuSoSanh?.Trim() ?? "=").ToUpperInvariant();
        string goc_gia_tri = dieu_kien.GiaTri?.Trim() ?? string.Empty;

        return truong switch
        {
            nameof(NhanVien.NgayVaoLam) or nameof(NhanVien.NgaySinh) => TaoNgayBoSoKhop(truong, op, goc_gia_tri),
            nameof(NhanVien.LuongCoBanHienHanh) => TaoThapPhanBoSoKhop(truong, op, goc_gia_tri),
            nameof(NhanVien.Ma) => TaoChuoiBoSoKhop(e => e.Ma, truong, op, goc_gia_tri),
            nameof(NhanVien.Ho) => TaoChuoiBoSoKhop(e => e.Ho, truong, op, goc_gia_tri),
            nameof(NhanVien.TenRieng) => TaoChuoiBoSoKhop(e => e.TenRieng, truong, op, goc_gia_tri),
            nameof(NhanVien.HoTen) => TaoChuoiBoSoKhop(e => e.HoTen, truong, op, goc_gia_tri),
            nameof(NhanVien.GioiTinh) => TaoChuoiBoSoKhop(e => e.GioiTinh, truong, op, goc_gia_tri),
            nameof(NhanVien.SoDienThoai) => TaoChuoiBoSoKhop(e => e.SoDienThoai, truong, op, goc_gia_tri),
            nameof(NhanVien.Email) => TaoChuoiBoSoKhop(e => e.Email ?? string.Empty, truong, op, goc_gia_tri),
            nameof(NhanVien.TenPhongBan) => TaoChuoiBoSoKhop(e => e.TenPhongBan, truong, op, goc_gia_tri),
            nameof(NhanVien.TenChucVu) => TaoChuoiBoSoKhop(e => e.TenChucVu, truong, op, goc_gia_tri),
            nameof(NhanVien.TrangThai) => TaoChuoiBoSoKhop(e => e.TrangThai, truong, op, goc_gia_tri),
            nameof(NhanVien.BangCap) => TaoChuoiBoSoKhop(e => e.BangCap ?? string.Empty, truong, op, goc_gia_tri),
            _ => throw new ArgumentException($"Trường tìm kiếm '{truong}' không tồn tại trong hồ sơ nhân viên.")
        };
    }

    private static Func<NhanVien, bool> TaoChuoiBoSoKhop(Func<NhanVien, string> bo_chon, string truong, string op, string gia_tri)
    {
        if (op is not ("=" or "<>" or "LIKE"))
            throw new ArgumentException($"Trường kiểu chuỗi '{truong}' chỉ hỗ trợ toán tử '=', '<>' hoặc 'LIKE'.");

        return op switch
        {
            "=" => e => string.Equals(bo_chon(e), gia_tri, StringComparison.OrdinalIgnoreCase),
            "<>" => e => !string.Equals(bo_chon(e), gia_tri, StringComparison.OrdinalIgnoreCase),
            "LIKE" => e => bo_chon(e).Contains(gia_tri, StringComparison.OrdinalIgnoreCase),
            _ => _ => false
        };
    }

    private static Func<NhanVien, bool> TaoNgayBoSoKhop(string truong, string op, string goc_gia_tri)
    {
        if (op is not ("=" or "<>" or ">" or ">=" or "<" or "<="))
            throw new ArgumentException($"Trường ngày '{truong}' chỉ hỗ trợ toán tử '=', '<>', '>', '>=', '<', '<='.");

        if (!DateTime.TryParseExact(goc_gia_tri, _ngay_cac_dinh_dang, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dich_ngay))
            throw new ArgumentException($"Giá trị '{goc_gia_tri}' cho trường '{truong}' không đúng định dạng ngày (ví dụ: 15/01/2025 hoặc 2025-01-15).");

        DateTime bo_chon(NhanVien e) => truong == nameof(NhanVien.NgaySinh) ? e.NgaySinh.Date : e.NgayVaoLam.Date;

        return op switch
        {
            "=" => e => bo_chon(e) == dich_ngay.Date,
            "<>" => e => bo_chon(e) != dich_ngay.Date,
            ">" => e => bo_chon(e) > dich_ngay.Date,
            ">=" => e => bo_chon(e) >= dich_ngay.Date,
            "<" => e => bo_chon(e) < dich_ngay.Date,
            "<=" => e => bo_chon(e) <= dich_ngay.Date,
            _ => _ => false
        };
    }

    private static Func<NhanVien, bool> TaoThapPhanBoSoKhop(string truong, string op, string goc_gia_tri)
    {
        if (op is not ("=" or "<>" or ">" or ">=" or "<" or "<="))
            throw new ArgumentException($"Trường số '{truong}' chỉ hỗ trợ toán tử '=', '<>', '>', '>=', '<', '<='.");

        string da_chuan_hoa = goc_gia_tri.Replace(",", string.Empty).Replace(".", string.Empty);
        bool da_phan_tich_bat_bien = decimal.TryParse(goc_gia_tri, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal dich_so);
        if (!da_phan_tich_bat_bien && !decimal.TryParse(goc_gia_tri, NumberStyles.Number, CultureInfo.CurrentCulture, out dich_so))
        {
            if (!decimal.TryParse(da_chuan_hoa, NumberStyles.Number, CultureInfo.InvariantCulture, out dich_so))
                throw new ArgumentException($"Giá trị '{goc_gia_tri}' cho trường '{truong}' phải là số hợp lệ.");
        }

        return op switch
        {
            "=" => e => e.LuongCoBanHienHanh == dich_so,
            "<>" => e => e.LuongCoBanHienHanh != dich_so,
            ">" => e => e.LuongCoBanHienHanh > dich_so,
            ">=" => e => e.LuongCoBanHienHanh >= dich_so,
            "<" => e => e.LuongCoBanHienHanh < dich_so,
            "<=" => e => e.LuongCoBanHienHanh <= dich_so,
            _ => _ => false
        };
    }
}
