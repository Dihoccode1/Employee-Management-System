using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BUS;
using DAO;

namespace GUI;

/// <summary>Form tra cứu Phòng ban: lọc trên ArrayList ở BUS và trả kết quả qua biến static dùng một lần.</summary>
public sealed class ManHinhChonPhongBan : Form
{
    private readonly PhongBanBUS _phong_ban_dich_vu;
    private readonly ArrayList _danh_sach_phong_ban;
    private readonly TextBox _tim_kiem_o_nhap = new() { Dock = DockStyle.Top, PlaceholderText = "Tìm theo mã, tên hoặc mô tả phòng ban..." };
    private readonly ListView _phong_ban_danh_sach = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false
    };

    public ManHinhChonPhongBan(PhongBanBUS phong_ban_dich_vu, List<PhongBan> danh_sach_phong_ban)
    {
        _phong_ban_dich_vu = phong_ban_dich_vu;
        _danh_sach_phong_ban = new ArrayList(danh_sach_phong_ban);
        // Xóa lựa chọn cũ ngay khi mở lại form tra cứu để tránh dùng nhầm kết quả trước đó.
        KhoLuaChonTraCuu.DatPhongBan(null);

        Text = "Tra cứu phòng ban";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(680, 420);
        Font = new Font("Segoe UI", 9.5f);

        _phong_ban_danh_sach.Columns.Add("Mã phòng ban", 120);
        _phong_ban_danh_sach.Columns.Add("Tên phòng ban", 220);
        _phong_ban_danh_sach.Columns.Add("Mô tả", 310);

        var chon_nut = new Button { Text = "Chọn phòng ban", Dock = DockStyle.Bottom, Height = 36 };
        chon_nut.Click += (_, _) => XacNhanLuaChon();
        _phong_ban_danh_sach.DoubleClick += (_, _) => XacNhanLuaChon();
        _tim_kiem_o_nhap.TextChanged += (_, _) => KetXuatDanhSachPhongBan();
        AcceptButton = chon_nut;

        Controls.Add(_phong_ban_danh_sach);
        Controls.Add(_tim_kiem_o_nhap);
        Controls.Add(chon_nut);
        KetXuatDanhSachPhongBan();
        BoCucCotBang.ApDung(this);
    }

    /// <summary>Form gọi lấy đối tượng phòng ban đã chọn một lần rồi xóa biến static.</summary>
    public static PhongBan? LayLuaChon() => KhoLuaChonTraCuu.LayPhongBan();

    private void XacNhanLuaChon()
    {
        if (_phong_ban_danh_sach.SelectedItems.Count != 1)
            return;

        KhoLuaChonTraCuu.DatPhongBan((PhongBan)_phong_ban_danh_sach.SelectedItems[0].Tag!);
        DialogResult = DialogResult.OK;
    }

    private void KetXuatDanhSachPhongBan()
    {
        _phong_ban_danh_sach.BeginUpdate();
        try
        {
            _phong_ban_danh_sach.Items.Clear();
            foreach (PhongBan phong_ban in _phong_ban_dich_vu.TimKiem(_danh_sach_phong_ban, _tim_kiem_o_nhap.Text))
            {
                _phong_ban_danh_sach.Items.Add(new ListViewItem([
                    phong_ban.Ma,
                    phong_ban.Ten,
                    phong_ban.MoTa
                ])
                {
                    Tag = phong_ban
                });
            }
        }
        finally
        {
            _phong_ban_danh_sach.EndUpdate();
        }
    }
}
