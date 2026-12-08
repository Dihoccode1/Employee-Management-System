using System.Text.Json;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace HumanResourceManagement.Tests;

internal static class EmployeeMembershipCases
{
    public static async Task ValidateAsync()
    {
        var service = new EmployeeBUS(null!);
        await Program.Reject<ArgumentException>(() => service.AssignDepartmentAsync("", "PB001"));
        await Program.Reject<ArgumentException>(() => service.AssignDepartmentAsync("NV001", " "));
        await Program.Reject<ArgumentException>(() => service.AssignPositionAsync(" ", "CV001"));
        await Program.Reject<ArgumentException>(() => service.AssignPositionAsync("NV001", ""));
    }

    // Chỉ chạy trong database GUID do SqlIntegration tạo và tự xóa.
    public static async Task RunSqlAsync(string connection_string)
    {
        var service = ServiceFactory.CreateEmployeeService(connection_string);
        var original = (await service.GetAllAsync()).First();
        var department = (await ServiceFactory.CreateDepartmentService(connection_string).GetAllAsync())
            .First(item => item.Id != original.DepartmentId);
        var position = (await ServiceFactory.CreatePositionService(connection_string).GetAllAsync())
            .First(item => item.Id != original.PositionId);
        string expected_department = original.DepartmentId!;
        string expected_position = original.PositionId!;
        string original_snapshot = JsonSerializer.Serialize(original);
        long employees_before = await CountAsync(connection_string, "dbo.NhanVien");
        long contracts_before = await CountAsync(connection_string, "dbo.HopDong");
        try
        {
            await service.AssignDepartmentAsync(" " + original.Id + " ", " " + department.Id + " ");
            var after_department = (await service.GetAllAsync()).Single(item => item.Id == original.Id);
            original.DepartmentId = department.Id;
            original.DepartmentName = department.Name;
            Program.Assert(JsonSerializer.Serialize(after_department) == JsonSerializer.Serialize(original),
                "Gán phòng ban chỉ đổi phòng ban, giữ mã, chức vụ và toàn bộ thông tin khác.");

            await service.AssignPositionAsync(original.Id, position.Id);
            var after_position = (await service.GetAllAsync()).Single(item => item.Id == original.Id);
            original.PositionId = position.Id;
            original.PositionName = position.Name;
            Program.Assert(JsonSerializer.Serialize(after_position) == JsonSerializer.Serialize(original),
                "Gán chức vụ chỉ đổi chức vụ, giữ phòng ban và hồ sơ hiện có.");

            await service.AssignDepartmentAsync(original.Id, department.Id);
            await service.AssignPositionAsync(original.Id, position.Id);
            string missing = Guid.NewGuid().ToString("N")[..18];
            await Program.Reject<InvalidOperationException>(() => service.AssignDepartmentAsync("NV" + missing, department.Id));
            await Program.Reject<InvalidOperationException>(() => service.AssignPositionAsync("NV" + missing, position.Id));
            await Program.Reject<InvalidOperationException>(() => service.AssignDepartmentAsync(original.Id, "PB" + missing));
            await Program.Reject<InvalidOperationException>(() => service.AssignPositionAsync(original.Id, "CV" + missing));
            Program.Assert(await CountAsync(connection_string, "dbo.NhanVien") == employees_before
                && await CountAsync(connection_string, "dbo.HopDong") == contracts_before,
                "Gán nhân viên có sẵn không tạo nhân viên, không sinh mã mới hoặc hợp đồng mới.");
            Program.Assert(JsonSerializer.Serialize((await service.GetAllAsync()).Single(item => item.Id == original.Id))
                == JsonSerializer.Serialize(original), "Lỗi khóa ngoại không làm thay đổi liên kết đã lưu.");
        }
        finally
        {
            await service.AssignDepartmentAsync(original.Id, expected_department);
            await service.AssignPositionAsync(original.Id, expected_position);
        }
        Program.Assert(JsonSerializer.Serialize((await service.GetAllAsync()).Single(item => item.Id == original.Id)) == original_snapshot,
            "Khôi phục hồ sơ thử nghiệm sau khi kiểm tra.");
    }

    private static async Task<long> CountAsync(string connection_string, string table)
    {
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        using var command = new SqlCommand("SELECT COUNT_BIG(*) FROM " + table, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
