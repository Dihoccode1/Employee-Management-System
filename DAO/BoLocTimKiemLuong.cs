namespace DAO;

// Liệt kê cách ghép từ khóa với điều kiện số trong ManHinhTimKiemLuong.cs.
public enum CachGhepTimKiemLuong { TatCa, BatKy }
// Liệt kê các phép so sánh số mà TimKiemLuong.cs áp dụng.
public enum ToanTuTimKiemLuong { Bang, KhongBang, LonHon, LonHonHoacBang, NhoHon, NhoHonHoacBang }

// Mang bộ lọc từ ManHinhTimKiemLuong.cs sang TimKiemLuong.cs.
public sealed record BoLocTimKiemLuong(
    string TuKhoa,
    CachGhepTimKiemLuong Ghep,
    bool PhuDinh,
    ToanTuTimKiemLuong SoSanh,
    decimal? GiaTri);
