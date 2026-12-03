using System.Collections;
using BUS;
using DAO;

namespace GUI;

internal abstract class ManHinhLuongCoSo<T> : ManHinhThaoTacCoSo
{
    private readonly BoDungLocThongTinLuong<T>? bo_loc;
    private ArrayList _cac_ban_ghi = new();
    protected ArrayList CacBanGhi => _cac_ban_ghi;
    private BoLocThongTinLuong loc = new();

    protected const decimal ToiDaTien = 9999999999999999.99m;

    protected ManHinhLuongCoSo(string tieu_de, bool dung_bo_loc_chung = true)
        : base(tieu_de, tieu_de.Replace("Thông tin ", "").ToLowerInvariant())
    {
        if (!dung_bo_loc_chung) return;
        bo_loc=new BoDungLocThongTinLuong<T>(_nang_cao_tim_kiem);
    }

    protected override void ApDungTimKiem()
    {
        _bang.DataSource=TimKiemThongTinLuongBUS.TimKiem<T>(_cac_ban_ghi,loc,_tim_kiem_o_nhap.Text);
    }

    protected void DatCacBanGhi(List<T> cac_ban_ghi)
    {
        _cac_ban_ghi=new ArrayList(cac_ban_ghi);
        bo_loc?.NapLuaChon(cac_ban_ghi);
    }

    protected void ThemNutXemChiTiet(Action<T> mo_chi_tiet)
    {
        var nut=ThemNutChucNang("Xem chi tiết",()=>
        {
            if(_bang.Enabled && _bang.SelectedRows.Count==1 && _bang.CurrentRow?.DataBoundItem is T muc)
                mo_chi_tiet(muc);
        });
        nut.Name="XemChiTiet"+typeof(T).Name;
        void CapNhat() => nut.Enabled=_bang.Enabled && _bang.SelectedRows.Count==1 && _bang.CurrentRow?.DataBoundItem is T;
        _bang.SelectionChanged+=(_,_)=>CapNhat();
        _bang.CurrentCellChanged+=(_,_)=>CapNhat();
        _bang.EnabledChanged+=(_,_)=>CapNhat();
        _bang.DataBindingComplete+=(_,_)=>CapNhat();
        CapNhat();
    }

    protected static TextBox VanBanONhapCho(int toi_da) => new() { MaxLength = toi_da };
    protected static TextBox KetQuaONhap() => new() { ReadOnly = true };
    protected static NumericUpDown SoNguyenONhap(int toi_thieu, int toi_da, int gia_tri) =>
        new() { Minimum = toi_thieu, Maximum = toi_da, Value = gia_tri };

    protected static void LienKetTuyChonDanhSachDuAn(ComboBox o_nhap, List<MucTraCuu> danh_sach_du_an)
    {
        var cac_lua_chon = new List<MucTraCuu> { new() { Ma = string.Empty, Ten = "Không có dự án" } };
        cac_lua_chon.AddRange(danh_sach_du_an);
        LienKetCacLuaChon(o_nhap, cac_lua_chon);
    }

    protected Control NhanVienTruong(NhanVienBUS dich_vu, TextBox nhan_vien_ten, Action<string> dat_ma)
    {
        var dong = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Height = 32 };
        dong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        dong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        nhan_vien_ten.Dock = DockStyle.Fill;
        var tra_cuu_nut = new Button { Text = "…", Dock = DockStyle.Fill, AccessibleName = "Chọn nhân viên" };
        tra_cuu_nut.Click += async (_, _) => await ThucHienAsync(async () =>
        {
            tra_cuu_nut.Enabled = false;
            try
            {
                using var man_hinh = new ManHinhChonNhanVien(dich_vu, await dich_vu.LayDanhSachAsync());
                if (dong.IsDisposed || man_hinh.ShowDialog(dong.FindForm()) != DialogResult.OK)
                    return;

                NhanVien? nhan_vien = ManHinhChonNhanVien.LayLuaChon();
                if (nhan_vien is null)
                    return;

                dat_ma(nhan_vien.Ma);
                nhan_vien_ten.Text = $"{nhan_vien.Ma} - {nhan_vien.HoTen}";
            }
            catch (Exception) when (dong.IsDisposed)
            {
            }
            catch (Exception)
            {
                MessageBox.Show(dong.FindForm(), "Không thể tải danh sách nhân viên.", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!tra_cuu_nut.IsDisposed)
                    tra_cuu_nut.Enabled = true;
            }
        });
        dong.Controls.Add(nhan_vien_ten, 0, 0);
        dong.Controls.Add(tra_cuu_nut, 1, 0);
        return dong;
    }

    protected override void DatNangCaoLoc()
    {
        var moi=bo_loc!.Doc(_nang_cao_tim_kiem.KhopBatKy,_nang_cao_tim_kiem.LoaiTruKetQuaKhop);
        _=TimKiemThongTinLuongBUS.TimKiem<T>(_cac_ban_ghi,moi);
        loc=moi;
    }

    protected override void XoaTrangNangCaoLoc() =>
        loc = new();
}
