using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuQuyDinhPhat
{
    public static async Task ThucHienSqlAsync(string chuoi_ket_noi)
    {
        var quy_dinh = BoTaoDichVu.TaoQuyDinhPhatDichVu(chuoi_ket_noi);
        var ds = await quy_dinh.LayDanhSachAsync();
        ChuongTrinh.XacNhan(ds.Count == 4 && ds.Select(q => q.SoTienPhat).Order().SequenceEqual(new decimal[] { 100000,150000,200000,300000 }),
            "Script phạt chạy lại không trùng, có đủ bốn quy định mẫu.");
        string ma_xem = await quy_dinh.XemMaTiepTheoAsync();
        ChuongTrinh.XacNhan(ma_xem == await quy_dinh.XemMaTiepTheoAsync(), "Xem mã phạt không tiêu thụ sequence.");
        var q = new QuyDinhPhat { Ten = "Đi trễ kiểm thử", MoTa = "Theo biên bản BBTEST", SoTienPhat = 100000.25m, NgayHieuLuc = new(2024,1,1) };
        string ma = await quy_dinh.LuuAsync(q);
        ChuongTrinh.XacNhan(ma == ma_xem && ma.StartsWith("QDP"), "SQL tự sinh đúng mã QDP và giữ số tiền lẻ.");
        q = q with { Ma = ma };
        var ket_noi = new MyConnection(chuoi_ket_noi);
        var nhan_vien = (await BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi).LayDanhSachAsync()).First();
        var cong_dao = new ChamCongThangDAO(ket_noi);
        string ma_cong = await cong_dao.LuuAsync(new() { MaNhanVien = nhan_vien.Ma, Thang = 1, Nam = 2025, NgayCongChuan = 26, NgayDiLam = 26, NgayCongTinhLuong = 26 });
        var luong = BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi);
        var tinh = await luong.TinhLuongAsync(ma_cong,0,q.SoTienPhat,"Chờ chi trả",ma_quy_dinh_phat:ma);
        ChuongTrinh.XacNhan(tinh.MaQuyDinhPhat == ma && tinh.LyDoPhat == q.Ten && tinh.NguonChiTiet?.QuyDinhPhat?.SoTienPhat == q.SoTienPhat,
            "Tính lương gắn quy định và lưu nguồn, tự điền lý do khi chưa nhập.");
        string ma_luong = await luong.ThemAsync(ma_cong,0,q.SoTienPhat,"Chờ chi trả",ma_quy_dinh_phat:ma);
        var da_luu = (await luong.LayDanhSachAsync()).Single(x=>x.Ma==ma_luong);
        ChuongTrinh.XacNhan(da_luu.MaQuyDinhPhat == ma && da_luu.QuyDinhPhat?.Ten == q.Ten && da_luu.TienPhat == q.SoTienPhat,
            "Đọc lại bảng lương giữ FK, tên quy định và tiền phạt.");
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(()=>quy_dinh.XoaAsync(ma));
        await quy_dinh.LuuAsync(q with { Ten = "Tên đã đổi", SoTienPhat = 200000.75m });
        da_luu = (await luong.LayDanhSachAsync()).Single(x=>x.Ma==ma_luong);
        var giai_thich = await luong.LayGiaiThichAsync(da_luu,nameof(BangLuong.TienPhat));
        ChuongTrinh.XacNhan(giai_thich.CacDong.Any(d=>d.Any(o=>o is string s && s.Contains(q.Ten)))
            && da_luu.TienPhat == q.SoTienPhat && da_luu.NguonChiTiet?.QuyDinhPhat?.SoTienPhat == q.SoTienPhat,
            "Sửa mức quy định không làm sai lý do và mức tham khảo đã lưu cùng bảng lương.");
        await quy_dinh.LuuAsync(q with { NgayHieuLuc = new(2026,1,1) });
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>luong.TinhLuongAsync(ma_cong,0,100000,"Chờ chi trả",ma_quy_dinh_phat:ma));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>luong.TinhLuongAsync(ma_cong,0,100000,"Chờ chi trả",ma_quy_dinh_phat:"QDP999999"));
        await quy_dinh.LuuAsync(q);
        await luong.SuaAsync(ma_luong,ma_cong,0,150000.25m,"Chờ chi trả","Phạt hai lần theo biên bản",ma_quy_dinh_phat:ma);
        da_luu = (await luong.LayDanhSachAsync()).Single(x=>x.Ma==ma_luong);
        ChuongTrinh.XacNhan(da_luu.TienPhat == 150000.25m && da_luu.LyDoPhat == "Phạt hai lần theo biên bản",
            "Giữ khoản áp dụng và lý do người dùng nhập nếu khác mức tham khảo.");
        await luong.SuaAsync(ma_luong,ma_cong,0,90000,"Chờ chi trả","Khoản nhập thủ công");
        da_luu = (await luong.LayDanhSachAsync()).Single(x=>x.Ma==ma_luong);
        ChuongTrinh.XacNhan(da_luu.MaQuyDinhPhat is null && da_luu.TienPhat == 90000 && da_luu.NguonChiTiet?.QuyDinhPhat is null,
            "Bỏ lựa chọn quy định chuyển về nhập thủ công, không còn liên kết cũ.");
        await luong.XoaAsync(ma_luong);
        await cong_dao.XoaAsync(ma_cong);
        await quy_dinh.XoaAsync(ma);
        ChuongTrinh.XacNhan((await quy_dinh.LayDanhSachAsync()).Count == 4, "Thêm/sửa/xóa quy định phạt hoạt động, giữ bốn bản ghi mẫu.");
        Console.WriteLine("PASS SQL: quy định phạt, CRUD, FK, ngày hiệu lực, lý do và nguồn lịch sử.");
    }
}
