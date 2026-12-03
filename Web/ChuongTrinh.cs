// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Nhập các hàm mở rộng của Web để gọi DangKyDichVuNghiepVu và đăng ký lớp BUS vào DI.
using Web.MoRong;

// Tạo bộ dựng ứng dụng; nạp cấu hình JSON, biến môi trường, tham số dòng lệnh và các dịch vụ nền của ASP.NET Core.
var bo_tao = WebApplication.CreateBuilder(args);
// Đăng ký MVC controller, ánh xạ dữ liệu JSON và cơ chế kiểm tra model; chưa tạo đường dẫn API ở bước này.
bo_tao.Services.AddControllers();
// Đăng ký Razor Pages: giao diện .cshtml và handler C# .cshtml.cs tương tự mẫu Web_CSharp.
bo_tao.Services.AddRazorPages();
// Đăng ký dịch vụ tạo phản hồi lỗi Problem Details theo dạng JSON chuẩn để middleware xử lý lỗi có thể sử dụng.
bo_tao.Services.AddProblemDetails();
// Gọi hàm mở rộng của dự án để đọc cấu hình kết nối và đăng ký NhanVienBUS, BangLuongBUS cùng CauHinhCoSoDuLieu.
bo_tao.Services.DangKyDichVuNghiepVu(bo_tao.Configuration);

// Hoàn tất cấu hình DI và tạo đối tượng ứng dụng để sắp xếp middleware xử lý các yêu cầu HTTP.
var ung_dung = bo_tao.Build();
// Bắt lỗi chưa được xử lý ở những middleware phía sau; kết hợp Problem Details để trả lỗi thay vì để yêu cầu dừng đột ngột.
ung_dung.UseExceptionHandler();
// Ô number của HTML gửi dấu chấm thập phân; dùng cùng culture khi bind form để tránh đọc sai số tiền.
ung_dung.UseRequestLocalization(new RequestLocalizationOptions().SetDefaultCulture("en-US").AddSupportedCultures("en-US").AddSupportedUICultures("en-US"));
// wwwroot chỉ chứa tài nguyên CSS/JS; giao diện bảng lương được Razor dựng từ Pages/BangLuong.cshtml.
ung_dung.UseStaticFiles();
// Ánh xạ @page và các handler OnGet/OnPost; POST của Razor tự kiểm tra token chống giả mạo.
ung_dung.MapRazorPages();
// Đưa các route khai báo bằng attribute trong controller vào bảng định tuyến, ví dụ GET /api/payroll.
ung_dung.MapControllers();
// Giữ liên kết file HTML cũ hoạt động sau khi chuyển trang chính sang Razor Pages.
ung_dung.MapGet("/index.html", () => Results.Redirect("/"));

// Giữ tương thích địa chỉ trang lương cũ: mọi phần đường dẫn phía sau BangLuong đều được chuyển về trang gốc /.
ung_dung.MapGet("/pages/SalaryInformation/Payroll/{**path}", () => Results.Redirect("/"));
// Tạo GET /health trả HTTP 200 và JSON status=ok để biết tiến trình Web còn phục vụ; không thử kết nối database.
ung_dung.MapGet("/health", () => Results.Ok(new { status = "ok" }));
// Khởi động máy chủ HTTP và tiếp tục nhận yêu cầu cho tới khi tiến trình ứng dụng được dừng.
ung_dung.Run();
