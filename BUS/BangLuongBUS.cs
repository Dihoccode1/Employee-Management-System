using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS bảng lương: đọc công, lương cơ bản, thưởng, phụ cấp để tính lương và gọi DAO lưu.
// Các thuộc tính của Payroll giữ tên dùng chung với DAO và giao diện.
public sealed class BangLuongBUS
{
    private readonly BangLuongDAO _dao_bang_luong;
    private readonly MonthlyAttendanceDao _dao_cham_cong_thang;
    private readonly PayrollInputsDao _dao_du_lieu_luong;
    // Tương tự dssv trong mẫu: mỗi BUS giữ danh sách bảng lương của lần đọc gần nhất.
    private ArrayList _danh_sach = new ArrayList();

    // Nhận DAO từ ServiceFactory; mỗi DAO chịu trách nhiệm đọc/ghi nhóm dữ liệu tương ứng.
    public BangLuongBUS(BangLuongDAO dao_bang_luong, MonthlyAttendanceDao dao_cham_cong_thang,
        PayrollInputsDao dao_du_lieu_luong)
    {
        _dao_bang_luong = dao_bang_luong;
        _dao_cham_cong_thang = dao_cham_cong_thang;
        _dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // Đọc danh sách bảng lương đã lưu, không tính lại các bản ghi.
    public async Task<List<Payroll>> LayDanhSachAsync()
    {
        List<Payroll> ket_qua = await _dao_bang_luong.DocDanhSachAsync();
        _danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem mã BL kế tiếp; việc xem chưa tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _dao_bang_luong.XemMaTiepTheoAsync();
    }

    // Lấy các bản công tháng để chọn kỳ lập bảng lương.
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

        // Bước 2: lấy công tháng; nếu không còn bản ghi thì báo lỗi bằng if.
        MonthlyAttendance? cham_cong = await _dao_cham_cong_thang.GetByIdAsync(ma_cham_cong_thang);
        if (cham_cong == null)
            throw new InvalidOperationException("Bản chấm công tháng không còn tồn tại.");
        var ky_luong = MonthRange(cham_cong.Month, cham_cong.Year); // Kiểm tra tháng/năm hợp lệ.
        DateTime ngay_dau_thang = ky_luong.StartDate;
        DateTime ngay_cuoi_thang = ky_luong.EndDate;
        if (cham_cong.StandardWorkDays <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");

        // Bước 3: đọc lương hiện hành trong hồ sơ và các khoản phụ cấp, thưởng giao với kỳ.
        decimal? luong_trong_ho_so = await _dao_du_lieu_luong.GetBaseSalaryAsync(cham_cong.EmployeeId);
        if (luong_trong_ho_so == null)
            throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên để lấy lương cơ bản.");
        decimal luong_co_ban = luong_trong_ho_so.Value;
        List<EmployeeSeniorityAllowance> danh_sach_phu_cap = await _dao_du_lieu_luong.GetAllowancesAsync(cham_cong.EmployeeId, ngay_dau_thang, ngay_cuoi_thang);
        List<EmployeeReward> danh_sach_thuong = await _dao_du_lieu_luong.GetRewardsAsync(cham_cong.EmployeeId, ngay_dau_thang, ngay_cuoi_thang);

        // Bước 4: dùng foreach và if/else để cộng tiền từng nhóm, giống cách duyệt trong mẫu.
        decimal phu_cap_tham_nien = 0, phu_cap_du_an = 0;
        foreach (EmployeeSeniorityAllowance phu_cap in danh_sach_phu_cap)
        {
            if (phu_cap.ProjectId == null)
                phu_cap_tham_nien += phu_cap.AllowanceAmount;
            else
                phu_cap_du_an += phu_cap.AllowanceAmount;
        }
        decimal thuong_le_tet = 0, thuong_du_an = 0;
        foreach (EmployeeReward thuong in danh_sach_thuong)
        {
            if (thuong.ProjectId == null)
                thuong_le_tet += thuong.RewardAmount;
            else
                thuong_du_an += thuong.RewardAmount;
        }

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

    // HÀM 1 - THÊM: nhận công tháng và tiền nhập; tính lương rồi INSERT, trả mã BL mới.
    public async Task<string> ThemAsync(string ma_cham_cong_thang, decimal phu_cap_chuc_vu,
        decimal tien_phat, string trang_thai)
    {
        // Hàm tính lương thực hiện kiểm tra và tính từ dữ liệu nguồn trước khi lưu.
        Payroll bang_luong = await TinhLuongAsync(ma_cham_cong_thang, phu_cap_chuc_vu, tien_phat, trang_thai);
        string ma = await _dao_bang_luong.ThemAsync(bang_luong with { Id = string.Empty });
        _danh_sach.Add(bang_luong with { Id = ma }); // Lưu SQL thành công rồi mới thêm danh sách.
        return ma;
    }

    // HÀM 2 - SỬA: nhận thêm mã bảng lương, tính lại rồi UPDATE đúng bản ghi đó.
    public async Task<string> SuaAsync(string ma_bang_luong, string ma_cham_cong_thang,
        decimal phu_cap_chuc_vu, decimal tien_phat, string trang_thai)
    {
        PositiveId(ma_bang_luong, "bảng lương cần sửa"); // Mã rỗng không được chuyển thành thêm.
        Payroll bang_luong = await TinhLuongAsync(ma_cham_cong_thang, phu_cap_chuc_vu, tien_phat, trang_thai);
        bang_luong = bang_luong with { Id = ma_bang_luong };
        string ma = await _dao_bang_luong.SuaAsync(bang_luong);
        CapNhatDanhSach(bang_luong);
        return ma;
    }

    // HÀM 3 - XÓA: nhận mã bảng lương, kiểm tra không trống rồi yêu cầu DAO xóa.
    public async Task XoaAsync(string ma_bang_luong)
    {
        if (string.IsNullOrWhiteSpace(ma_bang_luong))
            throw new ArgumentException("Hãy chọn bảng lương.");
        await _dao_bang_luong.XoaAsync(ma_bang_luong);
        XoaKhoiDanhSach(ma_bang_luong);
    }

    // HÀM 4 - TÌM KIẾM: giống timkiem(ma) của mẫu, chỉ xét danh sách đã đọc vào BUS.
    public bool TimKiem(string ma)
    {
        foreach (Payroll bang_luong in _danh_sach)
        {
            if (bang_luong.Id == ma)
                return true;
        }
        return false;
    }

    // Thay đúng vị trí của bản ghi vừa sửa; giữ mã và thứ tự của danh sách.
    private void CapNhatDanhSach(Payroll bang_luong_moi)
    {
        for (int i = 0; i < _danh_sach.Count; i++)
        {
            Payroll bang_luong_cu = (Payroll)_danh_sach[i]!;
            if (bang_luong_cu.Id == bang_luong_moi.Id)
            {
                _danh_sach[i] = bang_luong_moi;
                return;
            }
        }
        _danh_sach.Add(bang_luong_moi);
    }

    // Chỉ xóa khỏi ArrayList khi việc xóa SQL Server đã hoàn tất.
    private void XoaKhoiDanhSach(string ma)
    {
        for (int i = _danh_sach.Count - 1; i >= 0; i--)
        {
            Payroll bang_luong = (Payroll)_danh_sach[i]!;
            if (bang_luong.Id == ma)
                _danh_sach.RemoveAt(i);
        }
    }
}
