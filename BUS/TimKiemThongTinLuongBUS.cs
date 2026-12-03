using System.Collections;
using System.Globalization;
using DAO;
using static DAO.KieuTruongLocLuong;

namespace BUS;

// Cấu hình riêng theo bảng; các trường được phép lọc không lấy từ đầu vào tùy ý.
public static class TimKiemThongTinLuongBUS
{
    public const string KhongGanDuAn="#KHONG_DU_AN#";
    public static IReadOnlyList<TruongLocLuong> CacTruong<T>() => typeof(T).Name switch
    {
        nameof(ChamCongThang)=>[
            new("Ma","Mã công tháng",VanBan,"VD: CCT001"),new("MaNhanVien","Nhân viên",DanhSach,TenHienThi:"TenNhanVien"),
            new("Thang","Tháng",Thang),new("Nam","Năm",Nam,"VD: 2026"),
            new("NgayCongChuan","Công chuẩn",KhoangSo,"VD: 26",ToiDa:31),new("NgayDiLam","Ngày đi làm",KhoangSo,"VD: 25",ToiDa:31),
            new("NgayNghiHuongLuong","Nghỉ hưởng lương",KhoangSo,"VD: 1",ToiDa:31),new("NgayNghiKhongLuong","Nghỉ không lương",KhoangSo,"VD: 2",ToiDa:31),
            new("NgayNghiCoPhep","Nghỉ có phép",KhoangSo,"VD: 1",ToiDa:31),new("NgayNghiKhongPhep","Nghỉ không phép",KhoangSo,"VD: 1",ToiDa:31),
            new("GioTangCa","Giờ tăng ca",KhoangSo,"VD: 4,5",ToiDa:744),new("NgayCongTinhLuong","Công tính lương",KhoangSo,"VD: 26",ToiDa:31)],
        nameof(PhuCapNhanVien)=>[
            new("Ma","Mã phụ cấp",VanBan,"VD: PCNV001"),new("MaNhanVien","Nhân viên",DanhSach,TenHienThi:"TenNhanVien"),
            new("MaQuyDinhPhuCap","Quy định phụ cấp",DanhSach,TenHienThi:"QuyDinhTen"),new("MaDuAn","Dự án",DanhSach,TenHienThi:"TenDuAn"),
            new("TrangThaiChiTra","Trạng thái chi trả",DanhSach),new("SoTienPhuCap","Tiền phụ cấp",KhoangSo,"VD: 500.000"),
            new("NgayBatDau","Ngày bắt đầu",KhoangNgay),new("NgayKetThuc","Ngày kết thúc",KhoangNgay),new("LyDo","Lý do",VanBan,"VD: thâm niên")],
        nameof(KhenThuongNhanVien)=>[
            new("Ma","Mã khen thưởng",VanBan,"VD: KT001"),new("MaNhanVien","Nhân viên",DanhSach,TenHienThi:"TenNhanVien"),
            new("MaQuyDinhThuong","Quy định thưởng",DanhSach,TenHienThi:"QuyDinhTen"),new("MaDuAn","Dự án",DanhSach,TenHienThi:"TenDuAn"),
            new("TrangThaiChiTra","Trạng thái chi trả",DanhSach),new("SoTienThuong","Tiền thưởng",KhoangSo,"VD: 1.000.000"),
            new("NgayThuong","Ngày thưởng",KhoangNgay),new("LyDo","Lý do",VanBan,"VD: Quốc khánh")],
        nameof(QuyDinhPhuCapThamNien)=>[
            new("Ma","Mã quy định",VanBan,"VD: QDPC001"),new("Ten","Tên quy định",DanhSach),
            new("SoTienPhuCap","Mức phụ cấp",KhoangSo,"VD: 500.000"),new("NgayCongToiThieu","Công tối thiểu",KhoangSo,"VD: 20",ToiDa:999.99m),
            new("DieuKienHuong","Điều kiện hưởng",VanBan,"VD: 5 năm"),new("MoTa","Mô tả",VanBan,"VD: thâm niên")],
        nameof(QuyDinhThuong)=>[
            new("Ma","Mã quy định",VanBan,"VD: QDT001"),new("Ten","Tên quy định",DanhSach),
            new("SoTienThuong","Mức thưởng",KhoangSo,"VD: 1.000.000"),new("NgayCongToiThieu","Công tối thiểu",KhoangSo,"VD: 20",ToiDa:999.99m),
            new("NgayHieuLuc","Ngày hiệu lực",KhoangNgay),new("DieuKienThuong","Điều kiện thưởng",VanBan,"VD: chuyên cần"),new("MoTa","Mô tả",VanBan,"VD: lễ")],
        nameof(QuyDinhPhat)=>[
            new("Ma","Mã quy định",VanBan,"VD: QDP001"),new("Ten","Tên quy định",DanhSach),
            new("SoTienPhat","Mức phạt",KhoangSo,"VD: 100.000"),new("NgayHieuLuc","Ngày hiệu lực",KhoangNgay),new("MoTa","Lý do / mô tả",VanBan,"VD: đi trễ")],
        nameof(ThongTinPhat)=>[
            new("Ma","Mã bảng lương",VanBan,"VD: BL001"),new("MaNhanVien","Nhân viên",DanhSach,TenHienThi:"TenNhanVien"),
            new("Thang","Tháng",Thang),new("Nam","Năm",Nam,"VD: 2026"),
            new("MaQuyDinhPhat","Quy định phạt",DanhSach,TenHienThi:"QuyDinhTen"),
            new("SoTienPhat","Tiền phạt",KhoangSo,"VD: 100.000"),new("LyDo","Lý do",VanBan,"VD: đi trễ"),
            new("TrangThai","Trạng thái bảng lương",DanhSach)],
        _=>throw new ArgumentException("Bảng chưa có cấu hình tìm kiếm nâng cao.")
    };

