using System.Collections;
using DAO;
using static BUS.KiemTraDuLieuLuong;

namespace BUS;

// BUS bảng lương: đọc công, lương cơ bản, thưởng, phụ cấp để tính lương và gọi DAO lưu.
// Các thuộc tính của BangLuong giữ tên dùng chung với DAO và giao diện.
public sealed class BangLuongBUS
{
    private readonly BangLuongDAO dao_bang_luong;
    private readonly ChamCongThangDAO dao_cham_cong_thang;
    private readonly DuLieuTinhLuongDAO dao_du_lieu_luong;
    // Tương tự dssv trong mẫu: mỗi BUS giữ danh sách bảng lương của lần đọc gần nhất.
    private ArrayList danh_sach = new ArrayList();

    // Nhận DAO từ BoTaoDichVu; mỗi DAO chịu trách nhiệm đọc/ghi nhóm dữ liệu tương ứng.
    public BangLuongBUS(BangLuongDAO dao_bang_luong, ChamCongThangDAO dao_cham_cong_thang,
        DuLieuTinhLuongDAO dao_du_lieu_luong)
    {
        this.dao_bang_luong = dao_bang_luong;
        this.dao_cham_cong_thang = dao_cham_cong_thang;
        this.dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // Giống DsSV trong mẫu: danh sách bảng lương đã đọc vào BUS.
    public ArrayList DanhSach
    {
        get { return danh_sach; }
    }

    // ĐỌC: lấy dữ liệu từ DAO và đưa vào ArrayList, giống doc_dssv().
    public void DocDanhSach()
    {
        danh_sach = new ArrayList(dao_bang_luong.DocDanhSach());
    }

    // THÊM: nhận bảng lương đã tính; SQL sinh mã rồi mới thêm vào danh sách.
    public void Them(BangLuong bl)
    {
        ArgumentNullException.ThrowIfNull(bl);
        KiemTraKyThemMoi.Ky(bl.ThangLuong,bl.NamLuong,"Kỳ bảng lương");
        if (TonTaiMa(bl.Ma))
            throw new ArgumentException("Trùng mã bảng lương.");
        if (!string.IsNullOrEmpty(bl.Ma))
            throw new ArgumentException("Thêm bảng lương mới phải để trống mã.");
        bl.Ma = dao_bang_luong.Them(bl);
        danh_sach.Add(bl);
    }

    // SỬA: nhận vị trí và bản mới; không thay đổi mã, giữ nguyên vị trí trong danh sách.
    public void Sua(int vi_tri, BangLuong bl)
    {
        KiemTraViTri(vi_tri, bl.Ma);
        dao_bang_luong.Sua(bl);
        danh_sach.RemoveAt(vi_tri);
        danh_sach.Insert(vi_tri, bl);
    }

    // XÓA: nhận bảng lương cần xóa; xóa SQL thành công rồi mới xóa khỏi ArrayList.
    public void Xoa(BangLuong bl)
    {
        int vi_tri = TimViTri(bl.Ma);
        dao_bang_luong.Xoa(bl.Ma);
        danh_sach.RemoveAt(vi_tri);
    }

    // Đọc danh sách bảng lương đã lưu, không tính lại các bản ghi.
    public async Task<List<BangLuong>> LayDanhSachAsync()
    {
        List<BangLuong> ket_qua = await dao_bang_luong.DocDanhSachAsync();
        danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem mã BL kế tiếp; việc xem chưa tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return dao_bang_luong.XemMaTiepTheoAsync();
    }

    // Lấy các bản công tháng để chọn kỳ lập bảng lương.
    public Task<List<ChamCongThang>> LayChamCongThangAsync()
    {
        return dao_cham_cong_thang.LayDanhSachAsync();
    }

    // Hàm nghiệp vụ bổ sung: đầu vào là mã công tháng, phụ cấp chức vụ, phạt và trạng thái.
    // Kết quả là một đối tượng BangLuong để xem trước; hàm này chưa ghi vào cơ sở dữ liệu.
    public async Task<BangLuong> TinhLuongAsync(string ma_cham_cong_thang, decimal phu_cap_chuc_vu,
        decimal tien_phat, string trang_thai, string ly_do_phat = "", string ly_do_phu_cap_chuc_vu = "", string? ma_quy_dinh_phat = null)
    {
        // Bước 1: kiểm tra mã, số tiền và trạng thái nhận từ form.
        KiemTraMaBatBuoc(ma_cham_cong_thang, "bản chấm công tháng");
        KiemTraSo(phu_cap_chuc_vu, "Phụ cấp chức vụ", ToiDaTien);
        KiemTraSo(tien_phat, "Tiền phạt", ToiDaTien);
        trang_thai = LamSachChuoi(trang_thai, "Trạng thái bảng lương", 50, true);
        ly_do_phat = LamSachChuoi(ly_do_phat ?? "", "Lý do phạt", 500);
        ly_do_phu_cap_chuc_vu = LamSachChuoi(ly_do_phu_cap_chuc_vu ?? "", "Lý do phụ cấp chức vụ", 500);

        // Bước 2: lấy công tháng; nếu không còn bản ghi thì báo lỗi bằng if.
        ChamCongThang? cham_cong = await dao_cham_cong_thang.LayTheoMaAsync(ma_cham_cong_thang);
        if (cham_cong == null)
            throw new InvalidOperationException("Bản chấm công tháng không còn tồn tại.");
        var ky_luong = KhoangNgayTrongThang(cham_cong.Thang, cham_cong.Nam); // Kiểm tra tháng/năm hợp lệ.
        DateTime ngay_dau_thang = ky_luong.NgayBatDau;
        DateTime ngay_cuoi_thang = ky_luong.NgayKetThuc;
        if (cham_cong.NgayCongChuan <= 0)
            throw new InvalidOperationException("Ngày công chuẩn của kỳ phải lớn hơn 0.");
        QuyDinhPhat? quy_dinh_phat = null;
        ma_quy_dinh_phat = string.IsNullOrWhiteSpace(ma_quy_dinh_phat) ? null : KiemTraMaBatBuoc(ma_quy_dinh_phat, "quy định phạt");
        if (ma_quy_dinh_phat is not null)
        {
            quy_dinh_phat = await dao_du_lieu_luong.LayQuyDinhPhatTheoMaAsync(ma_quy_dinh_phat)
                ?? throw new ArgumentException("Quy định phạt không còn tồn tại.");
            if (quy_dinh_phat.NgayHieuLuc.Date > ngay_cuoi_thang)
                throw new ArgumentException("Quy định phạt chưa có hiệu lực trong kỳ lương này.");
            if (string.IsNullOrWhiteSpace(ly_do_phat)) ly_do_phat = quy_dinh_phat.Ten;
        }

        // Bước 3: đọc lương hiện hành trong hồ sơ và các khoản phụ cấp, thưởng giao với kỳ.
        HoSoTinhLuong? ho_so = await dao_du_lieu_luong.LayHoSoTinhLuongAsync(cham_cong.MaNhanVien);
        if (ho_so == null)
            throw new InvalidOperationException("Không tìm thấy hồ sơ nhân viên để lấy lương cơ bản.");
        decimal luong_co_ban = ho_so.LuongCoBan;
        List<PhuCapNhanVien> danh_sach_phu_cap = await dao_du_lieu_luong.LayPhuCapAsync(cham_cong.MaNhanVien, ngay_dau_thang, ngay_cuoi_thang);
        List<KhenThuongNhanVien> danh_sach_thuong = await dao_du_lieu_luong.LayThuongAsync(cham_cong.MaNhanVien, ngay_dau_thang, ngay_cuoi_thang);

        // Bước 4: dùng foreach và if/else để cộng tiền từng nhóm, giống cách duyệt trong mẫu.
        decimal phu_cap_tham_nien = 0, phu_cap_du_an = 0;
        foreach (PhuCapNhanVien phu_cap in danh_sach_phu_cap)
        {
            if (phu_cap.MaDuAn == null)
                phu_cap_tham_nien += phu_cap.SoTienPhuCap;
            else
                phu_cap_du_an += phu_cap.SoTienPhuCap;
        }
        decimal thuong_le_tet = 0, thuong_du_an = 0;
        foreach (KhenThuongNhanVien thuong in danh_sach_thuong)
        {
            if (thuong.MaDuAn == null)
                thuong_le_tet += thuong.SoTienThuong;
            else
                thuong_du_an += thuong.SoTienThuong;
        }

        // Bước 5: lương theo công = lương cơ bản x công tính lương / công chuẩn; LamTron làm tròn 2 số lẻ.
        decimal luong_theo_cong = LamTron(luong_co_ban * (cham_cong.NgayCongTinhLuong / cham_cong.NgayCongChuan));
        // Thực nhận = lương theo công + mọi khoản thưởng/phụ cấp - tiền phạt.
        decimal luong_thuc_nhan = LamTron(luong_theo_cong + thuong_le_tet + thuong_du_an + phu_cap_chuc_vu +
            phu_cap_tham_nien + phu_cap_du_an - tien_phat);
        KiemTraSo(luong_thuc_nhan, "Lương thực nhận", ToiDaTien);
        KiemTraSo(phu_cap_du_an, "Tổng phụ cấp dự án", ToiDaTien);
        KiemTraSo(phu_cap_tham_nien, "Tổng phụ cấp thâm niên", ToiDaTien);
        KiemTraSo(thuong_le_tet, "Tổng thưởng lễ/Tết", ToiDaTien);
        KiemTraSo(thuong_du_an, "Tổng thưởng dự án", ToiDaTien);

        // Bước 6: đóng gói kết quả; chưa gọi DAO lưu nên có thể dùng để xem trước.
        return new BangLuong
        {
            MaNhanVien = cham_cong.MaNhanVien,
            TenNhanVien = cham_cong.TenNhanVien,
            // Một mã chỉ trỏ được một khoản phụ cấp; nhiều khoản thì để null nhưng vẫn cộng đủ tiền.
            PhuCapMa = danh_sach_phu_cap.Count == 1 ? danh_sach_phu_cap[0].Ma : null,
            MaChamCongThang = cham_cong.Ma,
            ThangLuong = cham_cong.Thang,
            NamLuong = cham_cong.Nam,
            QuyLuong = (cham_cong.Thang - 1) / 3 + 1, // Tháng 1–3: quý 1; 4–6: quý 2; ...
            NgayCong = cham_cong.NgayCongTinhLuong,
            LuongCoBan = luong_co_ban,
            ThuongLeTet = thuong_le_tet,
            ThuongDuAn = thuong_du_an,
            PhuCapChucVu = phu_cap_chuc_vu,
            PhuCapThamNien = phu_cap_tham_nien,
            PhuCapDuAn = phu_cap_du_an,
            TienPhat = tien_phat,
            MaQuyDinhPhat = ma_quy_dinh_phat,
            QuyDinhPhat = quy_dinh_phat,
            LyDoPhat = ly_do_phat,
            LyDoPhuCapChucVu = ly_do_phu_cap_chuc_vu,
            NguonChiTiet = new NguonChiTietBangLuong
            {
                HoSo = ho_so, CongThang = cham_cong, PhuCap = danh_sach_phu_cap, KhenThuong = danh_sach_thuong,
                QuyDinhPhat = quy_dinh_phat
            },
            LuongThucNhan = luong_thuc_nhan,
            TrangThai = trang_thai
        };
    }

    // Hàm nối với Web/WinForms: tính lương rồi gọi Them ở trên trên luồng nền.
    // Người học ba thao tác CRUD tập trung vào Them, Sua, Xoa; không cần viết lại phần nối này.
    public async Task<string> ThemAsync(string ma_cham_cong_thang, decimal phu_cap_chuc_vu,
        decimal tien_phat, string trang_thai, string ly_do_phat = "", string ly_do_phu_cap_chuc_vu = "", string? ma_quy_dinh_phat = null)
    {
        BangLuong bl = await TinhLuongAsync(ma_cham_cong_thang, phu_cap_chuc_vu, tien_phat, trang_thai, ly_do_phat, ly_do_phu_cap_chuc_vu, ma_quy_dinh_phat);
        await Task.Run(() => Them(bl));
        return bl.Ma;
    }

    // Tìm vị trí theo mã để giao diện hiện tại gọi được hàm Sua(vi_tri, bl).
    public async Task<string> SuaAsync(string ma_bang_luong, string ma_cham_cong_thang,
        decimal phu_cap_chuc_vu, decimal tien_phat, string trang_thai, string ly_do_phat = "", string ly_do_phu_cap_chuc_vu = "", string? ma_quy_dinh_phat = null)
    {
        KiemTraMaBatBuoc(ma_bang_luong, "bảng lương cần sửa");
        BangLuong bl = await TinhLuongAsync(ma_cham_cong_thang, phu_cap_chuc_vu, tien_phat, trang_thai, ly_do_phat, ly_do_phu_cap_chuc_vu, ma_quy_dinh_phat);
        bl.Ma = ma_bang_luong;
        await LayDanhSachAsync();
        int vi_tri = TimViTri(ma_bang_luong);
        await Task.Run(() => Sua(vi_tri, bl));
        return bl.Ma;
    }

    // Đổi mã từ giao diện thành đối tượng để gọi Xoa(bl) giống mẫu.
    public async Task XoaAsync(string ma_bang_luong)
    {
        if (string.IsNullOrWhiteSpace(ma_bang_luong))
            throw new ArgumentException("Hãy chọn bảng lương.");
        await LayDanhSachAsync();
        BangLuong bl = (BangLuong)danh_sach[TimViTri(ma_bang_luong)]!;
        await Task.Run(() => Xoa(bl));
    }

    public Task<GiaiThichKhoanLuong> LayGiaiThichAsync(BangLuong bl, string thuoc_tinh) =>
        new GiaiThichBangLuongBUS(dao_du_lieu_luong, dao_cham_cong_thang).LayAsync(bl, thuoc_tinh);

    public Task<List<QuyDinhPhat>> LayQuyDinhPhatAsync() => dao_du_lieu_luong.LayQuyDinhPhatAsync();

    public Task<List<GiaiThichKhoanLuong>> LayTatCaGiaiThichAsync(BangLuong bl) =>
        new GiaiThichBangLuongBUS(dao_du_lieu_luong, dao_cham_cong_thang).LayTatCaAsync(bl);

    // TÌM KIẾM: gom các bảng lương có tên nhân viên chứa từ cần tìm vào ArrayList mới.
    public ArrayList TimKiem(string ten)
    {
        ArrayList ket_qua = new ArrayList();
        ten = ten.Trim();
        foreach (BangLuong bl in danh_sach)
            if (bl.TenNhanVien.Contains(ten, StringComparison.OrdinalIgnoreCase))
                ket_qua.Add(bl);
        return ket_qua;
    }

    // Kiểm tra trùng mã khi thêm; hàm này khác với tìm danh sách theo tên.
    public bool TonTaiMa(string ma)
    {
        foreach (BangLuong bl in danh_sach)
        {
            if (bl.Ma == ma)
                return true;
        }
        return false;
    }

    // Tìm số thứ tự của bảng lương; dùng khi giao diện chỉ truyền mã.
    private int TimViTri(string ma)
    {
        for (int i = 0; i < danh_sach.Count; i++)
        {
            BangLuong bl = (BangLuong)danh_sach[i]!;
            if (bl.Ma == ma)
                return i;
        }
        throw new InvalidOperationException("Không tìm thấy bảng lương cần sửa hoặc xóa.");
    }

    // Không cho sửa nhầm dòng hoặc đổi mã của bản ghi đang chọn.
    private void KiemTraViTri(int vi_tri, string ma)
    {
        if (vi_tri < 0 || vi_tri >= danh_sach.Count)
            throw new ArgumentException("Vị trí bảng lương không hợp lệ.");
        BangLuong bang_luong_cu = (BangLuong)danh_sach[vi_tri]!;
        if (bang_luong_cu.Ma != ma)
            throw new ArgumentException("Không được thay đổi mã bảng lương khi sửa.");
    }
}





























