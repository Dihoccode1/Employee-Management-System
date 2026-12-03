namespace DAO;

// Nội dung đang xem trong cửa sổ chi tiết, dùng chung cho PDF và Excel.
public sealed class BaoCaoChiTietBangLuong
{
    public BangLuong BangLuong { get; init; } = new();
    public string GhiChuNguon { get; set; } = "";
    public List<DongBaoCaoLuong> CacKhoan { get; } = [];
    public IReadOnlyList<GiaiThichKhoanLuong> CacNguon { get; init; } = [];
}

public sealed record DongBaoCaoLuong(string TenKhoan, string NoiDung, decimal SoTien, bool LaTong = false);
