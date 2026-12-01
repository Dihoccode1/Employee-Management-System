namespace DAO;

public sealed class Attendance
{
    public string Id { get; init; } = string.Empty;
    public string EmployeeId { get; init; } = string.Empty;
    public string AttendanceStatusId { get; init; } = string.Empty;
    public DateTime WorkDate { get; init; }
    public TimeSpan CheckIn { get; init; }
    public TimeSpan CheckOut { get; init; }
    public string AttendanceStatus { get; init; } = string.Empty;

    // Hai giá trị từ bảng Employees dùng để hiển thị và tìm kiếm.
    public string EmployeeName { get; init; } = string.Empty;
}
