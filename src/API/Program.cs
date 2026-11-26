using API.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddBusinessServices(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
// Đường dẫn cũ quay về trang bảng lương duy nhất ở trang gốc.
app.MapGet("/pages/SalaryInformation/Payroll/{**path}", () => Results.Redirect("/"));
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.Run();
