// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Nhập các hàm mở rộng của Web để gọi DangKyDichVuNghiepVu và đăng ký lớp BUS vào DI.
using Web.Extensions;

// Tạo bộ dựng ứng dụng; nạp cấu hình JSON, biến môi trường, tham số dòng lệnh và các dịch vụ nền của ASP.NET Core.
var builder = WebApplication.CreateBuilder(args);
// Đăng ký MVC controller, ánh xạ dữ liệu JSON và cơ chế kiểm tra model; chưa tạo đường dẫn API ở bước này.
builder.Services.AddControllers();
// Đăng ký Razor Pages: giao diện .cshtml và handler C# .cshtml.cs tương tự mẫu Web_CSharp.
builder.Services.AddRazorPages();
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options=>
{
    options.IdleTimeout=TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly=true;
    options.Cookie.IsEssential=true;
});
// Đăng ký dịch vụ tạo phản hồi lỗi Problem Details theo dạng JSON chuẩn để middleware xử lý lỗi có thể sử dụng.
builder.Services.AddProblemDetails();
// Gọi hàm mở rộng của dự án để đọc cấu hình kết nối và đăng ký NhanVienBUS, BangLuongBUS cùng CauHinhCoSoDuLieu.
builder.Services.AddBusinessServices(builder.Configuration);

// Hoàn tất cấu hình DI và tạo đối tượng ứng dụng để sắp xếp middleware xử lý các yêu cầu HTTP.
var app = builder.Build();
// Bắt lỗi chưa được xử lý ở những middleware phía sau; kết hợp Problem Details để trả lỗi thay vì để yêu cầu dừng đột ngột.
app.UseExceptionHandler();
// Ô number của HTML gửi dấu chấm thập phân; dùng cùng culture khi bind form để tránh đọc sai số tiền.
app.UseRequestLocalization(new RequestLocalizationOptions().SetDefaultCulture("en-US").AddSupportedCultures("en-US").AddSupportedUICultures("en-US"));
// wwwroot chỉ chứa tài nguyên CSS/JS; giao diện bảng lương được Razor dựng từ Pages/BangLuong.cshtml.
app.UseStaticFiles();
app.UseSession();
// Ánh xạ @page và các handler OnGet/OnPost; POST của Razor tự kiểm tra token chống giả mạo.
app.MapRazorPages();
// Đưa các route khai báo bằng attribute trong controller vào bảng định tuyến, ví dụ GET /api/payroll.
app.MapControllers();
// Giữ liên kết file HTML cũ hoạt động sau khi chuyển trang chính sang Razor Pages.
app.MapGet("/index.html", () => Results.Redirect("/"));

// Giữ tương thích địa chỉ trang lương cũ: mọi phần đường dẫn phía sau BangLuong đều được chuyển về trang gốc /.
app.MapGet("/pages/SalaryInformation/Payroll/{**path}", () => Results.Redirect("/"));
// Tạo GET /health trả HTTP 200 và JSON status=ok để biết tiến trình Web còn phục vụ; không thử kết nối database.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
// Khởi động máy chủ HTTP và tiếp tục nhận yêu cầu cho tới khi tiến trình ứng dụng được dừng.
app.Run();
