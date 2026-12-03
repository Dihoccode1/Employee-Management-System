namespace DAO;

public sealed record QuyDinhThuong
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("minimumWorkDays")]
    public decimal NgayCongToiThieu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("rewardConditions")]
    public string DieuKienThuong { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("rewardAmount")]
    public decimal SoTienThuong { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("effectiveDate")]
    public DateTime NgayHieuLuc { get; init; }
}
