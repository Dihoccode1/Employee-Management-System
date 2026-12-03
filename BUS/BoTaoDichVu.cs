using DAO;

namespace BUS;

// Khởi tạo dịch vụ cho WinForms và API. Các DAO và chuỗi kết nối được nối tại đây.
public static class BoTaoDichVu
{
    // TƯ DUY: Nhận cấu hình và tạo dịch vụ đọc, ghi phòng ban.
    public static PhongBanBUS TaoPhongBanDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Nối dịch vụ với DAO dùng chuỗi kết nối đã truyền.
        return new PhongBanBUS(new PhongBanDAO(new MyConnection(chuoi_ket_noi)));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ đọc, ghi chức vụ.
    public static ChucVuBUS TaoChucVuDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Nối dịch vụ với DAO dùng chuỗi kết nối đã truyền.
        return new ChucVuBUS(new ChucVuDAO(new MyConnection(chuoi_ket_noi)));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ quản lý hồ sơ nhân viên.
    public static NhanVienBUS TaoNhanVienDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Dùng cùng cấu hình cho hồ sơ và tham số lương tối thiểu.
        MyConnection ket_noi = new MyConnection(chuoi_ket_noi);
        return new NhanVienBUS(new NhanVienDAO(ket_noi), new ThamSoHeThongDAO(ket_noi));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ nhập, xuất danh sách nhân viên.
    public static NhapXuatNhanVienExcelBUS TaoNhanVienExcelDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Tạo các dịch vụ dùng để kiểm tra nhân viên, phòng ban và chức vụ.
        return new NhapXuatNhanVienExcelBUS(
            TaoNhanVienDichVu(chuoi_ket_noi),
            TaoPhongBanDichVu(chuoi_ket_noi),
            TaoChucVuDichVu(chuoi_ket_noi));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ đọc, ghi tham số hệ thống.
    public static ThamSoHeThongBUS TaoHeThongThamSoDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Nối dịch vụ với DAO dùng chuỗi kết nối đã truyền.
        return new ThamSoHeThongBUS(new ThamSoHeThongDAO(new MyConnection(chuoi_ket_noi)));
    }

    // TƯ DUY: Trả về dịch vụ chấm công cho nơi gọi.
    public static ChamCongBUS TaoChamCongDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho chấm công.
        return new(new ChamCongDAO(new MyConnection(chuoi_ket_noi)));
    }

    public static TrangThaiChamCongBUS TaoChamCongTrangThaiDichVu(string chuoi_ket_noi)
        => new(new TrangThaiChamCongDAO(new MyConnection(chuoi_ket_noi)));

    // Khởi tạo BUS ChamCongThang và các DAO bằng MyConnection.
    public static ChamCongThangBUS TaoHangThangChamCongDichVu(string chuoi_ket_noi)
    {
        var ket_noi_bo_tao = new MyConnection(chuoi_ket_noi);
        return new(new ChamCongThangDAO(ket_noi_bo_tao), new DuLieuTinhLuongDAO(ket_noi_bo_tao),
            new ThamSoHeThongDAO(ket_noi_bo_tao));
    }

    // Khởi tạo BUS BangLuong và các DAO bằng MyConnection.
    public static BangLuongBUS TaoBangLuongDichVu(string chuoi_ket_noi)
    {
        var ket_noi_bo_tao = new MyConnection(chuoi_ket_noi);
        return new(new BangLuongDAO(ket_noi_bo_tao), new ChamCongThangDAO(ket_noi_bo_tao), new DuLieuTinhLuongDAO(ket_noi_bo_tao));
    }

    public static QuyDinhPhatBUS TaoQuyDinhPhatDichVu(string chuoi_ket_noi) =>
        new(new QuyDinhPhatDAO(new MyConnection(chuoi_ket_noi)));

    public static ThongTinPhatBUS TaoThongTinPhatDichVu(string chuoi_ket_noi)
    {
        var ket_noi = new MyConnection(chuoi_ket_noi);
        return new(new ThongTinPhatDAO(ket_noi), new QuyDinhPhatDAO(ket_noi));
    }

    // Khởi tạo BUS QuyDinhPhuCapThamNien và các DAO bằng MyConnection.
    public static QuyDinhPhuCapThamNienBUS TaoThamNienPhuCapQuyDinhDichVu(string chuoi_ket_noi)
    {
        var ket_noi_bo_tao = new MyConnection(chuoi_ket_noi);
        return new(new QuyDinhPhuCapThamNienDAO(ket_noi_bo_tao));
    }

    // Khởi tạo BUS PhuCapNhanVien và các DAO bằng MyConnection.
    public static PhuCapNhanVienBUS TaoNhanVienThamNienPhuCapDichVu(string chuoi_ket_noi)
    {
        var ket_noi_bo_tao = new MyConnection(chuoi_ket_noi);
        return new(new PhuCapNhanVienDAO(ket_noi_bo_tao), new QuyDinhPhuCapThamNienDAO(ket_noi_bo_tao), new DuLieuTinhLuongDAO(ket_noi_bo_tao));
    }

    // Khởi tạo BUS QuyDinhThuong và các DAO bằng MyConnection.
    public static QuyDinhThuongBUS TaoKhenThuongQuyDinhDichVu(string chuoi_ket_noi)
    {
        var ket_noi_bo_tao = new MyConnection(chuoi_ket_noi);
        return new(new QuyDinhThuongDAO(ket_noi_bo_tao));
    }

    // Khởi tạo BUS KhenThuongNhanVien và các DAO bằng MyConnection.
    public static KhenThuongNhanVienBUS TaoNhanVienKhenThuongDichVu(string chuoi_ket_noi)
    {
        var ket_noi_bo_tao = new MyConnection(chuoi_ket_noi);
        return new(new KhenThuongNhanVienDAO(ket_noi_bo_tao), new QuyDinhThuongDAO(ket_noi_bo_tao), new DuLieuTinhLuongDAO(ket_noi_bo_tao));
    }

    // GUI chỉ gọi factory; việc tạo DAO được giữ trong BUS.
    // TƯ DUY: Trả về dịch vụ dự án cho nơi gọi.
    public static DuAnBUS TaoDuAnDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho dự án.
        var dao = new DuAnDAO(new MyConnection(chuoi_ket_noi));
        return new DuAnBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ chi tiết dự án cho nơi gọi.
    public static ChiTietDuAnBUS TaoDuAnChiTietDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho chi tiết dự án.
        var dao = new ChiTietDuAnDAO(new MyConnection(chuoi_ket_noi));
        return new ChiTietDuAnBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ công việc dự án cho nơi gọi.
    public static CongViecDuAnBUS TaoDuAnCongViecDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho công việc dự án.
        var dao = new CongViecDuAnDAO(new MyConnection(chuoi_ket_noi));
        return new CongViecDuAnBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ phân công cho nơi gọi.
    public static PhanCongBUS TaoPhanCongDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho phân công.
        var dao = new PhanCongDAO(new MyConnection(chuoi_ket_noi));
        return new PhanCongBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ tra cứu dự án cho nơi gọi.
    public static TraCuuDuAnBUS TaoDuAnTraCuuDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho tra cứu dự án.
        var dao = new TraCuuDuAnDAO(new MyConnection(chuoi_ket_noi));
        return new TraCuuDuAnBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ thống kê dự án cho nơi gọi.
    public static ThongKeDuAnBUS TaoDuAnThongKeDichVu(string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho thống kê dự án.
        var dao = new ThongKeDuAnDAO(new MyConnection(chuoi_ket_noi));
        return new ThongKeDuAnBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ xuất báo cáo PDF cho nơi gọi.
    public static XuatBaoCaoDuAnPDFBUS TaoDuAnPdfBaoCaoDichVu()
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho xuất báo cáo PDF.
        return new();
    }

    public static XuatThongKeDuAnExcelBUS TaoDuAnThongKeExcelDichVu() => new();

    public static ThongKeBUS TaoThongKeDichVu(string chuoi_ket_noi) =>
        new(new ThongKeDAO(new MyConnection(chuoi_ket_noi)), TaoDuAnThongKeDichVu(chuoi_ket_noi));
}
