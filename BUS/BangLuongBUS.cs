using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

public sealed class BangLuongBUS
{
    public CompanyPayrollBUS CompanyPayroll => new(new CompanyPayrollDAO(du_lieu_tinh_luong_dao.ConnectionFactory));
    public PayrollEntryBUS PayrollEntry => new(du_lieu_tinh_luong_dao.ConnectionFactory,this);
    private readonly BangLuongDAO bang_luong_dao;
    private readonly MonthlyAttendanceDAO cham_cong_thang_dao;
    private readonly PayrollInputsDAO du_lieu_tinh_luong_dao;
    private ArrayList danh_sach = new ArrayList();

    public BangLuongBUS(BangLuongDAO bang_luong_dao, MonthlyAttendanceDAO cham_cong_thang_dao,
        PayrollInputsDAO du_lieu_tinh_luong_dao)
    {
        this.bang_luong_dao = bang_luong_dao;
        this.cham_cong_thang_dao = cham_cong_thang_dao;
        this.du_lieu_tinh_luong_dao = du_lieu_tinh_luong_dao;
    }

    public ArrayList DanhSach
    {
        get { return danh_sach; }
    }

    public void DocDanhSach()
    {
        danh_sach = new ArrayList(bang_luong_dao.DocDanhSach());
    }

    // 1. THÊM BẢNG LƯƠNG.
    public void Them(Payroll bang_luong)
    {
        ArgumentNullException.ThrowIfNull(bang_luong);
        CreationPeriodValidation.Period(bang_luong.SalaryMonth,bang_luong.SalaryYear,"Kỳ bảng lương");
        if (KiemTraTrungMa(bang_luong.Id))
            throw new ArgumentException("Trùng mã bảng lương.");
        if (!string.IsNullOrEmpty(bang_luong.Id))
            throw new ArgumentException("Thêm bảng lương mới phải để trống mã.");
        bang_luong.Id = bang_luong_dao.Them(bang_luong);
        danh_sach.Add(bang_luong);
    }

    // 2. SỬA BẢNG LƯƠNG.
    public void Sua(int vi_tri, Payroll bang_luong)
    {
        KiemTraViTri(vi_tri, bang_luong.Id);
        bang_luong_dao.Sua(bang_luong);
        danh_sach.RemoveAt(vi_tri);
        danh_sach.Insert(vi_tri, bang_luong);
    }

    // 3. XÓA BẢNG LƯƠNG.
    public void Xoa(Payroll bang_luong)
    {
        int vi_tri = TimViTri(bang_luong.Id);
        bang_luong_dao.Xoa(bang_luong.Id);
        danh_sach.RemoveAt(vi_tri);
    }

