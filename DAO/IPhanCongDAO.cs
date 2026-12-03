namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IPhanCongDAO
{
    Task<List<PhanCong>> LayDanhSachAsync();
    Task<string> XemMaTiepTheoAsync();
    Task<string> ThemAsync(PhanCong muc);
    Task SuaAsync(PhanCong muc);
    Task XoaAsync(string id);
}
