using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuLocBangLuong
{
    public static async Task ThucHienAsync()
    {
        var b1 = new BangLuong { Ma="BL001",MaNhanVien="NV001",TenNhanVien="Nguyễn An",ThangLuong=9,NamLuong=2026,QuyLuong=3,
            TrangThai="Đã chi trả",LuongThucNhan=1000,LuongCoBan=1200,NgayCong=26 };
        var b2 = new BangLuong { Ma="BL002",MaNhanVien="NV002",TenNhanVien="Trần Bình",ThangLuong=10,NamLuong=2026,QuyLuong=4,
            TrangThai="Chờ chi trả",LuongThucNhan=2000,LuongCoBan=2200,NgayCong=25.5m,TienPhat=100.25m,LyDoPhat="Đi trễ QDP001",
            ThuongLeTet=20,ThuongDuAn=30,PhuCapChucVu=5,PhuCapThamNien=10,PhuCapDuAn=15 };
        var b3 = new BangLuong { Ma="BL003",MaNhanVien="NV003",TenNhanVien="Lê An",ThangLuong=11,NamLuong=2026,QuyLuong=4,
            TrangThai="Đã chi trả",LuongThucNhan=3000,TienPhat=300,LyDoPhat="Nghỉ không phép QDP005" };
        var b4 = new BangLuong { Ma="BL004",MaNhanVien="NV004",TenNhanVien="Đỗ Vũ",ThangLuong=9,NamLuong=2025,QuyLuong=3,
            TrangThai="Chờ chi trả",LuongThucNhan=1500,TienPhat=100,LyDoPhat="Về sớm QDP003" };
        var nguon = new ArrayList { b1,b2,b3,b4,"ignore" };
        List<BangLuong> Tim(BoLocBangLuong f,string nhanh="") => TimKiemBangLuongBUS.TimKiem(nguon,f,nhanh);
        void CoMa(BoLocBangLuong f,params string[] ma) => ChuongTrinh.XacNhan(Tim(f).Select(b=>b.Ma).SequenceEqual(ma),"Lọc đúng các mã theo tiêu chí đã chọn.");
        CoMa(new(),"BL001","BL002","BL003","BL004");
        CoMa(new() {Thang=9,Nam=2026,Quy=3},"BL001");
        CoMa(new() {Quy=4},"BL002","BL003");
        CoMa(new() {TrangThai="  đÃ CHI trả  ",CoPhat=true},"BL003");
        CoMa(new() {CoPhat=false},"BL001");
        CoMa(new() {PhatTu=100.25m,PhatDen=300},"BL002","BL003");
        CoMa(new() {MaNhanVien=" nv002 ",LyDoPhat=CachLocLyDoPhat.TheoQuyDinh,MaQuyDinhPhat=" QDP001 "},"BL002");
        CoMa(new() {LyDoPhat=CachLocLyDoPhat.TheoQuyDinh,MaQuyDinhPhat="qdp005"},"BL003");
        CoMa(new() {TrangThai="không tồn tại"});
        var hoac = new BoLocBangLuong { Thang=9,Nam=2026,MaNhanVien="NV003",Ghep=CachGhepTimKiemLuong.BatKy };
        CoMa(hoac,"BL001","BL003");
        CoMa(hoac with {PhuDinh=true},"BL002","BL004");
        ChuongTrinh.XacNhan(Tim(hoac,"NV001").Single().Ma=="BL001" && Tim(hoac with {PhuDinh=true},"NV004").Single().Ma=="BL004",
            "Tìm nhanh luôn thu hẹp kết quả OR/NOT.");
        ChuongTrinh.XacNhan(Tim(new(),"11/2026").Single().Ma=="BL003","Tìm nhanh nhận kỳ và các mã nguồn.");
        CoMa(new() {PhatTu=101,PhatDen=299,Ghep=CachGhepTimKiemLuong.BatKy});
        CoMa(new() {ThucNhanTu=1500,ThucNhanDen=2000},"BL002","BL004");
        CoMa(new() {ThucNhanTu=2000},"BL002","BL003");
        CoMa(new() {ThucNhanDen=1500},"BL001","BL004");
        CoMa(new() {ThucNhanTu=0,ThucNhanDen=0});
        CoMa(new() {ThucNhanTu=2000,ThucNhanDen=2000},"BL002");
        CoMa(new() {ThucNhanTu=1500,ThucNhanDen=2500,PhatTu=100.25m,PhatDen=300},"BL002");
        var khoang_hoac=new BoLocBangLuong {ThucNhanTu=1500,ThucNhanDen=2000,Thang=9,Nam=2026,Ghep=CachGhepTimKiemLuong.BatKy};
        CoMa(khoang_hoac,"BL001","BL002","BL004");
        CoMa(khoang_hoac with {PhuDinh=true},"BL003");
        foreach(var sai in new BoLocBangLuong[] { new() {Thang=0},new() {Thang=13},new() {Nam=1752},new() {Nam=10000},
            new() {Quy=0},new() {Quy=5},new() {Thang=9,Quy=4},new() {PhatTu=300,PhatDen=100},new() {PhatTu=-1},
            new() {ThucNhanTu=-1},new() {ThucNhanDen=1.001m},new() {ThucNhanTu=3000,ThucNhanDen=2000},
            new() {PhuDinh=true},new() {Ghep=(CachGhepTimKiemLuong)99},new() {LyDoPhat=(CachLocLyDoPhat)99},
            new() {LyDoPhat=CachLocLyDoPhat.TheoQuyDinh},
            new() {LyDoPhat=CachLocLyDoPhat.TheoQuyDinh,MaQuyDinhPhat="QDP001 lỗi"} })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(()=>Task.FromResult(Tim(sai)));
        var cac_loi = new ArrayList
        {
            new BangLuong {Ma="don",TienPhat=300,MaQuyDinhPhat="QDP004",LyDoPhat="Vi phạm nội quy"},
            new BangLuong {Ma="nhieu",TienPhat=350,LyDoPhat="Đi trễ (QDP001); về sớm (QDP003); nghỉ (QDP005)"},
            new BangLuong {Ma="lap",TienPhat=200,LyDoPhat="Nghỉ ngày 1 (QDP005); nghỉ ngày 2 (QDP005)"},
            new BangLuong {Ma="ma_dai",TienPhat=100,LyDoPhat="QDP0010"},
            new BangLuong {Ma="khac",TienPhat=100,LyDoPhat="Lý do riêng chưa gắn quy định"},
            new BangLuong {Ma="khong_phat",TienPhat=0,MaQuyDinhPhat="QDP004",LyDoPhat="QDP001 QDP005"}
        };
        void KiemTraLyDo(CachLocLyDoPhat kieu,string ma,params string[] ket_qua) => ChuongTrinh.XacNhan(
            TimKiemBangLuongBUS.TimKiem(cac_loi,new() {LyDoPhat=kieu,MaQuyDinhPhat=ma})
                .Select(b=>b.Ma).SequenceEqual(ket_qua),"Lọc theo quy định, nhiều lỗi và lý do khác đúng mã chứng từ.");
        KiemTraLyDo(CachLocLyDoPhat.TheoQuyDinh,"QDP004","don");
        KiemTraLyDo(CachLocLyDoPhat.TheoQuyDinh,"QDP001","nhieu");
        KiemTraLyDo(CachLocLyDoPhat.TheoQuyDinh,"QDP003","nhieu");
        KiemTraLyDo(CachLocLyDoPhat.TheoQuyDinh,"QDP005","nhieu","lap");
        KiemTraLyDo(CachLocLyDoPhat.NhieuLoi,"","nhieu","lap");
        KiemTraLyDo(CachLocLyDoPhat.Khac,"","khac");
        CoMa(new() {Thang=10,TrangThai="Chờ chi trả",PhatTu=100,PhatDen=101,
            LyDoPhat=CachLocLyDoPhat.TheoQuyDinh,MaQuyDinhPhat="QDP001"},"BL002");
        var ket_qua=Tim(new()); ket_qua.Clear();
        ChuongTrinh.XacNhan(nguon.Count==5 && Tim(new()).Count==4,"Lọc và sửa kết quả không làm thay đổi danh sách gốc.");
    }
}
