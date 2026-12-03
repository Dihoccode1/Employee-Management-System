namespace DAO;

public enum CachLocLyDoPhat { TatCa, TheoQuyDinh, NhieuLoi, Khac }

// Bộ lọc giao diện; không thêm cột hoặc thay đổi dữ liệu lương trong DB.
public sealed record BoLocBangLuong
{
    public string TuKhoa { get; init; } = "";
    public string MaNhanVien { get; init; } = "";
    public string TrangThai { get; init; } = "";
    public CachLocLyDoPhat LyDoPhat { get; init; } = CachLocLyDoPhat.TatCa;
    public string MaQuyDinhPhat { get; init; } = "";
    public int? Thang { get; init; }
    public int? Nam { get; init; }
    public int? Quy { get; init; }
    public bool? CoPhat { get; init; }
    public decimal? PhatTu { get; init; }
    public decimal? PhatDen { get; init; }
    public decimal? ThucNhanTu { get; init; }
    public decimal? ThucNhanDen { get; init; }
    public CachGhepTimKiemLuong Ghep { get; init; } = CachGhepTimKiemLuong.TatCa;
    public bool PhuDinh { get; init; }
}
