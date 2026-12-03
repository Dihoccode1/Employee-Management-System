using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS bảng lương: đọc công, lương cơ bản, thưởng, phụ cấp để tính lương và gọi DAO lưu.
// Các thuộc tính của BangLuong giữ tên dùng chung với DAO và giao diện.
public sealed class PayrollBUS
{
    private readonly PayrollDAO payroll_dao;
    private readonly MonthlyAttendanceDAO monthly_attendance_dao;
    private readonly PayrollInputsDAO payroll_inputs_dao;
    // Tương tự dssv trong mẫu: mỗi BUS giữ danh sách bảng lương của lần đọc gần nhất.
    private ArrayList list = new ArrayList();

    // Nhận DAO từ BoTaoDichVu; mỗi DAO chịu trách nhiệm đọc/ghi nhóm dữ liệu tương ứng.
    public PayrollBUS(PayrollDAO payroll_dao, MonthlyAttendanceDAO monthly_attendance_dao,
        PayrollInputsDAO payroll_inputs_dao)
    {
        this.payroll_dao = payroll_dao;
        this.monthly_attendance_dao = monthly_attendance_dao;
        this.payroll_inputs_dao = payroll_inputs_dao;
    }

    // Giống DsSV trong mẫu: danh sách bảng lương đã đọc vào BUS.
    public ArrayList Items
    {
        get { return list; }
    }

    // ĐỌC: lấy dữ liệu từ DAO và đưa vào ArrayList, giống doc_dssv().
    public void LoadItems()
    {
        list = new ArrayList(payroll_dao.LoadItems());
    }

    // THÊM: nhận bảng lương đã tính; SQL sinh mã rồi mới thêm vào danh sách.
    public void Add(Payroll payroll_record)
    {
        ArgumentNullException.ThrowIfNull(payroll_record);
        CreationPeriodValidation.Period(payroll_record.SalaryMonth,payroll_record.SalaryYear,"Kỳ bảng lương");
        if (ContainsId(payroll_record.Id))
            throw new ArgumentException("Trùng mã bảng lương.");
        if (!string.IsNullOrEmpty(payroll_record.Id))
            throw new ArgumentException("Thêm bảng lương mới phải để trống mã.");
        payroll_record.Id = payroll_dao.Add(payroll_record);
        list.Add(payroll_record);
    }

    // SỬA: nhận vị trí và bản mới; không thay đổi mã, giữ nguyên vị trí trong danh sách.
    public void Edit(int index, Payroll payroll_record)
    {
        ValidateIndex(index, payroll_record.Id);
        payroll_dao.Edit(payroll_record);
        list.RemoveAt(index);
        list.Insert(index, payroll_record);
    }

    // XÓA: nhận bảng lương cần xóa; xóa SQL thành công rồi mới xóa khỏi ArrayList.
    public void Delete(Payroll payroll_record)
    {
        int index = FindIndex(payroll_record.Id);
        payroll_dao.Delete(payroll_record.Id);
        list.RemoveAt(index);
    }

    // Đọc danh sách bảng lương đã lưu, không tính lại các bản ghi.
    public async Task<List<Payroll>> GetAllAsync()
    {
        List<Payroll> result = await payroll_dao.LoadItemsAsync();
        list = new ArrayList(result);
        return result;
    }

    // Xem mã BL kế tiếp; việc xem chưa tiêu thụ mã.
    public Task<string> GetNextIdPreviewAsync()
    {
        return payroll_dao.GetNextIdPreviewAsync();
    }

    // Lấy các bản công tháng để chọn kỳ lập bảng lương.
    public Task<List<MonthlyAttendance>> GetMonthlyAttendanceAsync()
    {
        return monthly_attendance_dao.GetAllAsync();
    }

