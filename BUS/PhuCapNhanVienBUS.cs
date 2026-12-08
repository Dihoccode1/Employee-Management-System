using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS phụ cấp nhân viên: kiểm tra dữ liệu rồi chuyển cho DAO đọc/ghi SQL Server.
// Task<T> biểu diễn kết quả sẽ có sau khi thao tác bất đồng bộ hoàn tất.
// Tên kiểu dữ liệu và thuộc tính như Employee_ID/MaNhanVien dùng chung với DAO nên giữ nguyên.
public sealed class PhuCapNhanVienBUS
{
    public CompanyAllowanceBUS CompanyAllowance => new(new CompanyAllowanceDAO(du_lieu_tinh_luong_dao.ConnectionFactory));
    private readonly PhuCapNhanVienDAO phu_cap_dao;
    private readonly SeniorityAllowanceRuleDAO quy_dinh_dao;
    private readonly PayrollInputsDAO du_lieu_tinh_luong_dao;
    // Giống dssv trong mẫu: giữ danh sách đã đọc để tìm kiếm và cập nhật sau khi lưu.
    private ArrayList danh_sach = new ArrayList();

    // Hàm khởi tạo nhận ba DAO từ BoTaoDichVu và giữ lại để các hàm bên dưới sử dụng.
    public PhuCapNhanVienBUS(PhuCapNhanVienDAO phu_cap_dao,
        SeniorityAllowanceRuleDAO quy_dinh_dao, PayrollInputsDAO du_lieu_tinh_luong_dao)
    {
        this.phu_cap_dao = phu_cap_dao;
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
        danh_sach = new ArrayList(phu_cap_dao.DocDanhSach());
    }

    // THÊM: kiểm tra, ghi SQL để lấy mã tự sinh rồi thêm đối tượng vào ArrayList.
    public void Them(EmployeeAllowance phu_cap)
    {
        KiemTraVaChuanHoa(phu_cap);
        if (KiemTraTrungMa(phu_cap.Id))
            throw new ArgumentException("Trùng mã phụ cấp.");
        if (!string.IsNullOrEmpty(phu_cap.Id))
            throw new ArgumentException("Thêm phụ cấp mới phải để trống mã.");
        phu_cap.Id = phu_cap_dao.Them(phu_cap);
        danh_sach.Add(phu_cap);
    }

    // SỬA: nhận vị trí và đối tượng mới, giống sua(vitri, sv) trong mẫu.
    public void Sua(int vi_tri, EmployeeAllowance phu_cap)
    {
        KiemTraVaChuanHoa(phu_cap);
        KiemTraViTri(vi_tri, phu_cap.Id);
        phu_cap_dao.Sua(phu_cap);
        danh_sach.RemoveAt(vi_tri);
        danh_sach.Insert(vi_tri, phu_cap);
    }

    // XÓA: nhận đối tượng, xóa SQL thành công rồi mới bỏ khỏi danh sách.
    public void Xoa(EmployeeAllowance phu_cap)
    {
        int vi_tri = TimViTri(phu_cap.Id);
        phu_cap_dao.Xoa(phu_cap.Id);
        danh_sach.RemoveAt(vi_tri);
    }

