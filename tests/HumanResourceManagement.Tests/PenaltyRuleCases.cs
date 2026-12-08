using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class PenaltyRuleCases
{
    public static async Task RunSqlAsync(string connection_string)
    {
        var rule = ServiceFactory.CreatePenaltyRuleService(connection_string);
        var items = await rule.GetAllAsync();
        Program.Assert(items.Count == 4 && items.Select(q => q.PenaltyAmount).Order().SequenceEqual(new decimal[] { 100000,150000,200000,300000 }),
            "Script phạt chạy lại không trùng, có đủ bốn quy định mẫu.");
        string preview_id = await rule.GetNextIdPreviewAsync();
        Program.Assert(preview_id == await rule.GetNextIdPreviewAsync(), "Xem mã phạt không tiêu thụ sequence.");
        var q = new PenaltyRule { Name = "Đi trễ kiểm thử", Description = "Theo biên bản BBTEST", PenaltyAmount = 100000.25m, EffectiveDate = new(2024,1,1) };
        string id = await rule.SaveAsync(q);
        Program.Assert(id == preview_id && id.StartsWith("QDP"), "SQL tự sinh đúng mã QDP và giữ số tiền lẻ.");
        q = q with { Id = id };
        var connection = new MyConnection(connection_string);
        var emp = (await ServiceFactory.CreateEmployeeService(connection_string).GetAllAsync()).First();
        var attendance_dao = new MonthlyAttendanceDAO(connection);
        string attendance_id = await attendance_dao.SaveAsync(new() { EmployeeId = emp.Id, Month = 1, Year = 2025, StandardWorkDays = 26, ActualWorkDays = 26, PayrollWorkDays = 26 });
        BangLuongBUS stream = ServiceFactory.CreatePayrollService(connection_string);
        var calculated = await stream.TinhLuongAsync(attendance_id,0,q.PenaltyAmount,"Chờ chi trả",ma_quy_dinh_phat:id);
        Program.Assert(calculated.PenaltyRuleId == id && calculated.PenaltyReason == q.Name && calculated.SourceDetails?.PenaltyRule?.PenaltyAmount == q.PenaltyAmount,
            "Tính lương gắn quy định và lưu nguồn, tự điền lý do khi chưa nhập.");
        string payroll_id = await stream.ThemAsync(attendance_id,0,q.PenaltyAmount,"Chờ chi trả",ma_quy_dinh_phat:id);
        var saved = (await stream.LayDanhSachAsync()).Single(x=>x.Id==payroll_id);
        Program.Assert(saved.PenaltyRuleId == id && saved.PenaltyRule?.Name == q.Name && saved.Penalty == q.PenaltyAmount,
            "Đọc lại bảng lương giữ FK, tên quy định và tiền phạt.");
        await Program.Reject<InvalidOperationException>(()=>rule.DeleteAsync(id));
        await rule.SaveAsync(q with { Name = "Tên đã đổi", PenaltyAmount = 200000.75m });
        saved = (await stream.LayDanhSachAsync()).Single(x=>x.Id==payroll_id);
        var explanation = await stream.LayGiaiThichAsync(saved,nameof(Payroll.Penalty));
        Program.Assert(explanation.Rows.Any(d=>d.Any(o=>o is string s && s.Contains(q.Name)))
            && saved.Penalty == q.PenaltyAmount && saved.SourceDetails?.PenaltyRule?.PenaltyAmount == q.PenaltyAmount,
            "Sửa mức quy định không làm sai lý do và mức tham khảo đã lưu cùng bảng lương.");
        await rule.SaveAsync(q with { EffectiveDate = new(2026,1,1) });
        await Program.Reject<ArgumentException>(()=>stream.TinhLuongAsync(attendance_id,0,100000,"Chờ chi trả",ma_quy_dinh_phat:id));
        await Program.Reject<ArgumentException>(()=>stream.TinhLuongAsync(attendance_id,0,100000,"Chờ chi trả",ma_quy_dinh_phat:"QDP999999"));
        await rule.SaveAsync(q);
        await stream.SuaAsync(payroll_id,attendance_id,0,150000.25m,"Chờ chi trả","Phạt hai lần theo biên bản",ma_quy_dinh_phat:id);
        saved = (await stream.LayDanhSachAsync()).Single(x=>x.Id==payroll_id);
        Program.Assert(saved.Penalty == 150000.25m && saved.PenaltyReason == "Phạt hai lần theo biên bản",
            "Giữ khoản áp dụng và lý do người dùng nhập nếu khác mức tham khảo.");
        await stream.SuaAsync(payroll_id,attendance_id,0,90000,"Chờ chi trả","Khoản nhập thủ công");
        saved = (await stream.LayDanhSachAsync()).Single(x=>x.Id==payroll_id);
        Program.Assert(saved.PenaltyRuleId is null && saved.Penalty == 90000 && saved.SourceDetails?.PenaltyRule is null,
            "Bỏ lựa chọn quy định chuyển về nhập thủ công, không còn liên kết cũ.");
        await stream.XoaAsync(payroll_id);
        await attendance_dao.DeleteAsync(attendance_id);
        await rule.DeleteAsync(id);
        Program.Assert((await rule.GetAllAsync()).Count == 4, "Thêm/sửa/xóa quy định phạt hoạt động, giữ bốn bản ghi mẫu.");
        Console.WriteLine("PASS SQL: quy định phạt, CRUD, FK, ngày hiệu lực, lý do và nguồn lịch sử.");
    }
}
