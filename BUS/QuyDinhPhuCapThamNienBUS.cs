using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của QuyDinhPhuCapThamNien; DAO chịu trách nhiệm SQL.
public sealed class QuyDinhPhuCapThamNienBUS
{
    private readonly QuyDinhPhuCapThamNienDAO _phu_cap_quy_dinh_dao;

    public QuyDinhPhuCapThamNienBUS(QuyDinhPhuCapThamNienDAO phu_cap_quy_dinh_dao)
    {
        _phu_cap_quy_dinh_dao = phu_cap_quy_dinh_dao;
    }

    public Task<List<QuyDinhPhuCapThamNien>> LayDanhSachAsync() => _phu_cap_quy_dinh_dao.LayDanhSachAsync();

    public Task<string> XemMaTiepTheoAsync() => _phu_cap_quy_dinh_dao.XemMaTiepTheoAsync();

    public Task<string> LuuAsync(QuyDinhPhuCapThamNien muc)
    {
        KiemTraMaBanGhi(muc.Ma);
        KiemTraSo(muc.NgayCongToiThieu, "Số ngày công tối thiểu", 999.99m);
        KiemTraSo(muc.SoTienPhuCap, "Mức phụ cấp", ToiDaTien);
        return _phu_cap_quy_dinh_dao.LuuAsync(muc with
        {
            Ten = LamSachChuoi(muc.Ten, "Tên quy định phụ cấp", 100, true),
            MoTa = LamSachChuoi(muc.MoTa, "Mô tả", 500),
            DieuKienHuong = LamSachChuoi(muc.DieuKienHuong, "Điều kiện hưởng", 500)
        });
    }

    public Task XoaAsync(string id) => _phu_cap_quy_dinh_dao.XoaAsync(KiemTraMaBatBuoc(id, "quy định phụ cấp"));
}
