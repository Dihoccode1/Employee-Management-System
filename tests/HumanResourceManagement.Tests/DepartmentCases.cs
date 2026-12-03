using System.Collections;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class DepartmentCases
{
    public static async Task RunAsync()
    {
        var service = new DepartmentBUS(new DepartmentDAO(new MyConnection("")));
        var source = new ArrayList
        {
            new Department { Id = "PB001", Name = "Nhân sự", Description = "Quản lý hồ sơ" },
            new Department { Id = "PB002", Name = "Công nghệ thông tin", Description = "Phát triển phần mềm" },
            new Department { Id = "PB003", Name = "Nhân sự chi nhánh", Description = "Chi nhánh" },
            "ignore"
        };
        string[] Ids(DepartmentSearchFilter filter) => service.SearchFiltered(source, filter).Cast<Department>().Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).SequenceEqual(new[] { "PB001", "PB002", "PB003" }), "Blank department filters preserve all records and order.");
        Program.Assert(Ids(new() { Name = " NHÂN SỰ ", Description = "hồ sơ" }).SequenceEqual(new[] { "PB001" }), "AND, trimming and case-insensitive matching.");
        var either = new DepartmentSearchFilter { Id = "PB002", Description = "hồ sơ", MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "PB001", "PB002" }), "OR across code/name/description fields.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "PB003" }), "NOT excludes the combined matched set.");
        Program.Assert(Ids(new() { Name = "Không tồn tại" }).Length == 0, "No matching departments returns an empty result.");
        await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), new() { ExcludeMatches = true })));
        Program.Assert(source.Count == 4 && ((Department)source[0]!).Name == "Nhân sự", "Department search must not mutate source records.");
    }
}
