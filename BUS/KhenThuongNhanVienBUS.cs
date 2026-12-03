using System.Collections;
using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

// BUS khen thưởng nhân viên: kiểm tra thông tin thưởng rồi gọi DAO đọc/ghi dữ liệu.
// Async là hàm bất đồng bộ; await chờ kết quả mà không chặn luồng giao diện.
public sealed class KhenThuongNhanVienBUS
{
    private readonly KhenThuongNhanVienDAO dao_khen_thuong;
    private readonly QuyDinhThuongDAO dao_quy_dinh;
    private readonly DuLieuTinhLuongDAO dao_du_lieu_luong;
    // Danh sách trong bộ nhớ, tương tự dssv của mẫu quản lý sinh viên.
    private ArrayList danh_sach = new ArrayList();

    // Nhận DAO từ BoTaoDichVu; BUS dùng DAO để truy cập dữ liệu, không viết SQL tại đây.
    public KhenThuongNhanVienBUS(KhenThuongNhanVienDAO dao_khen_thuong,
        QuyDinhThuongDAO dao_quy_dinh, DuLieuTinhLuongDAO dao_du_lieu_luong)
    {
        this.dao_khen_thuong = dao_khen_thuong;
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
        danh_sach = new ArrayList(dao_khen_thuong.DocDanhSach());
    }

    // THÊM: kiểm tra, ghi SQL để lấy mã tự sinh rồi thêm đối tượng vào ArrayList.
    public void Them(KhenThuongNhanVien khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        KiemTraKyThemMoi.Ngay(khen_thuong.NgayThuong,"Ngày thưởng");
        KiemTraVaChuanHoa(khen_thuong);
        if (TonTaiMa(khen_thuong.Ma))
            throw new ArgumentException("Trùng mã khen thưởng.");
        if (!string.IsNullOrEmpty(khen_thuong.Ma))
            throw new ArgumentException("Thêm khen thưởng mới phải để trống mã.");
        khen_thuong.Ma = dao_khen_thuong.Them(khen_thuong);
        danh_sach.Add(khen_thuong);
    }

    // SỬA: nhận vị trí và đối tượng mới, giống sua(vitri, sv) trong mẫu.
    public void Sua(int vi_tri, KhenThuongNhanVien khen_thuong)
    {
        KiemTraVaChuanHoa(khen_thuong);
        KiemTraViTri(vi_tri, khen_thuong.Ma);
        dao_khen_thuong.Sua(khen_thuong);
        danh_sach.RemoveAt(vi_tri);
        danh_sach.Insert(vi_tri, khen_thuong);
    }

    // XÓA: nhận đối tượng, xóa SQL thành công rồi mới bỏ khỏi danh sách.
    public void Xoa(KhenThuongNhanVien khen_thuong)
    {
        int vi_tri = TimViTri(khen_thuong.Ma);
        dao_khen_thuong.Xoa(khen_thuong.Ma);
        danh_sach.RemoveAt(vi_tri);
    }

