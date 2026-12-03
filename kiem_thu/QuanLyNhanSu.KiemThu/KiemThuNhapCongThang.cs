using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuNhapCongThang
{
    public static async Task ThucHienAsync()
    {
        foreach(var (thang,nam,chuan) in new[] {(9,2026,26),(10,2026,27),(11,2026,25),(2,2024,25),(2,2026,24)})
            ChuongTrinh.XacNhan(ChamCongThangBUS.TinhNgayCongChuan(thang,nam)==chuan,"Công chuẩn theo tháng, năm nhuận và Chủ nhật.");
        var hop_le=new ChamCongThang {MaNhanVien=" nv001 ",Thang=9,Nam=2026,NgayDiLam=23,
            NgayNghiHuongLuong=1,NgayNghiKhongLuong=2,NgayNghiCoPhep=2,NgayNghiKhongPhep=1,GioTangCa=4.5m,
            NgayCongChuan=999,NgayCongTinhLuong=999};
        var tinh=ChamCongThangBUS.KiemTraNhapTay(hop_le);
        ChuongTrinh.XacNhan(tinh.MaNhanVien=="NV001" && tinh.NgayCongChuan==26 && tinh.NgayCongTinhLuong==24
            && hop_le.NgayCongChuan==999,"Tự tính công chuẩn và công hưởng lương, không cộng trùng nghỉ có phép, không sửa nguồn.");
        var nua_ngay=hop_le with {NgayDiLam=23.5m,NgayNghiKhongLuong=1.5m,NgayNghiKhongPhep=.5m};
        ChuongTrinh.XacNhan(ChamCongThangBUS.KiemTraNhapTay(nua_ngay).NgayCongTinhLuong==24.5m,"Nhận nửa ngày và giờ tăng ca lẻ.");
        foreach(var sai in new[] {
            hop_le with {MaNhanVien=""},hop_le with {Thang=13},hop_le with {Nam=1752},
            hop_le with {NgayDiLam=-1},hop_le with {NgayNghiHuongLuong=-1},hop_le with {NgayNghiKhongLuong=-1},
            hop_le with {NgayNghiCoPhep=-1},hop_le with {NgayNghiKhongPhep=-1},hop_le with {NgayDiLam=27},
            hop_le with {NgayDiLam=22},hop_le with {NgayDiLam=24},hop_le with {NgayNghiCoPhep=0},
            hop_le with {NgayNghiCoPhep=3},hop_le with {NgayNghiKhongPhep=2},
            hop_le with {GioTangCa=-1},hop_le with {GioTangCa=721},hop_le with {GioTangCa=1.001m},
            hop_le with {NgayDiLam=23.001m},
            hop_le with {NgayDiLam=0,NgayNghiHuongLuong=0,NgayNghiKhongLuong=26,NgayNghiCoPhep=26,NgayNghiKhongPhep=0,GioTangCa=1}
        }) await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>Task.FromResult(ChamCongThangBUS.KiemTraNhapTay(sai)));
        ChuongTrinh.XacNhan(ChamCongThangBUS.KiemTraNhapTay(hop_le with {NgayDiLam=26,NgayNghiHuongLuong=0,
            NgayNghiKhongLuong=0,NgayNghiCoPhep=0,NgayNghiKhongPhep=0}).NgayCongTinhLuong==26,"Đi làm đủ công.");
    }

    // Chỉ được gọi trên database GUID riêng của bộ kiểm thử SQL.
    public static async Task ThucHienSqlAsync(string ket_noi)
    {
        var bus=BoTaoDichVu.TaoHangThangChamCongDichVu(ket_noi);
        var dao=new ChamCongThangDAO(new MyConnection(ket_noi));
        var nv=(await BoTaoDichVu.TaoNhanVienDichVu(ket_noi).LayDanhSachAsync()).First();
        int chuan=ChamCongThangBUS.TinhNgayCongChuan(2,2025);
        var muc=new ChamCongThang {MaNhanVien=nv.Ma,Thang=2,Nam=2025,NgayDiLam=chuan-2,
            NgayNghiHuongLuong=1,NgayNghiKhongLuong=1,NgayNghiCoPhep=1,NgayNghiKhongPhep=1,GioTangCa=3.5m};
        string ma=await bus.LuuNhapTayAsync(muc);
        var doc=(await dao.LayTheoMaAsync(ma))!;
        ChuongTrinh.XacNhan(ma.StartsWith("CCT") && doc.NgayCongChuan==chuan && doc.NgayDiLam==chuan-2
            && doc.NgayCongTinhLuong==chuan-1 && doc.GioTangCa==3.5m,"Nhập tay lưu đúng dù chưa có chấm công ngày, CCT tự sinh.");
        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(()=>bus.LuuNhapTayAsync(muc));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>bus.LuuNhapTayAsync(muc with {MaNhanVien="NV_KHONG_TON_TAI"}));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>bus.LuuNhapTayAsync(muc with {Ma=ma,NgayDiLam=chuan}));
        ChuongTrinh.XacNhan((await dao.LayTheoMaAsync(ma))!.NgayDiLam==chuan-2,"Lưu sai tổng không làm đổi dữ liệu.");
        await bus.LuuNhapTayAsync(muc with {Ma=ma,NgayDiLam=chuan-3,NgayNghiKhongLuong=2,NgayNghiKhongPhep=2});
        ChuongTrinh.XacNhan((await dao.LayTheoMaAsync(ma))!.NgayCongTinhLuong==chuan-2,"Sửa lưu đúng các số nhập.");
        var payroll=BoTaoDichVu.TaoBangLuongDichVu(ket_noi);
        var tinh=await payroll.TinhLuongAsync(ma,0,0,"Chờ chi trả");
        ChuongTrinh.XacNhan(tinh.NgayCong==chuan-2,"Tính lương dùng công tháng nhập tay.");
        await bus.XoaAsync(ma);
        ChuongTrinh.XacNhan(await dao.LayTheoMaAsync(ma) is null,"Xóa bản công nhập tay.");
        Console.WriteLine("PASS SQL: chấm công tháng nhập tay, CCT, trùng kỳ, mã NV, sửa/xóa và tính lương");
    }
}
