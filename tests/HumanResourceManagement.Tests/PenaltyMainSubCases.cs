using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class PenaltyMainSubCases
{
    public static Task RunAsync()
    {
        var service = new PenaltyInfoBUS(null!, null!);
        var records = new List<PenaltyInfo>
        {
            new() { Id = "BL001", EmployeeId = "NV001", EmployeeName = "Nguyễn An", Month = 10, Year = 2026, PenaltyAmount = 100_000 },
            new() { Id = "BL002", EmployeeId = "NV001", EmployeeName = "Nguyễn An", Month = 11, Year = 2026, PenaltyAmount = 250_000 },
            new() { Id = "BL003", EmployeeId = "NV001", EmployeeName = "Nguyễn An", Month = 12, Year = 2026 },
            new() { Id = "BL004", EmployeeId = "NV002", EmployeeName = "Nguyễn An", Month = 11, Year = 2026, PenaltyAmount = 75_000 },
            new() { Id = "BL005", EmployeeId = "NV0010", EmployeeName = "Trần Hà", Month = 11, Year = 2026, PenaltyAmount = 300_000 },
            new() { Id = "BL006", EmployeeId = "NV003", EmployeeName = "Lê Anh", Month = 11, Year = 2026 }
        };
        var summary = service.SummarizeEmployees(records);
        Program.Assert(summary.Count == 4, "Main nhóm theo mã nhân viên, không gộp hai người trùng tên.");
        var employee = summary.Single(item => item.EmployeeId == "NV001");
        Program.Assert(employee.PenaltyPeriodCount == 2 && employee.TotalPenalty == 350_000,
            "Tổng phạt và số kỳ của Main chỉ tính đúng nhân viên, bỏ kỳ không phạt.");
        Program.Assert(summary.Single(item => item.EmployeeId == "NV003").PenaltyPeriodCount == 0,
            "Nhân viên chưa có phạt vẫn xuất hiện để chọn và thêm phạt.");
        var penalties = service.GetEmployeePenalties(records, "nv001");
        Program.Assert(penalties.Select(item => item.Id).SequenceEqual(new[] { "BL002", "BL001" }),
            "Sub lấy đúng mã, sắp xếp kỳ mới nhất trước và không lẫn NV0010/người trùng tên.");
        Program.Assert(service.GetAvailablePayroll(records, "NV001").Single().Id == "BL003",
            "Thêm phạt chỉ cho chọn kỳ chưa có phạt của nhân viên ở Main.");
        Program.Assert(service.GetEmployeePenalties(records, "NV003").Count == 0,
            "Sub rỗng khi nhân viên chưa bị phạt, không hiện phạt của người khác.");
        Program.Assert(service.GetEmployeePenalties(records, "").Count == 0 && service.GetAvailablePayroll(records, "").Count == 0,
            "Không chọn Main thì không được dùng toàn bộ kỳ lương.");
        Program.Assert(service.SummarizeEmployees([]).Count == 0 && records.Count == 6,
            "Nguồn rỗng hợp lệ và thao tác xem không thay đổi dữ liệu.");
        return Task.CompletedTask;
    }
}
