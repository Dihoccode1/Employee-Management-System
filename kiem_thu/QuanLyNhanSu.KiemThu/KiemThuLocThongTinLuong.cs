using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuLocThongTinLuong
{
    public static async Task ThucHienAsync()
    {
        await KiemTra<ChamCongThang>();await KiemTra<PhuCapNhanVien>();await KiemTra<KhenThuongNhanVien>();
        await KiemTra<QuyDinhPhuCapThamNien>();await KiemTra<QuyDinhThuong>();await KiemTra<QuyDinhPhat>();
        var nguon=new ArrayList {new ChamCongThang {Ma="A",Thang=9,Nam=2025,NgayCongTinhLuong=10},new ChamCongThang {Ma="B",Thang=10,Nam=2026,NgayCongTinhLuong=20}};
        var ky=new BoLocThongTinLuong {KhopBatKy=true,CacDieuKien=[new() {Truong="Thang",VanBan="9"},new() {Truong="Nam",VanBan="2026"}]};
        ChuongTrinh.XacNhan(TimKiemThongTinLuongBUS.TimKiem<ChamCongThang>(nguon,ky).Count==0,"Tháng/năm cùng một kỳ, OR không lấy tháng ở năm khác.");
        var loc=new BoLocThongTinLuong {CacDieuKien=[new() {Truong="NgayCongTinhLuong",Tu=10,Den=20}]};
        ChuongTrinh.XacNhan(TimKiemThongTinLuongBUS.TimKiem<ChamCongThang>(nguon,loc,"A").Single().Ma=="A","Tìm nhanh thu hẹp bộ lọc.");
        var ket_qua=TimKiemThongTinLuongBUS.TimKiem<ChamCongThang>(nguon,loc);ket_qua.Clear();
        ChuongTrinh.XacNhan(nguon.Count==2,"Không làm thay đổi nguồn.");
        var trang_thai=new ArrayList {new DuAn {Ma="A",TrangThai="Hoàn thành"},new DuAn {Ma="B",TrangThai="Chưa hoàn thành"}};
        ChuongTrinh.XacNhan(new DuAnBUS(null!).TimKiemTheoBoLoc(trang_thai,new() {TrangThai="Hoàn thành",LuaChonChinhXac=true}).Single().Ma=="A","Chọn Hoàn thành không lấy Chưa hoàn thành.");
        var viec=new ArrayList {new CongViecDuAn {Ma="A",TrangThai="Hoàn thành",Loai="Kiểm thử",DoUuTien="Cao"},
            new CongViecDuAn {Ma="B",TrangThai="Chưa hoàn thành",Loai="Kiểm thử bổ sung",DoUuTien="Rất cao"}};
        foreach(var f in new BoLocCongViecDuAn[] {new() {TrangThai="Hoàn thành",LuaChonChinhXac=true},
            new() {Loai="Kiểm thử",LuaChonChinhXac=true},new() {DoUuTien="Cao",LuaChonChinhXac=true}})
            ChuongTrinh.XacNhan(new CongViecDuAnBUS(null!).TimKiemTheoBoLoc(viec,f).Single().Ma=="A","Loại, ưu tiên, trạng thái chọn đúng giá trị, không khớp chuỗi chứa.");
        var pc=new ArrayList {new PhanCong {Ma="A",TrangThai="Hoàn thành"},new PhanCong {Ma="B",TrangThai="Chưa hoàn thành"}};
        ChuongTrinh.XacNhan(new PhanCongBUS(null!).TimKiemTheoBoLoc(pc,new() {TrangThai="Hoàn thành",LuaChonChinhXac=true}).Single().Ma=="A","Phân công chọn trạng thái chính xác.");
        var ct=new ArrayList {new ChiTietDuAn {Ma="A",MaDuAn="DA001",TrangThai="Hoàn thành"},
            new ChiTietDuAn {Ma="B",MaDuAn="DA001",TrangThai="Chưa hoàn thành"},new ChiTietDuAn {Ma="C",MaDuAn="DA002",TrangThai="Chưa hoàn thành"}};
        ChuongTrinh.XacNhan(new ChiTietDuAnBUS(null!).TimKiemTheoBoLoc(ct,"DA001",new() {TrangThai="Hoàn thành",LuaChonChinhXac=true,LoaiTruKetQuaKhop=true}).Single().Ma=="B","NOT vẫn giới hạn trong dự án đang chọn.");
        var tt=new ArrayList {new TrangThaiChamCong {Ma="A",ChamCongTrangThai="Nghỉ có phép"},new TrangThaiChamCong {Ma="B",ChamCongTrangThai="Nghỉ có phép không lương"}};
        ChuongTrinh.XacNhan(new TrangThaiChamCongBUS(null!).TimKiemTheoBoLoc(tt,new() {Ten="Nghỉ có phép",LuaChonChinhXac=true}).Single().Ma=="A","Danh mục trạng thái chọn đúng tên.");
        foreach(var dk in new DieuKienLocThongTinLuong[] {new() {Truong="Thang",VanBan="13"},new() {Truong="Nam",VanBan="1752"},new() {Truong="Nam",VanBan="10000"}})
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>Task.FromResult(TimKiemThongTinLuongBUS.TimKiem<ChamCongThang>(nguon,new() {CacDieuKien=[dk]})));
    }

    private static async Task KiemTra<T>() where T:new()
    {
        var ds=TimKiemThongTinLuongBUS.CacTruong<T>();var a=new T();var b=new T();
        foreach(var t in ds)
        {
            var p=typeof(T).GetProperty(t.Ma)!;ChuongTrinh.XacNhan(p is not null,"Cấu hình chỉ có trường thực của bảng.");
            object? va=t.Kieu switch {KieuTruongLocLuong.KhoangSo=>5m,KieuTruongLocLuong.KhoangNgay=>new DateTime(2026,1,1),
                KieuTruongLocLuong.Thang=>9,KieuTruongLocLuong.Nam=>2025,_=>t.Ma=="MaDuAn"?null:"A"};
            object vb=t.Kieu switch {KieuTruongLocLuong.KhoangSo=>10m,KieuTruongLocLuong.KhoangNgay=>new DateTime(2026,2,1),
                KieuTruongLocLuong.Thang=>10,KieuTruongLocLuong.Nam=>2026,_=>"B"};
            p!.SetValue(a,va);p.SetValue(b,vb);
        }
        var nguon=new ArrayList {a!,b!,"bỏ qua"};
        List<T> Tim(BoLocThongTinLuong loc)=>TimKiemThongTinLuongBUS.TimKiem<T>(nguon,loc);
        ChuongTrinh.XacNhan(Tim(new()).Count==2,"Không lọc trả mọi bản ghi đúng kiểu.");
        foreach(var t in ds)
        {
            var dk=new DieuKienLocThongTinLuong {Truong=t.Ma};
            dk=t.Kieu switch
            {
                KieuTruongLocLuong.KhoangSo=>dk with {Tu=5,Den=5},
                KieuTruongLocLuong.KhoangNgay=>dk with {TuNgay=new(2026,1,1),DenNgay=new(2026,1,1)},
                KieuTruongLocLuong.Thang=>dk with {VanBan="9"},KieuTruongLocLuong.Nam=>dk with {VanBan="2025"},
                _=>dk with {VanBan=t.Ma=="MaDuAn"?TimKiemThongTinLuongBUS.KhongGanDuAn:" a "}
            };
            var loc=new BoLocThongTinLuong {CacDieuKien=[dk]};
            ChuongTrinh.XacNhan(Tim(loc).Count==1&&ReferenceEquals(Tim(loc)[0],a),$"{typeof(T).Name}: lọc đúng trường {t.Ma}.");
            ChuongTrinh.XacNhan(ReferenceEquals(Tim(loc with {LoaiTru=true}).Single(),b),"NOT loại trừ đúng.");
            if(t.Kieu==KieuTruongLocLuong.KhoangSo)
            {
                ChuongTrinh.XacNhan(Tim(loc with {CacDieuKien=[dk with {Tu=6,Den=9}],KhopBatKy=true}).Count==0,"Hai cận là một khoảng khi OR.");
                ChuongTrinh.XacNhan(Tim(loc with {CacDieuKien=[dk with {Tu=null,Den=5}]}).Count==1,"Cho nhập riêng cận đến.");
                foreach(var sai in new[] {dk with {Tu=10,Den=5},dk with {Tu=-1},dk with {Tu=.001m},dk with {Tu=t.ToiDa+1,Den=null}})
                    await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>Task.FromResult(Tim(new() {CacDieuKien=[sai]})));
            }
            if(t.Kieu==KieuTruongLocLuong.KhoangNgay)
                await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>Task.FromResult(Tim(new() {CacDieuKien=[dk with {TuNgay=new(2026,3,1)}]})));
        }
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>Task.FromResult(Tim(new() {LoaiTru=true})));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>Task.FromResult(Tim(new() {CacDieuKien=[new() {Truong="KhongThuocBang"}]})));
        var ket_hop=new BoLocThongTinLuong {CacDieuKien=[new() {Truong="Ma",VanBan="A"},new() {Truong=ds.First(t=>t.Kieu==KieuTruongLocLuong.KhoangSo).Ma,Tu=10}]};
        ChuongTrinh.XacNhan(Tim(ket_hop).Count==0&&Tim(ket_hop with {KhopBatKy=true}).Count==2,"AND/OR ghép đúng các tiêu chí độc lập.");
    }
}
