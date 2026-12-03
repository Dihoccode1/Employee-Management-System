using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BUS;
using DAO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.CauHinh;
using Web.MoHinh;

namespace Web.Pages;

// Lớp giao diện Web: nhận GET/POST rồi gọi BUS; không viết SQL hoặc công thức lương ở đây.
public sealed class TrangBangLuong(
    BangLuongBUS bang_luong_dich_vu,
    CauHinhCoSoDuLieu co_so_du_lieu,
    ILogger<TrangBangLuong> bo_ghi_nhat_ky) : PageModel
{
    private static readonly CultureInfo hien_thi_van_hoa = CultureInfo.GetCultureInfo("vi-VN");

    // Razor tự liên kết các ô ten="du_lieu_nhap.…" khi người dùng gửi màn hình POST.
    [BindProperty]
    public DuLieuNhapBangLuong input { get; set; } = new();

    // Bộ lọc và mã lựa chọn được giữ trên URL để chọn dòng và tải lại trang.
    [BindProperty(SupportsGet = true)]
    public BoLocTrangBangLuong filter { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? selected_id { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool show_search { get; set; }

    // Bốn chế độ giao diện giống ung_dung; thay đổi bằng GET, không thay đổi dữ liệu SQL.
    [BindProperty(SupportsGet = true)]
    public string? mode { get; set; } = "add";

    // Tìm nhanh độc lập với các điều kiện nâng cao, giống ô Tìm nhanh trong WinForms.
    [BindProperty(SupportsGet = true), StringLength(200, ErrorMessage = "Từ khóa tối đa 200 ký tự.")]
    public string? quick_search { get; set; }

    public List<BangLuong> danh_sach_bang_luong { get; private set; } = [];
    public List<ChamCongThang> danh_sach_cong_thang { get; private set; } = [];
    public List<QuyDinhPhat> danh_sach_quy_dinh_phat { get; private set; } = [];
    public BangLuong? ban_ghi_da_chon { get; private set; }
    public BangLuong? ket_qua { get; private set; }
    public bool da_tai_du_lieu { get; private set; }
    public bool xac_nhan_xoa { get; private set; }
    public int tong_so { get; private set; }
    public string? thong_bao { get; private set; }
    public string ma_tiep_theo { get; private set; } = string.Empty;
    public string ma => mode == "add" ? ma_tiep_theo : ban_ghi_da_chon?.Ma ?? string.Empty;
    public bool che_do_tim => mode == "search";
    public bool co_the_sua => da_tai_du_lieu && (mode == "add" || mode == "edit" && ban_ghi_da_chon is not null);
    public bool co_the_luu => co_the_sua && danh_sach_cong_thang.Count > 0;
    public string nhan_nut_luu => mode switch
    {
        "edit" => "Lưu thay đổi",
        "delete" => "Xác nhận xóa",
        _ => "Lưu bảng lương mới"
    };
    public string nhan_ban_ghi => mode switch
    {
        "edit" => ban_ghi_da_chon is null ? "Sửa: chọn bảng lương trong bảng bên dưới" : $"Sửa bảng lương [{ban_ghi_da_chon.Ma}]",
        "delete" => ban_ghi_da_chon is null ? "Xóa: chọn bảng lương trong bảng bên dưới" : $"Xóa bảng lương [{ban_ghi_da_chon.Ma}]",
        "search" => "Tìm kiếm bảng lương",
        _ => "Thêm bảng lương mới"
    };

    // GET chỉ tải dữ liệu và hiển thị lựa chọn; không thay đổi cơ sở dữ liệu.
    public async Task OnGetAsync()
    {
        if (await TaiTrangDuLieuAsync())
            HienThiDaChonBanGhi();
    }

    // Tính thử bằng đúng BangLuongBUS mà WinForms đang sử dụng; chưa lưu vào SQL Server.
    public async Task<IActionResult> OnPostXemTruocAsync()
    {
        if (!await TaiTrangDuLieuAsync() || !ModelState.IsValid || !KiemTraNhapLieuCheDo())
            return Page();

        try
        {
            ket_qua = await bang_luong_dich_vu.TinhLuongAsync(input.MaChamCongThang,
                input.PhuCapChucVu, input.TienPhat, input.TrangThai, input.LyDoPhat, input.LyDoPhuCapChucVu, input.MaQuyDinhPhat);
            thong_bao = "Đã tính lương. Kết quả chưa được lưu.";
        }
        catch (Exception ngoai_le)
        {
            HienThiLoi(ngoai_le);
        }
        return Page();
    }

    // Lưu luôn tính lại trong BUS, bỏ qua mọi giá trị lương tự tính giả mạo từ trình duyệt.
    public async Task<IActionResult> OnPostLuuAsync()
    {
        if (!await TaiTrangDuLieuAsync() || !ModelState.IsValid || !KiemTraNhapLieuCheDo())
            return Page();

        try
        {
            string da_luu_ma = mode == "add"
                ? await bang_luong_dich_vu.ThemAsync(input.MaChamCongThang, input.PhuCapChucVu, input.TienPhat, input.TrangThai, input.LyDoPhat, input.LyDoPhuCapChucVu, input.MaQuyDinhPhat)
                : await bang_luong_dich_vu.SuaAsync(selected_id ?? string.Empty,
                    input.MaChamCongThang, input.PhuCapChucVu, input.TienPhat, input.TrangThai, input.LyDoPhat, input.LyDoPhuCapChucVu, input.MaQuyDinhPhat);
            TempData["SuccessMessage"] = $"Đã lưu bảng lương mã {da_luu_ma}.";
            // POST/Redirect/GET: F5 sau khi lưu chỉ tải lại GET, tránh gửi lại lệnh thêm.
            return RedirectToPage("/BangLuong", mode == "add" ? LayGiaTriDuongDan() : LayGiaTriDuongDan(da_luu_ma));
        }
        catch (Exception ngoai_le)
        {
            HienThiLoi(ngoai_le);
            return Page();
        }
    }

    // Bước đầu chỉ hiện xác nhận xóa; những ô nhập chưa hoàn thành không cản việc chọn xóa.
    public async Task<IActionResult> OnPostXacNhanXoaAsync()
    {
        BoQuaNhapLieuKiemTra();
        if (await TaiTrangDuLieuAsync() && KiemTraXoaCheDo())
        {
            HienThiDaChonBanGhi();
            xac_nhan_xoa = true;
        }
        return Page();
    }

    // Chỉ màn hình xác nhận POST có token chống giả mạo mới gọi nghiệp vụ xóa thực tế.
    public async Task<IActionResult> OnPostXoaAsync()
    {
        BoQuaNhapLieuKiemTra();
        if (!await TaiTrangDuLieuAsync() || !ModelState.IsValid || !KiemTraXoaCheDo())
            return Page();

        try
        {
            string dang_xoa_ma = ban_ghi_da_chon!.Ma;
            await bang_luong_dich_vu.XoaAsync(dang_xoa_ma);
            TempData["SuccessMessage"] = $"Đã xóa bảng lương mã {dang_xoa_ma}.";
            return RedirectToPage("/BangLuong", LayGiaTriDuongDan());
        }
        catch (Exception ngoai_le)
        {
            HienThiLoi(ngoai_le);
            HienThiDaChonBanGhi();
            return Page();
        }
    }

    // Nạp qua BUS; luôn tra lựa chọn từ toàn bộ danh sách trước khi áp dụng bộ lọc.
    private async Task<bool> TaiTrangDuLieuAsync()
    {
        ChuanHoaCheDo();
        if (!co_so_du_lieu.LaDaCauHinh)
        {
            ModelState.AddModelError(string.Empty, "Chưa cấu hình kết nối SQL Server. Hãy thiết lập HRM_CONNECTION_STRING.");
            return false;
        }
        try
        {
            var tat_ca_cac_ban_ghi = await bang_luong_dich_vu.LayDanhSachAsync();
            danh_sach_cong_thang = await bang_luong_dich_vu.LayChamCongThangAsync();
            danh_sach_quy_dinh_phat = await bang_luong_dich_vu.LayQuyDinhPhatAsync();
            // Chỉ xem mã tiếp theo; SQL Server vẫn tự sinh mã thực tế khi INSERT.
            if (mode == "add") ma_tiep_theo = await bang_luong_dich_vu.XemMaTiepTheoAsync();
            tong_so = tat_ca_cac_ban_ghi.Count;
            ban_ghi_da_chon = tat_ca_cac_ban_ghi.FirstOrDefault(ban_ghi => ban_ghi.Ma == selected_id);
            danh_sach_bang_luong = LocCacBanGhi(tat_ca_cac_ban_ghi);
            da_tai_du_lieu = true;
            return true;
        }
        catch (Exception ngoai_le)
        {
            HienThiLoi(ngoai_le);
            return false;
        }
    }

    // Giữ ô nhập hợp lệ khi mở lại bản ghi; chỉ gọi khi muốn hiển thị dữ liệu đã lưu.
    private void HienThiDaChonBanGhi()
    {
        if (mode is "add" or "search" || !KiemTraLuaChon() || ban_ghi_da_chon is null)
            return;
        input = new DuLieuNhapBangLuong
        {
            MaChamCongThang = ban_ghi_da_chon.MaChamCongThang,
            PhuCapChucVu = ban_ghi_da_chon.PhuCapChucVu,
            TienPhat = ban_ghi_da_chon.TienPhat,
            MaQuyDinhPhat = ban_ghi_da_chon.MaQuyDinhPhat,
            LyDoPhat = ban_ghi_da_chon.LyDoPhat,
            LyDoPhuCapChucVu = ban_ghi_da_chon.LyDoPhuCapChucVu,
            TrangThai = ban_ghi_da_chon.TrangThai
        };
        ket_qua = ban_ghi_da_chon;
    }

    // Không cho một mã đã bị người khác xóa chuyển thành thao tác thêm mới ngoài ý muốn.
    private bool KiemTraLuaChon(bool yeu_cau_da_ton_tai = false)
    {
        if (ban_ghi_da_chon is not null || (!yeu_cau_da_ton_tai && string.IsNullOrEmpty(selected_id)))
            return true;
        ModelState.AddModelError(string.Empty, "Bảng lương đã chọn không còn tồn tại. Hãy tải lại hoặc chọn Thêm mới.");
        return false;
    }

    // Giữ tương thích liên kết cũ chưa có mode; chỉ chấp nhận bốn chế độ đã định nghĩa.
    private void ChuanHoaCheDo()
    {
        bool co_che_do = Request.Query.ContainsKey(nameof(mode))
            || Request.HasFormContentType && Request.Form.ContainsKey(nameof(mode));
        if (!co_che_do)
            mode = show_search ? "search" : string.IsNullOrEmpty(selected_id) ? "add" : "edit";
        if (mode is not ("add" or "edit" or "delete" or "search"))
        {
            ModelState.AddModelError(nameof(mode), "Chế độ thao tác không hợp lệ.");
            mode = "add";
        }
        show_search = che_do_tim;
    }

    // Tách Thêm/Sửa khỏi Xóa/Tìm kiếm cả ở server, tránh nút ẩn vẫn gửi lệnh lưu được.
    private bool KiemTraNhapLieuCheDo()
    {
        if (mode == "add" && string.IsNullOrEmpty(selected_id)) return true;
        if (mode == "edit") return KiemTraLuaChon(yeu_cau_da_ton_tai: true);
        ModelState.AddModelError(string.Empty, "Hãy chọn chế độ Thêm hoặc Sửa để lưu hoặc tính lương.");
        return false;
    }

    private bool KiemTraXoaCheDo()
    {
        if (mode == "delete") return KiemTraLuaChon(yeu_cau_da_ton_tai: true);
        ModelState.AddModelError(string.Empty, "Hãy chọn chế độ Xóa và chọn bảng lương cần xóa.");
        return false;
    }

    // Chuyển lựa chọn trên màn hình sang bộ lọc BUS dùng chung với WinForms, tìm trên ArrayList.
    private List<BangLuong> LocCacBanGhi(List<BangLuong> tat_ca_cac_ban_ghi)
    {
        // Giữ danh sách khi số tiền/từ khóa liên kết không hợp lệ; validation tổng hợp giải thích lỗi.
        if (ModelState.Any(muc => muc.Key.StartsWith("filter.", StringComparison.OrdinalIgnoreCase)
            && muc.Value?.Errors.Count > 0))
            return tat_ca_cac_ban_ghi;
        var tim_kiem_loc = new BoLocTimKiemLuong(filter.TuKhoa ?? string.Empty,
            filter.Ghep switch
            {
                "and" => CachGhepTimKiemLuong.TatCa,
                "or" => CachGhepTimKiemLuong.BatKy,
                _ => throw new ArgumentException("Hãy chọn AND hoặc OR.")
            }, filter.PhuDinh,
            filter.SoSanh switch
            {
                "eq" => ToanTuTimKiemLuong.Bang,
                "ne" => ToanTuTimKiemLuong.KhongBang,
                "gt" => ToanTuTimKiemLuong.LonHon,
                "ge" => ToanTuTimKiemLuong.LonHonHoacBang,
                "lt" => ToanTuTimKiemLuong.NhoHon,
                "le" => ToanTuTimKiemLuong.NhoHonHoacBang,
                _ => throw new ArgumentException("Toán tử so sánh không hợp lệ.")
            }, filter.DungDieuKienSo ? filter.SoTien : null);
        // BUS so sánh decimal và ghép AND/OR/NOT; PageModel chỉ cung cấp các trường hiển thị.
        string TimKiemVanBan(BangLuong ban_ghi) => $"{ban_ghi.Ma} {ban_ghi.TenNhanVien} {ban_ghi.ThangLuong:00}/{ban_ghi.NamLuong} {ban_ghi.TrangThai}";
        var da_loc = TimKiemLuong.TimKiem<BangLuong>(new ArrayList(tat_ca_cac_ban_ghi), tim_kiem_loc, TimKiemVanBan, ban_ghi => ban_ghi.LuongThucNhan);
        var nhanh_loc = new BoLocTimKiemLuong(quick_search ?? string.Empty, CachGhepTimKiemLuong.TatCa,
            false, ToanTuTimKiemLuong.Bang, null);
        return TimKiemLuong.TimKiem<BangLuong>(new ArrayList(da_loc), nhanh_loc, TimKiemVanBan, ban_ghi => ban_ghi.LuongThucNhan);
    }

    // Các handler xóa chỉ cần mã bản ghi, không yêu cầu ô chấm công/tiền của màn hình sửa.
    private void BoQuaNhapLieuKiemTra()
    {
        // Khi POST không có nhóm du_lieu_nhap, model binder có thể dùng tên trường không kèm tiền tố.
        string[] nhap_lieu_cac_khoa = [nameof(input), nameof(DuLieuNhapBangLuong.MaChamCongThang),
            nameof(DuLieuNhapBangLuong.PhuCapChucVu), nameof(DuLieuNhapBangLuong.TienPhat), nameof(DuLieuNhapBangLuong.TrangThai),
            nameof(DuLieuNhapBangLuong.MaQuyDinhPhat)];
        foreach (string khoa in ModelState.Keys.Where(khoa => khoa.StartsWith("input.", StringComparison.OrdinalIgnoreCase)
            || nhap_lieu_cac_khoa.Contains(khoa, StringComparer.OrdinalIgnoreCase)).ToArray())
            ModelState.Remove(khoa);
    }

    // Lỗi nghiệp vụ hiển thị cho người dùng; lỗi kết nối/kỹ thuật được ghi log phía server.
    private void HienThiLoi(Exception ngoai_le)
    {
        bo_ghi_nhat_ky.LogError(ngoai_le, "Không thể thực hiện thao tác bảng lương.");
        string loi = ngoai_le is ArgumentException or InvalidOperationException
            ? ngoai_le.Message : "Không thể truy cập dữ liệu. Hãy kiểm tra kết nối SQL Server và thử lại.";
        ModelState.AddModelError(string.Empty, loi);
    }

    // Tái sử dụng bộ lọc khi chọn dòng, tính lương, xác nhận xóa và chuyển hướng sau khi lưu.
    public Dictionary<string, string> LayGiaTriDuongDan(string? ban_ghi_ma = null, string? thao_tac_che_do = null, bool xoa_trang_loc = false) => new()
    {
        ["selected_id"] = ban_ghi_ma ?? string.Empty,
        ["mode"] = thao_tac_che_do ?? mode ?? "add",
        ["quick_search"] = xoa_trang_loc ? string.Empty : quick_search ?? string.Empty,
        ["filter.TuKhoa"] = xoa_trang_loc ? string.Empty : filter.TuKhoa ?? string.Empty,
        ["filter.DungDieuKienSo"] = (!xoa_trang_loc && filter.DungDieuKienSo).ToString().ToLowerInvariant(),
        ["filter.Ghep"] = xoa_trang_loc ? "and" : filter.Ghep,
        ["filter.SoSanh"] = xoa_trang_loc ? "eq" : filter.SoSanh,
        ["filter.SoTien"] = xoa_trang_loc ? string.Empty : filter.SoTien?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
        ["filter.PhuDinh"] = (!xoa_trang_loc && filter.PhuDinh).ToString().ToLowerInvariant()
    };

    // Chỉ định dạng tiếng Việt khi hiển thị; giá trị nhập so vẫn dùng dấu chấm thập phân.
    public static string DinhDangSo(decimal? gia_tri) => gia_tri?.ToString("N2", hien_thi_van_hoa) ?? string.Empty;
}
