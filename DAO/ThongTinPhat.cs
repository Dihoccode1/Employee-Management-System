namespace DAO;

// Một khoản phạt của nhân viên trong một kỳ lương; dùng lại khóa bảng lương đang có.
public sealed record ThongTinPhat
{
    public string Ma { get; init; } = "";
    public string MaNhanVien { get; init; } = "";
    public string TenNhanVien { get; init; } = "";
    public int Thang { get; init; }
    public int Nam { get; init; }
    public string? MaQuyDinhPhat { get; init; }
    public string QuyDinhTen { get; init; } = "";
    public decimal SoTienPhat { get; init; }
    public string LyDo { get; init; } = "";
    public decimal LuongThucNhan { get; init; }
    public string TrangThai { get; init; } = "";
}
