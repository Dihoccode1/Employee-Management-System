// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Nhập namespace BUS, nơi chứa service nghiệp vụ; controller gọi service thay vì tự viết SQL hoặc tính lương.
using BUS;
// Nhập DatabaseSettings để controller kiểm tra sự hiện diện của chuỗi kết nối đã cấu hình.
using Web.Configuration;

// Gom kiểu vào Web.Extensions bằng namespace dạng file; toàn bộ khai báo phía dưới thuộc namespace này.
namespace Web.Extensions;

// Tạo lớp chứa extension method đăng ký nghiệp vụ; lớp static không cần tạo đối tượng.
public static class ServiceCollectionExtensions
// Mở khối lệnh cho phần vừa khai báo: Tạo lớp chứa extension method đăng ký nghiệp vụ; lớp static không cần tạo đối tượng.
{
    // Khai báo hàm đăng ký phụ thuộc và trả lại IServiceCollection để có thể nối tiếp các lệnh đăng ký khác.
    public static IServiceCollection AddBusinessServices(
        // Từ khóa this biến phương thức thành hàm mở rộng của services; configuration cung cấp các giá trị cấu hình đã nạp.
        this IServiceCollection services, IConfiguration configuration)
    // Mở khối lệnh cho phần vừa khai báo: Từ khóa this biến phương thức thành hàm mở rộng của services; configuration cung cấp các giá trị cấu hình đã nạp.
    {
        // Tạo đối tượng cấu hình bất biến, chứa chuỗi kết nối mà các service sẽ sử dụng.
        var settings = new DatabaseSettings(
            // Ưu tiên khóa HRM_CONNECTION_STRING trong cấu hình, thường được cung cấp bằng biến môi trường cùng tên.
            configuration["HRM_CONNECTION_STRING"]
            // Nếu giá trị ưu tiên là null thì lấy ConnectionStrings:HumanResourceManagement; toán tử ?? không thay thế chuỗi rỗng.
            ?? configuration.GetConnectionString("HumanResourceManagement"));
        // Đăng ký một DatabaseSettings dùng chung suốt vòng đời ứng dụng; không mở kết nối database ở đây.
        services.AddSingleton(settings);
        // Đăng ký EmployeeService theo mỗi scope HTTP; ServiceFactory nối BUS với DAO/MyConnection bằng chuỗi kết nối đã chọn.
        services.AddScoped(_ => ServiceFactory.CreateEmployeeService(settings.ConnectionString ?? string.Empty));
        // Đăng ký PayrollService theo scope; các DAO của nghiệp vụ lương dùng cùng cấu hình SQL Server.
        services.AddScoped(_ => ServiceFactory.CreatePayrollService(settings.ConnectionString ?? string.Empty));
        // Trả lại bộ đăng ký phụ thuộc sau khi thêm các service; không trả về dữ liệu nghiệp vụ.
        return services;
    // Đóng khối: Từ khóa this biến phương thức thành hàm mở rộng của services; configuration cung cấp các giá trị cấu hình đã nạp.
    }
// Đóng khối: Tạo lớp chứa extension method đăng ký nghiệp vụ; lớp static không cần tạo đối tượng.
}
