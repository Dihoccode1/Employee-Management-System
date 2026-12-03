// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Gom kiểu vào Web.CauHinh bằng namespace dạng tep; toàn bộ khai báo phía dưới thuộc namespace này.
namespace Web.Configuration;

// Record lưu chuỗi kết nối có thể null; sealed giữ kiểu cấu hình này không bị kế thừa.
public sealed record DatabaseSettings(string? ConnectionString)
// Mở khối lệnh cho phần vừa khai báo: Record lưu chuỗi kết nối có thể null; sealed giữ kiểu cấu hình này không bị kế thừa.
{
    // Thuộc tính tính toán trả true khi chuỗi kết nối có nội dung; không xác minh server, quyền truy cập hay tên cơ sở dữ liệu.
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
    // Đóng khối: Record lưu chuỗi kết nối có thể null; sealed giữ kiểu cấu hình này không bị kế thừa.
}
