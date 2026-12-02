// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Nhập namespace BUS, nơi chứa service nghiệp vụ; controller gọi service thay vì tự viết SQL hoặc tính lương.
using BUS;
// Nhập các thành phần MVC như ControllerBase, ApiController, Route, IActionResult và ProblemDetails.
using Microsoft.AspNetCore.Mvc;
// Nhập DatabaseSettings để controller kiểm tra sự hiện diện của chuỗi kết nối đã cấu hình.
using Web.Configuration;
// Nhập PayrollRequest, mẫu dữ liệu JSON mà trình duyệt gửi khi tính, thêm hoặc sửa bảng lương.
using Web.Models;

// Gom kiểu vào Web.Controllers bằng namespace dạng file; toàn bộ khai báo phía dưới thuộc namespace này.
namespace Web.Controllers;

// Bật quy ước API của ASP.NET Core, gồm suy luận dữ liệu body và tự trả HTTP 400 khi model không hợp lệ.
[ApiController]
// Đặt tiền tố /api/payroll cho toàn bộ action của controller; mỗi HTTP verb hoặc route con xác định chức năng cụ thể.
[Route("api/payroll")]
// Định nghĩa controller không cho kế thừa thêm; ControllerBase cung cấp Ok, Problem, NoContent và các kết quả HTTP.
public sealed class PayrollController : ControllerBase
// Mở khối lệnh cho phần vừa khai báo: Định nghĩa controller không cho kế thừa thêm; ControllerBase cung cấp Ok, Problem, NoContent và các kết quả HTTP.
{
    // Giữ tham chiếu service bảng lương được DI cấp; readonly ngăn gán lại tham chiếu sau khi khởi tạo controller.
    private readonly PayrollService _payroll_service;
    // Giữ cấu hình kết nối dùng để trả lỗi 503 khi máy chạy API chưa được thiết lập chuỗi kết nối.
    private readonly DatabaseSettings _database;

    // Constructor nhận các phụ thuộc từ DI; không tạo service hoặc chuỗi kết nối thủ công cho từng action.
    public PayrollController(PayrollService payroll_service, DatabaseSettings database)
    // Mở khối lệnh cho phần vừa khai báo: Constructor nhận các phụ thuộc từ DI; không tạo service hoặc chuỗi kết nối thủ công cho từng action.
    {
        // Gán service được DI truyền vào để các action dùng chung trong vòng đời controller của yêu cầu hiện tại.
        _payroll_service = payroll_service;
        // Lưu DatabaseSettings được DI truyền vào để kiểm tra cấu hình trước khi gọi nghiệp vụ.
        _database = database;
    // Đóng khối: Constructor nhận các phụ thuộc từ DI; không tạo service hoặc chuỗi kết nối thủ công cho từng action.
    }
    // Ánh xạ phương thức GET tới route gốc của controller; dùng cho thao tác đọc dữ liệu.
    [HttpGet]
    // Khai báo action đọc danh sách bảng lương bất đồng bộ; Task chứa kết quả HTTP chứ không phải dữ liệu đã đọc ngay lập tức.
    public Task<IActionResult> GetAll()
    // Mở khối lệnh cho phần vừa khai báo: Khai báo action đọc danh sách bảng lương bất đồng bộ; Task chứa kết quả HTTP chứ không phải dữ liệu đã đọc ngay lập tức.
    {
        // Đưa việc đọc danh sách qua hàm xử lý lỗi chung; await lấy dữ liệu từ BUS rồi Ok đóng gói HTTP 200 và JSON.
        return ExecuteAsync(async () => Ok(await _payroll_service.LayDanhSachAsync()));
    // Đóng khối: Khai báo action đọc danh sách bảng lương bất đồng bộ; Task chứa kết quả HTTP chứ không phải dữ liệu đã đọc ngay lập tức.
    }

    // Ánh xạ GET /api/payroll/monthly-attendance để cung cấp danh sách chấm công tháng cho ô chọn trên form.
    [HttpGet("monthly-attendance")]
    // Khai báo action lấy các kỳ chấm công tháng; action này phục vụ lựa chọn kỳ khi lập bảng lương.
    public Task<IActionResult> GetMonthlyAttendance()
    // Mở khối lệnh cho phần vừa khai báo: Khai báo action lấy các kỳ chấm công tháng; action này phục vụ lựa chọn kỳ khi lập bảng lương.
    {
        // Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        return ExecuteAsync(async () =>
            // Chờ BUS lấy chấm công tháng rồi trả HTTP 200; JavaScript dùng danh sách này để tạo các option của select.
            Ok(await _payroll_service.LayChamCongThangAsync()));
    // Đóng khối: Khai báo action lấy các kỳ chấm công tháng; action này phục vụ lựa chọn kỳ khi lập bảng lương.
    }

    // Ánh xạ POST /api/payroll/preview: nhận dữ liệu đầu vào để xem trước tiền lương.
    [HttpPost("preview")]
    // Nhận JSON dưới dạng PayrollRequest đã qua kiểm tra model; chuyển cho BUS tính, không lưu bản ghi trong action này.
    public Task<IActionResult> Preview(PayrollRequest request)
    // Mở khối lệnh cho phần vừa khai báo: Nhận JSON dưới dạng PayrollRequest đã qua kiểm tra model; chuyển cho BUS tính, không lưu bản ghi trong action này.
    {
        // Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        return ExecuteAsync(async () =>
            // Gọi nghiệp vụ tính lương với mã chấm công tháng đã chọn; tiền và công được lấy, kiểm tra trong BUS/DAO.
            Ok(await _payroll_service.TinhLuongAsync(request.MonthlyAttendanceId,
                // Truyền phụ cấp chức vụ, tiền phạt và trạng thái vào phép tính; trả kết quả xem trước dưới dạng HTTP 200.
                request.PositionAllowance, request.Penalty, request.Status)));
    // Đóng khối: Nhận JSON dưới dạng PayrollRequest đã qua kiểm tra model; chuyển cho BUS tính, không lưu bản ghi trong action này.
    }

    // Ánh xạ POST /api/payroll để tạo một bảng lương mới.
    [HttpPost]
    // Nhận dữ liệu tạo bảng lương; mã bảng lương không nằm trong request vì database tự sinh khi thêm.
    public Task<IActionResult> Create(PayrollRequest request)
    // Mở khối lệnh cho phần vừa khai báo: Nhận dữ liệu tạo bảng lương; mã bảng lương không nằm trong request vì database tự sinh khi thêm.
    {
        // Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        return ExecuteAsync(async () =>
        // Mở khối lệnh cho phần vừa khai báo: Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        {
            // Gửi mã rỗng để BUS hiểu là thêm mới; chờ DAO INSERT và trả lại mã BL... thực tế do SQL Server sinh.
            string saved_id = await _payroll_service.LuuAsync(string.Empty, request.MonthlyAttendanceId,
                // Hoàn tất đối số lưu gồm phụ cấp chức vụ, tiền phạt và trạng thái; BUS tính lại tiền trước khi ghi.
                request.PositionAllowance, request.Penalty, request.Status);
            // Trả HTTP 201 và JSON chứa id vừa tạo; action này không tạo thêm header Location.
            return StatusCode(StatusCodes.Status201Created, new { id = saved_id });
        // Kết thúc hàm bất đồng bộ truyền cho ExecuteAsync và trả Task kết quả của bộ xử lý chung.
        });
    // Đóng khối: Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
    }

    // Ánh xạ PUT /api/payroll/{id}; id trên URL xác định bản ghi sẽ được cập nhật.
    [HttpPut("{id}")]
    // Nhận mã bảng lương từ route và các giá trị mới từ JSON body để sửa đúng bản ghi đó.
    public Task<IActionResult> Update(string id, PayrollRequest request)
    // Mở khối lệnh cho phần vừa khai báo: Nhận mã bảng lương từ route và các giá trị mới từ JSON body để sửa đúng bản ghi đó.
    {
        // Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        return ExecuteAsync(async () =>
        // Mở khối lệnh cho phần vừa khai báo: Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        {
            // Giữ mã hiện có khi gọi SaveAsync để BUS cập nhật bảng lương, thay vì tạo một mã mới.
            string saved_id = await _payroll_service.LuuAsync(id, request.MonthlyAttendanceId,
                // Hoàn tất đối số lưu gồm phụ cấp chức vụ, tiền phạt và trạng thái; BUS tính lại tiền trước khi ghi.
                request.PositionAllowance, request.Penalty, request.Status);
            // Trả HTTP 200 cùng mã bản ghi đã lưu để trình duyệt giữ đúng trạng thái chỉnh sửa.
            return Ok(new { id = saved_id });
        // Kết thúc hàm bất đồng bộ truyền cho ExecuteAsync và trả Task kết quả của bộ xử lý chung.
        });
    // Đóng khối: Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
    }

    // Ánh xạ DELETE /api/payroll/{id}; chỉ mã trong URL được dùng để xác định bảng lương cần xóa.
    [HttpDelete("{id}")]
    // Khai báo action xóa bảng lương; việc xác nhận người dùng được thực hiện ở giao diện trước khi gửi yêu cầu.
    public Task<IActionResult> Delete(string id)
    // Mở khối lệnh cho phần vừa khai báo: Khai báo action xóa bảng lương; việc xác nhận người dùng được thực hiện ở giao diện trước khi gửi yêu cầu.
    {
        // Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        return ExecuteAsync(async () =>
        // Mở khối lệnh cho phần vừa khai báo: Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
        {
            // Chờ BUS kiểm tra mã và DAO xóa bản ghi; lỗi ràng buộc dữ liệu được xử lý theo ngoại lệ nghiệp vụ.
            await _payroll_service.XoaAsync(id);
            // Trả HTTP 204 báo đã xử lý xong và không có JSON body; phía JavaScript phải tránh gọi response.json() cho kết quả này.
            return NoContent();
        // Kết thúc hàm bất đồng bộ truyền cho ExecuteAsync và trả Task kết quả của bộ xử lý chung.
        });
    // Đóng khối: Truyền một hàm bất đồng bộ cho ExecuteAsync để kiểm tra cấu hình và chuyển lỗi nghiệp vụ thành phản hồi HTTP.
    }

    // Hàm bao chung nhận một thao tác API bất đồng bộ, giúp các action dùng cùng cách kiểm tra cấu hình và trả lỗi.
    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    // Mở khối lệnh cho phần vừa khai báo: Hàm bao chung nhận một thao tác API bất đồng bộ, giúp các action dùng cùng cách kiểm tra cấu hình và trả lỗi.
    {
        // Chỉ kiểm tra chuỗi kết nối có được cấu hình hay không; đây chưa phải thao tác thử đăng nhập SQL Server.
        if (!_database.IsConfigured)
            // Tạo phản hồi lỗi HTTP 503 theo cấu trúc Problem Details khi API chưa có cấu hình kết nối.
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                // Đặt thông báo ngắn trong thuộc tính title của JSON lỗi để phía trình duyệt có thể hiển thị cho người dùng.
                title: "Chưa cấu hình kết nối SQL Server.",
                // Bổ sung hướng dẫn cấu hình biến môi trường trên máy chủ API; không yêu cầu máy mở trình duyệt kết nối SQL trực tiếp.
                detail: "Thiết lập HRM_CONNECTION_STRING trên máy chạy API.");

        // Bắt đầu vùng thực hiện thao tác API mà các catch phía dưới sẽ xử lý ngoại lệ nghiệp vụ.
        try
        // Mở khối lệnh cho phần vừa khai báo: Bắt đầu vùng thực hiện thao tác API mà các catch phía dưới sẽ xử lý ngoại lệ nghiệp vụ.
        {
            // Thực thi thao tác được truyền vào, chờ hoàn thành và trả nguyên kết quả HTTP do action tạo.
            return await action();
        // Đóng khối: Bắt đầu vùng thực hiện thao tác API mà các catch phía dưới sẽ xử lý ngoại lệ nghiệp vụ.
        }
        // Bắt lỗi dữ liệu đầu vào do BUS ném ra, ví dụ thiếu kỳ công hoặc số tiền không hợp lệ.
        catch (ArgumentException exception)
        // Mở khối lệnh cho phần vừa khai báo: Bắt lỗi dữ liệu đầu vào do BUS ném ra, ví dụ thiếu kỳ công hoặc số tiền không hợp lệ.
        {
            // Trả HTTP 400 cùng thông báo nghiệp vụ để người dùng sửa lại dữ liệu nhập.
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: exception.Message);
        // Đóng khối: Bắt lỗi dữ liệu đầu vào do BUS ném ra, ví dụ thiếu kỳ công hoặc số tiền không hợp lệ.
        }
        // Bắt tình huống nghiệp vụ không thể tiếp tục, ví dụ bản ghi không còn tồn tại hoặc vi phạm quan hệ dữ liệu.
        catch (InvalidOperationException exception)
        // Mở khối lệnh cho phần vừa khai báo: Bắt tình huống nghiệp vụ không thể tiếp tục, ví dụ bản ghi không còn tồn tại hoặc vi phạm quan hệ dữ liệu.
        {
            // Trả HTTP 409 cùng nội dung xung đột nghiệp vụ; những loại lỗi không bắt ở đây sẽ đi tới middleware xử lý lỗi.
            return Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        // Đóng khối: Bắt tình huống nghiệp vụ không thể tiếp tục, ví dụ bản ghi không còn tồn tại hoặc vi phạm quan hệ dữ liệu.
        }
    // Đóng khối: Hàm bao chung nhận một thao tác API bất đồng bộ, giúp các action dùng cùng cách kiểm tra cấu hình và trả lỗi.
    }
// Đóng khối: Khai báo action xóa bảng lương; việc xác nhận người dùng được thực hiện ở giao diện trước khi gửi yêu cầu.
}
