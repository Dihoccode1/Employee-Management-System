using System.Globalization;
using DAO;

namespace BUS;

// Đối chiếu đúng kỳ/nhân viên; ưu tiên nguồn đã chụp khi tính và lưu bảng lương.
public sealed class GiaiThichBangLuongBUS(DuLieuTinhLuongDAO du_lieu, ChamCongThangDAO cong_thang)
{
    public async Task<GiaiThichKhoanLuong> LayAsync(BangLuong bl, string thuoc_tinh)
    {
        ArgumentNullException.ThrowIfNull(bl);
        return GiaiThich(bl, thuoc_tinh, await LayNguonAsync(bl));
    }

    // Cửa sổ tổng quan tải nguồn một lần cho tất cả khoản của cùng bảng lương.
    public async Task<List<GiaiThichKhoanLuong>> LayTatCaAsync(BangLuong bl)
    {
        ArgumentNullException.ThrowIfNull(bl);
        var nguon = await LayNguonAsync(bl);
        string[] cac_khoan = [nameof(BangLuong.LuongCoBan), nameof(BangLuong.NgayCong),
            nameof(BangLuong.ThuongLeTet), nameof(BangLuong.ThuongDuAn), nameof(BangLuong.PhuCapChucVu),
            nameof(BangLuong.PhuCapThamNien), nameof(BangLuong.PhuCapDuAn), nameof(BangLuong.TienPhat),
            nameof(BangLuong.LuongThucNhan)];
        return cac_khoan.Select(cot => GiaiThich(bl, cot, nguon)).ToList();
    }

    private async Task<NguonChiTietBangLuong> LayNguonAsync(BangLuong bl)
    {
        if (bl.NguonChiTiet is { } da_luu) return da_luu;
        var ky = KiemTraDuLieuLuong.KhoangNgayTrongThang(bl.ThangLuong, bl.NamLuong);
        return new NguonChiTietBangLuong
        {
            HoSo = await du_lieu.LayHoSoTinhLuongAsync(bl.MaNhanVien) ?? new HoSoTinhLuong(),
            CongThang = await cong_thang.LayTheoMaAsync(bl.MaChamCongThang),
            PhuCap = await du_lieu.LayPhuCapAsync(bl.MaNhanVien, ky.NgayBatDau, ky.NgayKetThuc),
            KhenThuong = await du_lieu.LayThuongAsync(bl.MaNhanVien, ky.NgayBatDau, ky.NgayKetThuc),
            QuyDinhPhat = bl.QuyDinhPhat
        };
    }

