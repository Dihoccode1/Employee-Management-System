using System.Collections;
using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

// BUS phụ cấp nhân viên: kiểm tra dữ liệu rồi chuyển cho DAO đọc/ghi SQL Server.
// Task<T> biểu diễn kết quả sẽ có sau khi thao tác bất đồng bộ hoàn tất.
// Tên kiểu dữ liệu và thuộc tính như Employee_ID/MaNhanVien dùng chung với DAO nên giữ nguyên.
public sealed class PhuCapNhanVienBUS
{
    private readonly PhuCapNhanVienDAO dao_phu_cap;
    private readonly QuyDinhPhuCapThamNienDAO dao_quy_dinh;
    private readonly DuLieuTinhLuongDAO dao_du_lieu_luong;
    // Giống dssv trong mẫu: giữ danh sách đã đọc để tìm kiếm và cập nhật sau khi lưu.
    private ArrayList danh_sach = new ArrayList();

    // Hàm khởi tạo nhận ba DAO từ BoTaoDichVu và giữ lại để các hàm bên dưới sử dụng.
    public PhuCapNhanVienBUS(PhuCapNhanVienDAO dao_phu_cap,
        QuyDinhPhuCapThamNienDAO dao_quy_dinh, DuLieuTinhLuongDAO dao_du_lieu_luong)
    {
        this.dao_phu_cap = dao_phu_cap;
        this.dao_quy_dinh = dao_quy_dinh;
        this.dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // Giống DsSV trong mẫu: danh sách đã đọc vào BUS.
    public ArrayList DanhSach
    {
        get { return danh_sach; }
    }

    // ĐỌC: gọi DAO rồi nạp ArrayList, giống doc_dssv().
    public void DocDanhSach()
    {
        danh_sach = new ArrayList(dao_phu_cap.DocDanhSach());
    }

    // THÊM: kiểm tra, ghi SQL để lấy mã tự sinh rồi thêm đối tượng vào ArrayList.
    public void Them(PhuCapNhanVien phu_cap)
    {
        KiemTraVaChuanHoa(phu_cap);
        if (TonTaiMa(phu_cap.Ma))
            throw new ArgumentException("Trùng mã phụ cấp.");
        if (!string.IsNullOrEmpty(phu_cap.Ma))
            throw new ArgumentException("Thêm phụ cấp mới phải để trống mã.");
        phu_cap.Ma = dao_phu_cap.Them(phu_cap);
        danh_sach.Add(phu_cap);
    }

    // SỬA: nhận vị trí và đối tượng mới, giống sua(vitri, sv) trong mẫu.
    public void Sua(int vi_tri, PhuCapNhanVien phu_cap)
    {
        KiemTraVaChuanHoa(phu_cap);
        KiemTraViTri(vi_tri, phu_cap.Ma);
        dao_phu_cap.Sua(phu_cap);
        danh_sach.RemoveAt(vi_tri);
        danh_sach.Insert(vi_tri, phu_cap);
    }

    // XÓA: nhận đối tượng, xóa SQL thành công rồi mới bỏ khỏi danh sách.
    public void Xoa(PhuCapNhanVien phu_cap)
    {
        int vi_tri = TimViTri(phu_cap.Ma);
        dao_phu_cap.Xoa(phu_cap.Ma);
        danh_sach.RemoveAt(vi_tri);
    }

    // Đọc danh sách phụ cấp nhân viên qua DAO.
    public async Task<List<PhuCapNhanVien>> LayDanhSachAsync()
    {
        List<PhuCapNhanVien> ket_qua = await dao_phu_cap.DocDanhSachAsync();
        danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem mã PCNV kế tiếp, chưa lưu và chưa tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return dao_phu_cap.XemMaTiepTheoAsync();
    }

    // Lấy các quy định để người dùng chọn khi lập phụ cấp.
    public Task<List<QuyDinhPhuCapThamNien>> LayQuyDinhPhuCapAsync()
    {
        return dao_quy_dinh.LayDanhSachAsync();
    }

    // Trả mã/tên dự án để điền danh sách chọn trên màn hình.
    public Task<List<MucTraCuu>> LayDanhSachDuAnAsync()
    {
        return dao_du_lieu_luong.LayDuAnAsync();
    }

    // Phần nối với Web/WinForms; gọi đúng các hàm đơn giản ở trên trên luồng nền.
    public async Task<string> ThemAsync(PhuCapNhanVien phu_cap)
    {
        await Task.Run(() => Them(phu_cap));
        return phu_cap.Ma;
    }

    public async Task<string> SuaAsync(PhuCapNhanVien phu_cap)
    {
        ArgumentNullException.ThrowIfNull(phu_cap);
        KiemTraMaBatBuoc(phu_cap.Ma, "khoản phụ cấp cần sửa");
        await LayDanhSachAsync();
        int vi_tri = TimViTri(phu_cap.Ma);
        await Task.Run(() => Sua(vi_tri, phu_cap));
        return phu_cap.Ma;
    }

    public async Task XoaAsync(string ma)
    {
        KiemTraMaBatBuoc(ma, "khoản phụ cấp");
        await LayDanhSachAsync();
        PhuCapNhanVien phu_cap = (PhuCapNhanVien)danh_sach[TimViTri(ma)]!;
        await Task.Run(() => Xoa(phu_cap));
    }

    // TÌM KIẾM: trả danh sách phụ cấp có tên nhân viên chứa từ cần tìm.
    public ArrayList TimKiem(string ten)
    {
        ArrayList ket_qua = new ArrayList();
        ten = ten.Trim();
        foreach (PhuCapNhanVien phu_cap in danh_sach)
            if (phu_cap.TenNhanVien.Contains(ten, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(phu_cap);
        return ket_qua;
    }

    // Kiểm tra mã đã có trong danh sách, dùng để phát hiện trùng mã khi thêm.
    public bool TonTaiMa(string ma)
    {
        foreach (PhuCapNhanVien phu_cap in danh_sach)
        {
            if (phu_cap.Ma == ma)
                return true;
        }
        return false;
    }

    // Tìm vị trí khi giao diện chỉ truyền mã bản ghi.
    private int TimViTri(string ma)
    {
        for (int i = 0; i < danh_sach.Count; i++)
        {
            PhuCapNhanVien phu_cap = (PhuCapNhanVien)danh_sach[i]!;
            if (phu_cap.Ma == ma)
                return i;
        }
        throw new InvalidOperationException("Không tìm thấy khoản phụ cấp cần sửa hoặc xóa.");
    }

    // Sửa đúng dòng đang chọn, không cho đổi mã của bản ghi.
    private void KiemTraViTri(int vi_tri, string ma)
    {
        if (vi_tri < 0 || vi_tri >= danh_sach.Count)
            throw new ArgumentException("Vị trí phụ cấp không hợp lệ.");
        PhuCapNhanVien ban_ghi_cu = (PhuCapNhanVien)danh_sach[vi_tri]!;
        if (ban_ghi_cu.Ma != ma)
            throw new ArgumentException("Không được đổi mã khi sửa phụ cấp.");
    }

    // Dùng chung cho Thêm và Sửa: kiểm tra và làm sạch dữ liệu trước khi ghi SQL.
    private static void KiemTraVaChuanHoa(PhuCapNhanVien phu_cap)
    {
        ArgumentNullException.ThrowIfNull(phu_cap);
        KiemTraMaBatBuoc(phu_cap.MaNhanVien, "nhân viên");
        KiemTraMaBatBuoc(phu_cap.MaQuyDinhPhuCap, "quy định phụ cấp");
        // Dấu ?. cho phép ngày kết thúc trống; nếu có ngày thì phải từ ngày bắt đầu trở đi.
        if (phu_cap.NgayKetThuc?.Date < phu_cap.NgayBatDau.Date)
            throw new ArgumentException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        // KiemTraSo kiểm tra tiền không âm, không vượt giới hạn và có tối đa hai số thập phân.
        KiemTraSo(phu_cap.SoTienPhuCap, "Số tiền phụ cấp", ToiDaTien);
        // Chuẩn hóa nội dung trên đối tượng, giống cách gán thuộc tính trong mẫu.
        phu_cap.LyDo = LamSachChuoi(phu_cap.LyDo, "Lý do", 500);
        phu_cap.TrangThaiChiTra = LamSachChuoi(phu_cap.TrangThaiChiTra, "Trạng thái chi trả", 50, true);
    }
}
