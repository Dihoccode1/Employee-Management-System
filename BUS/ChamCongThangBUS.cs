using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của ChamCongThang; DAO chịu trách nhiệm SQL.
public sealed class ChamCongThangBUS
{
    private readonly ChamCongThangDAO _hang_thang_dao;
    private readonly DuLieuTinhLuongDAO _cac_du_lieu_nhap_dao;
    private readonly ThamSoHeThongBUS? _tham_so_dich_vu;

    public ChamCongThangBUS(ChamCongThangDAO hang_thang_dao, DuLieuTinhLuongDAO cac_du_lieu_nhap_dao,
        IThamSoHeThongDAO? tham_so_dao = null)
    {
        _hang_thang_dao = hang_thang_dao;
        _cac_du_lieu_nhap_dao = cac_du_lieu_nhap_dao;
        _tham_so_dich_vu = tham_so_dao is null ? null : new ThamSoHeThongBUS(tham_so_dao);
    }

    public Task<List<ChamCongThang>> LayDanhSachAsync() => _hang_thang_dao.LayDanhSachAsync();

    public Task<string> XemMaTiepTheoAsync() => _hang_thang_dao.XemMaTiepTheoAsync();

    // Lịch làm việc thứ Hai đến thứ Bảy, cùng quy tắc với dữ liệu chấm công hiện có.
    public static int TinhNgayCongChuan(int thang, int nam)
    {
        var (dau, cuoi) = KhoangNgayTrongThang(thang, nam);
        return Enumerable.Range(0, cuoi.Day).Count(n => dau.AddDays(n).DayOfWeek != DayOfWeek.Sunday);
    }

    public static ChamCongThang KiemTraNhapTay(ChamCongThang muc)
    {
        ArgumentNullException.ThrowIfNull(muc);
        KiemTraMaBanGhi(muc.Ma);
        string ma_nv = LamSachChuoi(muc.MaNhanVien, "Mã nhân viên", 25, true).ToUpperInvariant();
        decimal chuan = TinhNgayCongChuan(muc.Thang, muc.Nam);
        foreach (var (so, nhan) in new[] { (muc.NgayDiLam,"Ngày đi làm"), (muc.NgayNghiHuongLuong,"Nghỉ hưởng lương"),
            (muc.NgayNghiKhongLuong,"Nghỉ không lương"), (muc.NgayNghiCoPhep,"Nghỉ có phép"), (muc.NgayNghiKhongPhep,"Nghỉ không phép") })
            KiemTraSo(so, nhan, chuan);
        KiemTraSo(muc.GioTangCa, "Giờ tăng ca", DateTime.DaysInMonth(muc.Nam, muc.Thang) * 24);
        if (muc.NgayDiLam + muc.NgayNghiHuongLuong + muc.NgayNghiKhongLuong != chuan)
            throw new ArgumentException($"Đi làm + nghỉ hưởng lương + nghỉ không lương phải bằng {chuan} ngày công chuẩn.");
        if (muc.NgayNghiCoPhep < muc.NgayNghiHuongLuong
            || muc.NgayNghiCoPhep - muc.NgayNghiHuongLuong + muc.NgayNghiKhongPhep != muc.NgayNghiKhongLuong)
            throw new ArgumentException("Nghỉ có phép phải bao gồm nghỉ hưởng lương. Nghỉ có phép - nghỉ hưởng lương + nghỉ không phép phải bằng nghỉ không lương.");
        if (muc.NgayDiLam == 0 && muc.GioTangCa > 0)
            throw new ArgumentException("Không có ngày đi làm thì không được nhập giờ tăng ca.");
        return muc with { MaNhanVien = ma_nv, NgayCongChuan = chuan,
            NgayCongTinhLuong = muc.NgayDiLam + muc.NgayNghiHuongLuong };
    }

    // Lưu đúng số người dùng nhập, không ghi đè bằng dữ liệu chấm công ngày.
    public async Task<string> LuuNhapTayAsync(ChamCongThang muc)
    {
        muc = KiemTraNhapTay(muc);
        if(string.IsNullOrEmpty(muc.Ma)) KiemTraKyThemMoi.Ky(muc.Thang,muc.Nam,"Kỳ chấm công tháng");
        if (await _cac_du_lieu_nhap_dao.LayHoSoTinhLuongAsync(muc.MaNhanVien) is null)
            throw new ArgumentException("Mã nhân viên không tồn tại. Hãy nhập mã hoặc chọn từ gợi ý.");
        if (await _hang_thang_dao.TonTaiKyAsync(muc.MaNhanVien, muc.Thang, muc.Nam, muc.Ma))
            throw new InvalidOperationException("Nhân viên đã có chấm công tháng này. Hãy chọn Sửa để cập nhật.");
        return await _hang_thang_dao.LuuAsync(muc);
    }

