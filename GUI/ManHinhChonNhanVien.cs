using System.Collections;
using BUS;
using DAO;

namespace GUI;

public sealed class ManHinhChonNhanVien : Form
{
    private readonly NhanVienBUS _nhan_vien_dich_vu;
    private readonly ArrayList _danh_sach_nhan_vien;
    private readonly TextBox _tim_kiem_o_nhap = new() { Dock = DockStyle.Top, PlaceholderText = "Tìm theo mã hoặc họ tên" };
    private readonly ListView _nhan_vien_danh_sach = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false
    };

    public ManHinhChonNhanVien(NhanVienBUS nhan_vien_dich_vu, List<NhanVien> danh_sach_nhan_vien)
    {
        _nhan_vien_dich_vu = nhan_vien_dich_vu;
        _danh_sach_nhan_vien = new ArrayList(danh_sach_nhan_vien);
        // Xóa lựa chọn cũ mỗi lần mở lại form tra cứu.
        KhoLuaChonTraCuu.DatNhanVien(null);

        Text = "Chọn nhân viên";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(580, 380);
        _nhan_vien_danh_sach.Columns.Add("Mã nhân viên", 140);
        _nhan_vien_danh_sach.Columns.Add("Họ tên", 390);

        var chon_nut = new Button { Text = "Chọn", Dock = DockStyle.Bottom, Height = 36 };
        chon_nut.Click += (_, _) => XacNhanLuaChon();
        _nhan_vien_danh_sach.DoubleClick += (_, _) => XacNhanLuaChon();
        _tim_kiem_o_nhap.TextChanged += (_, _) => KetXuatDanhSachNhanVien();
        AcceptButton = chon_nut;

        Controls.Add(_nhan_vien_danh_sach);
        Controls.Add(_tim_kiem_o_nhap);
        Controls.Add(chon_nut);
        KetXuatDanhSachNhanVien();
        BoCucCotBang.ApDung(this);
    }

    // Form gọi lấy kết quả một lần qua KhoLuaChonTraCuu (static). Lần mở tiếp theo không dùng lại lựa chọn cũ.
    public static NhanVien? LayLuaChon() => KhoLuaChonTraCuu.LayNhanVien();

    private void XacNhanLuaChon()
    {
        if (_nhan_vien_danh_sach.SelectedItems.Count != 1)
            return;

        KhoLuaChonTraCuu.DatNhanVien((NhanVien)_nhan_vien_danh_sach.SelectedItems[0].Tag!);
        DialogResult = DialogResult.OK;
    }

    private void KetXuatDanhSachNhanVien()
    {
        _nhan_vien_danh_sach.BeginUpdate();
        try
        {
            _nhan_vien_danh_sach.Items.Clear();
            foreach (NhanVien nhan_vien in _nhan_vien_dich_vu.TimKiem(_danh_sach_nhan_vien, _tim_kiem_o_nhap.Text))
            {
                _nhan_vien_danh_sach.Items.Add(new ListViewItem([nhan_vien.Ma, nhan_vien.HoTen])
                {
                    Tag = nhan_vien
                });
            }
        }
        finally
        {
            _nhan_vien_danh_sach.EndUpdate();
        }
    }
}
