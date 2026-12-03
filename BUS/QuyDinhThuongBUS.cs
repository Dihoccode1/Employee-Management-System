using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

// BUS chỉ xử lý nghiệp vụ của QuyDinhThuong; DAO chịu trách nhiệm SQL.
public sealed class QuyDinhThuongBUS
{
    private readonly QuyDinhThuongDAO _khen_thuong_quy_dinh_dao;

    public QuyDinhThuongBUS(QuyDinhThuongDAO khen_thuong_quy_dinh_dao)
    {
        _khen_thuong_quy_dinh_dao = khen_thuong_quy_dinh_dao;
    }

    public Task<List<QuyDinhThuong>> LayDanhSachAsync() => _khen_thuong_quy_dinh_dao.LayDanhSachAsync();

    public Task<string> XemMaTiepTheoAsync() => _khen_thuong_quy_dinh_dao.XemMaTiepTheoAsync();

    public Task<string> LuuAsync(QuyDinhThuong muc)
    {
        KiemTraMaBanGhi(muc.Ma);
        KiemTraSo(muc.NgayCongToiThieu, "Số ngày công tối thiểu", 999.99m);
        KiemTraSo(muc.SoTienThuong, "Mức thưởng", ToiDaTien);
        return _khen_thuong_quy_dinh_dao.LuuAsync(muc with
        {
            Ten = LamSachChuoi(muc.Ten, "Tên quy định thưởng", 100, true),
            MoTa = LamSachChuoi(muc.MoTa, "Mô tả", 500),
            DieuKienThuong = LamSachChuoi(muc.DieuKienThuong, "Điều kiện thưởng", 500)
        });
    }

    public Task XoaAsync(string id) => _khen_thuong_quy_dinh_dao.XoaAsync(KiemTraMaBatBuoc(id, "quy định thưởng"));
}