    public static List<T> TimKiem<T>(ArrayList nguon,BoLocThongTinLuong loc,string nhanh="")
    {
        ArgumentNullException.ThrowIfNull(nguon);ArgumentNullException.ThrowIfNull(loc);
        var cau_hinh=CacTruong<T>().ToDictionary(t=>t.Ma);
        var cac_dk=new List<Func<T,bool>>();var ky=new List<Func<T,bool>>();
        foreach(var dk in loc.CacDieuKien)
        {
            if(!cau_hinh.TryGetValue(dk.Truong,out var truong))throw new ArgumentException("Trường lọc không thuộc bảng đang tìm.");
            var thuoc_tinh=typeof(T).GetProperty(truong.Ma)!;
            string chu=dk.VanBan.Trim();
            switch(truong.Kieu)
            {
                case VanBan:
                case DanhSach:
                    if(chu.Length==0)continue;
                    cac_dk.Add(muc=>
                    {
                        string gia_tri=thuoc_tinh.GetValue(muc)?.ToString() ?? "";
                        if(truong.Ma=="MaDuAn" && chu==KhongGanDuAn)return string.IsNullOrWhiteSpace(gia_tri);
                        return truong.Kieu==DanhSach ? string.Equals(gia_tri,chu,StringComparison.OrdinalIgnoreCase)
                            : gia_tri.Contains(chu,StringComparison.OrdinalIgnoreCase);
                    });break;
                case Thang:
                case Nam:
                    if(chu.Length==0)continue;
                    if(!int.TryParse(chu,NumberStyles.None,CultureInfo.InvariantCulture,out int so)
                        || (truong.Kieu==Thang ? so is <1 or >12 : so is <1753 or >9999))
                        throw new ArgumentException(truong.Nhan+" không hợp lệ.");
                    ky.Add(muc=>(int)thuoc_tinh.GetValue(muc)! == so);break;
                case KhoangSo:
                    if(dk.Tu is decimal tu)KiemTraDuLieuLuong.KiemTraSo(tu,truong.Nhan+" từ",truong.ToiDa);
                    if(dk.Den is decimal den)KiemTraDuLieuLuong.KiemTraSo(den,truong.Nhan+" đến",truong.ToiDa);
                    if(dk.Tu>dk.Den)throw new ArgumentException(truong.Nhan+": cận từ không được lớn hơn cận đến.");
                    if(!dk.Tu.HasValue&&!dk.Den.HasValue)continue;
                    cac_dk.Add(muc=>
                    {
                        decimal gia_tri=(decimal)thuoc_tinh.GetValue(muc)!;
                        return (!dk.Tu.HasValue||gia_tri>=dk.Tu)&&(!dk.Den.HasValue||gia_tri<=dk.Den);
                    });break;
                case KhoangNgay:
                    if(dk.TuNgay?.Date>dk.DenNgay?.Date)throw new ArgumentException(truong.Nhan+": từ ngày không được sau đến ngày.");
                    if(!dk.TuNgay.HasValue&&!dk.DenNgay.HasValue)continue;
                    cac_dk.Add(muc=>thuoc_tinh.GetValue(muc) is DateTime ngay
                        &&(!dk.TuNgay.HasValue||ngay.Date>=dk.TuNgay.Value.Date)&&(!dk.DenNgay.HasValue||ngay.Date<=dk.DenNgay.Value.Date));break;
            }
        }
        // Tháng và năm cùng chỉ một kỳ, kể cả khi ghép OR với các tiêu chí khác.
        if(ky.Count>0)cac_dk.Add(muc=>ky.All(d=>d(muc)));
        if(loc.LoaiTru&&cac_dk.Count==0)throw new ArgumentException("Chọn ít nhất một tiêu chí trước khi loại trừ.");
        var cac_thuoc_tinh=cau_hinh.Keys.Concat(cau_hinh.Values.Select(t=>t.TenHienThi).OfType<string>()).Distinct()
            .Select(ma=>typeof(T).GetProperty(ma)!).ToArray();
        string tu_khoa=nhanh.Trim();
        return nguon.OfType<T>().Where(muc=>
        {
            bool khop=cac_dk.Count==0||(loc.KhopBatKy?cac_dk.Any(d=>d(muc)):cac_dk.All(d=>d(muc)));
            if(loc.LoaiTru)khop=!khop;
            if(!khop||tu_khoa.Length==0)return khop;
            string van_ban=string.Join(" ",cac_thuoc_tinh.Select(p=>p.GetValue(muc) is DateTime ngay?ngay.ToString("dd/MM/yyyy"):p.GetValue(muc)?.ToString()));
            if(muc is ChamCongThang cong)van_ban+=$" {cong.Thang:00}/{cong.Nam}";
            return van_ban.Contains(tu_khoa,StringComparison.OrdinalIgnoreCase);
        }).ToList();
    }
}
