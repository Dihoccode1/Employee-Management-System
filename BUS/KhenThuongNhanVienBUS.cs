using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS khen thưởng nhân viên: kiểm tra thông tin thưởng rồi gọi DAO đọc/ghi dữ liệu.
// Async là hàm bất đồng bộ; await chờ kết quả mà không chặn luồng giao diện.
public sealed class KhenThuongNhanVienBUS
{
    private readonly KhenThuongNhanVienDAO khen_thuong_dao;
    private readonly RewardRuleDAO quy_dinh_dao;
    private readonly PayrollInputsDAO du_lieu_tinh_luong_dao;
    // Danh sách trong bộ nhớ, tương tự dssv của mẫu quản lý sinh viên.
    private ArrayList danh_sach = new ArrayList();

    // Nhận DAO từ BoTaoDichVu; BUS dùng DAO để truy cập dữ liệu, không viết SQL tại đây.
    public KhenThuongNhanVienBUS(KhenThuongNhanVienDAO khen_thuong_dao,
        RewardRuleDAO quy_dinh_dao, PayrollInputsDAO du_lieu_tinh_luong_dao)
    {
        this.khen_thuong_dao = khen_thuong_dao;
        this.quy_dinh_dao = quy_dinh_dao;
        this.du_lieu_tinh_luong_dao = du_lieu_tinh_luong_dao;
    }

    // Giống DsSV trong mẫu: danh sách đã đọc vào BUS.
    public ArrayList DanhSach
    {
        get { return danh_sach; }
    }

    // ĐỌC: gọi DAO rồi nạp ArrayList, giống doc_dssv().
    public void DocDanhSach()
    {
        danh_sach = new ArrayList(khen_thuong_dao.DocDanhSach());
    }

    // THÊM: kiểm tra, ghi SQL để lấy mã tự sinh rồi thêm đối tượng vào ArrayList.
    public void Them(EmployeeReward khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        CreationPeriodValidation.Day(khen_thuong.RewardDate,"Ngày thưởng");
        KiemTraVaChuanHoa(khen_thuong);
        if (KiemTraTrungMa(khen_thuong.Id))
            throw new ArgumentException("Trùng mã khen thưởng.");
        if (!string.IsNullOrEmpty(khen_thuong.Id))
            throw new ArgumentException("Thêm khen thưởng mới phải để trống mã.");
        khen_thuong.Id = khen_thuong_dao.Them(khen_thuong);
        danh_sach.Add(khen_thuong);
    }

    // SỬA: nhận vị trí và đối tượng mới, giống sua(vitri, sv) trong mẫu.
    public void Sua(int vi_tri, EmployeeReward khen_thuong)
    {
        KiemTraVaChuanHoa(khen_thuong);
        KiemTraViTri(vi_tri, khen_thuong.Id);
        khen_thuong_dao.Sua(khen_thuong);
        danh_sach.RemoveAt(vi_tri);
        danh_sach.Insert(vi_tri, khen_thuong);
    }

    // XÓA: nhận đối tượng, xóa SQL thành công rồi mới bỏ khỏi danh sách.
    public void Xoa(EmployeeReward khen_thuong)
    {
        int vi_tri = TimViTri(khen_thuong.Id);
        khen_thuong_dao.Xoa(khen_thuong.Id);
        danh_sach.RemoveAt(vi_tri);
    }

