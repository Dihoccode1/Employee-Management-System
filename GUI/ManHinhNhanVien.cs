using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using BUS;
using DAO;

using SystemParameter = DAO.ThamSoHeThong;

namespace GUI;

/// <summary>
/// Màn hình Hồ sơ Nhân viên tích hợp đầy đủ:
/// - Thuộc tính ERD ([H2])
/// - Tách chế độ Thêm mới và Sửa với Mã NV chỉ đọc khi sửa ([H3])
/// - Nút tra cứu Phòng ban và Chức vụ ([H5])
/// - Tìm kiếm nâng cao AND/OR/NOT trên ArrayList ở BUS ([H6])
/// - Nhập và xuất Excel .xls ([H7])
/// - Đọc tham số lương cơ bản tối thiểu từ DB ([H8])
/// </summary>
public sealed class ManHinhNhanVien : Form
{
    private readonly string _chuoi_ket_noi;
    private readonly NhanVienBUS _nhan_vien_dich_vu;
    private readonly PhongBanBUS _phong_ban_dich_vu;
    private readonly ChucVuBUS _chuc_vu_dich_vu;
    private readonly NhapXuatNhanVienExcelBUS _excel_dich_vu;
    private readonly ThamSoHeThongBUS _tham_so_dich_vu;

    private ArrayList _da_luu_tam_cac_muc = new();
    private ArrayList _da_hien_thi_cac_muc = new();
    private BoLocNhanVien? _da_ap_dung_tim_kiem_loc;
    private string _da_chon_ma = string.Empty;
    private string? _da_chon_phong_ban_ma;
    private string? _da_chon_chuc_vu_ma;
    private bool _la_sua_che_do;
    private bool _dang_cap_nhat_cac_du_lieu_nhap;
    private bool _la_dang_luu;
    private NhanVienThaoTac _hien_tai_thao_tac = NhanVienThaoTac.Them;
    private string _tiep_theo_nhan_vien_ma = string.Empty;
    private int _ma_xem_truoc_phien_ban;
    private decimal _toi_thieu_co_ban_luong = 4960000m;

    private readonly Label _che_do_nhan = new() { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.FromArgb(24, 90, 140), TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _tham_so_goi_y_nhan = new() { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _ban_ghi_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _o_chu_ma = new() { MaxLength = 25, ReadOnly = true, TabStop = false };
    private readonly TextBox _o_chu_cuoi_ten = new() { MaxLength = 100 };
    private readonly TextBox _o_chu_dau_ten = new() { MaxLength = 50 };
    private readonly DateTimePicker _o_ngay_ngay_sinh = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
    private readonly ComboBox _o_chon_gioi_tinh = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _o_chu_dien_thoai = new() { MaxLength = 20 };
    private readonly TextBox _o_chu_email = new() { MaxLength = 254 };
    private readonly TextBox _o_chu_phong_ban_hien_thi = new() { ReadOnly = true, PlaceholderText = "Chọn phòng ban..." };
    private readonly Button _nut_phong_ban_tra_cuu = new() { Text = "…" };
    private readonly Button _nut_phong_ban_xoa_trang = new() { Text = "X" };
    private readonly TextBox _o_chu_chuc_vu_hien_thi = new() { ReadOnly = true, PlaceholderText = "Chọn chức vụ..." };
    private readonly Button _nut_chuc_vu_tra_cuu = new() { Text = "…" };
    private readonly Button _nut_chuc_vu_xoa_trang = new() { Text = "X" };
    private readonly DateTimePicker _o_ngay_vao_lam = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
    private readonly TextBox _o_chu_luong = new() { PlaceholderText = "0" };
    private readonly ComboBox _o_chon_trang_thai = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _o_chon_bang_cap = new() { DropDownStyle = ComboBoxStyle.DropDown };

    private readonly Button _nut_them = TaoNut("Thêm");
    private readonly Button _nut_sua = TaoNut("Sửa");
    private readonly Button _nut_xoa = TaoNut("Xóa");
    private readonly Button _nut_nang_cao_tim_kiem = TaoNut("Tìm kiếm nâng cao");
    private readonly Button _nut_luu = TaoNut("Lưu nhân viên mới");
    private readonly Button _nut_moi = TaoNut("Làm mới");
    private readonly Button _nut_nhap_xls = TaoNut("Nhập Excel (.xls)");
    private readonly Button _nut_xuat_xls = TaoNut("Xuất Excel (.xls)");
    private readonly Button _nut_tai = TaoNut("Tải lại");

    private readonly TextBox _o_chu_nhanh_tim_kiem = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm nhanh theo mã, tên, phòng ban, SĐT..." };
    private readonly TextBox _tim_kiem_ten = new() { PlaceholderText = "Ví dụ: Châu" };
    private readonly TextBox _tim_kiem_ma = new() { PlaceholderText = "Ví dụ: NV001" };
    private readonly ComboBox _tim_kiem_phong_ban = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _tim_kiem_chuc_vu = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _tim_kiem_trang_thai = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _tim_kiem_luong_tu = new() { PlaceholderText = "Không giới hạn" };
    private readonly TextBox _tim_kiem_luong_den = new() { PlaceholderText = "Không giới hạn" };
    private readonly DateTimePicker _tim_kiem_vao_lam_tu = TaoTimKiemNgay();
    private readonly DateTimePicker _tim_kiem_vao_lam_den = TaoTimKiemNgay();
    private readonly ComboBox _tim_kiem_khop = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _tim_kiem_loai_tru = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly Label _tim_kiem_tong_hop = new() { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, Text = "Chưa áp dụng bộ lọc." };
    private readonly Button _nut_ap_dung_nang_cao = TaoNut("Tìm kiếm");
    private readonly Button _nut_xoa_trang_nang_cao = TaoNut("Xóa bộ lọc");
    private readonly Panel _nang_cao_tim_kiem_khung = new() { Dock = DockStyle.Fill };
    private readonly Panel _noi_dung_khung = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _nhap_lieu_khung = new() { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 5 };
    private readonly TableLayoutPanel _bo_cuc = new() { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 7 };
    private readonly TableLayoutPanel _nhanh_tim_kiem_khung = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };

    private readonly ListView _nhan_vien_danh_sach = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };

