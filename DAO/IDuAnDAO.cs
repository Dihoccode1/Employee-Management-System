namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IDuAnDAO
{
    Task<List<DuAn>> LayDanhSachAsync();
    Task<string> XemMaTiepTheoAsync();
    Task<string> ThemAsync(DuAn muc);
    Task SuaAsync(DuAn muc);
    Task XoaAsync(string id);
}
