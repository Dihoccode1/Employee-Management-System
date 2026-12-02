// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Nhập namespace BUS, nơi chứa service nghiệp vụ; controller gọi service thay vì tự viết SQL hoặc tính lương.
using BUS;
// Nhập model dữ liệu trong DAO để khai báo kiểu Employee trả về; dòng using này không tự mở kết nối SQL.
using DAO;
// Nhập các thành phần MVC như ControllerBase, ApiController, Route, IActionResult và ProblemDetails.
using Microsoft.AspNetCore.Mvc;
// Nhập DatabaseSettings để controller kiểm tra sự hiện diện của chuỗi kết nối đã cấu hình.
using Web.Configuration;

// Gom kiểu vào Web.Controllers bằng namespace dạng file; toàn bộ khai báo phía dưới thuộc namespace này.
namespace Web.Controllers;

// Bật quy ước API của ASP.NET Core, gồm suy luận dữ liệu body và tự trả HTTP 400 khi model không hợp lệ.
[ApiController]
// Đặt route gốc /api/employees cho API đọc nhân viên; endpoint này không tạo thêm một trang giao diện riêng.
[Route("api/employees")]
// Định nghĩa controller đọc nhân viên, dùng các kết quả HTTP sẵn có của MVC.
public sealed class EmployeesController : ControllerBase
// Mở khối lệnh cho phần vừa khai báo: Định nghĩa controller đọc nhân viên, dùng các kết quả HTTP sẵn có của MVC.
{
    // Lưu service nhân viên do DI cấp; service chịu trách nhiệm lấy hồ sơ qua tầng DAO.
    private readonly EmployeeService _employeeService;
    // Giữ cấu hình kết nối dùng để trả lỗi 503 khi máy chạy API chưa được thiết lập chuỗi kết nối.
    private readonly DatabaseSettings _database;

    // Nhận service nhân viên và cấu hình kết nối từ DI thay vì tự dựng phụ thuộc trong action.
    public EmployeesController(EmployeeService employeeService, DatabaseSettings database)
    // Mở khối lệnh cho phần vừa khai báo: Nhận service nhân viên và cấu hình kết nối từ DI thay vì tự dựng phụ thuộc trong action.
    {
        // Ghi nhớ service dùng để đọc danh sách nhân viên cho yêu cầu hiện tại.
        _employeeService = employeeService;
        // Lưu DatabaseSettings được DI truyền vào để kiểm tra cấu hình trước khi gọi nghiệp vụ.
        _database = database;
    // Đóng khối: Nhận service nhân viên và cấu hình kết nối từ DI thay vì tự dựng phụ thuộc trong action.
    }

    // Ánh xạ phương thức GET tới route gốc của controller; dùng cho thao tác đọc dữ liệu.
    [HttpGet]
    // Khai báo metadata: HTTP 200 chứa danh sách Employee; attribute này mô tả API, không tự tạo dữ liệu trả về.
    [ProducesResponseType(typeof(IReadOnlyList<Employee>), StatusCodes.Status200OK)]
    // Khai báo metadata: HTTP 503 trả ProblemDetails nếu thiếu cấu hình kết nối.
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    // Nhận tín hiệu hủy gắn với yêu cầu HTTP; action trả kết quả có kiểu danh sách nhân viên.
    public async Task<ActionResult<IReadOnlyList<Employee>>> GetAll(CancellationToken cancellationToken)
    // Mở khối lệnh cho phần vừa khai báo: Nhận tín hiệu hủy gắn với yêu cầu HTTP; action trả kết quả có kiểu danh sách nhân viên.
    {
        // Chỉ kiểm tra chuỗi kết nối có được cấu hình hay không; đây chưa phải thao tác thử đăng nhập SQL Server.
        if (!_database.IsConfigured)
        // Mở khối lệnh cho phần vừa khai báo: Chỉ kiểm tra chuỗi kết nối có được cấu hình hay không; đây chưa phải thao tác thử đăng nhập SQL Server.
        {
            // Tạo phản hồi lỗi HTTP 503 theo cấu trúc Problem Details khi API chưa có cấu hình kết nối.
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                // Đặt thông báo ngắn trong thuộc tính title của JSON lỗi để phía trình duyệt có thể hiển thị cho người dùng.
                title: "Chưa cấu hình kết nối SQL Server.",
                // Chỉ ra hai tên biến môi trường có thể cung cấp chuỗi kết nối; dấu __ biểu diễn cấp con trong cấu hình .NET.
                detail: "Thiết lập HRM_CONNECTION_STRING hoặc ConnectionStrings__HumanResourceManagement trên máy chạy API.");
        // Đóng khối: Chỉ kiểm tra chuỗi kết nối có được cấu hình hay không; đây chưa phải thao tác thử đăng nhập SQL Server.
        }

        // Chuyển CancellationToken xuống BUS/DAO để có thể hủy việc đọc, rồi trả HTTP 200 và danh sách nhân viên.
        return Ok(await _employeeService.GetAllAsync(cancellationToken));
    // Đóng khối: Nhận tín hiệu hủy gắn với yêu cầu HTTP; action trả kết quả có kiểu danh sách nhân viên.
    }
// Đóng khối: Định nghĩa controller đọc nhân viên, dùng các kết quả HTTP sẵn có của MVC.
}