    private static GiaiThichKhoanLuong GiaiThich(BangLuong bl, string thuoc_tinh, NguonChiTietBangLuong nguon)
    {
        bool da_luu = bl.NguonChiTiet is not null;
        GiaiThichKhoanLuong Moi(string ten, decimal so, string dien_giai, params string[] cot) => new()
        {
            TieuDe = ten, SoDaLuu = so, DienGiai = dien_giai, CacCot = cot.ToList(), NguonDaLuu = da_luu
        };
        GiaiThichKhoanLuong ket_qua;
        switch (thuoc_tinh)
        {
            case nameof(BangLuong.ThuongLeTet):
            case nameof(BangLuong.ThuongDuAn):
                bool thuong_du_an = thuoc_tinh == nameof(BangLuong.ThuongDuAn);
                ket_qua = Moi(thuong_du_an ? "Chi tiết thưởng dự án" : "Chi tiết thưởng lễ/Tết và thưởng khác",
                    thuong_du_an ? bl.ThuongDuAn : bl.ThuongLeTet,
                    thuong_du_an ? "Cộng các khoản thưởng có mã dự án, ngày thưởng nằm trong tháng lương."
                        : "Cộng các khoản thưởng không gắn dự án trong tháng, gồm thưởng lễ/Tết, chuyên cần hoặc khoản khác theo chứng từ.",
                    "Mã thưởng", "Mã quy định", "Quy định thưởng", "Mã dự án", "Dự án", "Ngày thưởng", "Lý do", "Số tiền (đ)");
                var thuong = nguon.KhenThuong.Where(t => (t.MaDuAn is not null) == thuong_du_an).ToList();
                foreach (var t in thuong)
                    ket_qua.CacDong.Add([t.Ma, t.MaQuyDinhThuong, t.QuyDinhTen, t.MaDuAn, t.TenDuAn,
                        t.NgayThuong, LyDo(t.LyDo), t.SoTienThuong]);
                ket_qua.TongNguon = thuong.Sum(t => t.SoTienThuong);
                break;

            case nameof(BangLuong.PhuCapThamNien):
            case nameof(BangLuong.PhuCapDuAn):
                bool phu_cap_du_an = thuoc_tinh == nameof(BangLuong.PhuCapDuAn);
                ket_qua = Moi(phu_cap_du_an ? "Chi tiết phụ cấp dự án" : "Chi tiết phụ cấp thâm niên",
                    phu_cap_du_an ? bl.PhuCapDuAn : bl.PhuCapThamNien,
                    "Cộng các khoản phụ cấp có thời gian hiệu lực giao với tháng lương. "
                        + (phu_cap_du_an ? "Chỉ lấy các khoản gắn mã dự án."
                            : $"Chỉ lấy các khoản không gắn dự án. Ngày vào làm: {nguon.HoSo.NgayVaoLam:dd/MM/yyyy}."),
                    "Mã phụ cấp", "Mã quy định", "Quy định phụ cấp", "Mã dự án", "Dự án", "Từ ngày", "Đến ngày", "Lý do", "Số tiền (đ)");
                var phu_cap = nguon.PhuCap.Where(p => (p.MaDuAn is not null) == phu_cap_du_an).ToList();
                foreach (var p in phu_cap)
                    ket_qua.CacDong.Add([p.Ma, p.MaQuyDinhPhuCap, p.QuyDinhTen, p.MaDuAn, p.TenDuAn,
                        p.NgayBatDau, p.NgayKetThuc, LyDo(p.LyDo), p.SoTienPhuCap]);
                ket_qua.TongNguon = phu_cap.Sum(p => p.SoTienPhuCap);
                break;

            case nameof(BangLuong.PhuCapChucVu):
                ket_qua = Moi("Chi tiết phụ cấp chức vụ", bl.PhuCapChucVu,
                    "Phụ cấp chức vụ là số tiền được nhập khi lập bảng lương. Mức của chức vụ là căn cứ tham khảo, không tự thay thế số đã lưu.",
                    "Mã chức vụ", "Chức vụ", "Mức theo chức vụ (đ)", "Số tiền đã lưu (đ)", "Lý do / ghi chú");
                string ly_do = bl.LyDoPhuCapChucVu;
                if (string.IsNullOrWhiteSpace(ly_do))
                    ly_do = bl.PhuCapChucVu == nguon.HoSo.PhuCapChucVuQuyDinh
                        ? "Số đã lưu bằng mức phụ cấp của chức vụ trong nguồn đối chiếu."
                        : "Số nhập khi lập bảng lương khác mức chức vụ; chưa lưu lý do điều chỉnh.";
                ket_qua.CacDong.Add([nguon.HoSo.MaChucVu, nguon.HoSo.TenChucVu,
                    nguon.HoSo.PhuCapChucVuQuyDinh, bl.PhuCapChucVu, ly_do]);
                break;

            case nameof(BangLuong.TienPhat):
                ket_qua = Moi("Chi tiết tiền phạt", bl.TienPhat,
                    "Tiền phạt được nhập khi lập bảng lương; không tự suy ra nguyên nhân từ ngày nghỉ hoặc số tiền.",
                    "Căn cứ", "Chi tiết", "Số tiền (đ)");
                string ly_do_phat = bl.TienPhat == 0 ? "Kỳ này không có tiền phạt." : string.IsNullOrWhiteSpace(bl.LyDoPhat)
                    ? "Chưa có lý do phạt được lưu. Cần bổ sung ở màn hình Sửa bảng lương." : bl.LyDoPhat;
                ket_qua.CacDong.Add([bl.Ma, ly_do_phat, bl.TienPhat]);
                var quy_dinh_phat = nguon.QuyDinhPhat ?? bl.QuyDinhPhat;
                if (quy_dinh_phat is not null)
                    ket_qua.CacDong.Add([quy_dinh_phat.Ma,
                        $"Quy định: {quy_dinh_phat.Ten}. Mức tham khảo: {So(quy_dinh_phat.SoTienPhat)} đ. "
                        + $"Hiệu lực: {quy_dinh_phat.NgayHieuLuc:dd/MM/yyyy}. {quy_dinh_phat.MoTa} "
                        + "Số tiền áp dụng là khoản đã lưu ở dòng bảng lương.", null]);
                if (nguon.CongThang is { } cong)
                    ket_qua.CacDong.Add([cong.Ma, $"Chấm công tham khảo: {cong.NgayNghiKhongPhep:N2} ngày nghỉ không phép; "
                        + $"{cong.NgayNghiKhongLuong:N2} ngày nghỉ không lương. Đây không phải lý do phạt nếu chưa được ghi nhận.", null]);
                ket_qua.TongNguon = bl.TienPhat;
                break;

            case nameof(BangLuong.LuongCoBan):
                ket_qua = Moi("Chi tiết lương cơ bản", bl.LuongCoBan,
                    "Lương cơ bản được lấy từ hồ sơ nhân viên khi tính lương, trước khi quy đổi theo ngày công.",
                    "Mã nhân viên", "Nhân viên", "Ngày vào làm", "Mã chức vụ", "Chức vụ", "Lương trong nguồn (đ)");
                ket_qua.CacDong.Add([bl.MaNhanVien, nguon.HoSo.TenNhanVien, nguon.HoSo.NgayVaoLam,
                    nguon.HoSo.MaChucVu, nguon.HoSo.TenChucVu, nguon.HoSo.LuongCoBan]);
                ket_qua.TongNguon = nguon.HoSo.LuongCoBan;
                break;

            case nameof(BangLuong.NgayCong):
                ket_qua = new GiaiThichKhoanLuong
                {
                    TieuDe = "Chi tiết ngày công tính lương", SoDaLuu = bl.NgayCong, DonVi = "ngày", NguonDaLuu = da_luu,
                    DienGiai = "Công tính lương = ngày đi làm + ngày nghỉ hưởng lương. Giờ tăng ca được theo dõi riêng, không tự cộng thành ngày công.",
                    CacCot = ["Mã công tháng", "Công chuẩn", "Đi làm", "Nghỉ hưởng lương", "Nghỉ không lương", "Nghỉ không phép", "Giờ tăng ca", "Công tính lương"]
                };
                if (nguon.CongThang is { } c)
                {
                    ket_qua.CacDong.Add([c.Ma, c.NgayCongChuan, c.NgayDiLam, c.NgayNghiHuongLuong,
                        c.NgayNghiKhongLuong, c.NgayNghiKhongPhep, c.GioTangCa, c.NgayCongTinhLuong]);
                    ket_qua.TongNguon = c.NgayCongTinhLuong;
                }
                break;

            case nameof(BangLuong.LuongThucNhan):
                ket_qua = Moi("Giải thích lương thực nhận", bl.LuongThucNhan,
                    "Thực nhận = lương theo công + thưởng lễ/Tết, thưởng khác + thưởng dự án + các phụ cấp − tiền phạt.",
                    "Khoản", "Cách tính / căn cứ", "Số tiền (đ)");
                decimal luong_cong;
                if (nguon.CongThang is { NgayCongChuan: > 0 } m)
                {
                    luong_cong = KiemTraDuLieuLuong.LamTron(bl.LuongCoBan * bl.NgayCong / m.NgayCongChuan);
                    ket_qua.CacDong.Add(["Lương theo ngày công", $"{So(bl.LuongCoBan)} × {So(bl.NgayCong)} / {So(m.NgayCongChuan)}", luong_cong]);
                }
                else
                {
                    luong_cong = bl.LuongThucNhan - bl.ThuongLeTet - bl.ThuongDuAn - bl.PhuCapChucVu - bl.PhuCapThamNien - bl.PhuCapDuAn + bl.TienPhat;
                    ket_qua.CacDong.Add(["Lương theo ngày công", "Không còn công chuẩn nguồn; phần lương này được suy ra từ tổng đã lưu.", luong_cong]);
                }
                ket_qua.CacDong.Add(["Thưởng lễ/Tết và khác", "Nhấp đúp cột thưởng để xem từng mã và lý do.", bl.ThuongLeTet]);
                ket_qua.CacDong.Add(["Thưởng dự án", "Nhấp đúp cột thưởng dự án để xem mã và tên dự án.", bl.ThuongDuAn]);
                ket_qua.CacDong.Add(["Phụ cấp chức vụ", bl.LyDoPhuCapChucVu, bl.PhuCapChucVu]);
                ket_qua.CacDong.Add(["Phụ cấp thâm niên", "Các khoản phụ cấp không gắn dự án.", bl.PhuCapThamNien]);
                ket_qua.CacDong.Add(["Phụ cấp dự án", "Các khoản phụ cấp gắn dự án.", bl.PhuCapDuAn]);
                ket_qua.CacDong.Add(["Tiền phạt (trừ)", LyDo(bl.LyDoPhat), -bl.TienPhat]);
                ket_qua.TongNguon = luong_cong + bl.ThuongLeTet + bl.ThuongDuAn + bl.PhuCapChucVu + bl.PhuCapThamNien + bl.PhuCapDuAn - bl.TienPhat;
                break;

            default:
                throw new ArgumentException("Cột này không phải khoản lương cần giải thích.");
        }
        ket_qua.ThuocTinh = thuoc_tinh;
        ket_qua.GhiChuNguon = da_luu ? "Nguồn đã được lưu cùng bảng lương tại lần tính/lưu gần nhất."
            : "Bảng lương cũ chưa lưu chi tiết nguồn. Đang đối chiếu với chứng từ và hồ sơ hiện tại; dữ liệu có thể đã thay đổi.";
        if (ket_qua.TongNguon is decimal tong && tong != ket_qua.SoDaLuu)
            ket_qua.GhiChuNguon += $" Tổng nguồn {So(tong)} {ket_qua.DonVi} khác số đã lưu {So(ket_qua.SoDaLuu)} {ket_qua.DonVi}. Không tự sửa số tiền bảng lương.";
        return ket_qua;
    }

    private static string LyDo(string chuoi) => string.IsNullOrWhiteSpace(chuoi) ? "Chưa ghi lý do." : chuoi;
    private static string So(decimal so) => so.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"));
}
