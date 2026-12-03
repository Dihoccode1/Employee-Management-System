// GHI CHÚ HỌC CODE: mỗi dòng bên dưới được giải thích ngay phía trên; luồng chạy giữ nguyên.

// Nhập các attribute kiểm tra đầu vào như Required, StringLength và RegularExpression.
using System.ComponentModel.DataAnnotations;

// Gom kiểu vào Web.MoHinh bằng namespace dạng tep; toàn bộ khai báo phía dưới thuộc namespace này.
namespace Web.Models;

// Mẫu dữ liệu đầu vào của API bảng lương; ban_ghi/init giúp thể hiện dữ liệu yêu cầu sau khi model binding.
public sealed record PayrollRequest
// Mở khối lệnh cho phần vừa khai báo: Mẫu dữ liệu đầu vào của API bảng lương; ban_ghi/init giúp thể hiện dữ liệu yêu cầu sau khi model binding.
{
    // Yêu cầu mã chấm công tháng có nội dung, tối đa 25 ký tự, bắt đầu bằng CCT và theo sau là chữ số; sự tồn tại của mã do BUS kiểm tra.
    [Required, StringLength(25), RegularExpression(@"^CCT[0-9]+$")]
    [System.Text.Json.Serialization.JsonPropertyName("monthlyAttendanceId")]
    // Nhận khóa chấm công tháng từ JSON monthlyAttendanceId; giá trị mặc định rỗng sẽ không vượt qua Required.
    public string MonthlyAttendanceId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("positionAllowance")]

    // Nhận phụ cấp chức vụ bằng decimal của C#; giới hạn và số chữ số thập phân được kiểm tra ở BUS.
    public decimal PositionAllowance { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("penalty")]
    // Nhận tiền phạt bằng decimal; không nhận lương thực nhận từ trình duyệt vì BUS sẽ tự tính.
    public decimal Penalty { get; init; }
    [StringLength(25), RegularExpression(@"^QDP[0-9]+$")]
    [System.Text.Json.Serialization.JsonPropertyName("penaltyRuleId")]
    public string? PenaltyRuleId { get; init; }
    [StringLength(500)]
    [System.Text.Json.Serialization.JsonPropertyName("penaltyReason")]
    public string PenaltyReason { get; init; } = "";
    [StringLength(500)]
    [System.Text.Json.Serialization.JsonPropertyName("positionAllowanceReason")]
    public string PositionAllowanceReason { get; init; } = "";

    // Bắt buộc trạng thái có nội dung và không vượt 50 ký tự trước khi controller gọi nghiệp vụ.
    [Required, StringLength(50)]
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    // Mặc định trạng thái là Chờ chi trả nếu JSON không truyền thuộc tính trang_thai; chuỗi rỗng vẫn bị Required từ chối.
    public string Status { get; init; } = "Chờ chi trả";
    // Đóng khối: Mẫu dữ liệu đầu vào của API bảng lương; ban_ghi/init giúp thể hiện dữ liệu yêu cầu sau khi model binding.
}
