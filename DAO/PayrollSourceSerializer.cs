using System.Text.Json;
using System.Text.Json.Nodes;

namespace DAO;

// Chỉ đổi tên khóa khi đọc JSON cũ; giữ nguyên giá trị và không ghi lại dữ liệu trong SQL.
public static class PayrollSourceSerializer
{
    private static readonly JsonSerializerOptions _options = new() { PropertyNameCaseInsensitive = true };
    private static readonly IReadOnlyDictionary<string, string> _legacy_names = new Dictionary<string, string>
    {
        ["HoSo"] = "EmployeeProfile", ["CongThang"] = "MonthlyAttendance", ["PhuCap"] = "Allowance",
        ["KhenThuong"] = "Rewards", ["QuyDinhPhat"] = "PenaltyRule",
        ["MaNhanVien"] = "EmployeeId", ["TenNhanVien"] = "EmployeeName", ["NgayVaoLam"] = "HireDate",
        ["MaChucVu"] = "PositionId", ["TenChucVu"] = "PositionName", ["LuongCoBan"] = "BaseSalary",
        ["PhuCapChucVuQuyDinh"] = "StandardPositionAllowance",
        ["Ma"] = "Id", ["Ten"] = "Name", ["MoTa"] = "Description",
        ["SoTienPhat"] = "PenaltyAmount", ["NgayHieuLuc"] = "EffectiveDate"
    };

    public static PayrollSourceDetails? Deserialize(string json)
    {
        var document = JsonNode.Parse(json);
        NormalizeNames(document);
        return document?.Deserialize<PayrollSourceDetails>(_options);
    }

    public static string Serialize(PayrollSourceDetails source) => JsonSerializer.Serialize(source, _options);

    private static void NormalizeNames(JsonNode? node)
    {
        if (node is JsonArray array)
        {
            foreach (var child in array) NormalizeNames(child);
            return;
        }
        if (node is not JsonObject obj) return;
        foreach (var property in obj.ToArray())
        {
            NormalizeNames(property.Value);
            if (!_legacy_names.TryGetValue(property.Key, out string? name)) continue;
            // Nếu JSON có cả hai định dạng, khóa tiếng Anh mới được ưu tiên.
            obj.Remove(property.Key);
            if (!obj.ContainsKey(name)) obj[name] = property.Value;
        }
    }
}
