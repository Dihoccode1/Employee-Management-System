using System.Collections;
using BUS;
using DAO;

namespace ProjectManagement.Tests;

internal static class PositionCases
{
    public static async Task RunAsync()
    {
        var service = new PositionService(new PositionDao(new MyConnection("")));
        var source = new ArrayList
        {
            new Position { Id = "CV001", Name = "Nhân viên", Description = "Nhân sự", AllowanceAmount = 500000 },
            new Position { Id = "CV002", Name = "Chuyên viên", Description = "Chuyên môn", AllowanceAmount = 1200000.25m },
            new Position { Id = "CV003", Name = "Trưởng phòng", Description = "Quản lý", AllowanceAmount = 3500000 },
            "ignore"
        };
        string[] Ids(PositionSearchFilter filter) => service.SearchFiltered(source, filter).Cast<Position>().Select(item => item.Id).ToArray();
        Program.Assert(Ids(new()).SequenceEqual(new[] { "CV001", "CV002", "CV003" }), "Blank filters return all positions in source order.");
        Program.Assert(Ids(new() { Name = " VIÊN ", AllowanceFrom = 1000000, AllowanceTo = 1500000 }).SequenceEqual(new[] { "CV002" }), "AND, case-insensitive names and allowance range.");
        var either = new PositionSearchFilter { Code = "CV001", AllowanceFrom = 1000000, AllowanceTo = 1500000, MatchAny = true };
        Program.Assert(Ids(either).SequenceEqual(new[] { "CV001", "CV002" }), "OR treats the allowance range as one complete criterion.");
        Program.Assert(Ids(either with { ExcludeMatches = true }).SequenceEqual(new[] { "CV003" }), "NOT excludes the complete matching set.");
        Program.Assert(Ids(new() { AllowanceFrom = 1200000.25m, AllowanceTo = 1200000.25m }).SequenceEqual(new[] { "CV002" }), "Keep exact decimal allowance boundaries.");
        Program.Assert(Ids(new() { Description = "quản lý" }).SequenceEqual(new[] { "CV003" }), "Description filter works independently.");
        foreach (var filter in new PositionSearchFilter[] { new() { AllowanceFrom = -1 }, new() { AllowanceFrom = 20, AllowanceTo = 10 }, new() { ExcludeMatches = true } })
            await Program.Reject<ArgumentException>(() => Task.FromResult(service.SearchFiltered(new ArrayList(), filter)));
        Program.Assert(source.Count == 4 && ((Position)source[1]!).AllowanceAmount == 1200000.25m, "Search must not change records or source collections.");
    }
}
