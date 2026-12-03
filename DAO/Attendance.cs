namespace DAO;

public sealed class Attendance
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeId")]
    public string EmployeeId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("attendanceStatusId")]
    public string AttendanceStatusId { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("workDate")]
    public DateTime WorkDate { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("checkIn")]
    public TimeSpan CheckIn { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("checkOut")]
    public TimeSpan CheckOut { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("attendanceStatus")]
    public string AttendanceStatus { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("employeeName")]

    // Hai giá trị từ bảng DanhSachNhanVien dùng để hiển thị và tìm kiếm.
    public string EmployeeName { get; init; } = string.Empty;
}
