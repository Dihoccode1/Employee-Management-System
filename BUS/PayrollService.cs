using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS bảng lương: đọc công, lương cơ bản, thưởng, phụ cấp để tính lương và gọi DAO lưu.
// Các thuộc tính của Payroll giữ tên dùng chung với DAO và giao diện.
public sealed class PayrollService
{
    private readonly PayrollDao _dao_bang_luong;
    private readonly MonthlyAttendanceDao _dao_cham_cong_thang;
    private readonly PayrollInputsDao _dao_du_lieu_luong;

    // Nhận DAO từ ServiceFactory; mỗi DAO chịu trách nhiệm đọc/ghi nhóm dữ liệu tương ứng.
    public PayrollService(PayrollDao dao_bang_luong, MonthlyAttendanceDao dao_cham_cong_thang,
        PayrollInputsDao dao_du_lieu_luong)
    {
        _dao_bang_luong = dao_bang_luong;
        _dao_cham_cong_thang = dao_cham_cong_thang;
        _dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // HÀM 1 (GetAllAsync): lấy danh sách bảng lương đã lưu, không tính lại các bản ghi.
    public Task<List<Payroll>> LayDanhSachAsync()
    {
        return _dao_bang_luong.GetAllAsync();
    }

    // HÀM 2 (GetNextIdPreviewAsync): xem mã BL kế tiếp; việc xem chưa tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _dao_bang_luong.GetNextIdPreviewAsync();
    }

    // HÀM 3 (GetMonthlyAttendanceAsync): lấy các bản công tháng để chọn kỳ lập bảng lương.
    public Task<List<MonthlyAttendance>> LayChamCongThangAsync()
    {
        return _dao_cham_cong_thang.GetAllAsync();
    }

