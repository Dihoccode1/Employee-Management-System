namespace API.Configuration;

// Giữ chuỗi kết nối dùng bởi ServiceCollectionExtensions.cs và các controller để kiểm tra cấu hình.
public sealed record DatabaseSettings(string? ConnectionString)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}
