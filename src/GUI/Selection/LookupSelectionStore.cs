using DTO.HumanResources.Departments;
using DTO.HumanResources.Employees;
using DTO.HumanResources.Positions;

namespace GUI.Selection;

/// <summary>
/// Lưu trữ kết quả lựa chọn từ các form tra cứu thông qua biến static (lấy một lần rồi xóa để tránh dùng lại dữ liệu cũ).
/// </summary>
// Chuyển lựa chọn từ các form tra cứu sang màn hình đã yêu cầu.
public static class LookupSelectionStore
{
    private static EmployeeDto? _selected_employee;
    private static DepartmentDto? _selected_department;
    private static PositionDto? _selected_position;

    // TƯ DUY: Nhận mục đã chọn và lưu lại để màn hình gọi lấy kết quả.
    public static void SetEmployee(EmployeeDto? employee)
    {
        // Bước 1: Ghi lựa chọn của lần tra cứu hiện tại.
        _selected_employee = employee;
    }

    // TƯ DUY: Trả về mục đã chọn để màn hình gọi tiếp tục xử lý.
    public static EmployeeDto? TakeEmployee()
    {
        // Bước 1: Lấy lựa chọn đã lưu rồi xóa nó để lần tra cứu sau bắt đầu sạch.
        EmployeeDto? item = _selected_employee;
        _selected_employee = null;
        return item;
    }

    // TƯ DUY: Nhận mục đã chọn và lưu lại để màn hình gọi lấy kết quả.
    public static void SetDepartment(DepartmentDto? department)
    {
        // Bước 1: Ghi lựa chọn của lần tra cứu hiện tại.
        _selected_department = department;
    }

    // TƯ DUY: Trả về mục đã chọn để màn hình gọi tiếp tục xử lý.
    public static DepartmentDto? TakeDepartment()
    {
        // Bước 1: Lấy lựa chọn đã lưu rồi xóa nó để lần tra cứu sau bắt đầu sạch.
        DepartmentDto? item = _selected_department;
        _selected_department = null;
        return item;
    }

    // TƯ DUY: Nhận mục đã chọn và lưu lại để màn hình gọi lấy kết quả.
    public static void SetPosition(PositionDto? position)
    {
        // Bước 1: Ghi lựa chọn của lần tra cứu hiện tại.
        _selected_position = position;
    }

    // TƯ DUY: Trả về mục đã chọn để màn hình gọi tiếp tục xử lý.
    public static PositionDto? TakePosition()
    {
        // Bước 1: Lấy lựa chọn đã lưu rồi xóa nó để lần tra cứu sau bắt đầu sạch.
        PositionDto? item = _selected_position;
        _selected_position = null;
        return item;
    }
}
