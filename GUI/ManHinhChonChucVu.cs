using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BUS;
using DAO;

namespace GUI;

/// <summary>Form tra cứu Chức vụ: lọc trên ArrayList ở BUS và trả kết quả qua biến static dùng một lần.</summary>
public sealed class ManHinhChonChucVu : Form
{
    private readonly ChucVuBUS _chuc_vu_dich_vu;
    private readonly ArrayList _danh_sach_chuc_vu;
    private readonly TextBox _tim_kiem_o_nhap = new() { Dock = DockStyle.Top, PlaceholderText = "Tìm theo mã, tên hoặc mô tả chức vụ..." };
    private readonly ListView _chuc_vu_danh_sach = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false
    };

    public ManHinhChonChucVu(ChucVuBUS chuc_vu_dich_vu, List<ChucVu> danh_sach_chuc_vu)
    {
        _chuc_vu_dich_vu = chuc_vu_dich_vu;
        _danh_sach_chuc_vu = new ArrayList(danh_sach_chuc_vu);
        // Xóa lựa chọn cũ mỗi lần mở lại form tra cứu.
        KhoLuaChonTraCuu.DatChucVu(null);

        Text = "Tra cứu chức vụ";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(700, 420);
        Font = new Font("Segoe UI", 9.5f);

        _chuc_vu_danh_sach.Columns.Add("Mã chức vụ", 120);
        _chuc_vu_danh_sach.Columns.Add("Tên chức vụ", 180);
        _chuc_vu_danh_sach.Columns.Add("Phụ cấp chức vụ", 130);
        _chuc_vu_danh_sach.Columns.Add("Mô tả", 240);

        var chon_nut = new Button { Text = "Chọn chức vụ", Dock = DockStyle.Bottom, Height = 36 };
        chon_nut.Click += (_, _) => XacNhanLuaChon();
        _chuc_vu_danh_sach.DoubleClick += (_, _) => XacNhanLuaChon();
        _tim_kiem_o_nhap.TextChanged += (_, _) => KetXuatDanhSachChucVu();
        AcceptButton = chon_nut;

        Controls.Add(_chuc_vu_danh_sach);
        Controls.Add(_tim_kiem_o_nhap);
        Controls.Add(chon_nut);
        KetXuatDanhSachChucVu();
        BoCucCotBang.ApDung(this);
    }

    /// <summary>Form gọi lấy đối tượng chức vụ đã chọn một lần rồi xóa biến static.</summary>
    public static ChucVu? LayLuaChon() => KhoLuaChonTraCuu.LayChucVu();

    private void XacNhanLuaChon()
    {
        if (_chuc_vu_danh_sach.SelectedItems.Count != 1)
            return;

        KhoLuaChonTraCuu.DatChucVu((ChucVu)_chuc_vu_danh_sach.SelectedItems[0].Tag!);
        DialogResult = DialogResult.OK;
    }

    private void KetXuatDanhSachChucVu()
    {
        _chuc_vu_danh_sach.BeginUpdate();
        try
        {
            _chuc_vu_danh_sach.Items.Clear();
            foreach (ChucVu chuc_vu in _chuc_vu_dich_vu.TimKiem(_danh_sach_chuc_vu, _tim_kiem_o_nhap.Text))
            {
                _chuc_vu_danh_sach.Items.Add(new ListViewItem([
                    chuc_vu.Ma,
                    chuc_vu.Ten,
                    chuc_vu.SoTienPhuCap.ToString("N0"),
                    chuc_vu.MoTa
                ])
                {
                    Tag = chuc_vu
                });
            }
        }
        finally
        {
            _chuc_vu_danh_sach.EndUpdate();
        }
    }
}
