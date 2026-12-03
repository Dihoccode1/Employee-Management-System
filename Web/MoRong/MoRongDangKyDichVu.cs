// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Nhập namespace BUS, nơi chứa dịch vụ nghiệp vụ; controller gọi dịch vụ thay vì tự viết SQL hoặc tính lương.
using BUS;
// Nhập CauHinhCoSoDuLieu để controller kiểm tra sự hiện diện của chuỗi kết nối đã cấu hình.
using Web.CauHinh;

// Gom kiểu vào Web.MoRong bằng namespace dạng tep; toàn bộ khai báo phía dưới thuộc namespace này.
namespace Web.MoRong;

// Tạo lớp chứa extension method đăng ký nghiệp vụ; lớp static không cần tạo đối tượng.
public static class MoRongDangKyDichVu
// Mở khối lệnh cho phần vừa khai báo: Tạo lớp chứa extension method đăng ký nghiệp vụ; lớp static không cần tạo đối tượng.
{
    // Khai báo hàm đăng ký phụ thuộc và trả lại IServiceCollection để có thể nối tiếp các lệnh đăng ký khác.
    public static IServiceCollection DangKyDichVuNghiepVu(
        // Từ khóa this biến phương thức thành hàm mở rộng của cac_dich_vu; cau_hinh cung cấp các giá trị cấu hình đã nạp.
        this IServiceCollection cac_dich_vu, IConfiguration cau_hinh_ung_dung)
    // Mở khối lệnh cho phần vừa khai báo: Từ khóa this biến phương thức thành hàm mở rộng của cac_dich_vu; cau_hinh cung cấp các giá trị cấu hình đã nạp.
    {
        // Tạo đối tượng cấu hình bất biến, chứa chuỗi kết nối mà các dịch vụ sẽ sử dụng.
        var cau_hinh = new CauHinhCoSoDuLieu(
            // Ưu tiên khóa HRM_CONNECTION_STRING trong cấu hình, thường được cung cấp bằng biến môi trường cùng tên.
            cau_hinh_ung_dung["HRM_CONNECTION_STRING"]
            // Nếu giá trị ưu tiên là null thì lấy ConnectionStrings:HumanResourceManagement; toán tử ?? không thay thế chuỗi rỗng.
            ?? cau_hinh_ung_dung.GetConnectionString("HumanResourceManagement"));
        // Đăng ký một CauHinhCoSoDuLieu dùng chung suốt vòng đời ứng dụng; không mở kết nối database ở đây.
        cac_dich_vu.AddSingleton(cau_hinh);
        // Đăng ký NhanVienBUS theo mỗi scope HTTP; BoTaoDichVu nối BUS với DAO/MyConnection bằng chuỗi kết nối đã chọn.
        cac_dich_vu.AddScoped(_ => BoTaoDichVu.TaoNhanVienDichVu(cau_hinh.ChuoiKetNoi ?? string.Empty));
        // Đăng ký BangLuongBUS theo scope; các DAO của nghiệp vụ lương dùng cùng cấu hình SQL Server.
        cac_dich_vu.AddScoped(_ => BoTaoDichVu.TaoBangLuongDichVu(cau_hinh.ChuoiKetNoi ?? string.Empty));
        // Trả lại bộ đăng ký phụ thuộc sau khi thêm các dịch vụ; không trả về dữ liệu nghiệp vụ.
        return cac_dich_vu;
        // Đóng khối: Từ khóa this biến phương thức thành hàm mở rộng của cac_dich_vu; cau_hinh cung cấp các giá trị cấu hình đã nạp.
    }
    // Đóng khối: Tạo lớp chứa extension method đăng ký nghiệp vụ; lớp static không cần tạo đối tượng.
}
