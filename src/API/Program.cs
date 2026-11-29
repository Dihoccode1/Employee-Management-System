using API.Extensions;

// Bước 1: Đọc cấu hình và đăng ký các service cần cho controller.
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddProblemDetails();
builder.Services.AddBusinessServices(builder.Configuration);

// Bước 2: Phục vụ giao diện tĩnh và chuyển các yêu cầu API đến controller.
var app = builder.Build();
app.UseExceptionHandler();
app.UseStaticFiles();
app.MapControllers();
app.MapRazorPages();

// Bước 3: Giữ đường dẫn trang bảng lương cũ và kiểm tra máy chủ.
app.MapGet("/pages/SalaryInformation/Payroll/{**path}", () => Results.Redirect("/payroll.html"));
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.Run();
