namespace DAO;

public sealed record QuyDinhPhuCapThamNien
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("minimumWorkDays")]
    public decimal NgayCongToiThieu { get; init; }
    [System.Text.Json.Serialization.JsonPropertyName("eligibilityConditions")]
    public string DieuKienHuong { get; init; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceAmount")]
    public decimal SoTienPhuCap { get; init; }
}
