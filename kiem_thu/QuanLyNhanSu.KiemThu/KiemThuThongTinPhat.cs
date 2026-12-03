using System.Collections;
using BUS;
using DAO;
using static QuanLyNhanSu.KiemThu.ChuongTrinh;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuThongTinPhat
{
    public static async Task ThucHienSqlAsync(string chuoi_ket_noi)
    {
        var ket_noi = new MyConnection(chuoi_ket_noi);
        var dich_vu = BoTaoDichVu.TaoThongTinPhatDichVu(chuoi_ket_noi);
        var luong = BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi);
        var cong = new ChamCongThangDAO(ket_noi);
        var quy_dinh = BoTaoDichVu.TaoQuyDinhPhatDichVu(chuoi_ket_noi);
        string nhan_vien = (await BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi).LayDanhSachAsync()).First().Ma;
        string ma_cong = await cong.LuuAsync(new()
        {
            MaNhanVien = nhan_vien, Thang = 2, Nam = 2025,
            NgayCongChuan = 26, NgayDiLam = 26, NgayCongTinhLuong = 26
        });
        string ma_quy_dinh = await quy_dinh.LuuAsync(new()
        {
            Ten = "Lỗi kiểm thử thông tin phạt", MoTa = "Biên bản Unicode", SoTienPhat = 100000.25m,
            NgayHieuLuc = new(2024, 1, 1)
        });
        string ma_luong = await luong.ThemAsync(ma_cong, 123456.78m, 0, "Chờ chi trả", ly_do_phu_cap_chuc_vu: "Giữ nguyên phụ cấp");
        async Task<ThongTinPhat> Doc() => (await dich_vu.LayBangLuongAsync()).Single(muc => muc.Ma == ma_luong);
        var ban_dau = await Doc();
        var luong_ban_dau = (await luong.LayDanhSachAsync()).Single(muc => muc.Ma == ma_luong);
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.ThemAsync(ban_dau, 0, "Lỗi", null));
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.ThemAsync(ban_dau, 1, " ", null));
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.ThemAsync(ban_dau, ban_dau.LuongThucNhan + 1, "Lỗi", null));
        // Bốn quy định mẫu có hiệu lực từ 2026, chưa áp dụng cho kỳ này.
        var chua_hieu_luc = (await dich_vu.LayQuyDinhAsync()).First(muc => muc.NgayHieuLuc.Year == 2026);
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.ThemAsync(ban_dau, 1, "Lỗi", chua_hieu_luc.Ma));

        await dich_vu.ThemAsync(ban_dau, 100000.25m, "  Đi trễ theo biên bản  ", ma_quy_dinh);
        var da_them = await Doc();
        XacNhan(da_them.SoTienPhat == 100000.25m && da_them.LyDo == "Đi trễ theo biên bản"
            && da_them.LuongThucNhan == ban_dau.LuongThucNhan - 100000.25m, "Thêm phạt trừ đúng tiền và giữ Unicode.");
        await KiemTraBaoLoi<InvalidOperationException>(() => dich_vu.ThemAsync(ban_dau, 50000, "Bản cũ", null));
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.ThemAsync(da_them, 50000, "Trùng", null));
        var luong_da_them = (await luong.LayDanhSachAsync()).Single(muc => muc.Ma == ma_luong);
        XacNhan(luong_da_them.NguonChiTiet?.QuyDinhPhat?.Ma == ma_quy_dinh
            && luong_da_them.PhuCapChucVu == luong_ban_dau.PhuCapChucVu
            && luong_da_them.LuongCoBan == luong_ban_dau.LuongCoBan
            && luong_da_them.LyDoPhuCapChucVu == luong_ban_dau.LyDoPhuCapChucVu,
            "Bảng lương đọc ngay tiền phạt mới; giữ các khoản và cập nhật nguồn quy định.");

        await dich_vu.SuaAsync(da_them, 150000.75m, "Nhiều lỗi theo biên bản", null);
        var da_sua = await Doc();
        XacNhan(da_sua.SoTienPhat == 150000.75m && da_sua.MaQuyDinhPhat is null
            && da_sua.LuongThucNhan == ban_dau.LuongThucNhan - 150000.75m, "Sửa chỉ bù chênh lệch phạt.");
        var tim = TimKiemThongTinLuongBUS.TimKiem<ThongTinPhat>(new ArrayList { da_sua }, new()
        {
            CacDieuKien = [new() { Truong = nameof(ThongTinPhat.MaNhanVien), VanBan = nhan_vien },
                new() { Truong = nameof(ThongTinPhat.SoTienPhat), Tu = 150000, Den = 160000 },
                new() { Truong = nameof(ThongTinPhat.Thang), VanBan = "2" }]
        }, "biên bản");
        XacNhan(tim.Count == 1, "Lọc nhân viên/kỳ/khoảng tiền và tìm nhanh lý do.");
        await KiemTraBaoLoi<InvalidOperationException>(() => dich_vu.XoaAsync(da_them));
        await dich_vu.XoaAsync(da_sua);
        var da_xoa = await Doc();
        var luong_da_xoa = (await luong.LayDanhSachAsync()).Single(muc => muc.Ma == ma_luong);
        XacNhan(da_xoa.SoTienPhat == 0 && da_xoa.LyDo == "" && da_xoa.MaQuyDinhPhat is null
            && da_xoa.LuongThucNhan == ban_dau.LuongThucNhan && luong_da_xoa.NguonChiTiet?.QuyDinhPhat is null,
            "Xóa phạt hoàn tiền, xóa nguồn phạt, vẫn giữ bảng lương.");
        await luong.XoaAsync(ma_luong);
        await cong.XoaAsync(ma_cong);
        await quy_dinh.XoaAsync(ma_quy_dinh);
        Console.WriteLine("PASS SQL: thông tin phạt, thêm/sửa/xóa, thực nhận, dữ liệu cũ, nguồn và tìm kiếm.");
    }
}