    // Đọc danh sách các khoản thưởng nhân viên.
    public async Task<List<EmployeeReward>> LayDanhSachAsync()
    {
        List<EmployeeReward> ket_qua = await khen_thuong_dao.DocDanhSachAsync();
        danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem trước mã KT kế tiếp; SQL Server cấp mã khi lưu.
    public Task<string> XemMaKeTiepAsync()
    {
        return khen_thuong_dao.XemMaKeTiepAsync();
    }

    // Lấy danh sách quy định để điền vào ô chọn quy định thưởng.
    public Task<List<RewardRule>> LayQuyDinhThuongAsync()
    {
        return quy_dinh_dao.GetAllAsync();
    }

    // Lấy mã/tên dự án, dùng khi lập khoản thưởng gắn với dự án.
    public Task<List<LookupItem>> LayDuAnAsync()
    {
        return du_lieu_tinh_luong_dao.GetProjectsAsync();
    }

    // Phần nối với Web/WinForms; gọi đúng các hàm đơn giản ở trên trên luồng nền.
    public async Task<string> ThemAsync(EmployeeReward khen_thuong)
    {
        await Task.Run(() => Them(khen_thuong));
        return khen_thuong.Id;
    }

    public async Task<string> SuaAsync(EmployeeReward khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        PositiveId(khen_thuong.Id, "khoản khen thưởng cần sửa");
        await LayDanhSachAsync();
        int vi_tri = TimViTri(khen_thuong.Id);
        await Task.Run(() => Sua(vi_tri, khen_thuong));
        return khen_thuong.Id;
    }

    public async Task XoaAsync(string ma)
    {
        PositiveId(ma, "khoản khen thưởng");
        await LayDanhSachAsync();
        EmployeeReward khen_thuong = (EmployeeReward)danh_sach[TimViTri(ma)]!;
        await Task.Run(() => Xoa(khen_thuong));
    }

    // TÌM KIẾM: trả danh sách khen thưởng có tên nhân viên chứa từ cần tìm.
    public ArrayList TimKiem(string ten)
    {
        ArrayList ket_qua = new ArrayList();
        ten = ten.Trim();
        foreach (EmployeeReward khen_thuong in danh_sach)
            if (khen_thuong.EmployeeName.Contains(ten, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(khen_thuong);
        return ket_qua;
    }

    // Kiểm tra mã đã có trong danh sách, dùng để phát hiện trùng mã khi thêm.
    public bool KiemTraTrungMa(string ma)
    {
        foreach (EmployeeReward khen_thuong in danh_sach)
        {
            if (khen_thuong.Id == ma)
                return true;
        }
        return false;
    }

    // Tìm vị trí khi giao diện chỉ truyền mã bản ghi.
    private int TimViTri(string ma)
    {
        for (int chi_so = 0; chi_so < danh_sach.Count; chi_so++)
        {
            EmployeeReward khen_thuong = (EmployeeReward)danh_sach[chi_so]!;
            if (khen_thuong.Id == ma)
                return chi_so;
        }
        throw new InvalidOperationException("Không tìm thấy khoản khen thưởng cần sửa hoặc xóa.");
    }

    // Sửa đúng dòng đang chọn, không cho đổi mã của bản ghi.
    private void KiemTraViTri(int vi_tri, string ma)
    {
        if (vi_tri < 0 || vi_tri >= danh_sach.Count)
            throw new ArgumentException("Vị trí khen thưởng không hợp lệ.");
        EmployeeReward ban_ghi_cu = (EmployeeReward)danh_sach[vi_tri]!;
        if (ban_ghi_cu.Id != ma)
            throw new ArgumentException("Không được đổi mã khi sửa khen thưởng.");
    }

    // Dùng chung cho Thêm và Sửa: kiểm tra số tiền, quy định, ngày thưởng và chuỗi nhập.
    private void KiemTraVaChuanHoa(EmployeeReward khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        PositiveId(khen_thuong.EmployeeId, "nhân viên");
        PositiveId(khen_thuong.RewardRuleId, "quy định thưởng");
        Number(khen_thuong.RewardAmount, "Số tiền thưởng", MaximumMoney);
        DateTime ngay_ap_dung = khen_thuong_dao.LayNgayApDungQuyDinh(khen_thuong.RewardRuleId);
        // Không cho thưởng trước ngày quy định bắt đầu có hiệu lực.
        if (khen_thuong.RewardDate.Date < ngay_ap_dung.Date)
            throw new ArgumentException("Ngày thưởng phải từ ngày áp dụng quy định trở đi.");

        // Làm sạch chuỗi trước khi lưu ở hàm Thêm/Sửa; ở đây chưa ghi cơ sở dữ liệu.
        khen_thuong.Reason = CleanText(khen_thuong.Reason, "Lý do", 500);
        khen_thuong.PaymentStatus = CleanText(khen_thuong.PaymentStatus, "Trạng thái chi trả", 50, true);
    }
}