    // Hàm nghiệp vụ bổ sung: đầu vào là mã công tháng, phụ cấp chức vụ, phạt và trạng thái.
    // Kết quả là một đối tượng BangLuong để xem trước; hàm này chưa ghi vào cơ sở dữ liệu.
    public async Task<Payroll> CalculatePayrollAsync(string monthly_attendance_id, decimal position_allowance,
        decimal penalty_amount, string status, string penalty_reason = "", string position_allowance_reason = "", string? penalty_rule_id = null)
    {
        // Bước 1: kiểm tra mã, số tiền và trạng thái nhận từ form.
        PositiveId(monthly_attendance_id, "bản chấm công tháng");
        Number(position_allowance, "Phụ cấp chức vụ", MaximumMoney);
        Number(penalty_amount, "Tiền phạt", MaximumMoney);
        status = CleanText(status, "Trạng thái bảng lương", 50, true);
        penalty_reason = CleanText(penalty_reason ?? "", "Lý do phạt", 500);
        position_allowance_reason = CleanText(position_allowance_reason ?? "", "Lý do phụ cấp chức vụ", 500);

        // Bước 2: lấy công tháng; nếu không còn bản ghi thì báo lỗi bằng if.
        MonthlyAttendance? attendance = await monthly_attendance_dao.GetByCodeAsync(monthly_attendance_id);
        if (attendance == null)
            throw new InvalidOperationException("Bản chấm công tháng không còn tồn tại.");
        var salary_period = MonthRange(attendance.Month, attendance.Year); // Kiểm tra tháng/năm hợp lệ.
        DateTime month_start = salary_period.StartDate;
        DateTime month_end = salary_period.EndDate;
        if (attendance.StandardWorkDays <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");
        PenaltyRule? penalty_rule = null;
        penalty_rule_id = string.IsNullOrWhiteSpace(penalty_rule_id) ? null : PositiveId(penalty_rule_id, "quy định phạt");
        if (penalty_rule_id is not null)
        {
            penalty_rule = await payroll_inputs_dao.GetPenaltyRuleByIdAsync(penalty_rule_id)
                ?? throw new ArgumentException("Quy định phạt không còn tồn tại.");
            if (penalty_rule.EffectiveDate.Date > month_end)
                throw new ArgumentException("Quy định phạt chưa có hiệu lực trong kỳ lương này.");
            if (string.IsNullOrWhiteSpace(penalty_reason)) penalty_reason = penalty_rule.Name;
        }

        // Bước 3: đọc lương hiện hành trong hồ sơ và các khoản phụ cấp, thưởng giao với kỳ.
        PayrollEmployeeProfile? profile = await payroll_inputs_dao.GetPayrollProfileAsync(attendance.EmployeeId);
        if (profile == null)
            throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên để lấy lương cơ bản.");
        decimal base_salary = profile.BaseSalary;
        List<EmployeeAllowance> allowances = await payroll_inputs_dao.GetAllowancesAsync(attendance.EmployeeId, month_start, month_end);
        List<EmployeeReward> reward_records = await payroll_inputs_dao.GetRewardsAsync(attendance.EmployeeId, month_start, month_end);

        // Bước 4: dùng foreach và if/else để cộng tiền từng nhóm, giống cách duyệt trong mẫu.
        decimal seniority_allowance = 0, project_allowance = 0;
        foreach (EmployeeAllowance allowance_item in allowances)
        {
            if (allowance_item.ProjectId == null)
                seniority_allowance += allowance_item.AllowanceAmount;
            else
                project_allowance += allowance_item.AllowanceAmount;
        }
        decimal holiday_bonus = 0, project_bonus = 0;
        foreach (EmployeeReward regular in reward_records)
        {
            if (regular.ProjectId == null)
                holiday_bonus += regular.RewardAmount;
            else
                project_bonus += regular.RewardAmount;
        }

        // Bước 5: lương theo công = lương cơ bản x công tính lương / công chuẩn; LamTron làm tròn 2 số lẻ.
        decimal attendance_salary = Round(base_salary * (attendance.PayrollWorkDays / attendance.StandardWorkDays));
        // Thực nhận = lương theo công + mọi khoản thưởng/phụ cấp - tiền phạt.
        decimal net_salary = Round(attendance_salary + holiday_bonus + project_bonus + position_allowance +
            seniority_allowance + project_allowance - penalty_amount);
        Number(net_salary, "Lương thực nhận", MaximumMoney);
        Number(project_allowance, "Tổng phụ cấp dự án", MaximumMoney);
        Number(seniority_allowance, "Tổng phụ cấp thâm niên", MaximumMoney);
        Number(holiday_bonus, "Tổng thưởng lễ/Tết", MaximumMoney);
        Number(project_bonus, "Tổng thưởng dự án", MaximumMoney);

        // Bước 6: đóng gói kết quả; chưa gọi DAO lưu nên có thể dùng để xem trước.
        return new Payroll
        {
            EmployeeId = attendance.EmployeeId,
            EmployeeName = attendance.EmployeeName,
            // Một mã chỉ trỏ được một khoản phụ cấp; nhiều khoản thì để null nhưng vẫn cộng đủ tiền.
            AllowanceId = allowances.Count == 1 ? allowances[0].Id : null,
            MonthlyAttendanceId = attendance.Id,
            SalaryMonth = attendance.Month,
            SalaryYear = attendance.Year,
            SalaryQuarter = (attendance.Month - 1) / 3 + 1, // Tháng 1–3: quý 1; 4–6: quý 2; ...
            WorkDays = attendance.PayrollWorkDays,
            BaseSalary = base_salary,
            HolidayBonus = holiday_bonus,
            ProjectBonus = project_bonus,
            PositionAllowance = position_allowance,
            SeniorityAllowance = seniority_allowance,
            ProjectAllowance = project_allowance,
            Penalty = penalty_amount,
            PenaltyRuleId = penalty_rule_id,
            PenaltyRule = penalty_rule,
            PenaltyReason = penalty_reason,
            PositionAllowanceReason = position_allowance_reason,
            SourceDetails = new PayrollSourceDetails
            {
                EmployeeProfile = profile, MonthlyAttendance = attendance, Allowance = allowances, Rewards = reward_records,
                PenaltyRule = penalty_rule
            },
            NetSalary = net_salary,
            Status = status
        };
    }

    // Hàm nối với Web/WinForms: tính lương rồi gọi Them ở trên trên luồng nền.
    // Người học ba thao tác CRUD tập trung vào Them, Sua, Xoa; không cần viết lại phần nối này.
    public async Task<string> AddAsync(string monthly_attendance_id, decimal position_allowance,
        decimal penalty_amount, string status, string penalty_reason = "", string position_allowance_reason = "", string? penalty_rule_id = null)
    {
        Payroll payroll_record = await CalculatePayrollAsync(monthly_attendance_id, position_allowance, penalty_amount, status, penalty_reason, position_allowance_reason, penalty_rule_id);
        await Task.Run(() => Add(payroll_record));
        return payroll_record.Id;
    }

    // Tìm vị trí theo mã để giao diện hiện tại gọi được hàm Sua(vi_tri, bl).
    public async Task<string> UpdateAsync(string payroll_id, string monthly_attendance_id,
        decimal position_allowance, decimal penalty_amount, string status, string penalty_reason = "", string position_allowance_reason = "", string? penalty_rule_id = null)
    {
        PositiveId(payroll_id, "bảng lương cần sửa");
        Payroll payroll_record = await CalculatePayrollAsync(monthly_attendance_id, position_allowance, penalty_amount, status, penalty_reason, position_allowance_reason, penalty_rule_id);
        payroll_record.Id = payroll_id;
        await GetAllAsync();
        int index = FindIndex(payroll_id);
        await Task.Run(() => Edit(index, payroll_record));
        return payroll_record.Id;
    }

    // Đổi mã từ giao diện thành đối tượng để gọi Xoa(bl) giống mẫu.
    public async Task DeleteAsync(string payroll_id)
    {
        if (string.IsNullOrWhiteSpace(payroll_id))
            throw new ArgumentException("Hãy chọn bảng lương.");
        await GetAllAsync();
        Payroll payroll_record = (Payroll)list[FindIndex(payroll_id)]!;
        await Task.Run(() => Delete(payroll_record));
    }

    public Task<SalaryComponentExplanation> GetExplanationAsync(Payroll payroll_record, string property) =>
        new SalaryExplanationBUS(payroll_inputs_dao, monthly_attendance_dao).GetAsync(payroll_record, property);

    public Task<List<PenaltyRule>> GetPenaltyRulesAsync() => payroll_inputs_dao.GetPenaltyRulesAsync();

    public Task<List<SalaryComponentExplanation>> GetAllExplanationsAsync(Payroll payroll_record) =>
        new SalaryExplanationBUS(payroll_inputs_dao, monthly_attendance_dao).GetAllAsync(payroll_record);

    // TÌM KIẾM: gom các bảng lương có tên nhân viên chứa từ cần tìm vào ArrayList mới.
    public ArrayList Search(string name)
    {
        ArrayList result = new ArrayList();
        name = name.Trim();
        foreach (Payroll payroll_record in list)
            if (payroll_record.EmployeeName.Contains(name, StringComparison.OrdinalIgnoreCase))
                result.Add(payroll_record);
        return result;
    }

    // Kiểm tra trùng mã khi thêm; hàm này khác với tìm danh sách theo tên.
    public bool ContainsId(string id)
    {
        foreach (Payroll payroll_record in list)
        {
            if (payroll_record.Id == id)
                return true;
        }
        return false;
    }

    // Tìm số thứ tự của bảng lương; dùng khi giao diện chỉ truyền mã.
    private int FindIndex(string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            Payroll payroll_record = (Payroll)list[i]!;
            if (payroll_record.Id == id)
                return i;
        }
        throw new InvalidOperationException("Không tìm thấy bảng lương cần sửa hoặc xóa.");
    }

    // Không cho sửa nhầm dòng hoặc đổi mã của bản ghi đang chọn.
    private void ValidateIndex(int index, string id)
    {
        if (index < 0 || index >= list.Count)
            throw new ArgumentException("Vị trí bảng lương không hợp lệ.");
        Payroll old_payroll = (Payroll)list[index]!;
        if (old_payroll.Id != id)
            throw new ArgumentException("Không được thay đổi mã bảng lương khi sửa.");
    }
}





























