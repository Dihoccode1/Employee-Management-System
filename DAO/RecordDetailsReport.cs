namespace DAO;

// Bản chụp nội dung đang xem để xuất; không phải bảng dữ liệu hoặc khóa mới trong SQL.
public sealed class RecordDetailsReport
{
    public string RecordId { get; init; } = "";
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public List<RecordDetailsSection> Sections { get; } = [];
}

public sealed class RecordDetailsSection
{
    public string Title { get; init; } = "";
    public List<RecordDetailsField> Fields { get; } = [];
}

public sealed record RecordDetailsField(string Label, string Value);
