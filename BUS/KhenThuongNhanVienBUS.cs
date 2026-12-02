using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS khen thưởng nhân viên: kiểm tra thông tin thưởng rồi gọi DAO đọc/ghi dữ liệu.
// Async là hàm bất đồng bộ; await chờ kết quả mà không chặn luồng giao diện.
public sealed class KhenThuongNhanVienBUS
{
    private readonly KhenThuongNhanVienDAO _dao_khen_thuong;
    private readonly RewardRuleDao _dao_quy_dinh;
    private readonly PayrollInputsDao _dao_du_lieu_luong;
    // Danh sách trong bộ nhớ, tương tự dssv của mẫu quản lý sinh viên.
    private ArrayList _danh_sach = new ArrayList();

    // Nhận DAO từ ServiceFactory; BUS dùng DAO để truy cập dữ liệu, không viết SQL tại đây.
    public KhenThuongNhanVienBUS(KhenThuongNhanVienDAO dao_khen_thuong,
        RewardRuleDao dao_quy_dinh, PayrollInputsDao dao_du_lieu_luong)
    {
        _dao_khen_thuong = dao_khen_thuong;
        _dao_quy_dinh = dao_quy_dinh;
        _dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // Đọc danh sách các khoản thưởng nhân viên.
    public async Task<List<EmployeeReward>> LayDanhSachAsync()
    {
        List<EmployeeReward> ket_qua = await _dao_khen_thuong.DocDanhSachAsync();
        _danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem trước mã KT kế tiếp; SQL Server cấp mã khi lưu.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _dao_khen_thuong.XemMaTiepTheoAsync();
    }

    // Lấy danh sách quy định để điền vào ô chọn quy định thưởng.
    public Task<List<RewardRule>> LayQuyDinhThuongAsync()
    {
        return _dao_quy_dinh.GetAllAsync();
    }

    // Lấy mã/tên dự án, dùng khi lập khoản thưởng gắn với dự án.
    public Task<List<Lookup>> LayDanhSachDuAnAsync()
    {
        return _dao_du_lieu_luong.GetProjectsAsync();
    }

    // HÀM 1 - THÊM: chỉ nhận khoản thưởng chưa có mã; trả mã KT do SQL Server cấp.
    public async Task<string> ThemAsync(EmployeeReward khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        if (khen_thuong.Id != string.Empty)
            throw new ArgumentException("Thêm khen thưởng mới phải để trống mã.");
        EmployeeReward thuong_hop_le = await KiemTraVaChuanHoaAsync(khen_thuong);
        string ma = await _dao_khen_thuong.ThemAsync(thuong_hop_le);
        _danh_sach.Add(thuong_hop_le with { Id = ma }); // SQL lưu thành công mới thêm vào danh sách.
        return ma;
    }

    // HÀM 2 - SỬA: mã phải được chọn; kiểm tra xong mới cập nhật và trả lại mã đó.
    public async Task<string> SuaAsync(EmployeeReward khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        PositiveId(khen_thuong.Id, "khoản thưởng cần sửa"); // Ngăn sửa với mã rỗng.
        EmployeeReward thuong_hop_le = await KiemTraVaChuanHoaAsync(khen_thuong);
        string ma = await _dao_khen_thuong.SuaAsync(thuong_hop_le);
        CapNhatDanhSach(thuong_hop_le);
        return ma;
    }

    // HÀM 3 - XÓA: nhận mã khoản thưởng, kiểm tra không trống rồi yêu cầu DAO xóa.
    public async Task XoaAsync(string ma_khen_thuong)
    {
        if (string.IsNullOrWhiteSpace(ma_khen_thuong))
            throw new ArgumentException("Hãy chọn khoản thưởng.");
        await _dao_khen_thuong.XoaAsync(ma_khen_thuong);
        XoaKhoiDanhSach(ma_khen_thuong);
    }

    // HÀM 4 - TÌM KIẾM: duyệt ArrayList đã đọc, thấy mã thì trả true, không thấy trả false.
    public bool TimKiem(string ma)
    {
        foreach (EmployeeReward khen_thuong in _danh_sach)
        {
            if (khen_thuong.Id == ma)
                return true;
        }
        return false;
    }

    // Giống sửa sinh viên trong mẫu: tìm bản cũ rồi thay bằng bản mới.
    private void CapNhatDanhSach(EmployeeReward thuong_moi)
    {
        for (int i = 0; i < _danh_sach.Count; i++)
        {
            EmployeeReward thuong_cu = (EmployeeReward)_danh_sach[i]!;
            if (thuong_cu.Id == thuong_moi.Id)
            {
                _danh_sach[i] = thuong_moi;
                return;
            }
        }
        _danh_sach.Add(thuong_moi);
    }

    // Chỉ cập nhật danh sách sau khi lệnh xóa SQL hoàn tất.
    private void XoaKhoiDanhSach(string ma)
    {
        for (int i = _danh_sach.Count - 1; i >= 0; i--)
        {
            EmployeeReward khen_thuong = (EmployeeReward)_danh_sach[i]!;
            if (khen_thuong.Id == ma)
                _danh_sach.RemoveAt(i);
        }
    }

    // Dùng chung cho Thêm và Sửa: kiểm tra số tiền, quy định, ngày thưởng và chuỗi nhập.
    private async Task<EmployeeReward> KiemTraVaChuanHoaAsync(EmployeeReward khen_thuong)
    {
        PositiveId(khen_thuong.EmployeeId, "nhân viên");
        PositiveId(khen_thuong.RewardRuleId, "quy định thưởng");
        Number(khen_thuong.RewardAmount, "Số tiền thưởng", MaximumMoney);
        // Tìm quy định có mã đang chọn; nếu đã bị xóa thì dừng và báo lỗi.
        List<RewardRule> danh_sach_quy_dinh = await _dao_quy_dinh.GetAllAsync();
        RewardRule? quy_dinh = null;
        foreach (RewardRule muc in danh_sach_quy_dinh)
        {
            if (muc.Id == khen_thuong.RewardRuleId)
            {
                quy_dinh = muc;
                break;
            }
        }
        if (quy_dinh == null)
            throw new InvalidOperationException("Quy định thưởng không còn tồn tại.");
        // Không cho thưởng trước ngày quy định bắt đầu có hiệu lực.
        if (khen_thuong.RewardDate.Date < quy_dinh.EffectiveDate.Date)
            throw new ArgumentException("Ngày thưởng phải từ ngày áp dụng quy định trở đi.");

        // Trả bản sao đã làm sạch cho hàm Thêm/Sửa; ở đây chưa ghi database.
        return khen_thuong with
        {
            Reason = CleanText(khen_thuong.Reason, "Lý do", 500),
            PaymentStatus = CleanText(khen_thuong.PaymentStatus, "Trạng thái chi trả", 50, true)
        };
    }
}
