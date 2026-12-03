namespace DAO;

public sealed class TrangThaiChamCong
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("attendanceStatus")]
    public string ChamCongTrangThai { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; init; } = string.Empty;
}
