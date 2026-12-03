using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

/// <summary>Nghiệp vụ nhập/xuất hồ sơ nhân viên bằng tệp Excel .xls đúng các cột ERD đã chốt.</summary>
public sealed class NhapXuatNhanVienExcelBUS(
    NhanVienBUS nhan_vien_dich_vu,
    PhongBanBUS phong_ban_dich_vu,
    ChucVuBUS chuc_vu_dich_vu)
{
    private static readonly string[] _ngay_cac_dinh_dang =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "M/d/yyyy"
    ];

    private static readonly string[] _xuat_cac_tieu_de =
    [
        "MaNhanVien",
        "Ho",
        "TenRieng",
        "NgaySinh",
        "GioiTinh",
        "SoDienThoai",
        "Email",
        "MaPhongBan",
        "MaChucVu",
        "NgayVaoLam",
        "LuongCoBanHienHanh",
        "TrangThai",
        "BangCap"
    ];

    public void XuatXLS(string tep_duong_dan, ArrayList da_hien_thi_danh_sach_nhan_vien)
    {
        if (string.IsNullOrWhiteSpace(tep_duong_dan))
            throw new ArgumentException("Đường dẫn tệp xuất Excel không hợp lệ.");

        ArgumentNullException.ThrowIfNull(da_hien_thi_danh_sach_nhan_vien);

        var cac_dong = new List<IReadOnlyList<object?>> { _xuat_cac_tieu_de };
        foreach (object? doi_tuong in da_hien_thi_danh_sach_nhan_vien)
        {
            if (doi_tuong is not NhanVien nhan_vien)
                continue;

            nhan_vien.DongBoHoTen();
            cac_dong.Add(
            [
                nhan_vien.Ma,
                nhan_vien.Ho,
                nhan_vien.TenRieng,
                nhan_vien.NgaySinh,
                nhan_vien.GioiTinh,
                nhan_vien.SoDienThoai,
                nhan_vien.Email ?? string.Empty,
                nhan_vien.MaPhongBan,
                nhan_vien.MaChucVu,
                nhan_vien.NgayVaoLam,
                nhan_vien.LuongCoBanHienHanh,
                nhan_vien.TrangThai,
                nhan_vien.BangCap ?? string.Empty
            ]);
        }

        BoMaHoaSoTinhXLS.GhiXLS(tep_duong_dan, "NhanVien", cac_dong);
    }

    public async Task<KetQuaNhapNhanVien> NhapXLSAsync(string tep_duong_dan, CancellationToken huy_ma_hieu = default)
    {
        if (string.IsNullOrWhiteSpace(tep_duong_dan) || !File.Exists(tep_duong_dan))
            throw new ArgumentException("Không tìm thấy tệp Excel cần nhập.");

        List<List<string>> goc_cac_dong = BoMaHoaSoTinhXLS.DocCacDongXLS(tep_duong_dan);
        var ket_qua = new KetQuaNhapNhanVien();
        if (goc_cac_dong.Count <= 1)
        {
            ket_qua.CacLoi.Add("Tệp Excel không có dữ liệu nhân viên (cần ít nhất 1 dòng tiêu đề và 1 dòng dữ liệu).");
            return ket_qua;
        }

        Dictionary<string, int> cot_anh_xa = TaoCotChiSoAnhXa(goc_cac_dong[0]);
        if (!cot_anh_xa.ContainsKey("Ma") || (!cot_anh_xa.ContainsKey("TenRieng") && !cot_anh_xa.ContainsKey("HoTen")))
        {
            ket_qua.CacLoi.Add("Dòng 1: Thiếu cột bắt buộc (mã nhân viên và họ/tên hoặc họ tên đầy đủ).");
            return ket_qua;
        }

        List<NhanVien> da_ton_tai_danh_sach_nhan_vien = await nhan_vien_dich_vu.LayDanhSachAsync(huy_ma_hieu);
        var da_ton_tai_cac_ma = new HashSet<string>(da_ton_tai_danh_sach_nhan_vien.Select(e => e.Ma), StringComparer.OrdinalIgnoreCase);

        List<PhongBan> danh_sach_phong_ban = await phong_ban_dich_vu.LayDanhSachAsync(huy_ma_hieu);
        var phong_ban_theo_ma = danh_sach_phong_ban.ToDictionary(d => d.Ma, StringComparer.OrdinalIgnoreCase);

        List<ChucVu> danh_sach_chuc_vu = await chuc_vu_dich_vu.LayDanhSachAsync(huy_ma_hieu);
        var chuc_vu_theo_ma = danh_sach_chuc_vu.ToDictionary(p => p.Ma, StringComparer.OrdinalIgnoreCase);

        var tep_cac_ma = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hop_le_cac_muc = new List<NhanVien>();

        for (int dong_chi_so = 1; dong_chi_so < goc_cac_dong.Count; dong_chi_so++)
        {
            List<string> dong = goc_cac_dong[dong_chi_so];
            if (dong.All(string.IsNullOrWhiteSpace))
                continue;

            int excel_dong = dong_chi_so + 1;
            ket_qua.TongCacDong++;

            string nhan_vien_ma = DocO(dong, cot_anh_xa, "Ma");
            if (!string.IsNullOrWhiteSpace(nhan_vien_ma) && !da_ton_tai_cac_ma.Contains(nhan_vien_ma))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Mã nhân viên được tạo tự động. Hãy để trống ô mã khi nhập nhân viên mới.");
                continue;
            }
            if (nhan_vien_ma.Length > 20)
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Mã nhân viên '{nhan_vien_ma}' vượt quá 20 ký tự.");
                continue;
            }
            if (!string.IsNullOrWhiteSpace(nhan_vien_ma) && !tep_cac_ma.Add(nhan_vien_ma))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Trùng mã nhân viên '{nhan_vien_ma}' trong tệp Excel.");
                continue;
            }
            if (da_ton_tai_cac_ma.Contains(nhan_vien_ma))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Mã nhân viên '{nhan_vien_ma}' đã tồn tại trong CSDL.");
                continue;
            }

            string cuoi_ten = DocO(dong, cot_anh_xa, "Ho");
            string dau_ten = DocO(dong, cot_anh_xa, "TenRieng");
            string day_du_ten = DocO(dong, cot_anh_xa, "HoTen");
            if (string.IsNullOrWhiteSpace(cuoi_ten) && string.IsNullOrWhiteSpace(dau_ten) && string.IsNullOrWhiteSpace(day_du_ten))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Họ và tên nhân viên không được để trống.");
                continue;
            }

            string ngay_sinh_goc = DocO(dong, cot_anh_xa, "NgaySinh");
            if (!ThuPhanTichNgay(ngay_sinh_goc, new DateTime(2000, 1, 1), out DateTime ngay_cua_sinh))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Ngày sinh '{ngay_sinh_goc}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");
                continue;
            }

            string vao_lam_goc = DocO(dong, cot_anh_xa, "NgayVaoLam");
            if (!ThuPhanTichNgay(vao_lam_goc, DateTime.Today, out DateTime vao_lam_ngay))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Ngày vào làm '{vao_lam_goc}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");
                continue;
            }

            string luong_goc = DocO(dong, cot_anh_xa, "LuongCoBanHienHanh");
            decimal luong = 0m;
            if (!string.IsNullOrWhiteSpace(luong_goc) && (!ThuPhanTichThapPhan(luong_goc, out luong) || luong < 0))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Lương cơ bản hiện hành '{luong_goc}' không phải số hợp lệ >= 0.");
                continue;
            }

            string phong_ban_ma = DocO(dong, cot_anh_xa, "MaPhongBan");
            PhongBan? da_khop_phong_ban = null;
            if (!string.IsNullOrWhiteSpace(phong_ban_ma) && !phong_ban_theo_ma.TryGetValue(phong_ban_ma, out da_khop_phong_ban))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Mã phòng ban '{phong_ban_ma}' không tồn tại.");
                continue;
            }

            string chuc_vu_ma = DocO(dong, cot_anh_xa, "MaChucVu");
            ChucVu? da_khop_chuc_vu = null;
            if (!string.IsNullOrWhiteSpace(chuc_vu_ma) && !chuc_vu_theo_ma.TryGetValue(chuc_vu_ma, out da_khop_chuc_vu))
            {
                ket_qua.CacLoi.Add($"Dòng {excel_dong}: Mã chức vụ '{chuc_vu_ma}' không tồn tại.");
                continue;
            }

            string trang_thai = DocO(dong, cot_anh_xa, "TrangThai");
            if (string.IsNullOrWhiteSpace(trang_thai))
                trang_thai = "Đang làm việc";

            string gioi_tinh = DocO(dong, cot_anh_xa, "GioiTinh");
            if (string.IsNullOrWhiteSpace(gioi_tinh))
                gioi_tinh = "Nam";

            string email = DocO(dong, cot_anh_xa, "Email");
            string dien_thoai = DocO(dong, cot_anh_xa, "SoDienThoai");
            string bang_cap = DocO(dong, cot_anh_xa, "BangCap");

            var nhan_vien = new NhanVien
            {
                Ma = nhan_vien_ma,
                Ho = cuoi_ten,
                TenRieng = dau_ten,
                HoTen = day_du_ten,
                NgaySinh = ngay_cua_sinh,
                GioiTinh = gioi_tinh,
                SoDienThoai = dien_thoai,
                Email = string.IsNullOrWhiteSpace(email) ? null : email,
                MaPhongBan = da_khop_phong_ban?.Ma,
                TenPhongBan = da_khop_phong_ban?.Ten ?? string.Empty,
                MaChucVu = da_khop_chuc_vu?.Ma,
                TenChucVu = da_khop_chuc_vu?.Ten ?? string.Empty,
                NgayVaoLam = vao_lam_ngay,
                LuongCoBanHienHanh = luong,
                TrangThai = trang_thai,
                DangHoatDong = !trang_thai.Equals("Đã nghỉ việc", StringComparison.OrdinalIgnoreCase),
                BangCap = string.IsNullOrWhiteSpace(bang_cap) ? null : bang_cap
            };
            nhan_vien.DongBoHoTen();
            hop_le_cac_muc.Add(nhan_vien);
        }

        // Chỉ lưu xuống CSDL khi toàn bộ dòng dữ liệu hợp lệ để tránh nhập dở dang.
        if (ket_qua.CoCacLoi)
            return ket_qua;

        try
        {
            // BUS kiểm tra tất cả dòng; DAO dùng một giao dịch cho cả tep để không nhập dở dang.
            await nhan_vien_dich_vu.ThemLoAsync(hop_le_cac_muc, huy_ma_hieu);
            ket_qua.DaNhapSoLuong = hop_le_cac_muc.Count;
        }
        catch (Exception ngoai_le) when (ngoai_le is ArgumentException or InvalidOperationException)
        {
            ket_qua.CacLoi.Add(ngoai_le.Message);
        }

        return ket_qua;
    }

    private static Dictionary<string, int> TaoCotChiSoAnhXa(List<string> tieu_de_dong)
    {
        var anh_xa = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < tieu_de_dong.Count; i++)
        {
            string da_chuan_hoa = tieu_de_dong[i].Trim();
            string chuan = da_chuan_hoa.ToLowerInvariant() switch
            {
                "employee_id" or "nhan_vien_ma" or "manhanvien" or "ma" or "id" or "ma_nhan_vien" or "mã nhân viên" or "mã nv" => "Ma",
                "lastname" or "ho" or "họ" => "Ho",
                "firstname" or "ten" or "tên" => "TenRieng",
                "fullname" or "họ tên" or "họ và tên" => "HoTen",
                "dateofbirth" or "ngay_sinh" or "ngày sinh" => "NgaySinh",
                "gender" or "gioi_tinh" or "giới tính" => "GioiTinh",
                "phonenumber" or "so_dien_thoai" or "số điện thoại" or "điện thoại" => "SoDienThoai",
                "email" => "Email",
                "department_id" or "phong_ban_ma" or "departmentid" or "ma_phong_ban" or "mã phòng ban" or "mã pb" => "MaPhongBan",
                "position_id" or "chuc_vu_ma" or "positionid" or "ma_chuc_vu" or "mã chức vụ" or "mã cv" => "MaChucVu",
                "hiredate" or "ngay_vao_lam" or "ngày vào làm" => "NgayVaoLam",
                "currentbasesalary" or "luong_co_ban_hien_hanh" or "lương cơ bản hiện hành" or "lương cơ bản" => "LuongCoBanHienHanh",
                "status" or "trang_thai" or "trạng thái" => "TrangThai",
                "degree" or "bang_cap" or "bằng cấp" => "BangCap",
                _ => da_chuan_hoa
            };

            anh_xa.TryAdd(chuan, i);
        }
        return anh_xa;
    }

    private static string DocO(List<string> dong, Dictionary<string, int> cot_anh_xa, string khoa)
    {
        if (!cot_anh_xa.TryGetValue(khoa, out int cot_chi_so) || cot_chi_so < 0 || cot_chi_so >= dong.Count)
            return string.Empty;
        return dong[cot_chi_so].Trim();
    }

    private static bool ThuPhanTichNgay(string goc, DateTime mac_dinh_neu_rong, out DateTime da_phan_tich)
    {
        if (string.IsNullOrWhiteSpace(goc))
        {
            da_phan_tich = mac_dinh_neu_rong;
            return true;
        }

        if (DateTime.TryParseExact(goc.Trim(), _ngay_cac_dinh_dang, CultureInfo.InvariantCulture, DateTimeStyles.None, out da_phan_tich))
            return true;

        return DateTime.TryParse(goc.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out da_phan_tich);
    }

    private static bool ThuPhanTichThapPhan(string goc, out decimal gia_tri)
    {
        string da_lam_sach = goc.Trim().Replace(" ", string.Empty);
        return decimal.TryParse(da_lam_sach, NumberStyles.Number, CultureInfo.InvariantCulture, out gia_tri)
               || decimal.TryParse(da_lam_sach, NumberStyles.Number, CultureInfo.CurrentCulture, out gia_tri);
    }
}
