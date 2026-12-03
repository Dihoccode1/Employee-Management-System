using BUS;
using DAO;

namespace GUI;

// Bốn chế độ dùng cùng khung với các tab lương; dữ liệu đọc/ghi qua BUS, không có SQL tại GUI.
internal sealed class ManHinhThongTinPhat : ManHinhLuongCoSo<ThongTinPhat>
{
    private readonly ThongTinPhatBUS _dich_vu;
    private readonly ComboBox _bang_luong = LuaChonONhap();
    private readonly ComboBox _quy_dinh = LuaChonONhap();
    private readonly NumericUpDown _so_tien = SoONhap(ToiDaTien);
    private readonly TextBox _ly_do = VanBanONhapCho(500);
    private readonly TextBox _nhan_vien = KetQuaONhap();
    private readonly TextBox _ky_luong = KetQuaONhap();
    private readonly TextBox _thuc_nhan = KetQuaONhap();
    private readonly TextBox _ghi_chu = KetQuaONhap();
    private List<ThongTinPhat> _cac_ky_luong = [];
    private List<QuyDinhPhat> _cac_quy_dinh = [];
    private ThongTinPhat? _ban_goc;

    public ManHinhThongTinPhat(ThongTinPhatBUS dich_vu) : base("Thông tin phạt")
    {
        _dich_vu = dich_vu;
        _bang_luong.DropDownWidth = 650;
        ThemTruong("Bảng lương / nhân viên", _bang_luong);
        ThemTruong("Quy định phạt", _quy_dinh);
        ThemTruong("Nhân viên", _nhan_vien);
        ThemTruong("Kỳ lương", _ky_luong);
        ThemTruong("Tiền phạt", _so_tien);
        ThemTruong("Lý do phạt", _ly_do);
        ThemTruong("Thực nhận sau phạt", _thuc_nhan);
        ThemTruong("Lưu ý", _ghi_chu);
        _ghi_chu.Text = "Xóa chỉ bỏ khoản phạt; bảng lương vẫn được giữ.";

        ThemCot(nameof(ThongTinPhat.Ma), "Mã bảng lương");
        ThemCot(nameof(ThongTinPhat.MaNhanVien), "Mã nhân viên");
        ThemCot(nameof(ThongTinPhat.TenNhanVien), "Nhân viên");
        ThemCot(nameof(ThongTinPhat.Thang), "Tháng");
        ThemCot(nameof(ThongTinPhat.Nam), "Năm");
        ThemCot(nameof(ThongTinPhat.QuyDinhTen), "Quy định phạt");
        ThemCot(nameof(ThongTinPhat.SoTienPhat), "Tiền phạt", "N2");
        ThemCot(nameof(ThongTinPhat.LyDo), "Lý do phạt");
        ThemCot(nameof(ThongTinPhat.LuongThucNhan), "Lương thực nhận", "N2");
        ThemCot(nameof(ThongTinPhat.TrangThai), "Trạng thái bảng lương");

        _bang_luong.SelectedValueChanged += (_, _) => HienThiKyLuong();
        _so_tien.ValueChanged += (_, _) => HienThiThucNhan();
        // Chỉ gợi ý khi người dùng chọn quy định; việc nạp bản ghi cũ giữ nguyên số tiền/lý do.
        _quy_dinh.SelectionChangeCommitted += (_, _) =>
        {
            var quy_dinh = _cac_quy_dinh.FirstOrDefault(muc => muc.Ma == LuaChonMa(_quy_dinh));
            if (quy_dinh is null) return;
            _so_tien.Value = quy_dinh.SoTienPhat;
            if (string.IsNullOrWhiteSpace(_ly_do.Text)) _ly_do.Text = quy_dinh.Ten;
        };
    }

    // Không sinh mã phạt riêng vì khoản phạt thuộc bảng lương có sẵn.
    protected override Task<string> XemMaTiepTheoAsync() => Task.FromResult("Theo mã bảng lương");

    protected override async Task TaiCacBanGhiAsync()
    {
        _cac_ky_luong = await _dich_vu.LayBangLuongAsync();
        _cac_quy_dinh = await _dich_vu.LayQuyDinhAsync();
        LienKetCacLuaChon(_quy_dinh, [new() { Ma = "", Ten = "Không gắn quy định / nhiều lỗi" },
            .._cac_quy_dinh.Select(muc => new MucTraCuu { Ma = muc.Ma, Ten = muc.Ten })]);
        DatCacBanGhi(_cac_ky_luong.Where(muc => muc.SoTienPhat > 0).ToList());
    }

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not ThongTinPhat muc) return;
        _da_chon_ma = muc.Ma;
        // Sửa/xóa chỉ tác động kỳ đã chọn, không cho chuyển khoản phạt sang nhân viên khác.
        LienKetCacLuaChon(_bang_luong, [LuaChonKy(muc)]);
        _bang_luong.SelectedValue = muc.Ma;
        _ban_goc = muc;
        _quy_dinh.SelectedValue = muc.MaQuyDinhPhat ?? "";
        _so_tien.Value = muc.SoTienPhat;
        _ly_do.Text = muc.LyDo;
        HienThiKyLuong();
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _ban_goc = null;
        LienKetCacLuaChon(_bang_luong, _cac_ky_luong.Where(muc => muc.SoTienPhat <= 0).Select(LuaChonKy).ToList());
        _quy_dinh.SelectedValue = "";
        _so_tien.Value = 0;
        _ly_do.Clear();
        _nhan_vien.Clear();
        _ky_luong.Clear();
        _thuc_nhan.Clear();
    }

    private static MucTraCuu LuaChonKy(ThongTinPhat muc) => new()
    {
        Ma = muc.Ma, Ten = $"{muc.Ma} — {muc.MaNhanVien} - {muc.TenNhanVien} — {muc.Thang:00}/{muc.Nam}"
    };

    private void HienThiKyLuong()
    {
        _ban_goc = _cac_ky_luong.FirstOrDefault(muc => muc.Ma == LuaChonMa(_bang_luong));
        _nhan_vien.Text = _ban_goc is null ? "" : $"{_ban_goc.MaNhanVien} - {_ban_goc.TenNhanVien}";
        _ky_luong.Text = _ban_goc is null ? "" : $"{_ban_goc.Thang:00}/{_ban_goc.Nam}";
        HienThiThucNhan();
    }

    private void HienThiThucNhan() => _thuc_nhan.Text = _ban_goc is null ? "" :
        (_ban_goc.LuongThucNhan + _ban_goc.SoTienPhat - _so_tien.Value).ToString("N2");

    protected override Task<string> LuuBanGhiAsync()
    {
        var ban_goc = _ban_goc ?? throw new ArgumentException("Hãy chọn bảng lương của nhân viên. Nếu chưa có, lập bảng lương trước.");
        return string.IsNullOrEmpty(_da_chon_ma)
            ? _dich_vu.ThemAsync(ban_goc, _so_tien.Value, _ly_do.Text, LuaChonMa(_quy_dinh))
            : _dich_vu.SuaAsync(ban_goc, _so_tien.Value, _ly_do.Text, LuaChonMa(_quy_dinh));
    }

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(
        _ban_goc ?? throw new ArgumentException("Hãy chọn khoản phạt cần xóa."));
}
