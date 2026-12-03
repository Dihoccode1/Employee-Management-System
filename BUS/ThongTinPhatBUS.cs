using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

public sealed class ThongTinPhatBUS(ThongTinPhatDAO dao, QuyDinhPhatDAO quy_dinh_dao)
{
    public Task<List<ThongTinPhat>> LayBangLuongAsync() => dao.LayBangLuongAsync();
    public Task<List<QuyDinhPhat>> LayQuyDinhAsync() => quy_dinh_dao.LayDanhSachAsync();

    public Task<string> ThemAsync(ThongTinPhat ban_goc, decimal so_tien, string ly_do, string? ma_quy_dinh)
    {
        ArgumentNullException.ThrowIfNull(ban_goc);
        if (ban_goc.SoTienPhat > 0)
            throw new ArgumentException("Kỳ lương đã có khoản phạt. Hãy dùng chức năng Sửa.");
        return LuuAsync(ban_goc, so_tien, ly_do, ma_quy_dinh);
    }

    public Task<string> SuaAsync(ThongTinPhat ban_goc, decimal so_tien, string ly_do, string? ma_quy_dinh)
    {
        KiemTraDaCoPhat(ban_goc);
        return LuuAsync(ban_goc, so_tien, ly_do, ma_quy_dinh);
    }

    // Xóa khoản phạt, hoàn lại đúng số tiền vào thực nhận; không xóa bảng lương của nhân viên.
    public async Task XoaAsync(ThongTinPhat ban_goc)
    {
        KiemTraDaCoPhat(ban_goc);
        KiemTraSo(ban_goc.LuongThucNhan + ban_goc.SoTienPhat, "Lương sau khi bỏ phạt", ToiDaTien);
        await dao.LuuAsync(ban_goc, 0, "", null);
    }

    private async Task<string> LuuAsync(ThongTinPhat ban_goc, decimal so_tien, string ly_do, string? ma_quy_dinh)
    {
        KiemTraMaBatBuoc(ban_goc.Ma, "bảng lương của nhân viên");
        KiemTraSo(so_tien, "Tiền phạt", ToiDaTien);
        if (so_tien == 0) throw new ArgumentException("Tiền phạt phải lớn hơn 0. Dùng Xóa để bỏ khoản phạt.");
        ly_do = LamSachChuoi(ly_do, "Lý do phạt", 500, true);
        KiemTraSo(ban_goc.LuongThucNhan + ban_goc.SoTienPhat - so_tien, "Lương sau khi phạt", ToiDaTien);
        QuyDinhPhat? quy_dinh = null;
        if (!string.IsNullOrWhiteSpace(ma_quy_dinh))
        {
            quy_dinh = await quy_dinh_dao.LayTheoMaAsync(ma_quy_dinh)
                ?? throw new ArgumentException("Quy định phạt không còn tồn tại.");
            if (quy_dinh.NgayHieuLuc.Date > KhoangNgayTrongThang(ban_goc.Thang, ban_goc.Nam).NgayKetThuc)
                throw new ArgumentException("Quy định phạt chưa có hiệu lực trong kỳ lương này.");
        }
        return await dao.LuuAsync(ban_goc, so_tien, ly_do, quy_dinh);
    }

    private static void KiemTraDaCoPhat(ThongTinPhat ban_goc)
    {
        ArgumentNullException.ThrowIfNull(ban_goc);
        if (ban_goc.SoTienPhat <= 0) throw new ArgumentException("Hãy chọn khoản phạt trong bảng bên dưới.");
    }
}
