using Web.Extensions;

// Bước 1: Đọc cấu hình và đăng ký các service cần cho controller.
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddBusinessServices(builder.Configuration);

// Bước 2: Phục vụ giao diện tĩnh và chuyển các yêu cầu API đến controller.
var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

// Bước 3: Giữ các đường dẫn dùng để chuyển hướng và kiểm tra máy chủ.
// Đường dẫn cũ quay về trang bảng lương duy nhất ở trang gốc.
app.MapGet("/pages/SalaryInformation/Payroll/{**path}", () => Results.Redirect("/"));
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.Run();
