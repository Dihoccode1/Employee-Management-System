namespace DAO;

/// <summary>Một điều kiện lọc nâng cao cho Dự án (hỗ trợ AND, OR, NOT và toán tử ngày/số).</summary>
// Mang một điều kiện lọc từ ManHinhDuAn.cs vào DuAnBUS.cs.
public sealed class DieuKienTimDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("logicalOperator")]
    public string ToanTuLogic { get; set; } = "AND";
    [System.Text.Json.Serialization.JsonPropertyName("fieldName")]
    public string TenTruong { get; set; } = "Ten";
    [System.Text.Json.Serialization.JsonPropertyName("comparisonOperator")]
    public string ToanTuSoSanh { get; set; } = "LIKE";
    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public string GiaTri { get; set; } = string.Empty;
}
