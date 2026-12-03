using BUS;

namespace GUI;

// Tạo trang chính, menu điều hướng và vùng chứa màn hình cho ChuongTrinh.cs.
public partial class ManHinhChinh : Form
{
    private readonly Panel _bang_thong_ke_khung = new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(36, 54, 71) };
    private readonly Panel _vung_lam_viec_khung = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly FlowLayoutPanel _trai_trinh_don_khung = new()
    {
        Dock = DockStyle.Left,
        Width = 235,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Color.FromArgb(32, 48, 64),
        Padding = new Padding(10)
    };
    private readonly Label _dang_hoat_dong_man_hinh_nhan = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 11f, FontStyle.Bold),
        ForeColor = Color.White,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(14, 0, 0, 0)
    };
    private readonly Label _dang_hoat_dong_trang_thai_nhan_trang_thai = new()
    {
        Dock = DockStyle.Right,
        Width = 240,
        Font = new Font("Segoe UI", 9.5f),
        ForeColor = Color.FromArgb(196, 224, 255),
        TextAlign = ContentAlignment.MiddleRight,
        Padding = new Padding(0, 0, 14, 0)
    };
    private readonly Panel _con_vung_chua_khung = new() { Dock = DockStyle.Fill, BackColor = SystemColors.Control };
    private readonly List<Button> _dieu_huong_cac_nut = [];
    private Form? _dang_hoat_dong_con_man_hinh;

    // TƯ DUY: Nhận dịch vụ và chuỗi kết nối để tạo cửa sổ chính.
    public ManHinhChinh(NhanVienBUS nhan_vien_dich_vu, string chuoi_ket_noi)
    {
        // Bước 1: Khởi tạo thông số cửa sổ trước khi dựng menu và vùng chứa màn hình.
        InitializeComponent();
        TaoKhungUngDung(nhan_vien_dich_vu, chuoi_ket_noi);
    }

    // TƯ DUY: Nhận các phụ thuộc để xây trang chính và vùng làm việc.
    private void TaoKhungUngDung(NhanVienBUS nhan_vien_dich_vu, string chuoi_ket_noi)
    {
        // Các mục báo cáo và tham số luôn nằm cuối menu, sau nhóm lương.
        List<ManHinhChucNang> cac_chuc_nang = TaoNhanSuCacChucNang(chuoi_ket_noi);
        cac_chuc_nang.AddRange(TaoDuAnCacChucNang(nhan_vien_dich_vu, chuoi_ket_noi));
        cac_chuc_nang.Add(new ManHinhChucNang("Thông tin lương", "Thông tin\nlương", "\uE8C7", Color.FromArgb(102, 224, 207),
                () => new ManHinhThongTinLuong(chuoi_ket_noi, nhan_vien_dich_vu)));
        cac_chuc_nang.Add(TaoDuAnThongKeChucNang(chuoi_ket_noi));
        cac_chuc_nang.Add(new ManHinhChucNang("Tham số nghiệp vụ", "Tham số\nnghiệp vụ", "\uE713", Color.FromArgb(170, 214, 154),
                () => new ManHinhThamSoHeThong(BoTaoDichVu.TaoHeThongThamSoDichVu(chuoi_ket_noi))));

        // Bước 2: Tạo trang chính và vùng chứa các chức năng.
        TaoBangThongKe(cac_chuc_nang);
        TaoDieuHuong(cac_chuc_nang);
        TaoVungLamViec();

        Controls.Add(_vung_lam_viec_khung);
        Controls.Add(_bang_thong_ke_khung);
    }

    // TƯ DUY: Nhận danh sách màn hình và tạo các ô ở trang chính.
    private void TaoBangThongKe(List<ManHinhChucNang> cac_chuc_nang)
    {
        // Bước 1: Tạo lưới trang chính và lưới hiển thị các mục chức năng.
        // 1. Màn hình mở đầu dạng ô (Dashboard Tiles)
        var thong_ke_bo_cuc = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.FromArgb(36, 54, 71),
            Margin = Padding.Empty
        };
        thong_ke_bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        thong_ke_bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        TableLayoutPanel cac_o_chuc_nang = TaoBangThongKeCacOChucNang(cac_chuc_nang);

        thong_ke_bo_cuc.Controls.Add(new TieuDeMenuQuanLy(), 0, 0);
        thong_ke_bo_cuc.Controls.Add(cac_o_chuc_nang, 0, 1);
        _bang_thong_ke_khung.Controls.Add(thong_ke_bo_cuc);
    }

    // TƯ DUY: Nhận danh sách màn hình và tạo menu trái.
    private void TaoDieuHuong(List<ManHinhChucNang> cac_chuc_nang)
    {
        // Bước 1: Gắn nút quay lại và các nút mở màn hình theo thứ tự.
        // 2. Màn hình quản lý với Menu trái + Vùng hiển thị màn hình con [D8]
        var quay_lai_nut = TaoDieuHuongNut("← Màn hình chính", la_chinh: true);
        quay_lai_nut.Click += (_, _) => HienThiBangThongKe();
        _trai_trinh_don_khung.Controls.Add(quay_lai_nut);
        _trai_trinh_don_khung.Controls.Add(new Label
        {
            Text = "DANH MỤC CHỨC NĂNG",
            ForeColor = Color.FromArgb(148, 175, 199),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            AutoSize = false,
            Width = 205,
            Height = 26,
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(4, 10, 0, 4)
        });

        foreach (ManHinhChucNang du in cac_chuc_nang)
        {
            var dieu_huong_nut = TaoDieuHuongNut(du.TieuDe, la_chinh: false);
            dieu_huong_nut.Tag = du;
            dieu_huong_nut.Click += (_, _) => MoChucNangTrongVungLamViec(du, dieu_huong_nut);
            _dieu_huong_cac_nut.Add(dieu_huong_nut);
            _trai_trinh_don_khung.Controls.Add(dieu_huong_nut);
        }
    }

    // TƯ DUY: Ghép vùng màn hình con với thanh tiêu đề và menu trái.
    private void TaoVungLamViec()
    {
        // Bước 1: Lắp tiêu đề và vùng chứa màn hình theo đúng thứ tự lớp giao diện.
        var bieu_ngu_khung = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = Color.FromArgb(44, 68, 92)
        };
        bieu_ngu_khung.Controls.Add(_dang_hoat_dong_man_hinh_nhan);
        bieu_ngu_khung.Controls.Add(_dang_hoat_dong_trang_thai_nhan_trang_thai);

        var phai_vung = new Panel { Dock = DockStyle.Fill };
        phai_vung.Controls.Add(_con_vung_chua_khung);
        phai_vung.Controls.Add(bieu_ngu_khung);

        _vung_lam_viec_khung.Controls.Add(phai_vung);
        _vung_lam_viec_khung.Controls.Add(_trai_trinh_don_khung);
    }

    // TƯ DUY: Nhận danh sách màn hình, trả về lưới chứa nút mở từng chức năng.
    private TableLayoutPanel TaoBangThongKeCacOChucNang(List<ManHinhChucNang> cac_chuc_nang)
    {
        // Năm cột chia đều: 10 chức năng thành hai hàng kín, không còn hai ô trống bên phải.
        const int cot_so_luong = 5;
        int dong_so_luong = Math.Max(1, (cac_chuc_nang.Count + cot_so_luong - 1) / cot_so_luong);
        var cac_o_chuc_nang = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = cot_so_luong,
            RowCount = dong_so_luong,
            Padding = new Padding(22, 24, 22, 24),
            Margin = Padding.Empty
        };
        for (int cot = 0; cot < cac_o_chuc_nang.ColumnCount; cot++)
            cac_o_chuc_nang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cac_o_chuc_nang.ColumnCount));
        for (int dong = 0; dong < cac_o_chuc_nang.RowCount; dong++)
            cac_o_chuc_nang.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / dong_so_luong));

        for (int i = 0; i < cac_chuc_nang.Count; i++)
        {
            ManHinhChucNang du = cac_chuc_nang[i];
            int cot = i % cot_so_luong;
            int dong = i / cot_so_luong;
            var o_chuc_nang = new OChucNangQuanLy(du.OChucNangNhan, du.KyTuGlyph, du.MauNhan);
            o_chuc_nang.Click += (_, _) => MoChucNangTrongVungLamViec(du, null);
            cac_o_chuc_nang.Controls.Add(o_chuc_nang, cot, dong);
        }
        return cac_o_chuc_nang;
    }

    // TƯ DUY: Nhận dịch vụ và cấu hình, trả về danh sách mục quản lý nhân sự.
    private static List<ManHinhChucNang> TaoNhanSuCacChucNang(string chuoi_ket_noi)
    {
        // Bước 1: Lưu cách mở từng màn hình để chỉ khởi tạo khi người dùng chọn.
        return new List<ManHinhChucNang>
        {
            new("Hồ sơ nhân viên", "Hồ sơ\nnhân viên", "\uE77B", Color.FromArgb(113, 221, 171),
                () => new ManHinhNhanVien(chuoi_ket_noi)),
            new("Phòng ban", "Phòng ban", "\uEC27", Color.FromArgb(148, 178, 255),
                () => new ManHinhPhongBan(chuoi_ket_noi)),
            new("Chức vụ", "Chức vụ", "\uE8F9", Color.FromArgb(249, 199, 102),
                () => new ManHinhChucVu(chuoi_ket_noi))
        };
    }

    // TƯ DUY: Nhận dịch vụ và cấu hình, trả về danh sách mục dự án.
    private static List<ManHinhChucNang> TaoDuAnCacChucNang(NhanVienBUS nhan_vien_dich_vu, string chuoi_ket_noi)
    {
        // Bước 1: Dùng cùng nguồn cấu hình cho việc mở mỗi màn hình dự án.
        return new List<ManHinhChucNang>
        {
            new("Quản lý dự án", "Dự án", "\uE8B7", Color.FromArgb(246, 164, 116),
                () => new ManHinhDuAn(
                    BoTaoDichVu.TaoDuAnDichVu(chuoi_ket_noi),
                    BoTaoDichVu.TaoDuAnTraCuuDichVu(chuoi_ket_noi),
                    BoTaoDichVu.TaoPhongBanDichVu(chuoi_ket_noi),
                    nhan_vien_dich_vu)),
            new("Chi tiết dự án (Main–Sub)", "Chi tiết\ndự án", "\uE9F9", Color.FromArgb(116, 206, 238),
                () => new ManHinhChiTietDuAn(
                    BoTaoDichVu.TaoDuAnChiTietDichVu(chuoi_ket_noi),
                    BoTaoDichVu.TaoDuAnDichVu(chuoi_ket_noi))),
            new("Công việc dự án", "Công việc", "\uE73A", Color.FromArgb(113, 221, 171),
                () => new ManHinhCongViecDuAn(
                    BoTaoDichVu.TaoDuAnCongViecDichVu(chuoi_ket_noi),
                    BoTaoDichVu.TaoDuAnChiTietDichVu(chuoi_ket_noi))),
            new("Phân công dự án", "Phân công", "\uE716", Color.FromArgb(240, 161, 209),
                () => new ManHinhPhanCong(
                    BoTaoDichVu.TaoPhanCongDichVu(chuoi_ket_noi),
                    BoTaoDichVu.TaoDuAnCongViecDichVu(chuoi_ket_noi),
                    BoTaoDichVu.TaoDuAnTraCuuDichVu(chuoi_ket_noi),
                    nhan_vien_dich_vu))
        };
    }

    // TƯ DUY: Nhận cấu hình kết nối và trả về mục mở màn hình thống kê dự án.
    private static ManHinhChucNang TaoDuAnThongKeChucNang(string chuoi_ket_noi)
    {
        // Bước 1: Giữ cách tạo màn hình để chỉ gọi khi người dùng chọn chức năng.
        return new ManHinhChucNang("Thống kê tổng hợp", "Thống kê\n& Báo cáo", "\uE9D2", Color.FromArgb(255, 193, 120),
            () => new ManHinhThongKeDuAn(
                BoTaoDichVu.TaoThongKeDichVu(chuoi_ket_noi),
                BoTaoDichVu.TaoDuAnPdfBaoCaoDichVu()));
    }

    // TƯ DUY: Chuyển màn hình đang hiển thị hoặc cập nhật trạng thái điều hướng.
    private void HienThiBangThongKe()
    {
        // Bước 1: Đưa vùng làm việc và nút điều hướng về trạng thái tương ứng với lựa chọn.
        GiaiPhongDangHoatDongConManHinh();
        _vung_lam_viec_khung.Visible = false;
        _bang_thong_ke_khung.Visible = true;
    }

    // TƯ DUY: Chuyển màn hình đang hiển thị hoặc cập nhật trạng thái điều hướng.
    private void MoChucNangTrongVungLamViec(ManHinhChucNang chuc_nang, Button? da_nhan_nut)
    {
        // Bước 1: Đưa vùng làm việc và nút điều hướng về trạng thái tương ứng với lựa chọn.
        Button? dich_nut = da_nhan_nut ?? _dieu_huong_cac_nut.FirstOrDefault(b => ReferenceEquals(b.Tag, chuc_nang));

        GiaiPhongDangHoatDongConManHinh();
        _bang_thong_ke_khung.Visible = false;
        _vung_lam_viec_khung.Visible = true;

        Form con = chuc_nang.TaoManHinh();
        con.TopLevel = false;
        con.FormBorderStyle = FormBorderStyle.None;
        con.Dock = DockStyle.Fill;

        _dang_hoat_dong_con_man_hinh = con;
        _con_vung_chua_khung.Controls.Add(con);
        con.Show();

        _dang_hoat_dong_man_hinh_nhan.Text = chuc_nang.TieuDe;
        _dang_hoat_dong_trang_thai_nhan_trang_thai.Text = $"▶ Đang mở: {chuc_nang.TieuDe}";
        ToSangDieuHuongNut(dich_nut);
    }

    // TƯ DUY: Chuyển màn hình đang hiển thị hoặc cập nhật trạng thái điều hướng.
    private void GiaiPhongDangHoatDongConManHinh()
    {
        // Bước 1: Đưa vùng làm việc và nút điều hướng về trạng thái tương ứng với lựa chọn.
        Form? man_hinh = _dang_hoat_dong_con_man_hinh;
        if (man_hinh is null)
            return;

        // Bỏ tham chiếu trước khi Close để sự kiện đóng không dọn lại cùng một form.
        _dang_hoat_dong_con_man_hinh = null;
        _con_vung_chua_khung.Controls.Remove(man_hinh);
        try
        {
            if (!man_hinh.IsDisposed) man_hinh.Close();
        }
        finally
        {
            // Close thường tự Dispose; chỉ dọn bổ sung nếu form chưa được giải phóng.
            if (!man_hinh.IsDisposed) man_hinh.Dispose();
        }
    }

    // TƯ DUY: Chuyển màn hình đang hiển thị hoặc cập nhật trạng thái điều hướng.
    private void ToSangDieuHuongNut(Button? dang_hoat_dong_nut)
    {
        // Bước 1: Đưa vùng làm việc và nút điều hướng về trạng thái tương ứng với lựa chọn.
        foreach (Button nut in _dieu_huong_cac_nut)
        {
            bool da_chon = ReferenceEquals(nut, dang_hoat_dong_nut);
            nut.BackColor = da_chon ? Color.FromArgb(62, 114, 164) : Color.FromArgb(42, 62, 82);
            nut.Font = new Font("Segoe UI", 9.5f, da_chon ? FontStyle.Bold : FontStyle.Regular);
        }
    }

    // TƯ DUY: Nhận các tùy chọn và trả về điều khiển đã cấu hình.
    private static Button TaoDieuHuongNut(string van_ban, bool la_chinh)
    {
        // Bước 1: Đặt thuộc tính hiển thị và giới hạn nhập phù hợp với loại dữ liệu.
        return new Button
        {
            Text = van_ban,
            Width = 208,
            Height = 36,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            BackColor = la_chinh ? Color.FromArgb(56, 128, 108) : Color.FromArgb(42, 62, 82),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 6, 0),
            Margin = new Padding(0, 2, 0, 2),
            Font = new Font("Segoe UI", 9.5f, la_chinh ? FontStyle.Bold : FontStyle.Regular),
            Cursor = Cursors.Hand
        };
    }

    // TƯ DUY: Giải phóng tài nguyên do điều khiển hoặc màn hình sở hữu.
    protected override void Dispose(bool dang_giai_phong)
    {
        // Bước 1: Chỉ dọn tài nguyên thuộc cửa sổ đang đóng.
        if (dang_giai_phong)
            GiaiPhongDangHoatDongConManHinh();
        base.Dispose(dang_giai_phong);
    }

    // Giữ tiêu đề, biểu tượng và cách mở màn hình dùng chung cho menu của ManHinhChinh.cs.
    private sealed record ManHinhChucNang(
        string TieuDe,
        string OChucNangNhan,
        string KyTuGlyph,
        Color MauNhan,
        Func<Form> TaoManHinh);
}
