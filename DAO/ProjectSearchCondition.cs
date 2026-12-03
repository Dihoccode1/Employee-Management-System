namespace DAO;

/// <summary>Một điều kiện lọc nâng cao cho Dự án (hỗ trợ AND, OR, NOT và toán tử ngày/số).</summary>
// Mang một điều kiện lọc từ ManHinhDuAn.cs vào DuAnBUS.cs.
public sealed class ProjectSearchCondition
{
    [System.Text.Json.Serialization.JsonPropertyName("logicalOperator")]
    public string LogicalOperator { get; set; } = "AND";
    [System.Text.Json.Serialization.JsonPropertyName("fieldName")]
    public string FieldName { get; set; } = "Name";
    [System.Text.Json.Serialization.JsonPropertyName("comparisonOperator")]
    public string ComparisonOperator { get; set; } = "LIKE";
    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}
