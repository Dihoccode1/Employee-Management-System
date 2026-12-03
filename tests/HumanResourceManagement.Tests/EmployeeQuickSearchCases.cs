using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class EmployeeQuickSearchCases
{
    public static Task RunAsync()
    {
        var records = new List<PenaltyInfo>
        {
            new() { Id = "BL001", EmployeeId = "NV001", EmployeeName = "Nguyễn Văn An", Reason = "Nghỉ không phép", Month = 10 },
            new() { Id = "BL002", EmployeeId = "NV001", EmployeeName = "Nguyễn Văn An", Month = 11 },
            new() { Id = "BL003", EmployeeId = "NV002", EmployeeName = "Nguyễn Văn An" },
            new() { Id = "BL004", EmployeeId = "NV0010", EmployeeName = "Lê Thị Hà" }
        };
        var employees = EmployeeQuickSearchBUS.GetEmployees(records);
        Program.Assert(employees.Count == 3, "Nhiều kỳ lương của một nhân viên chỉ có một gợi ý.");
        Program.Assert(EmployeeQuickSearchBUS.Suggest(employees, "nguyen van").Count == 2,
            "Gõ tên không dấu vẫn gợi ý các nhân viên trùng tên kèm mã riêng.");
        Program.Assert(EmployeeQuickSearchBUS.Search(records, "nguyen van").Count == 3, "Lọc bảng cùng cách khớp với gợi ý.");
        Program.Assert(EmployeeQuickSearchBUS.Search(records, "NV001 - Nguyễn Văn An", "NV001").Count == 2,
            "Chọn gợi ý lấy đủ các kỳ của đúng mã; không lấy người trùng tên hoặc NV0010.");
        Program.Assert(EmployeeQuickSearchBUS.Search(records, "Nghỉ không phép").Count == 0,
            "Tìm nhanh nhân viên không khớp nhầm lý do phạt.");
        Program.Assert(EmployeeQuickSearchBUS.Search(records, "BL001").Count == 0,
            "Mã bảng lương không được coi là mã nhân viên.");
        Program.Assert(EmployeeQuickSearchBUS.Search(records, "  ").Count == records.Count,
            "Xóa nội dung tìm nhanh trả lại bảng chưa lọc theo nhân viên.");
        var prefixed = new[] { new Payroll { EmployeeId = "NV003", EmployeeName = "NV003 - Trần Anh" } };
        Program.Assert(EmployeeQuickSearchBUS.GetEmployees(prefixed).Single().Name == "NV003 - Trần Anh",
            "Dữ liệu tên đã kèm mã không bị ghép mã hai lần.");
        Program.Assert(EmployeeQuickSearchBUS.Suggest(employees, "không tồn tại").Count == 0, "Không gợi ý nhân viên không khớp.");
        Program.Assert(EmployeeQuickSearchBUS.GetEmployees(Array.Empty<PenaltyInfo>()).Count == 0, "Nguồn rỗng vẫn hợp lệ.");
        return Task.CompletedTask;
    }
}
