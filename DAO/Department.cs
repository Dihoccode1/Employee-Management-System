namespace DAO;

/// <summary>Thông tin phòng ban theo ERD (một mã khóa chính duy nhất).</summary>
public sealed class Department
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