    // Đọc danh sách các khoản thưởng nhân viên.
    public async Task<List<KhenThuongNhanVien>> LayDanhSachAsync()
    {
        List<KhenThuongNhanVien> ket_qua = await dao_khen_thuong.DocDanhSachAsync();
        danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem trước mã KT kế tiếp; SQL Server cấp mã khi lưu.
    public Task<string> XemMaTiepTheoAsync()
    {
        return dao_khen_thuong.XemMaTiepTheoAsync();
    }

    // Lấy danh sách quy định để điền vào ô chọn quy định thưởng.
    public Task<List<QuyDinhThuong>> LayQuyDinhThuongAsync()
    {
        return dao_quy_dinh.LayDanhSachAsync();
    }

    // Lấy mã/tên dự án, dùng khi lập khoản thưởng gắn với dự án.
    public Task<List<MucTraCuu>> LayDanhSachDuAnAsync()
    {
        return dao_du_lieu_luong.LayDuAnAsync();
    }

    // Phần nối với Web/WinForms; gọi đúng các hàm đơn giản ở trên trên luồng nền.
    public async Task<string> ThemAsync(KhenThuongNhanVien khen_thuong)
    {
        await Task.Run(() => Them(khen_thuong));
        return khen_thuong.Ma;
    }

    public async Task<string> SuaAsync(KhenThuongNhanVien khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        KiemTraMaBatBuoc(khen_thuong.Ma, "khoản khen thưởng cần sửa");
        await LayDanhSachAsync();
        int vi_tri = TimViTri(khen_thuong.Ma);
        await Task.Run(() => Sua(vi_tri, khen_thuong));
        return khen_thuong.Ma;
    }

    public async Task XoaAsync(string ma)
    {
        KiemTraMaBatBuoc(ma, "khoản khen thưởng");
        await LayDanhSachAsync();
        KhenThuongNhanVien khen_thuong = (KhenThuongNhanVien)danh_sach[TimViTri(ma)]!;
        await Task.Run(() => Xoa(khen_thuong));
    }

    // TÌM KIẾM: trả danh sách khen thưởng có tên nhân viên chứa từ cần tìm.
    public ArrayList TimKiem(string ten)
    {
        ArrayList ket_qua = new ArrayList();
        ten = ten.Trim();
        foreach (KhenThuongNhanVien khen_thuong in danh_sach)
            if (khen_thuong.TenNhanVien.Contains(ten, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(khen_thuong);
        return ket_qua;
    }

    // Kiểm tra mã đã có trong danh sách, dùng để phát hiện trùng mã khi thêm.
    public bool TonTaiMa(string ma)
    {
        foreach (KhenThuongNhanVien khen_thuong in danh_sach)
        {
            if (khen_thuong.Ma == ma)
                return true;
        }
        return false;
    }

    // Tìm vị trí khi giao diện chỉ truyền mã bản ghi.
    private int TimViTri(string ma)
    {
        for (int i = 0; i < danh_sach.Count; i++)
        {
            KhenThuongNhanVien khen_thuong = (KhenThuongNhanVien)danh_sach[i]!;
            if (khen_thuong.Ma == ma)
                return i;
        }
        throw new InvalidOperationException("Không tìm thấy khoản khen thưởng cần sửa hoặc xóa.");
    }

    // Sửa đúng dòng đang chọn, không cho đổi mã của bản ghi.
    private void KiemTraViTri(int vi_tri, string ma)
    {
        if (vi_tri < 0 || vi_tri >= danh_sach.Count)
            throw new ArgumentException("Vị trí khen thưởng không hợp lệ.");
        KhenThuongNhanVien ban_ghi_cu = (KhenThuongNhanVien)danh_sach[vi_tri]!;
        if (ban_ghi_cu.Ma != ma)
            throw new ArgumentException("Không được đổi mã khi sửa khen thưởng.");
    }

    // Dùng chung cho Thêm và Sửa: kiểm tra số tiền, quy định, ngày thưởng và chuỗi nhập.
    private void KiemTraVaChuanHoa(KhenThuongNhanVien khen_thuong)
    {
        ArgumentNullException.ThrowIfNull(khen_thuong);
        KiemTraMaBatBuoc(khen_thuong.MaNhanVien, "nhân viên");
        KiemTraMaBatBuoc(khen_thuong.MaQuyDinhThuong, "quy định thưởng");
        KiemTraSo(khen_thuong.SoTienThuong, "Số tiền thưởng", ToiDaTien);
        DateTime ngay_hieu_luc = dao_khen_thuong.LayNgayHieuLucQuyDinh(khen_thuong.MaQuyDinhThuong);
        // Không cho thưởng trước ngày quy định bắt đầu có hiệu lực.
        if (khen_thuong.NgayThuong.Date < ngay_hieu_luc.Date)
            throw new ArgumentException("Ngày thưởng phải từ ngày áp dụng quy định trở đi.");

        // Làm sạch chuỗi trước khi lưu ở hàm Thêm/Sửa; ở đây chưa ghi cơ sở dữ liệu.
        khen_thuong.LyDo = LamSachChuoi(khen_thuong.LyDo, "Lý do", 500);
        khen_thuong.TrangThaiChiTra = LamSachChuoi(khen_thuong.TrangThaiChiTra, "Trạng thái chi trả", 50, true);
    }
}
