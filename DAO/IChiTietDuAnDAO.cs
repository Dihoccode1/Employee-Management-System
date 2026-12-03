namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IChiTietDuAnDAO
{
    Task<List<ChiTietDuAn>> LayDanhSachAsync();
    Task<string> XemMaTiepTheoAsync();
    Task<string> ThemAsync(ChiTietDuAn muc);
    Task SuaAsync(ChiTietDuAn muc);
    Task XoaAsync(string id);
}
