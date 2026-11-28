using System;

namespace DTO.HumanResources.Employees;

// Lưu hồ sơ nhân viên để EmployeeDao.cs, EmployeeService.cs và các màn hình
// nhân viên trao đổi cùng một bộ dữ liệu. EmployeeExcelService.cs cũng dùng lớp này khi đọc và ghi Excel.
public sealed class EmployeeDto
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; } = new DateTime(2000, 1, 1);
    public string Gender { get; set; } = "Nam";
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int? DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int? PositionId { get; set; }
    public string PositionCode { get; set; } = string.Empty;
    public string PositionName { get; set; } = string.Empty;
    public DateTime HireDate { get; set; } = DateTime.Today;
    public string Status { get; set; } = "Đang làm việc";
    public bool IsActive { get; set; } = true;
    public decimal CurrentBaseSalary { get; set; }
    public string? Degree { get; set; }

    // TƯ DUY: Dùng họ, tên và họ tên đầy đủ của hồ sơ để đồng bộ cả ba trường.
    // Hàm cập nhật trực tiếp hồ sơ, không nhận tham số và không trả về giá trị.
    public void SynchronizeNameFields()
    {
        // Bước 1: Chuẩn hóa cả ba trường trước khi xác định người dùng đã nhập phần nào.
        LastName = TrimNamePart(LastName);
        FirstName = TrimNamePart(FirstName);
        FullName = TrimNamePart(FullName);

        // Bước 2: Ưu tiên họ hoặc tên đã nhập để tạo họ tên đầy đủ.
        if (LastName.Length > 0 || FirstName.Length > 0)
        {
            FullName = CombineNameParts(LastName, FirstName);
            return;
        }

        // Bước 3: Nếu chỉ có họ tên đầy đủ, dùng trường này để điền họ và tên.
        if (FullName.Length > 0)
        {
            SplitFullName();
        }
    }

    // TƯ DUY: Nhận một phần của họ tên và trả về chuỗi đã bỏ khoảng trắng ở hai đầu.
    private static string TrimNamePart(string? namePart)
    {
        // Bước 1: Dùng chuỗi rỗng nếu đầu vào không có giá trị.
        if (namePart == null)
        {
            return string.Empty;
        }

        // Bước 2: Bỏ khoảng trắng ở hai đầu để giữ nguyên nội dung bên trong.
        return namePart.Trim();
    }

    // TƯ DUY: Nhận họ và tên đã chuẩn hóa, trả về họ tên đầy đủ.
    private static string CombineNameParts(string lastName, string firstName)
    {
        // Bước 1: Nếu thiếu họ, trả về tên để tránh thêm khoảng trắng thừa.
        if (lastName.Length == 0)
        {
            return firstName;
        }

        // Bước 2: Nếu thiếu tên, trả về phần họ đã nhập.
        if (firstName.Length == 0)
        {
            return lastName;
        }

        // Bước 3: Khi có đủ hai phần, nối chúng bằng một dấu cách.
        return lastName + " " + firstName;
    }

    // TƯ DUY: Dùng họ tên đầy đủ đã chuẩn hóa trong hồ sơ để điền họ và tên.
    // Hàm cập nhật hai trường này trực tiếp, không nhận tham số và không trả về giá trị.
    private void SplitFullName()
    {
        // Bước 1: Tìm dấu cách cuối cùng vì phần họ có thể gồm nhiều từ.
        int lastSpaceIndex = FullName.LastIndexOf(' ');

        // Bước 2: Nếu không có dấu cách phân tách, dùng toàn bộ chuỗi làm tên.
        if (lastSpaceIndex <= 0)
        {
            LastName = string.Empty;
            FirstName = FullName;
            return;
        }

        // Bước 3: Tách ở dấu cách cuối và bỏ khoảng trắng thừa ở hai đầu mỗi phần.
        LastName = FullName.Substring(0, lastSpaceIndex).Trim();
        FirstName = FullName.Substring(lastSpaceIndex + 1).Trim();
    }
}
