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

/// <summary>Màn hình xem và cấu hình các tham số nghiệp vụ dùng chung (ngày công chuẩn, lương tối thiểu, ...).</summary>
public sealed class ManHinhThamSoHeThong : Form
{
    private readonly ThamSoHeThongBUS _dich_vu;
    private ArrayList _da_luu_tam_cac_muc = new();
    private bool _la_sua_che_do;

    private readonly Label _che_do_nhan = new()
    {
        Location = new Point(20, 12),
        AutoSize = true,
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
        ForeColor = Color.FromArgb(24, 90, 140),
        Text = "Chế độ: Thêm mới tham số nghiệp vụ"
    };
    private readonly TextBox _o_chu_ma = new() { Location = new Point(140, 42), Width = 210, MaxLength = 50 };
    private readonly TextBox _o_chu_ten = new() { Location = new Point(140, 76), Width = 210, MaxLength = 150 };
    private readonly TextBox _o_chu_gia_tri = new() { Location = new Point(140, 110), Width = 210, MaxLength = 200 };
    private readonly ComboBox _o_chon_loai = new() { Location = new Point(470, 42), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _o_chu_toi_thieu = new() { Location = new Point(470, 76), Width = 140, PlaceholderText = "Không giới hạn" };
    private readonly TextBox _o_chu_toi_da = new() { Location = new Point(720, 76), Width = 140, PlaceholderText = "Không giới hạn" };
    private readonly TextBox _o_chu_mo_ta = new() { Location = new Point(470, 110), Width = 390, MaxLength = 500 };
    private readonly TextBox _o_chu_tim_kiem = new() { Location = new Point(140, 150), Width = 320, PlaceholderText = "Tìm theo mã, tên, giá trị hoặc mô tả..." };

    private readonly Button _nut_moi = new() { Text = "Làm mới", Location = new Point(640, 40), Width = 80 };
    private readonly Button _nut_them = new() { Text = "Thêm mới", Location = new Point(728, 40), Width = 90 };
    private readonly Button _nut_sua = new() { Text = "Cập nhật", Location = new Point(826, 40), Width = 90 };
    private readonly Button _nut_xoa = new() { Text = "Xóa", Location = new Point(874, 74), Width = 80 };
    private readonly Button _nut_tai = new() { Text = "Tải lại", Location = new Point(874, 108), Width = 80 };

    private readonly ListView _tham_so_danh_sach = new()
    {
        Location = new Point(20, 192),
        Size = new Size(940, 330),
        Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false
    };

    public ManHinhThamSoHeThong(ThamSoHeThongBUS dich_vu)
    {
        _dich_vu = dich_vu;
        KhoiTaoGiaoDien();
        BoCucCotBang.ApDung(this);
    }

    public ManHinhThamSoHeThong(string? chuoi_ket_noi = null)
    {
        string ket_noi = chuoi_ket_noi
                      ?? Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
                      ?? "Server=localhost;Database=HumanResourceManagement;Integrated Security=True;TrustServerCertificate=True";
        _dich_vu = BoTaoDichVu.TaoHeThongThamSoDichVu(ket_noi);
        KhoiTaoGiaoDien();
    }

    private void KhoiTaoGiaoDien()
    {
        Text = "Tham số nghiệp vụ hệ thống";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(980, 540);
        MinimumSize = new Size(900, 480);
        Font = new Font("Segoe UI", 9.5f);

        _o_chon_loai.Items.AddRange(["INT", "DECIMAL", "STRING"]);
        _o_chon_loai.SelectedIndex = 1;

        _tham_so_danh_sach.Columns.Add("Mã tham số", 190);
        _tham_so_danh_sach.Columns.Add("Tên tham số", 210);
        _tham_so_danh_sach.Columns.Add("Giá trị", 100);
        _tham_so_danh_sach.Columns.Add("Kiểu", 75);
        _tham_so_danh_sach.Columns.Add("Tối thiểu", 90);
        _tham_so_danh_sach.Columns.Add("Tối đa", 95);
        _tham_so_danh_sach.Columns.Add("Mô tả", 260);

        Controls.AddRange([
            _che_do_nhan,
            new Label { Text = "Mã tham số:", Location = new Point(20, 45), AutoSize = true }, _o_chu_ma,
            new Label { Text = "Tên tham số:", Location = new Point(20, 79), AutoSize = true }, _o_chu_ten,
            new Label { Text = "Giá trị:", Location = new Point(20, 113), AutoSize = true }, _o_chu_gia_tri,
            new Label { Text = "Kiểu dữ liệu:", Location = new Point(370, 45), AutoSize = true }, _o_chon_loai,
            new Label { Text = "Giá trị Min:", Location = new Point(370, 79), AutoSize = true }, _o_chu_toi_thieu,
            new Label { Text = "Giá trị Max:", Location = new Point(630, 79), AutoSize = true }, _o_chu_toi_da,
            new Label { Text = "Mô tả:", Location = new Point(370, 113), AutoSize = true }, _o_chu_mo_ta,
            new Label { Text = "Tìm kiếm:", Location = new Point(20, 153), AutoSize = true }, _o_chu_tim_kiem,
            _nut_moi, _nut_them, _nut_sua, _nut_xoa, _nut_tai,
            _tham_so_danh_sach
        ]);

        _nut_tai.Click += async (_, _) => await TaiDuLieuAsync();
        _nut_moi.Click += (_, _) => ChuyenDenThemCheDo();
        _nut_them.Click += async (_, _) => await LuuAsync(la_sua_che_do: false);
        _nut_sua.Click += async (_, _) => await LuuAsync(la_sua_che_do: true);
        _nut_xoa.Click += async (_, _) => await XoaDaChonAsync();
        _o_chu_tim_kiem.TextChanged += (_, _) => KetXuatDanhSach(_dich_vu.TimKiem(_da_luu_tam_cac_muc, _o_chu_tim_kiem.Text));
        _tham_so_danh_sach.SelectedIndexChanged += (_, _) => ChonTuDanhSach();

        ChuyenDenThemCheDo();
        Shown += async (_, _) => await TaiDuLieuAsync();
    }

    private void ChuyenDenThemCheDo()
    {
        _la_sua_che_do = false;
        _o_chu_ma.Clear();
        _o_chu_ten.Clear();
        _o_chu_gia_tri.Clear();
        _o_chu_toi_thieu.Clear();
        _o_chu_toi_da.Clear();
        _o_chu_mo_ta.Clear();
        _o_chon_loai.SelectedIndex = 1;
        _o_chu_ma.ReadOnly = true;
        _tham_so_danh_sach.SelectedItems.Clear();
        _nut_them.Enabled = true;
        _nut_sua.Enabled = false;
        _nut_xoa.Enabled = false;
        _che_do_nhan.Text = "Chế độ: Thêm mới tham số nghiệp vụ";
    }

    private void ChonTuDanhSach()
    {
        if (_tham_so_danh_sach.SelectedItems.Count != 1 || _tham_so_danh_sach.SelectedItems[0].Tag is not ThamSoHeThong tham_so)
            return;

        _la_sua_che_do = true;
        _o_chu_ma.Text = tham_so.Ma;
        _o_chu_ten.Text = tham_so.Ten;
        _o_chu_gia_tri.Text = tham_so.GiaTri;
        _o_chon_loai.SelectedItem = tham_so.GiaTriLoai;
        _o_chu_toi_thieu.Text = tham_so.ToiThieuGiaTri?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
        _o_chu_toi_da.Text = tham_so.ToiDaGiaTri?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
        _o_chu_mo_ta.Text = tham_so.MoTa;
        _o_chu_ma.ReadOnly = true;
        _nut_them.Enabled = false;
        _nut_sua.Enabled = true;
        _nut_xoa.Enabled = true;
        _che_do_nhan.Text = $"Chế độ: Đang sửa tham số [{tham_so.Ma}]";
    }

    private async Task TaiDuLieuAsync()
    {
        try
        {
            List<ThamSoHeThong> danh_sach = await _dich_vu.LayDanhSachAsync();
            _da_luu_tam_cac_muc = new ArrayList(danh_sach);
            KetXuatDanhSach(_dich_vu.TimKiem(_da_luu_tam_cac_muc, _o_chu_tim_kiem.Text));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tải tham số", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task LuuAsync(bool la_sua_che_do)
    {
        try
        {
            decimal? toi_thieu_gia_tri = PhanTichTuyChonThapPhan(_o_chu_toi_thieu.Text, "Giá trị tối thiểu");
            decimal? toi_da_gia_tri = PhanTichTuyChonThapPhan(_o_chu_toi_da.Text, "Giá trị tối đa");

            var du_lieu_truyen = new ThamSoHeThong
            {
                Ma = _o_chu_ma.Text,
                Ten = _o_chu_ten.Text,
                GiaTri = _o_chu_gia_tri.Text,
                GiaTriLoai = _o_chon_loai.SelectedItem?.ToString() ?? "DECIMAL",
                ToiThieuGiaTri = toi_thieu_gia_tri,
                ToiDaGiaTri = toi_da_gia_tri,
                MoTa = _o_chu_mo_ta.Text
            };

            await _dich_vu.LuuAsync(du_lieu_truyen, la_sua_che_do);
            ChuyenDenThemCheDo();
            await TaiDuLieuAsync();
            MessageBox.Show(this, la_sua_che_do ? "Đã cập nhật tham số." : "Đã thêm tham số mới.",
                "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Kiểm tra tham số", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task XoaDaChonAsync()
    {
        if (!_la_sua_che_do || string.IsNullOrWhiteSpace(_o_chu_ma.Text))
            return;

        if (MessageBox.Show(this, $"Xóa tham số '{_o_chu_ma.Text}'?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            await _dich_vu.XoaAsync(_o_chu_ma.Text);
            ChuyenDenThemCheDo();
            await TaiDuLieuAsync();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void KetXuatDanhSach(ArrayList nguon)
    {
        _tham_so_danh_sach.BeginUpdate();
        try
        {
            _tham_so_danh_sach.Items.Clear();
            foreach (object? doi_tuong in nguon)
            {
                if (doi_tuong is not ThamSoHeThong tham_so)
                    continue;

                _tham_so_danh_sach.Items.Add(new ListViewItem([
                    tham_so.Ma,
                    tham_so.Ten,
                    tham_so.GiaTri,
                    tham_so.GiaTriLoai,
                    tham_so.ToiThieuGiaTri?.ToString("N0") ?? "-",
                    tham_so.ToiDaGiaTri?.ToString("N0") ?? "-",
                    tham_so.MoTa
                ])
                {
                    Tag = tham_so
                });
            }
        }
        finally
        {
            _tham_so_danh_sach.EndUpdate();
        }
    }

    private static decimal? PhanTichTuyChonThapPhan(string goc_van_ban, string truong_ten)
    {
        if (string.IsNullOrWhiteSpace(goc_van_ban))
            return null;

        string da_lam_sach = goc_van_ban.Trim();
        if (decimal.TryParse(da_lam_sach, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal gia_tri)
            || decimal.TryParse(da_lam_sach, NumberStyles.Number, CultureInfo.CurrentCulture, out gia_tri))
            return gia_tri;

        throw new ArgumentException($"{truong_ten} phải là số hợp lệ.");
    }
}
