namespace DAO;

// Chỉ nạp các nguồn cần cho loại báo cáo được chọn.
public sealed class StatisticsSourceData
{
    [System.Text.Json.Serialization.JsonPropertyName("payroll")]
    public IReadOnlyList<Payroll> Payroll { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("employees")]
    public IReadOnlyList<Employee> Employees { get; init; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("attendance")]
    public IReadOnlyList<MonthlyAttendance> Attendance { get; init; } = [];
}
