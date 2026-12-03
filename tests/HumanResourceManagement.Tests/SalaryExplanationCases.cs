using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class SalaryExplanationCases
{
    public static async Task RunAsync()
    {
        var legacy = PayrollSourceSerializer.Deserialize("""
            {"HoSo":{"MaNhanVien":"NV001","TenNhanVien":"Nguyễn Hải","LuongCoBan":6000000,"PhuCapChucVuQuyDinh":500},
             "CongThang":{"id":"CCT001","month":9,"year":2026,"payrollWorkDays":22},
             "PhuCap":[{"id":"PCNV001","allowanceAmount":100}],
             "KhenThuong":[{"id":"KT001","rewardAmount":500}],
             "QuyDinhPhat":{"Ma":"QDP001","Ten":"Đi trễ","SoTienPhat":100,"NgayHieuLuc":"2026-01-01"}}
            """)!;
        Program.Assert(legacy.EmployeeProfile.EmployeeId == "NV001" && legacy.EmployeeProfile.BaseSalary == 6000000
            && legacy.MonthlyAttendance?.PayrollWorkDays == 22 && legacy.Allowance.Single().AllowanceAmount == 100
            && legacy.Rewards.Single().RewardAmount == 500 && legacy.PenaltyRule?.Id == "QDP001",
            "JSON chi tiết lương đã lưu trước khi đổi tên vẫn đọc đủ giá trị.");
        string new_json = PayrollSourceSerializer.Serialize(legacy);
        Program.Assert(new_json.Contains("EmployeeProfile") && !new_json.Contains("HoSo")
            && PayrollSourceSerializer.Deserialize(new_json)?.PenaltyRule?.Name == "Đi trễ",
            "JSON mới dùng khóa tiếng Anh và giữ nguyên dữ liệu tiếng Việt.");
        var service = ServiceFactory.CreatePayrollService("");
        var source = new PayrollSourceDetails
        {
            EmployeeProfile = new() { EmployeeId = "NV001", EmployeeName = "Nguyễn Hải", HireDate = new(2015, 1, 1),
                PositionId = "CV001", PositionName = "Trưởng nhóm", StandardPositionAllowance = 500, BaseSalary = 6000000 },
            MonthlyAttendance = new() { Id = "CCT001", EmployeeId = "NV001", Month = 9, Year = 2026,
                StandardWorkDays = 26, ActualWorkDays = 20, PaidLeaveDays = 2, PayrollWorkDays = 22, UnapprovedLeaveDays = 1 },
            Rewards =
            [
                new() { Id = "KT001", RewardRuleId = "QDT001", RuleName = "Quốc khánh", Reason = "Thưởng Quốc khánh 2/9", RewardAmount = 500, RewardDate = new(2026,9,2) },
                new() { Id = "KT002", RuleName = "Chuyên cần", Reason = "Chuyên cần tháng 9", RewardAmount = 250 },
                new() { Id = "KT003", ProjectId = "DA001", ProjectName = "Dự án A", Reason = "Hoàn thành giai đoạn 1", RewardAmount = 200 },
                new() { Id = "KT004", ProjectId = "DA002", ProjectName = "Dự án B", Reason = "Bàn giao", RewardAmount = 800 }
            ],
            Allowance =
            [
                new() { Id = "PCNV001", Reason = "Thâm niên", AllowanceAmount = 100 },
                new() { Id = "PCNV002", Reason = "Bổ sung thâm niên", AllowanceAmount = 300 },
                new() { Id = "PCNV003", ProjectId = "DA001", ProjectName = "Dự án A", Reason = "Đi công tác", AllowanceAmount = 200 },
                new() { Id = "PCNV004", ProjectId = "DA002", ProjectName = "Dự án B", Reason = "Trực dự án", AllowanceAmount = 400 }
            ]
        };
        var payroll_record = new Payroll
        {
            Id = "BL001", EmployeeId = "NV001", MonthlyAttendanceId = "CCT001", SalaryMonth = 9, SalaryYear = 2026,
            BaseSalary = 6000000, WorkDays = 22, HolidayBonus = 750, ProjectBonus = 1000,
            SeniorityAllowance = 400, ProjectAllowance = 600, PositionAllowance = 600, Penalty = 100,
            PenaltyReason = "Đi muộn theo biên bản BB001", PositionAllowanceReason = "Kiêm nhiệm nhóm dự án",
            NetSalary = 5080173.08m, SourceDetails = source
        };
        foreach (string column in new[] { nameof(Payroll.HolidayBonus), nameof(Payroll.ProjectBonus),
            nameof(Payroll.SeniorityAllowance), nameof(Payroll.ProjectAllowance) })
        {
            var detail = await service.GetExplanationAsync(payroll_record, column);
            Program.Assert(detail.HasSavedSource && detail.Rows.Count == 2 && detail.SourceTotal == detail.SavedAmount,
                "Mỗi loại khoản cộng đúng các chứng từ riêng và đối chiếu tổng chính xác.");
        }
        var regular = await service.GetExplanationAsync(payroll_record, nameof(Payroll.HolidayBonus));
        Program.Assert(regular.Rows[0].Contains("KT001") && regular.Rows[0].Contains("Thưởng Quốc khánh 2/9")
            && regular.Rows[1].Contains("Chuyên cần tháng 9"), "Hiện đúng thưởng lễ nào và khoản thưởng chuyên cần thực tế.");
        var project = await service.GetExplanationAsync(payroll_record, nameof(Payroll.ProjectBonus));
        Program.Assert(project.Rows[0].Contains("DA001") && project.Rows[0].Contains("Dự án A")
            && project.Rows[1].Contains("DA002"), "Thưởng dự án có mã, tên và từng số tiền tương ứng.");
        var penalty = await service.GetExplanationAsync(payroll_record, nameof(Payroll.Penalty));
        Program.Assert(penalty.Rows[0].Contains(payroll_record.PenaltyReason), "Tiền phạt hiện đúng lý do được nhập, không suy đoán từ ngày nghỉ.");
        var rule_based_penalty = await service.GetExplanationAsync(payroll_record with { PenaltyRuleId = "QDP001",
            PenaltyRule = new() { Id = "QDP001", Name = "Đi trễ dưới 30 phút", PenaltyAmount = 100, EffectiveDate = new(2026,1,1) } }, nameof(Payroll.Penalty));
        Program.Assert(rule_based_penalty.Rows.Any(d => d.Contains("QDP001"))
            && rule_based_penalty.Rows[0].Contains(payroll_record.PenaltyReason), "Chi tiết phạt có mã quy định và lý do áp dụng riêng.");
        var old_penalty = await service.GetExplanationAsync(payroll_record with { PenaltyReason = "" }, nameof(Payroll.Penalty));
        Program.Assert(old_penalty.Rows[0].Any(o => o is string text_value && text_value.Contains("Chưa có lý do phạt")),
            "Tiền phạt thiếu lý do được báo rõ thay vì bịa nguyên nhân.");
        var pos = await service.GetExplanationAsync(payroll_record, nameof(Payroll.PositionAllowance));
        Program.Assert(pos.Rows[0].Contains("CV001") && pos.Rows[0].Contains(payroll_record.PositionAllowanceReason),
            "Phụ cấp chức vụ hiện mã chức vụ và ghi chú điều chỉnh.");
        var attendance_service = await service.GetExplanationAsync(payroll_record, nameof(Payroll.WorkDays));
        Program.Assert(attendance_service.SourceTotal == 22 && attendance_service.Unit == "ngày", "Giải thích công theo bản chấm công đã lưu.");
        var stream = await service.GetExplanationAsync(payroll_record, nameof(Payroll.BaseSalary));
        Program.Assert(stream.SourceTotal == 6000000, "Lương cơ bản đối chiếu đúng nguồn hồ sơ.");
        var net_salary_value = await service.GetExplanationAsync(payroll_record, nameof(Payroll.NetSalary));
        Program.Assert(net_salary_value.SourceTotal == payroll_record.NetSalary, "Công thức thực nhận khớp đến hai chữ số lẻ.");
        var empty = await service.GetExplanationAsync(payroll_record with { HolidayBonus = 0, SourceDetails = new() }, nameof(Payroll.HolidayBonus));
        Program.Assert(empty.Rows.Count == 0 && empty.SourceTotal == 0, "Khoản bằng không không tự sinh chứng từ.");
        var all_items = await service.GetAllExplanationsAsync(payroll_record);
        Program.Assert(all_items.Count == 9 && all_items.All(k => k.HasSavedSource)
            && all_items.Select(k => k.Property).Distinct().Count() == 9
            && all_items.Single(k => k.Property == nameof(Payroll.ProjectBonus)).Title == project.Title
            && all_items.Single(k => k.Title == project.Title).Rows[1].Contains("DA002")
            && all_items.Single(k => k.Title == penalty.Title).Rows[0].Contains(payroll_record.PenaltyReason),
            "Xem chi tiết có đủ chín phần, giữ đúng dự án, lý do và trạng thái nguồn đã lưu.");
    }
}