    public async Task<ChamCongThang> TinhToanAsync(
        string nhan_vien_ma, int thang, int nam, decimal chuan_cac_ngay)
    {
        KiemTraMaBatBuoc(nhan_vien_ma, "nhân viên");
        var (bat_dau_ngay, ket_thuc_ngay) = KhoangNgayTrongThang(thang, nam);
        KiemTraSo(chuan_cac_ngay, "Ngày công chuẩn", DateTime.DaysInMonth(nam, thang));
        if (chuan_cac_ngay == 0)
            throw new ArgumentException("Ngày công chuẩn phải lớn hơn 0.");

        var cac_ban_ghi = await _cac_du_lieu_nhap_dao.LayChamCongNgayAsync(nhan_vien_ma, bat_dau_ngay, ket_thuc_ngay);
        if (cac_ban_ghi.Count == 0)
            throw new InvalidOperationException("Nhân viên chưa có dữ liệu chấm công trong tháng.");

        // Đọc tham số đang lưu trong SQL Server thay vì cố định 8 giờ cho mọi cấu hình.
        decimal chuan_hang_ngay_gio = _tham_so_dich_vu is null ? 8
            : await _tham_so_dich_vu.LayGiaTriThapPhanAsync("STANDARD_WORK_HOURS", 8, CancellationToken.None);
        if (chuan_hang_ngay_gio is <= 0 or > 24)
            throw new InvalidOperationException("Tham số giờ làm việc chuẩn phải lớn hơn 0 và không quá 24 giờ.");

        decimal thuc_te_cac_ngay = 0;
        decimal huong_luong_cac_ngay = 0;
        decimal khong_luong_cac_ngay = 0;
        decimal co_phep_cac_ngay = 0;
        decimal khong_phep_cac_ngay = 0;
        decimal tang_ca = 0;
        foreach (var ban_ghi in cac_ban_ghi)
        {
            switch (ban_ghi.ChamCongTrangThai.Trim().ToUpperInvariant())
            {
                case "CÓ MẶT":
                case "ĐI LÀM":
                    thuc_te_cac_ngay++;
                    double gio = (ban_ghi.GioRa - ban_ghi.GioVao).TotalHours;
                    if (gio < 0)
                        gio += 24; // Ca làm có thể kết thúc sau nửa đêm.
                    tang_ca += Math.Max(0, (decimal)gio - chuan_hang_ngay_gio);
                    break;
                case "NGHỈ HƯỞNG LƯƠNG":
                    huong_luong_cac_ngay++;
                    co_phep_cac_ngay++;
                    break;
                case "NGHỈ KHÔNG LƯƠNG":
                    khong_luong_cac_ngay++;
                    break;
                case "NGHỈ CÓ PHÉP":
                    co_phep_cac_ngay++;
                    khong_luong_cac_ngay++;
                    break;
                case "NGHỈ KHÔNG PHÉP":
                    khong_phep_cac_ngay++;
                    khong_luong_cac_ngay++;
                    break;
                default:
                    throw new InvalidOperationException($"Chưa có quy tắc tổng hợp cho trạng thái \"{ban_ghi.ChamCongTrangThai}\" ngày {ban_ghi.NgayLamViec:dd/MM/yyyy}.");
            }
        }

        return new ChamCongThang
        {
            MaNhanVien = nhan_vien_ma,
            Thang = thang,
            Nam = nam,
            NgayCongChuan = chuan_cac_ngay,
            NgayDiLam = thuc_te_cac_ngay,
            NgayNghiHuongLuong = huong_luong_cac_ngay,
            NgayNghiKhongLuong = khong_luong_cac_ngay,
            NgayNghiCoPhep = co_phep_cac_ngay,
            NgayNghiKhongPhep = khong_phep_cac_ngay,
            GioTangCa = LamTron(tang_ca),
            NgayCongTinhLuong = thuc_te_cac_ngay + huong_luong_cac_ngay
        };
    }

    public async Task<string> LuuAsync(
        string id, string nhan_vien_ma, int thang, int nam, decimal chuan_cac_ngay)
    {
        KiemTraMaBanGhi(id);
        if(string.IsNullOrEmpty(id)) KiemTraKyThemMoi.Ky(thang,nam,"Kỳ chấm công tháng");
        var muc = await TinhToanAsync(nhan_vien_ma, thang, nam, chuan_cac_ngay);
        return await _hang_thang_dao.LuuAsync(muc with { Ma = id });
    }

    public Task XoaAsync(string id) => _hang_thang_dao.XoaAsync(KiemTraMaBatBuoc(id, "bản chấm công tháng"));
}