    public async Task<List<Payroll>> LayDanhSachAsync()
    {
        List<Payroll> ket_qua = await bang_luong_dao.DocDanhSachAsync();
        danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    public Task<string> XemMaKeTiepAsync()
    {
        return bang_luong_dao.XemMaKeTiepAsync();
    }

    public async Task<int> SuaCaKyAsync(IReadOnlyList<Payroll> originals,IReadOnlyList<Payroll> edited,
        MonthlyAttendance? originalAttendance=null,MonthlyAttendance? editedAttendance=null)
    {
        if(originals.Count!=edited.Count || originals.Select(x=>x.Id).Distinct().Count()!=originals.Count)
            throw new ArgumentException("Danh sách bảng lương không hợp lệ.");
        var changes=new List<(Payroll Original,Payroll Updated)>();
        var attendance=await cham_cong_thang_dao.GetAllAsync();
        if(editedAttendance is not null)
        {
            if(originalAttendance is null || originals.Count!=1 || editedAttendance.Id!=originalAttendance.Id
                || editedAttendance.Id!=originals[0].MonthlyAttendanceId || editedAttendance.EmployeeId!=originals[0].EmployeeId
                || editedAttendance.Month!=originals[0].SalaryMonth || editedAttendance.Year!=originals[0].SalaryYear)
                throw new ArgumentException("Công tháng phải cùng nhân viên và kỳ bảng lương.");
            editedAttendance=MonthlyAttendanceBUS.ValidateManualEntry(editedAttendance);
        }
        for(int i=0;i<originals.Count;i++)
        {
            var old=originals[i];var item=edited[i];
            if(item.Id!=old.Id || item.EmployeeId!=old.EmployeeId || item.SalaryMonth!=old.SalaryMonth || item.SalaryYear!=old.SalaryYear)
                throw new ArgumentException("Không được đổi nhân viên hoặc kỳ của bảng lương.");
            if(item==old && editedAttendance is null)continue;
            if(editedAttendance is not null)item=item with {WorkDays=editedAttendance.PayrollWorkDays,
                SourceDetails=new PayrollSourceDetails {EmployeeProfile=old.SourceDetails?.EmployeeProfile??new(),
                    MonthlyAttendance=editedAttendance,Allowance=old.SourceDetails?.Allowance??[],Rewards=old.SourceDetails?.Rewards??[],PenaltyRule=old.SourceDetails?.PenaltyRule}};
            decimal standard=editedAttendance?.StandardWorkDays??old.SourceDetails?.MonthlyAttendance?.StandardWorkDays
                ??attendance.FirstOrDefault(work=>work.Id==old.MonthlyAttendanceId)?.StandardWorkDays??0;
            item=item with {NetSalary=CalculateEditedNetSalary(item,standard)};
            Number(item.WorkDays,"Ngày công",366);
            foreach(decimal amount in new[]{item.BaseSalary,item.HolidayBonus,item.ProjectBonus,item.SeniorityAllowance,
                item.ProjectAllowance,item.PositionAllowance,item.Penalty,item.NetSalary})Number(amount,"Số tiền bảng lương",MaximumMoney);
            var validated=item with {
                Status=CleanText(item.Status,"Trạng thái bảng lương",50,true),
                PenaltyReason=CleanText(item.PenaltyReason,"Lý do phạt",500),
                PositionAllowanceReason=CleanText(item.PositionAllowanceReason,"Ghi chú phụ cấp chức vụ",500),
                PenaltyRuleId=item.Penalty==old.Penalty?old.PenaltyRuleId:null};
            changes.Add((old,validated));
        }
        await bang_luong_dao.UpdateManyAsync(changes,originalAttendance,editedAttendance);
        return changes.Count;
    }

    public static decimal CalculateEditedNetSalary(Payroll item,decimal standardWorkDays)
    {
        if(standardWorkDays<=0)throw new InvalidOperationException("Chưa có ngày công chuẩn hợp lệ để tính lương thực nhận.");
        return Round(Round(item.BaseSalary*item.WorkDays/standardWorkDays)+item.HolidayBonus+item.ProjectBonus
            +item.SeniorityAllowance+item.ProjectAllowance+item.PositionAllowance-item.Penalty);
    }

    public Task<List<MonthlyAttendance>> LayChamCongThangAsync()
    {
        return cham_cong_thang_dao.GetAllAsync();
    }

    public Task<PayrollEmployeeProfile?> LayHoSoNhanVienAsync(string employee_id)
    {
        PositiveId(employee_id, "nhân viên");
        return du_lieu_tinh_luong_dao.GetPayrollProfileAsync(employee_id.Trim());
    }

    public async Task<Payroll> TinhLuongAsync(string ma_cham_cong_thang, decimal phu_cap_chuc_vu,
        decimal tien_phat, string trang_thai, string ly_do_phat = "", string ly_do_phu_cap_chuc_vu = "", string? ma_quy_dinh_phat = null)
    {
        PositiveId(ma_cham_cong_thang, "bản chấm công tháng");
        Number(phu_cap_chuc_vu, "Phụ cấp chức vụ", MaximumMoney);
        Number(tien_phat, "Tiền phạt", MaximumMoney);
        trang_thai = CleanText(trang_thai, "Trạng thái bảng lương", 50, true);
        ly_do_phat = CleanText(ly_do_phat ?? "", "Lý do phạt", 500);
        ly_do_phu_cap_chuc_vu = CleanText(ly_do_phu_cap_chuc_vu ?? "", "Lý do phụ cấp chức vụ", 500);

        MonthlyAttendance? cham_cong = await cham_cong_thang_dao.GetByCodeAsync(ma_cham_cong_thang);
        if (cham_cong == null)
            throw new InvalidOperationException("Bản chấm công tháng không còn tồn tại.");
        var ky_luong = MonthRange(cham_cong.Month, cham_cong.Year);
        DateTime dau_thang = ky_luong.StartDate;
        DateTime cuoi_thang = ky_luong.EndDate;
        if (cham_cong.StandardWorkDays <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");
        PenaltyRule? quy_dinh_phat = null;
        ma_quy_dinh_phat = string.IsNullOrWhiteSpace(ma_quy_dinh_phat) ? null : PositiveId(ma_quy_dinh_phat, "quy định phạt");
        if (ma_quy_dinh_phat is not null)
        {
            quy_dinh_phat = await du_lieu_tinh_luong_dao.GetPenaltyRuleByIdAsync(ma_quy_dinh_phat)
                ?? throw new ArgumentException("Quy định phạt không còn tồn tại.");
            if (quy_dinh_phat.EffectiveDate.Date > cuoi_thang)
                throw new ArgumentException("Quy định phạt chưa có hiệu lực trong kỳ lương này.");
            if (string.IsNullOrWhiteSpace(ly_do_phat)) ly_do_phat = quy_dinh_phat.Name;
        }

        PayrollEmployeeProfile? ho_so = await du_lieu_tinh_luong_dao.GetPayrollProfileAsync(cham_cong.EmployeeId);
        if (ho_so == null)
            throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên để lấy lương cơ bản.");
        decimal luong_co_ban = ho_so.BaseSalary;
        List<EmployeeAllowance> cac_khoan_phu_cap = await du_lieu_tinh_luong_dao.GetAllowancesAsync(cham_cong.EmployeeId, dau_thang, cuoi_thang);
        List<EmployeeReward> cac_khoan_thuong = await du_lieu_tinh_luong_dao.GetRewardsAsync(cham_cong.EmployeeId, dau_thang, cuoi_thang);

        decimal phu_cap_tham_nien = 0, phu_cap_du_an = 0;
        foreach (EmployeeAllowance phu_cap in cac_khoan_phu_cap)
        {
            if (phu_cap.ProjectId == null)
                phu_cap_tham_nien += phu_cap.AllowanceAmount;
            else
                phu_cap_du_an += phu_cap.AllowanceAmount;
        }
        decimal thuong_le_tet = 0, thuong_du_an = 0;
        foreach (EmployeeReward khoan_thuong in cac_khoan_thuong)
        {
            if (khoan_thuong.ProjectId == null)
                thuong_le_tet += khoan_thuong.RewardAmount;
            else
                thuong_du_an += khoan_thuong.RewardAmount;
        }

        decimal luong_theo_cong = Round(luong_co_ban * (cham_cong.PayrollWorkDays / cham_cong.StandardWorkDays));
        decimal luong_thuc_nhan = Round(luong_theo_cong + thuong_le_tet + thuong_du_an + phu_cap_chuc_vu +
            phu_cap_tham_nien + phu_cap_du_an - tien_phat);
        Number(luong_thuc_nhan, "Lương thực nhận", MaximumMoney);
        Number(phu_cap_du_an, "Tổng phụ cấp dự án", MaximumMoney);
        Number(phu_cap_tham_nien, "Tổng phụ cấp thâm niên", MaximumMoney);
        Number(thuong_le_tet, "Tổng thưởng lễ/Tết", MaximumMoney);
        Number(thuong_du_an, "Tổng thưởng dự án", MaximumMoney);

        return new Payroll
        {
            EmployeeId = cham_cong.EmployeeId,
            EmployeeName = cham_cong.EmployeeName,
            AllowanceId = cac_khoan_phu_cap.Count == 1 ? cac_khoan_phu_cap[0].Id : null,
            MonthlyAttendanceId = cham_cong.Id,
            SalaryMonth = cham_cong.Month,
            SalaryYear = cham_cong.Year,
            SalaryQuarter = (cham_cong.Month - 1) / 3 + 1,
            WorkDays = cham_cong.PayrollWorkDays,
            BaseSalary = luong_co_ban,
            HolidayBonus = thuong_le_tet,
            ProjectBonus = thuong_du_an,
            PositionAllowance = phu_cap_chuc_vu,
            SeniorityAllowance = phu_cap_tham_nien,
            ProjectAllowance = phu_cap_du_an,
            Penalty = tien_phat,
            PenaltyRuleId = ma_quy_dinh_phat,
            PenaltyRule = quy_dinh_phat,
            PenaltyReason = ly_do_phat,
            PositionAllowanceReason = ly_do_phu_cap_chuc_vu,
            SourceDetails = new PayrollSourceDetails
            {
                EmployeeProfile = ho_so, MonthlyAttendance = cham_cong, Allowance = cac_khoan_phu_cap, Rewards = cac_khoan_thuong,
                PenaltyRule = quy_dinh_phat
            },
            NetSalary = luong_thuc_nhan,
            Status = trang_thai
        };
    }

    public async Task<string> ThemAsync(string ma_cham_cong_thang, decimal phu_cap_chuc_vu,
        decimal tien_phat, string trang_thai, string ly_do_phat = "", string ly_do_phu_cap_chuc_vu = "", string? ma_quy_dinh_phat = null)
    {
        Payroll bang_luong = await TinhLuongAsync(ma_cham_cong_thang, phu_cap_chuc_vu, tien_phat, trang_thai, ly_do_phat, ly_do_phu_cap_chuc_vu, ma_quy_dinh_phat);
        await Task.Run(() => Them(bang_luong));
        return bang_luong.Id;
    }

    public async Task<string> SuaAsync(string ma_bang_luong, string ma_cham_cong_thang,
        decimal phu_cap_chuc_vu, decimal tien_phat, string trang_thai, string ly_do_phat = "", string ly_do_phu_cap_chuc_vu = "", string? ma_quy_dinh_phat = null)
    {
        PositiveId(ma_bang_luong, "bảng lương cần sửa");
        Payroll bang_luong = await TinhLuongAsync(ma_cham_cong_thang, phu_cap_chuc_vu, tien_phat, trang_thai, ly_do_phat, ly_do_phu_cap_chuc_vu, ma_quy_dinh_phat);
        bang_luong.Id = ma_bang_luong;
        await LayDanhSachAsync();
        int vi_tri = TimViTri(ma_bang_luong);
        await Task.Run(() => Sua(vi_tri, bang_luong));
        return bang_luong.Id;
    }

    public async Task XoaAsync(string ma_bang_luong)
    {
        if (string.IsNullOrWhiteSpace(ma_bang_luong))
            throw new ArgumentException("Hãy chọn bảng lương.");
        await LayDanhSachAsync();
        Payroll bang_luong = (Payroll)danh_sach[TimViTri(ma_bang_luong)]!;
        await Task.Run(() => Xoa(bang_luong));
    }

    public Task<SalaryComponentExplanation> LayGiaiThichAsync(Payroll bang_luong, string ten_thuoc_tinh) =>
        new SalaryExplanationBUS(du_lieu_tinh_luong_dao, cham_cong_thang_dao).GetAsync(bang_luong, ten_thuoc_tinh);

    public Task<List<PenaltyRule>> LayQuyDinhPhatAsync() => du_lieu_tinh_luong_dao.GetPenaltyRulesAsync();

    public Task<MonthlyAttendance?> LayCongThangTheoMaAsync(string ma_cong_thang) => cham_cong_thang_dao.GetByCodeAsync(ma_cong_thang);

    public Task<PayrollLeaveDetails> LayNgayNghiAsync(string ma_nhan_vien,int thang,int nam) =>
        new PayrollLeaveBUS(du_lieu_tinh_luong_dao).GetAsync(ma_nhan_vien,thang,nam);

    public Task<List<SalaryComponentExplanation>> LayTatCaGiaiThichAsync(Payroll bang_luong) =>
        new SalaryExplanationBUS(du_lieu_tinh_luong_dao, cham_cong_thang_dao).GetAllAsync(bang_luong);

    // 4. TÌM KIẾM BẢNG LƯƠNG THEO TÊN NHÂN VIÊN.
    public ArrayList TimKiem(string ten)
    {
        ArrayList ket_qua = new ArrayList();
        ten = ten.Trim();
        foreach (Payroll bang_luong in danh_sach)
            if (bang_luong.EmployeeName.Contains(ten, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(bang_luong);
        return ket_qua;
    }

    public bool KiemTraTrungMa(string ma)
    {
        foreach (Payroll bang_luong in danh_sach)
        {
            if (bang_luong.Id == ma)
                return true;
        }
        return false;
    }

    private int TimViTri(string ma)
    {
        for (int chi_so = 0; chi_so < danh_sach.Count; chi_so++)
        {
            Payroll bang_luong = (Payroll)danh_sach[chi_so]!;
            if (bang_luong.Id == ma)
                return chi_so;
        }
        throw new InvalidOperationException("Không tìm thấy bảng lương cần sửa hoặc xóa.");
    }

    private void KiemTraViTri(int vi_tri, string ma)
    {
        if (vi_tri < 0 || vi_tri >= danh_sach.Count)
            throw new ArgumentException("Vị trí bảng lương không hợp lệ.");
        Payroll bang_luong_cu = (Payroll)danh_sach[vi_tri]!;
        if (bang_luong_cu.Id != ma)
            throw new ArgumentException("Không được thay đổi mã bảng lương khi sửa.");
    }
}
