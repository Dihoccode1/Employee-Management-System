namespace DAO;

/// <summary>Thông tin chức vụ theo ERD (bao gồm mô tả và mức phụ cấp chức vụ).</summary>
public sealed class ChucVu
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Ten { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string MoTa { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("allowanceAmount")]
    public decimal SoTienPhuCap { get; set; }
}
