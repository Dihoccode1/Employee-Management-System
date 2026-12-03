using BUS;
using DAO;

namespace GUI;

internal sealed class ManHinhChamCongThang : ManHinhLuongCoSo<ChamCongThang>
{
    private readonly ChamCongThangBUS _dich_vu;
    private readonly NhanVienBUS _nhan_vien_dich_vu;
    private readonly TextBox ma_nhan_vien = new() { Name="MaNhanVienCongThang", MaxLength=150,
        PlaceholderText="Nhập mã NV hoặc chọn gợi ý", AutoCompleteMode=AutoCompleteMode.SuggestAppend,
        AutoCompleteSource=AutoCompleteSource.CustomSource };
    private readonly TextBox _nhan_vien_ten = KetQuaONhap();
    private readonly NumericUpDown _thang = SoNguyenONhap(1, 12, DateTime.Today.Month);
    private readonly NumericUpDown _nam = SoNguyenONhap(1753, 9999, DateTime.Today.Year);
    private readonly TextBox _chuan_cac_ngay = KetQuaONhap();
    private readonly ComboBox _thuc_te_lam_viec_cac_ngay = new() { Name="NgayDiLamCongThang",
        DropDownStyle=ComboBoxStyle.DropDownList, BindingContext=new BindingContext(), FormatString="0.##" };
    private readonly NumericUpDown _huong_luong_nghi_cac_ngay = OSoNgay("NghiHuongLuongCongThang");
    private readonly NumericUpDown _khong_luong_nghi_cac_ngay = OSoNgay("NghiKhongLuongCongThang");
    private readonly NumericUpDown _co_phep_nghi_cac_ngay = OSoNgay("NghiCoPhepCongThang");
    private readonly NumericUpDown _khong_phep_nghi_cac_ngay = OSoNgay("NghiKhongPhepCongThang");
    private readonly NumericUpDown _tang_ca_gio = OSoNgay("GioTangCaCongThang",744);
    private readonly TextBox _bang_luong_lam_viec_cac_ngay = KetQuaONhap();
    private readonly TextBox tong_ngay = KetQuaONhap();
    private List<NhanVien> cac_nhan_vien = [];
    private bool dang_dien;