    public ManHinhNhanVien(string? chuoi_ket_noi = null)
    {
        _chuoi_ket_noi = chuoi_ket_noi
                             ?? Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
                             ?? "Server=localhost;Database=HumanResourceManagement;Integrated Security=True;TrustServerCertificate=True";
        _nhan_vien_dich_vu = BoTaoDichVu.TaoNhanVienDichVu(_chuoi_ket_noi);
        _phong_ban_dich_vu = BoTaoDichVu.TaoPhongBanDichVu(_chuoi_ket_noi);
        _chuc_vu_dich_vu = BoTaoDichVu.TaoChucVuDichVu(_chuoi_ket_noi);
        _excel_dich_vu = BoTaoDichVu.TaoNhanVienExcelDichVu(_chuoi_ket_noi);
        _tham_so_dich_vu = BoTaoDichVu.TaoHeThongThamSoDichVu(_chuoi_ket_noi);

        Text = "Quản lý Hồ sơ Nhân viên";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1180, 720);
        MinimumSize = new Size(760, 560);
        Font = new Font("Segoe UI", 9.5f);

        KhoiTaoCacOChon();
        KhoiTaoDanhSachCacCot();
        ThemManHinhCacDieuKhien();
        GanSuKienCacSuKien();

        ChuyenCheDo(NhanVienThaoTac.Them);
        Shown += async (_, _) => await TaiDuLieuAsync();
        BoCucCotBang.ApDung(this);
    }

    private void KhoiTaoCacOChon()
    {
        _o_chon_gioi_tinh.Items.AddRange(["Nam", "Nữ", "Khác"]);
        _o_chon_gioi_tinh.SelectedIndex = 0;

        _o_chon_trang_thai.Items.AddRange(["Đang làm việc", "Thử việc", "Tạm nghỉ", "Đã nghỉ việc"]);
        _o_chon_trang_thai.SelectedIndex = 0;

        _o_chon_bang_cap.Items.AddRange(["", "Trung cấp", "Cao đẳng", "Đại học", "Thạc sĩ", "Tiến sĩ"]);

        _tim_kiem_khop.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _tim_kiem_khop.SelectedIndex = 0;
        LienKetTimKiemCacTuyChon(_tim_kiem_phong_ban, []);
        LienKetTimKiemCacTuyChon(_tim_kiem_chuc_vu, []);
        LienKetTimKiemCacTuyChon(_tim_kiem_trang_thai, []);
    }

    private void KhoiTaoDanhSachCacCot()
    {
        _nhan_vien_danh_sach.Columns.Add("Mã NV", 85);
        _nhan_vien_danh_sach.Columns.Add("Họ", 110);
        _nhan_vien_danh_sach.Columns.Add("Tên", 80);
        _nhan_vien_danh_sach.Columns.Add("Ngày sinh", 95);
        _nhan_vien_danh_sach.Columns.Add("Giới tính", 70);
        _nhan_vien_danh_sach.Columns.Add("Điện thoại", 100);
        _nhan_vien_danh_sach.Columns.Add("Email", 155);
        _nhan_vien_danh_sach.Columns.Add("Phòng ban", 130);
        _nhan_vien_danh_sach.Columns.Add("Chức vụ", 110);
        _nhan_vien_danh_sach.Columns.Add("Ngày vào làm", 95);
        _nhan_vien_danh_sach.Columns.Add("Lương CB", 105);
        _nhan_vien_danh_sach.Columns.Add("Trạng thái", 110);
        _nhan_vien_danh_sach.Columns.Add("Bằng cấp", 95);
    }

    private void ThemManHinhCacDieuKhien()
    {
        // Bốn thao tác chính luôn ở đầu màn hình, không bị khuất khi nhúng trong menu trái.
        var goc = _bo_cuc;
        foreach (int chieu_cao in new[] { 42, 26, 166, 36, 34 })
            goc.RowStyles.Add(new RowStyle(SizeType.Absolute, chieu_cao));
        goc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        var thanh_cong_cu = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        thanh_cong_cu.Controls.AddRange([_nut_them, _nut_sua, _nut_xoa, _nut_nang_cao_tim_kiem]);
        goc.Controls.Add(thanh_cong_cu, 0, 0);
        var che_do_khung = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        che_do_khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        che_do_khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        che_do_khung.Controls.Add(_che_do_nhan, 0, 0);
        che_do_khung.Controls.Add(_tham_so_goi_y_nhan, 1, 0);
        goc.Controls.Add(che_do_khung, 0, 1);

        var nhap_lieu = _nhap_lieu_khung;
        for (int nhom = 0; nhom < 3; nhom++)
        {
            nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        }
        for (int dong = 0; dong < 5; dong++) nhap_lieu.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        (string Nhan, Control DuLieuNhap)[] cac_truong =
        [
            ("Mã NV:", _o_chu_ma), ("Điện thoại:", _o_chu_dien_thoai), ("Lương CB:", _o_chu_luong),
            ("Họ:", _o_chu_cuoi_ten), ("Email:", _o_chu_email), ("Trạng thái:", _o_chon_trang_thai),
            ("Tên:", _o_chu_dau_ten), ("Phòng ban:", TaoTraCuu(_o_chu_phong_ban_hien_thi, _nut_phong_ban_tra_cuu, _nut_phong_ban_xoa_trang)), ("Bằng cấp:", _o_chon_bang_cap),
            ("Ngày sinh:", _o_ngay_ngay_sinh), ("Chức vụ:", TaoTraCuu(_o_chu_chuc_vu_hien_thi, _nut_chuc_vu_tra_cuu, _nut_chuc_vu_xoa_trang)), ("Ngày vào:", _o_ngay_vao_lam),
            ("Giới tính:", _o_chon_gioi_tinh)
        ];
        for (int chi_so = 0; chi_so < cac_truong.Length; chi_so++)
        {
            int cot = chi_so % 3 * 2;
            int dong = chi_so / 3;
            nhap_lieu.Controls.Add(new Label { Text = cac_truong[chi_so].Nhan, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, cot, dong);
            cac_truong[chi_so].DuLieuNhap.Dock = DockStyle.Fill;
            cac_truong[chi_so].DuLieuNhap.Margin = new Padding(3, 4, 8, 3);
            nhap_lieu.Controls.Add(cac_truong[chi_so].DuLieuNhap, cot + 1, dong);
        }
        _noi_dung_khung.Controls.Add(nhap_lieu);
        goc.Controls.Add(_noi_dung_khung, 0, 2);
        var tien_ich = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        tien_ich.Controls.AddRange([_nut_luu, _nut_moi, _nut_tai, _nut_nhap_xls, _nut_xuat_xls]);
        goc.Controls.Add(tien_ich, 0, 3);
        var nhanh_tim_kiem = _nhanh_tim_kiem_khung;
        nhanh_tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        nhanh_tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        nhanh_tim_kiem.Controls.Add(new Label { Text = "Tìm nhanh:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        nhanh_tim_kiem.Controls.Add(_o_chu_nhanh_tim_kiem, 1, 0);
        goc.Controls.Add(nhanh_tim_kiem, 0, 4);
        goc.Controls.Add(_nhan_vien_danh_sach, 0, 5);
        goc.Controls.Add(_ban_ghi_nhan, 0, 6);
        Controls.Add(goc);
        TaoNangCaoTimKiemKhung();
        _noi_dung_khung.Controls.Add(_nang_cao_tim_kiem_khung);
    }

    private static Button TaoNut(string van_ban) => new()
    {
        Text = van_ban,
        AutoSize = true,
        MinimumSize = new Size(80, 30),
        Margin = new Padding(3)
    };

    // Các thao tác dùng chung một màu; chỉ thao tác hiện tại được làm nổi bật.
    private void DatDangHoatDongThaoTac(Button dang_hoat_dong_nut)
    {
        Color thuong_mau = Color.FromArgb(44, 85, 119);
        Color dang_hoat_dong_mau = Color.FromArgb(22, 128, 96);
        foreach (Button nut in new[] { _nut_them, _nut_sua, _nut_xoa, _nut_nang_cao_tim_kiem })
        {
            Color mau = ReferenceEquals(nut, dang_hoat_dong_nut) ? dang_hoat_dong_mau : thuong_mau;
            nut.UseVisualStyleBackColor = false;
            nut.FlatStyle = FlatStyle.Flat;
            nut.FlatAppearance.BorderSize = 0;
            nut.BackColor = mau;
            nut.ForeColor = Color.White;
            nut.FlatAppearance.MouseOverBackColor = ControlPaint.Light(mau, .12f);
            nut.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(mau, .12f);
        }
    }

    private static Control TaoTraCuu(TextBox hien_thi, Button tra_cuu_nut, Button xoa_trang_nut)
    {
        var khung = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 26));
        Control[] cac_dieu_khien = [hien_thi, tra_cuu_nut, xoa_trang_nut];
        for (int chi_so = 0; chi_so < cac_dieu_khien.Length; chi_so++)
        {
            cac_dieu_khien[chi_so].Dock = DockStyle.Fill;
            cac_dieu_khien[chi_so].Margin = Padding.Empty;
            khung.Controls.Add(cac_dieu_khien[chi_so], chi_so, 0);
        }
        return khung;
    }

    private void TaoNangCaoTimKiemKhung()
    {
        var khung=new KhungTimKiemNangCao(khop:_tim_kiem_khop,loai_tru:_tim_kiem_loai_tru,nut_tim:_nut_ap_dung_nang_cao,nut_xoa:_nut_xoa_trang_nang_cao);
        _tim_kiem_ten.PlaceholderText="VD: An (khớp nguyên từ)";_tim_kiem_ma.PlaceholderText="VD: NV001";
        _tim_kiem_luong_tu.PlaceholderText="Từ; VD: 10.000.000";_tim_kiem_luong_den.PlaceholderText="Đến; VD: 20.000.000";
        khung.ThemTruong("Họ và tên:",_tim_kiem_ten);khung.ThemTruong("Mã nhân viên:",_tim_kiem_ma);
        khung.ThemTruong("Phòng ban:",_tim_kiem_phong_ban);khung.ThemTruong("Chức vụ:",_tim_kiem_chuc_vu);
        khung.ThemTruong("Trạng thái:",_tim_kiem_trang_thai);
        khung.ThemTruong("Lương từ/đến:",KhungTimKiemNangCao.TaoKhoang(_tim_kiem_luong_tu,_tim_kiem_luong_den));
        khung.ThemTruong("Ngày vào từ/đến:",KhungTimKiemNangCao.TaoKhoang(_tim_kiem_vao_lam_tu,_tim_kiem_vao_lam_den));
        var bo_cuc=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};
        bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent,100));bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute,22));
        bo_cuc.Controls.Add(khung,0,0);bo_cuc.Controls.Add(_tim_kiem_tong_hop,0,1);_nang_cao_tim_kiem_khung.Controls.Add(bo_cuc);
    }

    private static DateTimePicker TaoTimKiemNgay() => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        ShowCheckBox = true,
        Value = DateTime.Today,
        Checked = false
    };

    private static void LienKetTimKiemCacTuyChon(ComboBox o_chon, IEnumerable<TimKiemTuyChon> cac_gia_tri)
    {
        string da_chon_ma = o_chon.SelectedValue?.ToString() ?? string.Empty;
        var cac_tuy_chon = new List<TimKiemTuyChon> { new("", "Tất cả") };
        cac_tuy_chon.AddRange(cac_gia_tri);
        o_chon.BindingContext ??= new BindingContext();
        o_chon.DisplayMember = nameof(TimKiemTuyChon.Nhan);
        o_chon.ValueMember = nameof(TimKiemTuyChon.Ma);
        o_chon.DataSource = cac_tuy_chon;
        o_chon.SelectedIndex = Math.Max(0, cac_tuy_chon.FindIndex(tuy_chon => tuy_chon.Ma == da_chon_ma));
    }

    // Bốn nút chỉ chuyển chế độ. Lưu/xác nhận xóa nằm trong vùng chức năng bên dưới.
    private void ChuyenCheDo(NhanVienThaoTac thao_tac)
    {
        if (_la_dang_luu) return;
        _hien_tai_thao_tac = thao_tac;
        DatLaiNhanVienNhapLieu(xoa_trang_lua_chon: thao_tac is NhanVienThaoTac.Them or NhanVienThaoTac.TimKiem);
        if (thao_tac is NhanVienThaoTac.Sua or NhanVienThaoTac.Xoa) ChonTuDanhSach();
        SuaCheDoHienThi();
    }

    private void SuaCheDoHienThi()
    {
        bool co_lua_chon = _la_sua_che_do && !string.IsNullOrWhiteSpace(_da_chon_ma);
        bool che_do_tim = _hien_tai_thao_tac == NhanVienThaoTac.TimKiem;
        _bo_cuc.RowStyles[2].Height = che_do_tim ? 248 : 166;
        _bo_cuc.RowStyles[4].Height = che_do_tim ? 0 : 34;
        _nhanh_tim_kiem_khung.Visible = !che_do_tim;
        _tham_so_goi_y_nhan.Visible = !che_do_tim;
        _nut_moi.Visible = _nut_nhap_xls.Visible = !che_do_tim;
        _nhap_lieu_khung.Visible = !che_do_tim;
        _nang_cao_tim_kiem_khung.Visible = che_do_tim;
        if (che_do_tim) _nang_cao_tim_kiem_khung.BringToFront(); else _nhap_lieu_khung.BringToFront();
        _nhap_lieu_khung.Enabled = !_la_dang_luu && (_hien_tai_thao_tac == NhanVienThaoTac.Them || _hien_tai_thao_tac == NhanVienThaoTac.Sua && co_lua_chon);
        _nut_luu.Visible = !che_do_tim;
        _nut_luu.Enabled = !_la_dang_luu && (_hien_tai_thao_tac == NhanVienThaoTac.Them || co_lua_chon);
        _nut_luu.Text = _hien_tai_thao_tac switch
        {
            NhanVienThaoTac.Sua => "Lưu thay đổi",
            NhanVienThaoTac.Xoa => "Xác nhận xóa",
            _ => "Lưu nhân viên mới"
        };
        _che_do_nhan.Text = _hien_tai_thao_tac switch
        {
            NhanVienThaoTac.Them => "Thêm nhân viên mới",
            NhanVienThaoTac.Sua => co_lua_chon ? $"Sửa nhân viên [{_da_chon_ma}]" : "Sửa: chọn nhân viên trong bảng bên dưới",
            NhanVienThaoTac.Xoa => co_lua_chon ? $"Xóa nhân viên [{_da_chon_ma}]" : "Xóa: chọn nhân viên trong bảng bên dưới",
            _ => "Tìm kiếm nhân viên"
        };
        DatDangHoatDongThaoTac(_hien_tai_thao_tac switch
        {
            NhanVienThaoTac.Sua => _nut_sua,
            NhanVienThaoTac.Xoa => _nut_xoa,
            NhanVienThaoTac.TimKiem => _nut_nang_cao_tim_kiem,
            _ => _nut_them
        });
    }

    private async Task LuuHienTaiThaoTacAsync()
    {
        if (_la_dang_luu || _hien_tai_thao_tac == NhanVienThaoTac.TimKiem) return;
        if (_hien_tai_thao_tac != NhanVienThaoTac.Them && (!_la_sua_che_do || string.IsNullOrWhiteSpace(_da_chon_ma)))
        {
            MessageBox.Show(this, "Vui lòng chọn một nhân viên trong bảng bên dưới.", "Chọn nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        _la_dang_luu = true;
        _noi_dung_khung.Enabled = false;
        SuaCheDoHienThi();
        try
        {
            if (_hien_tai_thao_tac == NhanVienThaoTac.Xoa) await XoaDaChonAsync();
            else await LuuNhanVienAsync(la_sua_che_do: _hien_tai_thao_tac == NhanVienThaoTac.Sua);
        }
        finally
        {
            _la_dang_luu = false;
            if (!IsDisposed) { _noi_dung_khung.Enabled = true; SuaCheDoHienThi(); }
        }
    }

    private void GanSuKienCacSuKien()
    {
        _nut_tai.Click += async (_, _) => await TaiDuLieuAsync();
        _nut_moi.Click += async (_, _) =>
        {
            if (_la_dang_luu) return;
            if (_hien_tai_thao_tac == NhanVienThaoTac.TimKiem) XoaTrangNangCaoTimKiem();
            else
            {
                DatLaiNhanVienNhapLieu();
                if (_hien_tai_thao_tac == NhanVienThaoTac.Them) await LamMoiTiepTheoNhanVienMaAsync();
            }
        };
        _nut_them.Click += async (_, _) =>
        {
            if (_la_dang_luu) return;
            ChuyenCheDo(NhanVienThaoTac.Them);
            await LamMoiTiepTheoNhanVienMaAsync();
        };
        _nut_sua.Click += (_, _) => ChuyenCheDo(NhanVienThaoTac.Sua);
        _nut_xoa.Click += (_, _) => ChuyenCheDo(NhanVienThaoTac.Xoa);
        _nut_nang_cao_tim_kiem.Click += (_, _) => ChuyenCheDo(NhanVienThaoTac.TimKiem);
        _nut_luu.Click += async (_, _) => await LuuHienTaiThaoTacAsync();

        _nut_phong_ban_tra_cuu.Click += async (_, _) => await ChonPhongBanAsync();
        _nut_phong_ban_xoa_trang.Click += (_, _) => XoaTrangPhongBan();
        _nut_chuc_vu_tra_cuu.Click += async (_, _) => await ChonChucVuAsync();
        _nut_chuc_vu_xoa_trang.Click += (_, _) => XoaTrangChucVu();

        _o_chu_nhanh_tim_kiem.TextChanged += (_, _) =>
        {
            KetXuatDanhSachNhanVien(LocDaLuuTamDanhSachNhanVien());
        };

        _nut_ap_dung_nang_cao.Click += (_, _) => ApDungNangCaoTimKiem();
        _nut_xoa_trang_nang_cao.Click += (_, _) => XoaTrangNangCaoTimKiem();
        foreach (TextBox du_lieu_nhap in new[] { _tim_kiem_ten, _tim_kiem_ma, _tim_kiem_luong_tu, _tim_kiem_luong_den })
            du_lieu_nhap.KeyDown += (_, tham_so) =>
            {
                if (tham_so.KeyCode != Keys.Enter || tham_so.SuppressKeyPress) return;
                tham_so.SuppressKeyPress = true;
                ApDungNangCaoTimKiem();
            };

        _nut_xuat_xls.Click += (_, _) => XuatExcel();
        _nut_nhap_xls.Click += async (_, _) => await NhapExcelAsync();

        _nhan_vien_danh_sach.SelectedIndexChanged += (_, _) =>
        {
            if (!_dang_cap_nhat_cac_du_lieu_nhap && !_la_dang_luu) ChonTuDanhSach();
        };
    }

    private void DatLaiNhanVienNhapLieu(bool xoa_trang_lua_chon = true)
    {
        _dang_cap_nhat_cac_du_lieu_nhap = true;
        _la_sua_che_do = false;
        _da_chon_ma = string.Empty;
        _o_chu_ma.Text = _hien_tai_thao_tac == NhanVienThaoTac.Them ? _tiep_theo_nhan_vien_ma : string.Empty;
        _o_chu_ma.ReadOnly = true;
        _o_chu_cuoi_ten.Clear();
        _o_chu_dau_ten.Clear();
        _o_ngay_ngay_sinh.Value = new DateTime(2000, 1, 1);
        _o_chon_gioi_tinh.SelectedIndex = 0;
        _o_chu_dien_thoai.Clear();
        _o_chu_email.Clear();
        XoaTrangPhongBan();
        XoaTrangChucVu();
        _o_ngay_vao_lam.Value = DateTime.Today;
        _o_chu_luong.Text = _toi_thieu_co_ban_luong.ToString("0.##", CultureInfo.InvariantCulture);
        _o_chon_trang_thai.SelectedIndex = 0;
        _o_chon_bang_cap.Text = string.Empty;
        if (xoa_trang_lua_chon) _nhan_vien_danh_sach.SelectedItems.Clear();
        _dang_cap_nhat_cac_du_lieu_nhap = false;
        SuaCheDoHienThi();
    }

    private void ChonTuDanhSach()
    {
        if (_hien_tai_thao_tac is not (NhanVienThaoTac.Sua or NhanVienThaoTac.Xoa)) return;
        if (_nhan_vien_danh_sach.SelectedItems.Count != 1
            || _nhan_vien_danh_sach.SelectedItems[0].Tag is not NhanVien nhan_vien)
        {
            DatLaiNhanVienNhapLieu(xoa_trang_lua_chon: false);
            return;
        }

        nhan_vien.DongBoHoTen();
        _la_sua_che_do = true;
        _da_chon_ma = nhan_vien.Ma;
        _o_chu_ma.Text = nhan_vien.Ma;
        // Khi sửa hồ sơ đang chọn, giữ mã nhân viên ở chế độ chỉ đọc.
        _o_chu_ma.ReadOnly = true;
        _o_chu_cuoi_ten.Text = nhan_vien.Ho;
        _o_chu_dau_ten.Text = nhan_vien.TenRieng;
        _o_ngay_ngay_sinh.Value = nhan_vien.NgaySinh < _o_ngay_ngay_sinh.MinDate ? new DateTime(2000, 1, 1) : nhan_vien.NgaySinh;
        _o_chon_gioi_tinh.SelectedItem = nhan_vien.GioiTinh;
        _o_chu_dien_thoai.Text = nhan_vien.SoDienThoai;
        _o_chu_email.Text = nhan_vien.Email ?? string.Empty;

        _da_chon_phong_ban_ma = nhan_vien.MaPhongBan;
        // Chỉ hiện tên; mã phòng ban vẫn được giữ riêng để lưu khóa ngoại.
        _o_chu_phong_ban_hien_thi.Text = nhan_vien.TenPhongBan;

        _da_chon_chuc_vu_ma = nhan_vien.MaChucVu;
        _o_chu_chuc_vu_hien_thi.Text = nhan_vien.TenChucVu;

        _o_ngay_vao_lam.Value = nhan_vien.NgayVaoLam < _o_ngay_vao_lam.MinDate ? DateTime.Today : nhan_vien.NgayVaoLam;
        _o_chu_luong.Text = nhan_vien.LuongCoBanHienHanh.ToString("0.##", CultureInfo.InvariantCulture);
        _o_chon_trang_thai.SelectedItem = nhan_vien.TrangThai;
        _o_chon_bang_cap.Text = nhan_vien.BangCap ?? string.Empty;

        SuaCheDoHienThi();
    }

    private async Task TaiDuLieuAsync()
    {
        try
        {
            _toi_thieu_co_ban_luong = await _tham_so_dich_vu.LayGiaTriThapPhanAsync("MIN_BASE_SALARY", 4960000m);
            _tham_so_goi_y_nhan.Text = $"Lương CB tối thiểu theo tham số hệ thống: {_toi_thieu_co_ban_luong:N0} VNĐ";
            if (!_la_sua_che_do && string.IsNullOrWhiteSpace(_o_chu_ma.Text))
                _o_chu_luong.Text = _toi_thieu_co_ban_luong.ToString("0.##", CultureInfo.InvariantCulture);

            List<NhanVien> danh_sach = await _nhan_vien_dich_vu.LayDanhSachAsync();
            _da_luu_tam_cac_muc = new ArrayList(danh_sach);
            var danh_sach_phong_ban = await _phong_ban_dich_vu.LayDanhSachAsync();
            var danh_sach_chuc_vu = await _chuc_vu_dich_vu.LayDanhSachAsync();
            LienKetTimKiemCacTuyChon(_tim_kiem_phong_ban, danh_sach_phong_ban.Select(muc => new TimKiemTuyChon(muc.Ma, muc.Ten)));
            LienKetTimKiemCacTuyChon(_tim_kiem_chuc_vu, danh_sach_chuc_vu.Select(muc => new TimKiemTuyChon(muc.Ma, muc.Ten)));
            LienKetTimKiemCacTuyChon(_tim_kiem_trang_thai, danh_sach.Select(muc => muc.TrangThai).Where(trang_thai => !string.IsNullOrWhiteSpace(trang_thai))
                .Distinct().OrderBy(trang_thai => trang_thai).Select(trang_thai => new TimKiemTuyChon(trang_thai, trang_thai)));
            KetXuatDanhSachNhanVien(LocDaLuuTamDanhSachNhanVien());
            if (_hien_tai_thao_tac == NhanVienThaoTac.Them) await LamMoiTiepTheoNhanVienMaAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tải danh sách nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task LuuNhanVienAsync(bool la_sua_che_do)
    {
        try
        {
            string goc_luong = string.IsNullOrWhiteSpace(_o_chu_luong.Text) ? "0" : _o_chu_luong.Text.Trim();
            if (!decimal.TryParse(goc_luong, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal luong)
                && !decimal.TryParse(goc_luong, NumberStyles.Number, CultureInfo.CurrentCulture, out luong))
            {
                throw new ArgumentException("Lương cơ bản hiện hành phải là số hợp lệ.");
            }

            var du_lieu_truyen = new NhanVien
            {
                Ma = la_sua_che_do ? _da_chon_ma : string.Empty,
                Ho = _o_chu_cuoi_ten.Text,
                TenRieng = _o_chu_dau_ten.Text,
                NgaySinh = _o_ngay_ngay_sinh.Value.Date,
                GioiTinh = _o_chon_gioi_tinh.SelectedItem?.ToString() ?? "Nam",
                SoDienThoai = _o_chu_dien_thoai.Text,
                Email = _o_chu_email.Text,
                MaPhongBan = _da_chon_phong_ban_ma,
                MaChucVu = _da_chon_chuc_vu_ma,
                NgayVaoLam = _o_ngay_vao_lam.Value.Date,
                LuongCoBanHienHanh = luong,
                TrangThai = _o_chon_trang_thai.SelectedItem?.ToString() ?? "Đang làm việc",
                BangCap = _o_chon_bang_cap.Text
            };

            string da_luu_ma = await _nhan_vien_dich_vu.LuuAsync(du_lieu_truyen, la_sua_che_do);
            DatLaiNhanVienNhapLieu();
            await TaiDuLieuAsync();
            MessageBox.Show(this, la_sua_che_do ? $"Đã cập nhật hồ sơ nhân viên {da_luu_ma}." : $"Đã thêm nhân viên {da_luu_ma}.",
                "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Kiểm tra hồ sơ nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task LamMoiTiepTheoNhanVienMaAsync()
    {
        int yeu_cau_phien_ban = ++_ma_xem_truoc_phien_ban;
        if (_hien_tai_thao_tac == NhanVienThaoTac.Them) _o_chu_ma.PlaceholderText = "Đang lấy mã...";
        try
        {
            string ma_tiep_theo = await _nhan_vien_dich_vu.XemMaTiepTheoAsync();
            if (IsDisposed || yeu_cau_phien_ban != _ma_xem_truoc_phien_ban) return;
            _tiep_theo_nhan_vien_ma = ma_tiep_theo;
            if (_hien_tai_thao_tac == NhanVienThaoTac.Them && !_la_sua_che_do) _o_chu_ma.Text = ma_tiep_theo;
        }
        catch (Exception ex)
        {
            if (IsDisposed || yeu_cau_phien_ban != _ma_xem_truoc_phien_ban) return;
            _tiep_theo_nhan_vien_ma = string.Empty;
            if (_hien_tai_thao_tac != NhanVienThaoTac.Them) return;
            _o_chu_ma.Clear();
            _o_chu_ma.PlaceholderText = "Chưa lấy được mã";
            MessageBox.Show(this, ex.Message, "Mã nhân viên tự động", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task XoaDaChonAsync()
    {
        if (!_la_sua_che_do || string.IsNullOrWhiteSpace(_o_chu_ma.Text))
            return;

        if (MessageBox.Show(this, $"Xóa nhân viên '{_o_chu_ma.Text}'?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            await _nhan_vien_dich_vu.XoaAsync(_o_chu_ma.Text);
            DatLaiNhanVienNhapLieu();
            await TaiDuLieuAsync();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task ChonPhongBanAsync()
    {
        try
        {
            List<PhongBan> danh_sach_phong_ban = await _phong_ban_dich_vu.LayDanhSachAsync();
            using var tra_cuu = new ManHinhChonPhongBan(_phong_ban_dich_vu, danh_sach_phong_ban);
            if (tra_cuu.ShowDialog(this) != DialogResult.OK)
                return;

            PhongBan? da_chon = ManHinhChonPhongBan.LayLuaChon();
            if (da_chon is null)
                return;

            _da_chon_phong_ban_ma = da_chon.Ma;
            _o_chu_phong_ban_hien_thi.Text = da_chon.Ten;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu phòng ban", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ChonChucVuAsync()
    {
        try
        {
            List<ChucVu> danh_sach_chuc_vu = await _chuc_vu_dich_vu.LayDanhSachAsync();
            using var tra_cuu = new ManHinhChonChucVu(_chuc_vu_dich_vu, danh_sach_chuc_vu);
            if (tra_cuu.ShowDialog(this) != DialogResult.OK)
                return;

            ChucVu? da_chon = ManHinhChonChucVu.LayLuaChon();
            if (da_chon is null)
                return;

            _da_chon_chuc_vu_ma = da_chon.Ma;
            _o_chu_chuc_vu_hien_thi.Text = da_chon.Ten;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu chức vụ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void XoaTrangPhongBan()
    {
        _da_chon_phong_ban_ma = null;
        _o_chu_phong_ban_hien_thi.Clear();
    }

    private void XoaTrangChucVu()
    {
        _da_chon_chuc_vu_ma = null;
        _o_chu_chuc_vu_hien_thi.Clear();
    }

    private void ApDungNangCaoTimKiem()
    {
        try
        {
            var loc = new BoLocNhanVien
            {
                Ten = _tim_kiem_ten.Text.Trim(),
                MaNhanVien = _tim_kiem_ma.Text.Trim(),
                MaPhongBan = _tim_kiem_phong_ban.SelectedValue?.ToString() ?? "",
                MaChucVu = _tim_kiem_chuc_vu.SelectedValue?.ToString() ?? "",
                TrangThai = _tim_kiem_trang_thai.SelectedValue?.ToString() ?? "",
                LuongTu = DocTimKiemLuong(_tim_kiem_luong_tu, "Lương từ"),
                LuongDen = DocTimKiemLuong(_tim_kiem_luong_den, "Lương đến"),
                VaoLamTu = _tim_kiem_vao_lam_tu.Checked ? _tim_kiem_vao_lam_tu.Value.Date : null,
                VaoLamDen = _tim_kiem_vao_lam_den.Checked ? _tim_kiem_vao_lam_den.Value.Date : null,
                KhopBatKy = _tim_kiem_khop.SelectedIndex == 1,
                LoaiTruKetQuaKhop = _tim_kiem_loai_tru.Checked
            };
            // Chỉ thay bộ lọc đang áp dụng sau khi BUS kiểm tra hợp lệ.
            var ket_qua = _nhan_vien_dich_vu.TimKiemTheoBoLoc(_da_luu_tam_cac_muc, loc);
            _da_ap_dung_tim_kiem_loc = loc;
            _o_chu_nhanh_tim_kiem.Clear();
            KetXuatDanhSachNhanVien(ket_qua);
            _tim_kiem_tong_hop.Text = $"Tìm thấy {ket_qua.Count} nhân viên. Có thể sửa các ô phía trên rồi bấm Tìm kiếm lại.";
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private ArrayList LocDaLuuTamDanhSachNhanVien()
    {
        var nguon = _da_ap_dung_tim_kiem_loc is null ? _da_luu_tam_cac_muc : _nhan_vien_dich_vu.TimKiemTheoBoLoc(_da_luu_tam_cac_muc, _da_ap_dung_tim_kiem_loc);
        return _nhan_vien_dich_vu.TimKiem(nguon, _o_chu_nhanh_tim_kiem.Text);
    }

    private static decimal? DocTimKiemLuong(TextBox du_lieu_nhap, string nhan)
    {
        return KhungTimKiemNangCao.DocSo(du_lieu_nhap,nhan);
    }

    private void XoaTrangNangCaoTimKiem()
    {
        _da_ap_dung_tim_kiem_loc = null;
        _tim_kiem_ten.Clear();
        _tim_kiem_ma.Clear();
        _tim_kiem_luong_tu.Clear();
        _tim_kiem_luong_den.Clear();
        _tim_kiem_phong_ban.SelectedIndex = _tim_kiem_chuc_vu.SelectedIndex = _tim_kiem_trang_thai.SelectedIndex = 0;
        _tim_kiem_vao_lam_tu.Checked = _tim_kiem_vao_lam_den.Checked = false;
        _tim_kiem_khop.SelectedIndex = 0;
        _tim_kiem_loai_tru.Checked = false;
        _o_chu_nhanh_tim_kiem.Clear();
        KetXuatDanhSachNhanVien(_da_luu_tam_cac_muc);
        _tim_kiem_tong_hop.Text = "Đã xóa bộ lọc, đang hiển thị toàn bộ nhân viên.";
    }

    private void XuatExcel()
    {
        try
        {
            using var hop_thoai = new SaveFileDialog
            {
                Filter = "Excel 97-2003 (*.xls)|*.xls",
                FileName = $"DanhSachNhanVien_{DateTime.Now:yyyyMMdd_HHmm}.xls",
                Title = "Xuất danh sách nhân viên ra Excel .xls"
            };
            if (hop_thoai.ShowDialog(this) != DialogResult.OK)
                return;

            _excel_dich_vu.XuatXLS(hop_thoai.FileName, _da_hien_thi_cac_muc);
            MessageBox.Show(this, $"Đã xuất {_da_hien_thi_cac_muc.Count} nhân viên ra tệp:\n{hop_thoai.FileName}",
                "Xuất Excel thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task NhapExcelAsync()
    {
        try
        {
            using var hop_thoai = new OpenFileDialog
            {
                Filter = "Excel 97-2003 (*.xls)|*.xls|Tất cả tệp (*.*)|*.*",
                Title = "Chọn tệp Excel .xls danh sách nhân viên để nhập"
            };
            if (hop_thoai.ShowDialog(this) != DialogResult.OK)
                return;

            KetQuaNhapNhanVien ket_qua = await _excel_dich_vu.NhapXLSAsync(hop_thoai.FileName);
            if (ket_qua.CoCacLoi)
            {
                string xem_truoc = string.Join(Environment.NewLine, ket_qua.CacLoi.Take(15));
                if (ket_qua.CacLoi.Count > 15)
                    xem_truoc += $"{Environment.NewLine}... và {ket_qua.CacLoi.Count - 15} lỗi khác.";

                MessageBox.Show(this,
                    $"Không thể nhập dữ liệu vì phát hiện {ket_qua.CacLoi.Count} lỗi:\n\n{xem_truoc}",
                    "Lỗi dữ liệu nhập Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await TaiDuLieuAsync();
            MessageBox.Show(this, $"Đã nhập thành công {ket_qua.DaNhapSoLuong} nhân viên từ tệp Excel.",
                "Nhập Excel thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi nhập Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void KetXuatDanhSachNhanVien(ArrayList nguon)
    {
        _da_hien_thi_cac_muc = new ArrayList(nguon);
        _dang_cap_nhat_cac_du_lieu_nhap = true;
        _nhan_vien_danh_sach.BeginUpdate();
        try
        {
            _nhan_vien_danh_sach.Items.Clear();
            foreach (object? doi_tuong in nguon)
            {
                if (doi_tuong is not NhanVien nhan_vien)
                    continue;

                nhan_vien.DongBoHoTen();
                _nhan_vien_danh_sach.Items.Add(new ListViewItem([
                    nhan_vien.Ma,
                    nhan_vien.Ho,
                    nhan_vien.TenRieng,
                    nhan_vien.NgaySinh.ToString("dd/MM/yyyy"),
                    nhan_vien.GioiTinh,
                    nhan_vien.SoDienThoai,
                    nhan_vien.Email ?? string.Empty,
                    nhan_vien.TenPhongBan,
                    nhan_vien.TenChucVu,
                    nhan_vien.NgayVaoLam.ToString("dd/MM/yyyy"),
                    nhan_vien.LuongCoBanHienHanh.ToString("N0"),
                    nhan_vien.TrangThai,
                    nhan_vien.BangCap ?? string.Empty
                ])
                {
                    Tag = nhan_vien
                });
            }
        }
        finally
        {
            _nhan_vien_danh_sach.EndUpdate();
            _dang_cap_nhat_cac_du_lieu_nhap = false;
        }
        DatLaiNhanVienNhapLieu();
        _ban_ghi_nhan.Text = $"Đang hiển thị {_da_hien_thi_cac_muc.Count} / {_da_luu_tam_cac_muc.Count} nhân viên.";
    }

    protected override void Dispose(bool dang_giai_phong)
    {
        if (dang_giai_phong) _nang_cao_tim_kiem_khung.Dispose();
        base.Dispose(dang_giai_phong);
    }

    private enum NhanVienThaoTac { Them, Sua, Xoa, TimKiem }
    private sealed record TimKiemTuyChon(string Ma, string Nhan);
}
