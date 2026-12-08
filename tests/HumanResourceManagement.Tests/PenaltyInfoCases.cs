using System.Collections;
using BUS;
using DAO;
using static HumanResourceManagement.Tests.Program;

namespace HumanResourceManagement.Tests;

internal static class PenaltyInfoCases
{
    public static async Task RunSqlAsync(string connection_string)
    {
        var connection = new MyConnection(connection_string);
        var service = ServiceFactory.CreatePenaltyInfoService(connection_string);
        BangLuongBUS stream = ServiceFactory.CreatePayrollService(connection_string);
        var attendance_service = new MonthlyAttendanceDAO(connection);
        var rule = ServiceFactory.CreatePenaltyRuleService(connection_string);
        string emp = (await ServiceFactory.CreateEmployeeService(connection_string).GetAllAsync()).First().Id;
        string attendance_id = await attendance_service.SaveAsync(new()
        {
            EmployeeId = emp, Month = 2, Year = 2025,
            StandardWorkDays = 26, ActualWorkDays = 26, PayrollWorkDays = 26
        });
        string rule_id = await rule.SaveAsync(new()
        {
            Name = "Lỗi kiểm thử thông tin phạt", Description = "Biên bản Unicode", PenaltyAmount = 100000.25m,
            EffectiveDate = new(2024, 1, 1)
        });
        string payroll_id = await stream.ThemAsync(attendance_id, 123456.78m, 0, "Chờ chi trả", ly_do_phu_cap_chuc_vu: "Giữ nguyên phụ cấp");
        async Task<PenaltyInfo> Read() => (await service.GetPayrollAsync()).Single(item => item.Id == payroll_id);
        var initial = await Read();
        var initial_payroll = (await stream.LayDanhSachAsync()).Single(item => item.Id == payroll_id);
        await Reject<ArgumentException>(() => service.AddAsync(initial, 0, "Lỗi", null));
        await Reject<ArgumentException>(() => service.AddAsync(initial, 1, " ", null));
        await Reject<ArgumentException>(() => service.AddAsync(initial, initial.NetSalary + 1, "Lỗi", null));
        // Bốn quy định mẫu có hiệu lực từ 2026, chưa áp dụng cho kỳ này.
        var future_rule = (await service.GetRulesAsync()).First(item => item.EffectiveDate.Year == 2026);
        await Reject<ArgumentException>(() => service.AddAsync(initial, 1, "Lỗi", future_rule.Id));

        await service.AddAsync(initial, 100000.25m, "  Đi trễ theo biên bản  ", rule_id);
        var inserted = await Read();
        Assert(inserted.PenaltyAmount == 100000.25m && inserted.Reason == "Đi trễ theo biên bản"
            && inserted.NetSalary == initial.NetSalary - 100000.25m, "Thêm phạt trừ đúng tiền và giữ Unicode.");
        await Reject<InvalidOperationException>(() => service.AddAsync(initial, 50000, "Bản cũ", null));
        await Reject<ArgumentException>(() => service.AddAsync(inserted, 50000, "Trùng", null));
        var inserted_payroll = (await stream.LayDanhSachAsync()).Single(item => item.Id == payroll_id);
        Assert(inserted_payroll.SourceDetails?.PenaltyRule?.Id == rule_id
            && inserted_payroll.PositionAllowance == initial_payroll.PositionAllowance
            && inserted_payroll.BaseSalary == initial_payroll.BaseSalary
            && inserted_payroll.PositionAllowanceReason == initial_payroll.PositionAllowanceReason,
            "Bảng lương đọc ngay tiền phạt mới; giữ các khoản và cập nhật nguồn quy định.");

        await service.UpdateAsync(inserted, 150000.75m, "Nhiều lỗi theo biên bản", null);
        var updated = await Read();
        Assert(updated.PenaltyAmount == 150000.75m && updated.PenaltyRuleId is null
            && updated.NetSalary == initial.NetSalary - 150000.75m, "Sửa chỉ bù chênh lệch phạt.");
        var find = SalaryInfoSearchBUS.Search<PenaltyInfo>(new ArrayList { updated }, new()
        {
            Conditions = [new() { Field = nameof(PenaltyInfo.EmployeeId), Text = emp },
                new() { Field = nameof(PenaltyInfo.PenaltyAmount), From = 150000, To = 160000 },
                new() { Field = nameof(PenaltyInfo.Month), Text = "2" }]
        }, "biên bản");
        Assert(find.Count == 1, "Lọc nhân viên/kỳ/khoảng tiền và tìm nhanh lý do.");
        await Reject<InvalidOperationException>(() => service.DeleteAsync(inserted));
        await service.DeleteAsync(updated);
        var deleted = await Read();
        var cleared_payroll = (await stream.LayDanhSachAsync()).Single(item => item.Id == payroll_id);
        Assert(deleted.PenaltyAmount == 0 && deleted.Reason == "" && deleted.PenaltyRuleId is null
            && deleted.NetSalary == initial.NetSalary && cleared_payroll.SourceDetails?.PenaltyRule is null,
            "Xóa phạt hoàn tiền, xóa nguồn phạt, vẫn giữ bảng lương.");
        await stream.XoaAsync(payroll_id);
        await attendance_service.DeleteAsync(attendance_id);
        await rule.DeleteAsync(rule_id);
        Console.WriteLine("PASS SQL: thông tin phạt, thêm/sửa/xóa, thực nhận, dữ liệu cũ, nguồn và tìm kiếm.");
    }
}