    public ManHinhChamCongThang(ChamCongThangBUS dich_vu, NhanVienBUS nhan_vien_dich_vu)
        : base("Thông tin chấm công tháng")
    {
        _dich_vu = dich_vu;
        _nhan_vien_dich_vu = nhan_vien_dich_vu;
        _thang.Name="ThangCongThang"; _nam.Name="NamCongThang";
        _chuan_cac_ngay.Name="NgayCongChuanCongThang";
        _nhan_vien_ten.Name="TenNhanVienCongThang";
        _bang_luong_lam_viec_cac_ngay.Name="NgayCongTinhLuongCongThang";
        tong_ngay.Name="TongNgayCongThang";
        ThemTruong("Mã nhân viên", NhanVienTruong(nhan_vien_dich_vu, ma_nhan_vien, _ => { }));
        ThemTruong("Tên nhân viên", _nhan_vien_ten);
        ThemTruong("Tháng", _thang);
        ThemTruong("Năm", _nam);
        ThemTruong("Ngày công chuẩn", _chuan_cac_ngay);
        ThemTruong("Ngày đi làm", _thuc_te_lam_viec_cac_ngay);
        ThemTruong("Nghỉ hưởng lương", _huong_luong_nghi_cac_ngay);
        ThemTruong("Nghỉ không lương", _khong_luong_nghi_cac_ngay);
        ThemTruong("Nghỉ có phép (tổng)", _co_phep_nghi_cac_ngay);
        ThemTruong("Nghỉ không phép", _khong_phep_nghi_cac_ngay);
        ThemTruong("Giờ tăng ca", _tang_ca_gio);
        ThemTruong("Ngày công tính lương", _bang_luong_lam_viec_cac_ngay);
        ThemTruong("Tổng ngày / chuẩn", tong_ngay);
        ThemTruong("Cách phân loại nghỉ", new TextBox { ReadOnly=true, Text="Có phép gồm nghỉ hưởng lương và nghỉ có phép không lương." });
        ThemNut("Kiểm tra công", XemTruocAsync);
        ma_nhan_vien.TextChanged += (_,_) => HienTenNhanVien();
        _thang.ValueChanged += (_,_) => { if(!dang_dien) CapNhatKy(); };
        _nam.ValueChanged += (_,_) => { if(!dang_dien) CapNhatKy(); };
        _thuc_te_lam_viec_cac_ngay.SelectedIndexChanged += (_,_) => CapNhatTong();
        foreach(var o in new[] {_huong_luong_nghi_cac_ngay,_khong_luong_nghi_cac_ngay,_co_phep_nghi_cac_ngay,_khong_phep_nghi_cac_ngay,_tang_ca_gio})
            o.ValueChanged += (_,_) => CapNhatTong();
        CapNhatKy();

        ThemCot(nameof(ChamCongThang.Ma), "Mã");
        ThemCot(nameof(ChamCongThang.TenNhanVien), "Nhân viên");
        ThemCot(nameof(ChamCongThang.Thang), "Tháng");
        ThemCot(nameof(ChamCongThang.Nam), "Năm");
        ThemCot(nameof(ChamCongThang.NgayCongChuan), "Ngày công chuẩn", "N2");
        ThemCot(nameof(ChamCongThang.NgayDiLam), "Ngày đi làm", "N2");
        ThemCot(nameof(ChamCongThang.NgayNghiHuongLuong), "Nghỉ hưởng lương", "N2");
        ThemCot(nameof(ChamCongThang.NgayNghiKhongLuong), "Nghỉ không lương", "N2");
        ThemCot(nameof(ChamCongThang.NgayNghiCoPhep), "Nghỉ có phép", "N2");
        ThemCot(nameof(ChamCongThang.NgayNghiKhongPhep), "Nghỉ không phép", "N2");
        ThemCot(nameof(ChamCongThang.GioTangCa), "Giờ tăng ca", "N2");
        ThemCot(nameof(ChamCongThang.NgayCongTinhLuong), "Ngày công tính lương", "N2");
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync()
    {
        cac_nhan_vien = await _nhan_vien_dich_vu.LayDanhSachAsync();
        var goi_y = new AutoCompleteStringCollection();
        goi_y.AddRange(cac_nhan_vien.Select(n => $"{n.Ma} - {n.HoTen}").ToArray());
        ma_nhan_vien.AutoCompleteCustomSource = goi_y;
        HienTenNhanVien();
        DatCacBanGhi(await _dich_vu.LayDanhSachAsync());
    }

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not ChamCongThang muc)
            return;

