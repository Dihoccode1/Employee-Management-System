using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS khen thưởng nhân viên: kiểm tra thông tin thưởng rồi gọi DAO đọc/ghi dữ liệu.
// Async là hàm bất đồng bộ; await chờ kết quả mà không chặn luồng giao diện.
public sealed class EmployeeRewardService
{
    private readonly EmployeeRewardDao _dao_khen_thuong;
    private readonly RewardRuleDao _dao_quy_dinh;
    private readonly PayrollInputsDao _dao_du_lieu_luong;

    // Nhận DAO từ ServiceFactory; BUS dùng DAO để truy cập dữ liệu, không viết SQL tại đây.
    public EmployeeRewardService(EmployeeRewardDao dao_khen_thuong,
        RewardRuleDao dao_quy_dinh, PayrollInputsDao dao_du_lieu_luong)
    {
        _dao_khen_thuong = dao_khen_thuong;
        _dao_quy_dinh = dao_quy_dinh;
        _dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // HÀM 1 (GetAllAsync): không nhận đầu vào; trả danh sách các khoản thưởng nhân viên.
    public Task<List<EmployeeReward>> LayDanhSachAsync()
    {
        return _dao_khen_thuong.GetAllAsync();
    }

    // HÀM 2 (GetNextIdPreviewAsync): xem trước mã KT kế tiếp; SQL Server cấp mã khi lưu.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _dao_khen_thuong.GetNextIdPreviewAsync();
    }

    // HÀM 3 (GetRewardRulesAsync): lấy danh sách quy định để điền vào ô chọn quy định thưởng.
    public Task<List<RewardRule>> LayQuyDinhThuongAsync()
    {
        return _dao_quy_dinh.GetAllAsync();
    }

    // HÀM 4 (GetProjectsAsync): lấy mã/tên dự án, dùng khi lập khoản thưởng gắn với dự án.
    public Task<List<Lookup>> LayDanhSachDuAnAsync()
    {
        return _dao_du_lieu_luong.GetProjectsAsync();
    }

    // Hàm nghiệp vụ bổ sung: nhận khoản thưởng; kiểm tra, lưu và trả mã bản ghi.
    public async Task<string> LuuAsync(EmployeeReward khen_thuong)
    {
        // Mã bản ghi có thể rỗng khi thêm; nhân viên, quy định và số tiền phải hợp lệ.
        RecordId(khen_thuong.Id);
        PositiveId(khen_thuong.EmployeeId, "nhân viên");
        PositiveId(khen_thuong.RewardRuleId, "quy định thưởng");
        Number(khen_thuong.RewardAmount, "Số tiền thưởng", MaximumMoney);
        // Tìm quy định có mã đang chọn; nếu đã bị xóa thì dừng và báo lỗi.
        var danh_sach_quy_dinh = await _dao_quy_dinh.GetAllAsync();
        var quy_dinh = danh_sach_quy_dinh.SingleOrDefault(quy_dinh => quy_dinh.Id == khen_thuong.RewardRuleId)
            ?? throw new InvalidOperationException("Quy định thưởng không còn tồn tại.");
        // Không cho thưởng trước ngày quy định bắt đầu có hiệu lực.
        if (khen_thuong.RewardDate.Date < quy_dinh.EffectiveDate.Date)
            throw new ArgumentException("Ngày thưởng phải từ ngày áp dụng quy định trở đi.");

        // Làm sạch lý do, trạng thái rồi gửi bản sao cho DAO lưu vào SQL Server.
        return await _dao_khen_thuong.SaveAsync(khen_thuong with
        {
            Reason = CleanText(khen_thuong.Reason, "Lý do", 500),
            PaymentStatus = CleanText(khen_thuong.PaymentStatus, "Trạng thái chi trả", 50, true)
        });
    }

    // HÀM 5 (DeleteAsync): kiểm tra mã khoản thưởng không trống rồi gọi DAO xóa.
    public Task XoaAsync(string ma_khen_thuong)
    {
        return _dao_khen_thuong.DeleteAsync(PositiveId(ma_khen_thuong, "khoản thưởng"));
    }
}
