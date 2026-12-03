using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuKyThemMoi
{
    public static async Task ThucHienAsync()
    {
        // So theo cả năm và tháng: tháng 12 năm trước vẫn nhỏ hơn tháng 1 năm nay.
        foreach(var hom_nay in new[] {new DateTime(2026,1,1),new DateTime(2026,12,31),new DateTime(2024,2,29)})
        {
            var ky=new DateTime(hom_nay.Year,hom_nay.Month,1);
            KiemTraKyThemMoi.Ky(ky.Month,ky.Year,"Kỳ",hom_nay);
            KiemTraKyThemMoi.Ky(ky.AddMonths(-1).Month,ky.AddMonths(-1).Year,"Kỳ",hom_nay);
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>
            {
                var sau=ky.AddMonths(1);KiemTraKyThemMoi.Ky(sau.Month,sau.Year,"Kỳ",hom_nay);return Task.CompletedTask;
            });
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>
            {KiemTraKyThemMoi.Ky(1,hom_nay.Year+1,"Kỳ",hom_nay);return Task.CompletedTask;});
        }
        var nay=KiemTraKyThemMoi.NgayHienTai;
        var tuong_lai=new DateTime(nay.Year,nay.Month,1).AddMonths(1);
        KiemTraKyThemMoi.Ngay(new DateTime(nay.Year,nay.Month,DateTime.DaysInMonth(nay.Year,nay.Month)),"Cuối tháng hiện tại");
        var cong_moi=new ChamCongThang {MaNhanVien="NV001",Thang=tuong_lai.Month,Nam=tuong_lai.Year,
            NgayDiLam=ChamCongThangBUS.TinhNgayCongChuan(tuong_lai.Month,tuong_lai.Year)};
        NhanVien NV(DateTime vao_lam)=>new() {Ho="Kiểm thử",TenRieng="Kỳ",NgaySinh=new(1990,1,1),NgayVaoLam=vao_lam,LuongCoBanHienHanh=10000000};
        var cac_duong_them=new Func<Task>[]
        {
            ()=>new ChamCongThangBUS(null!,null!).LuuNhapTayAsync(cong_moi),
            ()=>new ChamCongThangBUS(null!,null!).LuuAsync("","NV001",tuong_lai.Month,tuong_lai.Year,26),
            ()=>{new BangLuongBUS(null!,null!,null!).Them(new() {ThangLuong=tuong_lai.Month,NamLuong=tuong_lai.Year});return Task.CompletedTask;},
            ()=>new ChamCongBUS(null!).LuuAsync(new() {MaNhanVien="NV001",MaTrangThaiChamCong="TTCC001",NgayLamViec=tuong_lai}),
            ()=>{new KhenThuongNhanVienBUS(null!,null!,null!).Them(new() {NgayThuong=tuong_lai});return Task.CompletedTask;},
            ()=>new NhanVienBUS(null!).ThemAsync(NV(tuong_lai)),
            ()=>new NhanVienBUS(null!).ThemLoAsync([NV(tuong_lai)]),
            ()=>new DuAnBUS(null!).LuuAsync(new() {NgayKetThuc=tuong_lai}),
            ()=>new CongViecDuAnBUS(null!).LuuAsync(new() {NgayHoanThanh=tuong_lai}),
            ()=>new PhanCongBUS(null!).LuuAsync(new() {NgayPhanCong=tuong_lai}),
            ()=>new PhanCongBUS(null!).LuuAsync(new() {NgayPhanCong=nay,NgayHoanThanh=tuong_lai})
        };
        // DAO null để khẳng định mọi đường trên chặn trước khi đọc/ghi SQL.
        foreach(var them in cac_duong_them)
        {
            try {await them();throw new Exception("Đã cho thêm kỳ tương lai");}
            catch(ArgumentException ex) {ChuongTrinh.XacNhan(ex.Message.Contains("vượt tháng hiện tại"),"Thông báo đúng nguyên nhân kỳ tương lai.");}
        }
        var du_an_dao=new DuAnDAOGiaLap();
        var du_an=new DuAn {Ten="Kế hoạch",MaPhongBan="PB001",QuanLyMa="NV001",TrangThai="Dự kiến",NgayBatDau=tuong_lai,HanHoanThanh=tuong_lai.AddMonths(2)};
        await new DuAnBUS(du_an_dao).LuuAsync(du_an);
        var viec=new CongViecDuAn {Ten="Dự kiến",MaChiTietDuAn="CTDA001",TrangThai="Dự kiến",NgayBatDau=tuong_lai,HanHoanThanh=tuong_lai.AddMonths(2)};
        var viec_dao=new CongViecDuAnDAOGiaLap();await new CongViecDuAnBUS(viec_dao).LuuAsync(viec);
        var phan_cong_dao=new PhanCongDAOGiaLap();
        await new PhanCongBUS(phan_cong_dao).LuuAsync(new() {CongViecMa="CVIEC001",MaNhanVien="NV001",TrangThai="Dự kiến",NgayPhanCong=nay,NgayBatDau=tuong_lai,HanHoanThanh=tuong_lai.AddMonths(2)});
        ChuongTrinh.XacNhan(du_an_dao.GhiSoLuong==1&&viec_dao.GhiSoLuong==1&&phan_cong_dao.GhiSoLuong==1,"Cho lập kế hoạch dự án, công việc và phân công trong tương lai.");
        du_an.Ma="DA001";du_an.NgayKetThuc=tuong_lai.AddMonths(3);
        await new DuAnBUS(du_an_dao).LuuAsync(du_an);
        ChuongTrinh.XacNhan(du_an_dao.GhiSoLuong==2,"Quy tắc chỉ áp dụng Thêm, không đổi chế độ Sửa.");
    }

    public static async Task ThucHienSqlAsync(string ket_noi)
    {
        var nay=KiemTraKyThemMoi.NgayHienTai;
        var sau=new DateTime(nay.Year,nay.Month,1).AddMonths(1);
        var nv=(await BoTaoDichVu.TaoNhanVienDichVu(ket_noi).LayDanhSachAsync()).First();
        var luong=BoTaoDichVu.TaoBangLuongDichVu(ket_noi);
        var cong=new ChamCongThangDAO(new MyConnection(ket_noi));
        string cct=await cong.LuuAsync(new() {MaNhanVien=nv.Ma,Thang=sau.Month,Nam=sau.Year,NgayCongChuan=26,NgayDiLam=26,NgayCongTinhLuong=26});
        int truoc=(await luong.LayDanhSachAsync()).Count;
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>luong.ThemAsync(cct,0,0,"Chờ chi trả"));
        ChuongTrinh.XacNhan((await luong.LayDanhSachAsync()).Count==truoc,"WinForms/Web/API dùng ThemAsync đều không lưu bảng lương kỳ tương lai.");
        await cong.XoaAsync(cct);
        var nhan_vien_bus=BoTaoDichVu.TaoNhanVienDichVu(ket_noi);
        int so_nv=(await nhan_vien_bus.LayDanhSachAsync()).Count;
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>nhan_vien_bus.ThemLoAsync([
            new() {Ho="Kiểm thử",TenRieng="Hợp lệ",NgaySinh=new(1990,1,1),NgayVaoLam=nay,LuongCoBanHienHanh=10000000},
            new() {Ho="Kiểm thử",TenRieng="Tương lai",NgaySinh=new(1990,1,1),NgayVaoLam=sau,LuongCoBanHienHanh=10000000}
        ]));
        ChuongTrinh.XacNhan((await nhan_vien_bus.LayDanhSachAsync()).Count==so_nv,"Đường nhập Excel qua ThemLoAsync có dòng tương lai thì không lưu dở dang dòng hợp lệ.");
        var qdt=BoTaoDichVu.TaoKhenThuongQuyDinhDichVu(ket_noi);
        string thuong=await qdt.LuuAsync(new() {Ten="Hiệu lực tương lai",NgayHieuLuc=sau});
        var qdp=BoTaoDichVu.TaoQuyDinhPhatDichVu(ket_noi);
        string phat=await qdp.LuuAsync(new() {Ten="Hiệu lực tương lai",NgayHieuLuc=sau});
        var qdpc=BoTaoDichVu.TaoThamNienPhuCapQuyDinhDichVu(ket_noi);
        string qpc=await qdpc.LuuAsync(new() {Ten="Phụ cấp dự kiến"});
        var pc=BoTaoDichVu.TaoNhanVienThamNienPhuCapDichVu(ket_noi);
        string pc_ma=await pc.ThemAsync(new() {MaNhanVien=nv.Ma,MaQuyDinhPhuCap=qpc,NgayBatDau=sau,NgayKetThuc=sau.AddMonths(2),TrangThaiChiTra="Chờ chi trả",SoTienPhuCap=100000});
        ChuongTrinh.XacNhan((await pc.LayDanhSachAsync()).Single(p=>p.Ma==pc_ma).NgayBatDau==sau,"Phụ cấp dự kiến và hiệu lực quy định được phép ở tương lai.");
        await pc.XoaAsync(pc_ma);await qdpc.XoaAsync(qpc);await qdt.XoaAsync(thuong);await qdp.XoaAsync(phat);
        Console.WriteLine("PASS SQL: chặn thêm lương tương lai qua BUS; vẫn lập trước phụ cấp và hiệu lực quy định");
    }
}