    // Hàm nghiệp vụ bổ sung: đầu vào là mã công tháng, phụ cấp chức vụ, phạt và trạng thái.
    // Kết quả là một đối tượng Payroll để xem trước; hàm này chưa ghi vào database.
    public async Task<Payroll> TinhLuongAsync(string ma_cham_cong_thang, decimal phu_cap_chuc_vu,
        decimal tien_phat, string trang_thai)
    {
        // Bước 1: kiểm tra mã, số tiền và trạng thái nhận từ form.
        PositiveId(ma_cham_cong_thang, "bản chấm công tháng");
        Number(phu_cap_chuc_vu, "Phụ cấp chức vụ", MaximumMoney);
        Number(tien_phat, "Tiền phạt", MaximumMoney);
        trang_thai = CleanText(trang_thai, "Trạng thái bảng lương", 50, true);

        // Bước 2: lấy công tháng; await chờ DAO trả dữ liệu, ?? throw báo lỗi nếu không còn.
        var cham_cong = await _dao_cham_cong_thang.GetByIdAsync(ma_cham_cong_thang)
            ?? throw new InvalidOperationException("Bản chấm công tháng không còn tồn tại.");
        var (ngay_dau_thang, ngay_cuoi_thang) = MonthRange(cham_cong.Month, cham_cong.Year);
        if (cham_cong.StandardWorkDays <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");

        // Bước 3: đọc lương hiện hành trong hồ sơ và các khoản phụ cấp, thưởng giao với kỳ.
        decimal luong_co_ban = await _dao_du_lieu_luong.GetBaseSalaryAsync(cham_cong.EmployeeId)
            ?? throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên để lấy lương cơ bản.");
        var danh_sach_phu_cap = await _dao_du_lieu_luong.GetAllowancesAsync(cham_cong.EmployeeId, ngay_dau_thang, ngay_cuoi_thang);
        var danh_sach_thuong = await _dao_du_lieu_luong.GetRewardsAsync(cham_cong.EmployeeId, ngay_dau_thang, ngay_cuoi_thang);

        // Bước 4: Where lọc nhóm, Sum cộng tiền. Khoản có mã dự án được xếp vào nhóm dự án.
        decimal phu_cap_tham_nien = danh_sach_phu_cap.Where(phu_cap => phu_cap.ProjectId is null).Sum(phu_cap => phu_cap.AllowanceAmount);
        decimal phu_cap_du_an = danh_sach_phu_cap.Where(phu_cap => phu_cap.ProjectId is not null).Sum(phu_cap => phu_cap.AllowanceAmount);
        decimal thuong_le_tet = danh_sach_thuong.Where(thuong => thuong.ProjectId is null).Sum(thuong => thuong.RewardAmount);
        decimal thuong_du_an = danh_sach_thuong.Where(thuong => thuong.ProjectId is not null).Sum(thuong => thuong.RewardAmount);

        // Bước 5: lương theo công = lương cơ bản x công tính lương / công chuẩn; Round làm tròn 2 số lẻ.
        decimal luong_theo_cong = Round(luong_co_ban * (cham_cong.PayrollWorkDays / cham_cong.StandardWorkDays));
        // Thực nhận = lương theo công + mọi khoản thưởng/phụ cấp - tiền phạt.
        decimal luong_thuc_nhan = Round(luong_theo_cong + thuong_le_tet + thuong_du_an + phu_cap_chuc_vu +
            phu_cap_tham_nien + phu_cap_du_an - tien_phat);
        Number(luong_thuc_nhan, "Lương thực nhận", MaximumMoney);
        Number(phu_cap_du_an, "Tổng phụ cấp dự án", MaximumMoney);
        Number(phu_cap_tham_nien, "Tổng phụ cấp thâm niên", MaximumMoney);
        Number(thuong_le_tet, "Tổng thưởng lễ/Tết", MaximumMoney);
        Number(thuong_du_an, "Tổng thưởng dự án", MaximumMoney);

        // Bước 6: đóng gói kết quả; chưa gọi DAO lưu nên có thể dùng để xem trước.
        return new Payroll
        {
            EmployeeId = cham_cong.EmployeeId,
            EmployeeName = cham_cong.EmployeeName,
            // Một mã chỉ trỏ được một khoản phụ cấp; nhiều khoản thì để null nhưng vẫn cộng đủ tiền.
            AllowanceId = danh_sach_phu_cap.Count == 1 ? danh_sach_phu_cap[0].Id : null,
            MonthlyAttendanceId = cham_cong.Id,
            SalaryMonth = cham_cong.Month,
            SalaryYear = cham_cong.Year,
            SalaryQuarter = (cham_cong.Month - 1) / 3 + 1, // Tháng 1–3: quý 1; 4–6: quý 2; ...
            WorkDays = cham_cong.PayrollWorkDays,
            BaseSalary = luong_co_ban,
            HolidayBonus = thuong_le_tet,
            ProjectBonus = thuong_du_an,
            PositionAllowance = phu_cap_chuc_vu,
            SeniorityAllowance = phu_cap_tham_nien,
            ProjectAllowance = phu_cap_du_an,
            Penalty = tien_phat,
            NetSalary = luong_thuc_nhan,
            Status = trang_thai
        };
    }

    // HÀM 4 (SaveAsync): nhận dữ liệu nhập và trả mã bảng lương đã được SQL Server lưu.
    public async Task<string> LuuAsync(string ma_bang_luong, string ma_cham_cong_thang, decimal phu_cap_chuc_vu,
        decimal tien_phat, string trang_thai)
    {
        // 1. Kiểm tra mã: rỗng là thêm mới, có mã là cập nhật, null là không hợp lệ.
        RecordId(ma_bang_luong);
        // 2. Tính lại từ dữ liệu nguồn, không tin số lương thực nhận do giao diện truyền lên.
        var bang_luong = await TinhLuongAsync(ma_cham_cong_thang, phu_cap_chuc_vu, tien_phat, trang_thai);
        // 3. Gắn mã vào bản sao, gọi DAO lưu và trả mã kết quả cho giao diện.
        return await _dao_bang_luong.SaveAsync(bang_luong with { Id = ma_bang_luong });
    }

    // HÀM 5 (DeleteAsync): nhận mã bảng lương, kiểm tra không trống rồi yêu cầu DAO xóa.
    public Task XoaAsync(string ma_bang_luong)
    {
        return _dao_bang_luong.DeleteAsync(PositiveId(ma_bang_luong, "bảng lương"));
    }
}
