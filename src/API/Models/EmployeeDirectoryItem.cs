namespace API.Models;

// Chỉ chứa các trường cần thiết cho danh bạ nhân viên nội bộ.
public sealed record EmployeeDirectoryItem(
    string EmployeeCode,
    string FullName,
    string DepartmentName,
    string PositionName,
    DateTime HireDate,
    string Status,
    bool IsActive);
