namespace DAO;

public enum KieuTruongLocLuong { VanBan, DanhSach, KhoangSo, KhoangNgay, Thang, Nam }

public sealed record TruongLocLuong(string Ma,string Nhan,KieuTruongLocLuong Kieu,string ViDu="",string? TenHienThi=null,decimal ToiDa=9999999999999999.99m);

public sealed record DieuKienLocThongTinLuong
{
    public string Truong {get;init;}="";
    public string VanBan {get;init;}="";
    public decimal? Tu {get;init;}
    public decimal? Den {get;init;}
    public DateTime? TuNgay {get;init;}
    public DateTime? DenNgay {get;init;}
}

public sealed record BoLocThongTinLuong
{
    public IReadOnlyList<DieuKienLocThongTinLuong> CacDieuKien {get;init;}=[];
    public bool KhopBatKy {get;init;}
    public bool LoaiTru {get;init;}
}
