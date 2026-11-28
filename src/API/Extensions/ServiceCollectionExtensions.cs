using API.Configuration;
using BUS;
using BUS.Common;

namespace API.Extensions;

// Đọc cấu hình API và nối các controller với các service do ServiceFactory.cs tạo.
public static class ServiceCollectionExtensions
{
    // TƯ DUY: Nhận cấu hình và đăng ký các service mà controller sử dụng.
    public static IServiceCollection AddBusinessServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Bước 1: Đọc biến môi trường hoặc thiết lập kết nối trước khi đăng ký.
        var settings = new DatabaseSettings(
            configuration["HRM_CONNECTION_STRING"]
            ?? configuration.GetConnectionString("HumanResourceManagement"));
        services.AddSingleton(settings);
        services.AddScoped(_ => ServiceFactory.CreateEmployeeService(settings.ConnectionString ?? string.Empty));
        services.AddScoped(_ => ServiceFactory.CreatePayrollService(settings.ConnectionString ?? string.Empty));
        return services;
    }
}
