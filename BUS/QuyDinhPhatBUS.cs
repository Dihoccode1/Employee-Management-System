using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

public sealed class QuyDinhPhatBUS(QuyDinhPhatDAO dao)
{
    public Task<List<QuyDinhPhat>> LayDanhSachAsync() => dao.LayDanhSachAsync();
    public Task<string> XemMaTiepTheoAsync() => dao.XemMaTiepTheoAsync();
    public Task<string> LuuAsync(QuyDinhPhat muc)
    {
        KiemTraMaBanGhi(muc.Ma);
        KiemTraSo(muc.SoTienPhat, "Mức phạt", ToiDaTien);
        return dao.LuuAsync(muc with
        {
            Ten = LamSachChuoi(muc.Ten, "Tên quy định phạt", 100, true),
            MoTa = LamSachChuoi(muc.MoTa, "Lý do / mô tả", 500)
        });
    }
    public Task XoaAsync(string ma) => dao.XoaAsync(KiemTraMaBatBuoc(ma, "quy định phạt"));
}
