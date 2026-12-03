using DAO;

namespace QuanLyNhanSu.KiemThu;

// DAO giả chỉ dùng để kiểm tra BUS, không cần kết nối SQL Server.
internal sealed class DuAnDAOGiaLap : IDuAnDAO
{
    public Task<string> XemMaTiepTheoAsync() => Task.FromResult("DA007");
    public int GhiSoLuong { get; private set; }
    public Task<List<DuAn>> LayDanhSachAsync() => Task.FromResult(new List<DuAn>());
    public Task<string> ThemAsync(DuAn muc) { GhiSoLuong++; return Task.FromResult("7"); }
    public Task SuaAsync(DuAn muc) { GhiSoLuong++; return Task.CompletedTask; }
    public Task XoaAsync(string id) { GhiSoLuong++; return Task.CompletedTask; }
}

internal sealed class ChiTietDuAnDAOGiaLap : IChiTietDuAnDAO
{
    public Task<string> XemMaTiepTheoAsync() => Task.FromResult("CTDA007");
    public int GhiSoLuong { get; private set; }
    public Task<List<ChiTietDuAn>> LayDanhSachAsync() => Task.FromResult(new List<ChiTietDuAn>());
    public Task<string> ThemAsync(ChiTietDuAn muc) { GhiSoLuong++; return Task.FromResult("7"); }
    public Task SuaAsync(ChiTietDuAn muc) { GhiSoLuong++; return Task.CompletedTask; }
    public Task XoaAsync(string id) { GhiSoLuong++; return Task.CompletedTask; }
}

internal sealed class CongViecDuAnDAOGiaLap : ICongViecDuAnDAO
{
    public Task<string> XemMaTiepTheoAsync() => Task.FromResult("CVIEC007");
    public int GhiSoLuong { get; private set; }
    public Task<List<CongViecDuAn>> LayDanhSachAsync() => Task.FromResult(new List<CongViecDuAn>());
    public Task<string> ThemAsync(CongViecDuAn muc) { GhiSoLuong++; return Task.FromResult("7"); }
    public Task SuaAsync(CongViecDuAn muc) { GhiSoLuong++; return Task.CompletedTask; }
    public Task XoaAsync(string id) { GhiSoLuong++; return Task.CompletedTask; }
}

internal sealed class PhanCongDAOGiaLap : IPhanCongDAO
{
    public Task<string> XemMaTiepTheoAsync() => Task.FromResult("PC007");
    public int GhiSoLuong { get; private set; }
    public Task<List<PhanCong>> LayDanhSachAsync() => Task.FromResult(new List<PhanCong>());
    public Task<string> ThemAsync(PhanCong muc) { GhiSoLuong++; return Task.FromResult("7"); }
    public Task SuaAsync(PhanCong muc) { GhiSoLuong++; return Task.CompletedTask; }
    public Task XoaAsync(string id) { GhiSoLuong++; return Task.CompletedTask; }
}
