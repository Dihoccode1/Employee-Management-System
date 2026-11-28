namespace DTO.SalaryInformation.AttendanceStatuses;

// Mang dữ liệu trạng thái chấm công giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed class AttendanceStatusDto
{
    public int Id { get; init; }
    public string AttendanceStatus { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
