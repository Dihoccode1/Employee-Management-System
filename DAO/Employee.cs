using System;

namespace DAO;

/// <summary>Hồ sơ nhân viên dùng một mã Ma duy nhất cho khóa chính và liên kết FK cùng các thuộc tính ERD.</summary>
public sealed class Employee
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("lastName")]
    public string LastName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("firstName")]
    public string FirstName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("fullName")]
    public string FullName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("dateOfBirth")]
    public DateTime DateOfBirth { get; set; } = new DateTime(2000, 1, 1);
    [System.Text.Json.Serialization.JsonPropertyName("gender")]
    public string Gender { get; set; } = "Nam";
    [System.Text.Json.Serialization.JsonPropertyName("phoneNumber")]
    public string PhoneNumber { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("email")]
    public string? Email { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string? DepartmentId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentName")]
    public string DepartmentName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("positionId")]
    public string? PositionId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("positionName")]
    public string PositionName { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("hireDate")]
    public DateTime HireDate { get; set; } = DateTime.Today;
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string Status { get; set; } = "Đang làm việc";
    [System.Text.Json.Serialization.JsonPropertyName("isActive")]
    public bool IsActive { get; set; } = true;
    [System.Text.Json.Serialization.JsonPropertyName("currentBaseSalary")]
    public decimal CurrentBaseSalary { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("degree")]
    public string? Degree { get; set; }

    /// <summary>Đồng bộ qua lại giữa Họ/Tên (theo ERD) và Họ tên đầy đủ (dùng cho Dự án/Chấm công).</summary>
    public void SynchronizeFullName()
    {
        LastName = LastName?.Trim() ?? string.Empty;
        FirstName = FirstName?.Trim() ?? string.Empty;
        FullName = FullName?.Trim() ?? string.Empty;

        // Nếu người dùng nhập Họ + Tên thì tự ghép HoTen tương ứng.
        if (!string.IsNullOrEmpty(LastName) || !string.IsNullOrEmpty(FirstName))
        {
            FullName = string.Join(" ", new[] { LastName, FirstName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
            return;
        }

        // Ngược lại, nếu chỉ truyền HoTen (từ API/chuc_nang khác) thì tách thành Họ và Tên.
        if (!string.IsNullOrEmpty(FullName))
        {
            int last_space = FullName.LastIndexOf(' ');
            if (last_space > 0)
            {
                LastName = FullName[..last_space].Trim();
                FirstName = FullName[(last_space + 1)..].Trim();
            }
            else
            {
                LastName = string.Empty;
                FirstName = FullName;
            }
        }
    }
}