    // Đọc danh sách phụ cấp nhân viên qua DAO.
    public async Task<List<EmployeeAllowance>> LayDanhSachAsync()
    {
        List<EmployeeAllowance> ket_qua = await phu_cap_dao.DocDanhSachAsync();
        danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem mã PCNV kế tiếp, chưa lưu và chưa tiêu thụ mã.
    public Task<string> XemMaKeTiepAsync()
    {
        return phu_cap_dao.XemMaKeTiepAsync();
    }

    // Lấy các quy định để người dùng chọn khi lập phụ cấp.
    public Task<List<SeniorityAllowanceRule>> LayQuyDinhPhuCapAsync()
    {
        return quy_dinh_dao.GetAllAsync();
    }

    // Trả mã/tên dự án để điền danh sách chọn trên màn hình.
    public Task<List<LookupItem>> LayDuAnAsync()
    {
        return du_lieu_tinh_luong_dao.GetProjectsAsync();
    }

    // Phần nối với Web/WinForms; gọi đúng các hàm đơn giản ở trên trên luồng nền.
    public async Task<string> ThemAsync(EmployeeAllowance phu_cap)
    {
        await Task.Run(() => Them(phu_cap));
        return phu_cap.Id;
    }

    public async Task<string> SuaAsync(EmployeeAllowance phu_cap)
    {
        ArgumentNullException.ThrowIfNull(phu_cap);
        PositiveId(phu_cap.Id, "khoản phụ cấp cần sửa");
        await LayDanhSachAsync();
        int vi_tri = TimViTri(phu_cap.Id);
        await Task.Run(() => Sua(vi_tri, phu_cap));
        return phu_cap.Id;
    }

    public async Task XoaAsync(string ma)
    {
        PositiveId(ma, "khoản phụ cấp");
        await LayDanhSachAsync();
        EmployeeAllowance phu_cap = (EmployeeAllowance)danh_sach[TimViTri(ma)]!;
        await Task.Run(() => Xoa(phu_cap));
    }

    // TÌM KIẾM: trả danh sách phụ cấp có tên nhân viên chứa từ cần tìm.
    public ArrayList TimKiem(string ten)
    {
        ArrayList ket_qua = new ArrayList();
        ten = ten.Trim();
        foreach (EmployeeAllowance phu_cap in danh_sach)
            if (phu_cap.EmployeeName.Contains(ten, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(phu_cap);
        return ket_qua;
    }

    // Kiểm tra mã đã có trong danh sách, dùng để phát hiện trùng mã khi thêm.
    public bool KiemTraTrungMa(string ma)
    {
        foreach (EmployeeAllowance phu_cap in danh_sach)
        {
            if (phu_cap.Id == ma)
                return true;
        }
        return false;
    }

    // Tìm vị trí khi giao diện chỉ truyền mã bản ghi.
    private int TimViTri(string ma)
    {
        for (int chi_so = 0; chi_so < danh_sach.Count; chi_so++)
        {
            EmployeeAllowance phu_cap = (EmployeeAllowance)danh_sach[chi_so]!;
            if (phu_cap.Id == ma)
                return chi_so;
        }
        throw new InvalidOperationException("Không tìm thấy khoản phụ cấp cần sửa hoặc xóa.");
    }

    // Sửa đúng dòng đang chọn, không cho đổi mã của bản ghi.
    private void KiemTraViTri(int vi_tri, string ma)
    {
        if (vi_tri < 0 || vi_tri >= danh_sach.Count)
            throw new ArgumentException("Vị trí phụ cấp không hợp lệ.");
        EmployeeAllowance ban_ghi_cu = (EmployeeAllowance)danh_sach[vi_tri]!;
        if (ban_ghi_cu.Id != ma)
            throw new ArgumentException("Không được đổi mã khi sửa phụ cấp.");
    }

    // Dùng chung cho Thêm và Sửa: kiểm tra và làm sạch dữ liệu trước khi ghi SQL.
    private static void KiemTraVaChuanHoa(EmployeeAllowance phu_cap)
    {
        ArgumentNullException.ThrowIfNull(phu_cap);
        PositiveId(phu_cap.EmployeeId, "nhân viên");
        PositiveId(phu_cap.AllowanceRuleId, "quy định phụ cấp");
        // Dấu ?. cho phép ngày kết thúc trống; nếu có ngày thì phải từ ngày bắt đầu trở đi.
        if (phu_cap.EndDate?.Date < phu_cap.StartDate.Date)
            throw new ArgumentException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        // KiemTraSo kiểm tra tiền không âm, không vượt giới hạn và có tối đa hai số thập phân.
        Number(phu_cap.AllowanceAmount, "Số tiền phụ cấp", MaximumMoney);
        // Chuẩn hóa nội dung trên đối tượng, giống cách gán thuộc tính trong mẫu.
        phu_cap.Reason = CleanText(phu_cap.Reason, "Lý do", 500);
        phu_cap.PaymentStatus = CleanText(phu_cap.PaymentStatus, "Trạng thái chi trả", 50, true);
    }
}
