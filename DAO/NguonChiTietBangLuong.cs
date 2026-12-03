namespace DAO;

// Chỉ giữ thông tin dùng để giải thích phép tính; không sao chép dữ liệu liên hệ cá nhân.
public sealed class HoSoTinhLuong
{
    public string MaNhanVien { get; init; } = "";
    public string TenNhanVien { get; init; } = "";
    public DateTime NgayVaoLam { get; init; }
    public string MaChucVu { get; init; } = "";
    public string TenChucVu { get; init; } = "";
    public decimal LuongCoBan { get; init; }
    public decimal PhuCapChucVuQuyDinh { get; init; }
}

public sealed class NguonChiTietBangLuong
{
    public HoSoTinhLuong HoSo { get; init; } = new();
    public ChamCongThang? CongThang { get; init; }
    public List<PhuCapNhanVien> PhuCap { get; init; } = [];
    public List<KhenThuongNhanVien> KhenThuong { get; init; } = [];
    public QuyDinhPhat? QuyDinhPhat { get; init; }
}

public sealed class GiaiThichKhoanLuong
{
    public string ThuocTinh { get; set; } = "";
    public string TieuDe { get; init; } = "";
    public string DienGiai { get; set; } = "";
    public string GhiChuNguon { get; set; } = "";
    public string DonVi { get; init; } = "đ";
    public decimal SoDaLuu { get; init; }
    public decimal? TongNguon { get; set; }
    public bool NguonDaLuu { get; init; }
    public List<string> CacCot { get; init; } = [];
    public List<object?[]> CacDong { get; init; } = [];
}