        _da_chon_ma = muc.Ma;
        dang_dien=true;
        try
        {
            ma_nhan_vien.Text = muc.MaNhanVien;
            _thang.Value = muc.Thang; _nam.Value = muc.Nam;
            CapNhatKy(muc.NgayDiLam);
            _huong_luong_nghi_cac_ngay.Value=muc.NgayNghiHuongLuong;
            _khong_luong_nghi_cac_ngay.Value=muc.NgayNghiKhongLuong;
            _co_phep_nghi_cac_ngay.Value=muc.NgayNghiCoPhep;
            _khong_phep_nghi_cac_ngay.Value=muc.NgayNghiKhongPhep;
            _tang_ca_gio.Value=muc.GioTangCa;
        }
        finally {dang_dien=false;}
        CapNhatTong();
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        dang_dien=true;
        try
        {
            ma_nhan_vien.Clear(); _nhan_vien_ten.Clear();
            _thang.Value=DateTime.Today.Month; _nam.Value=DateTime.Today.Year;
            CapNhatKy(0);
            foreach(var o in new[] {_huong_luong_nghi_cac_ngay,_khong_luong_nghi_cac_ngay,_co_phep_nghi_cac_ngay,_khong_phep_nghi_cac_ngay,_tang_ca_gio}) o.Value=0;
        }
        finally {dang_dien=false;}
        CapNhatTong();
    }

    private Task XemTruocAsync()
    {
        _ = ChamCongThangBUS.KiemTraNhapTay(DocNhapLieu());
        CapNhatTong();
        MessageBox.Show(this,"Số ngày hợp lệ, tổng ngày khớp công chuẩn.","Kiểm tra công",MessageBoxButtons.OK,MessageBoxIcon.Information);
        return Task.CompletedTask;
    }

    private static NumericUpDown OSoNgay(string ten, decimal toi_da=31) => new()
        {Name=ten,Maximum=toi_da,DecimalPlaces=2,Increment=0.5m};

    private string MaNhanVienNhap() => ma_nhan_vien.Text.Split(" - ",2,StringSplitOptions.None)[0].Trim().ToUpperInvariant();

    private void HienTenNhanVien() => _nhan_vien_ten.Text =
        cac_nhan_vien.FirstOrDefault(n=>string.Equals(n.Ma,MaNhanVienNhap(),StringComparison.OrdinalIgnoreCase))?.HoTen ?? "";

    private void CapNhatKy(decimal? ngay_di_lam=null)
    {
        decimal chuan=ChamCongThangBUS.TinhNgayCongChuan((int)_thang.Value,(int)_nam.Value);
        _chuan_cac_ngay.Text=$"{chuan:0.##} ngày (trừ Chủ nhật)";
        decimal da_chon=ngay_di_lam ?? (_thuc_te_lam_viec_cac_ngay.SelectedItem is decimal so ? so : 0);
        var cac_ngay=Enumerable.Range(0,(int)chuan*2+1).Select(n=>n/2m).ToList();
        if(da_chon<=chuan && !cac_ngay.Contains(da_chon)) {cac_ngay.Add(da_chon);cac_ngay.Sort();}
        _thuc_te_lam_viec_cac_ngay.DataSource=cac_ngay;
        _thuc_te_lam_viec_cac_ngay.SelectedItem=da_chon;
        CapNhatTong();
    }

    private void CapNhatTong()
    {
        if(dang_dien) return;
        decimal lam=_thuc_te_lam_viec_cac_ngay.SelectedItem is decimal so ? so : 0;
        decimal tong=lam+_huong_luong_nghi_cac_ngay.Value+_khong_luong_nghi_cac_ngay.Value;
        decimal chuan=ChamCongThangBUS.TinhNgayCongChuan((int)_thang.Value,(int)_nam.Value);
        tong_ngay.Text=$"{tong:0.##} / {chuan:0.##} ngày";
        tong_ngay.ForeColor=tong==chuan ? Color.DarkGreen : Color.Firebrick;
        _bang_luong_lam_viec_cac_ngay.Text=$"{lam+_huong_luong_nghi_cac_ngay.Value:0.##}";
    }

    private ChamCongThang DocNhapLieu()
    {
        if(string.IsNullOrEmpty(_da_chon_ma)) KiemTraKyThemMoi.Ky((int)_thang.Value,(int)_nam.Value,"Kỳ chấm công tháng");
        if(_thuc_te_lam_viec_cac_ngay.SelectedItem is not decimal lam)
            throw new ArgumentException("Hãy chọn số ngày đi làm trong công chuẩn của tháng.");
        if(!cac_nhan_vien.Any(n=>string.Equals(n.Ma,MaNhanVienNhap(),StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Mã nhân viên không tồn tại. Hãy nhập mã hoặc chọn từ gợi ý.");
        return new() {Ma=_da_chon_ma,MaNhanVien=MaNhanVienNhap(),Thang=(int)_thang.Value,Nam=(int)_nam.Value,
            NgayDiLam=lam,NgayNghiHuongLuong=_huong_luong_nghi_cac_ngay.Value,NgayNghiKhongLuong=_khong_luong_nghi_cac_ngay.Value,
            NgayNghiCoPhep=_co_phep_nghi_cac_ngay.Value,NgayNghiKhongPhep=_khong_phep_nghi_cac_ngay.Value,GioTangCa=_tang_ca_gio.Value};
    }

    protected override Task<string> LuuBanGhiAsync() => _dich_vu.LuuNhapTayAsync(DocNhapLieu());

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(_da_chon_ma);
}
