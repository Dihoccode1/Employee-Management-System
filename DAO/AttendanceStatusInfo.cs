namespace DAO;

public sealed class AttendanceStatusInfo
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("attendanceStatus")]
    public string AttendanceStatus { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;
}
