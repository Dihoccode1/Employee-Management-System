namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface ICongViecDuAnDAO
{
    Task<List<CongViecDuAn>> LayDanhSachAsync();
    Task<string> XemMaTiepTheoAsync();
    Task<string> ThemAsync(CongViecDuAn muc);
    Task SuaAsync(CongViecDuAn muc);
    Task XoaAsync(string id);
}
