using DAO;

namespace GUI;

// Cho phép chỉnh điều kiện số rồi trả lại bộ lọc cho ManHinhLuongCoSo.cs.
internal sealed class ManHinhTimKiemLuong : Form
{
    private readonly CheckBox _dung_so_tien = new() { Text = "Bật điều kiện số", AutoSize = true };
    private readonly ComboBox _ghep = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _so_sanh = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _so_tien = new()
    {
        DecimalPlaces = 2,
        ThousandsSeparator = true,
        Maximum = 9999999999999999.99m
    };
    private readonly CheckBox _phu_dinh = new() { Text = "NOT (phủ định kết quả)", AutoSize = true };
    private static readonly (string Nhan, ToanTuTimKiemLuong GiaTri)[] CacPhepSoSanh =
    [
        ("=", ToanTuTimKiemLuong.Bang), ("<>", ToanTuTimKiemLuong.KhongBang),
        (">", ToanTuTimKiemLuong.LonHon), (">=", ToanTuTimKiemLuong.LonHonHoacBang),
        ("<", ToanTuTimKiemLuong.NhoHon), ("<=", ToanTuTimKiemLuong.NhoHonHoacBang)
    ];

    public BoLocTimKiemLuong Loc { get; private set; }

    // TƯ DUY: Nhận bộ lọc cùng tên trường số để mở hộp thoại tìm kiếm.
    public ManHinhTimKiemLuong(string so_tien_nhan, BoLocTimKiemLuong loc)
    {
        // Bước 1: Đưa giá trị của bộ lọc hiện tại lên các control trước khi hiển thị.
        Loc = loc;
        Text = "Tìm kiếm nâng cao";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 252);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _dung_so_tien.Checked = loc.GiaTri.HasValue;
        _phu_dinh.Checked = loc.PhuDinh;
        _ghep.Items.AddRange(["AND", "OR"]);
        _ghep.SelectedIndex = loc.Ghep == CachGhepTimKiemLuong.TatCa ? 0 : 1;
        _so_sanh.Items.AddRange(CacPhepSoSanh.Select(muc => muc.Nhan).Cast<object>().ToArray());
        _so_sanh.SelectedIndex = Math.Max(0, Array.FindIndex(CacPhepSoSanh, muc => muc.GiaTri == loc.SoSanh));
        _so_tien.Value = loc.GiaTri ?? 0;

        Controls.Add(TaoBoCuc(so_tien_nhan));
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    private static void ThemDong(TableLayoutPanel bo_cuc, int dong, string tieu_de, Control du_lieu_nhap)
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        bo_cuc.Controls.Add(new Label { Text = tieu_de, AutoSize = true, Anchor = AnchorStyles.Left }, 0, dong);
        du_lieu_nhap.Dock = DockStyle.Fill;
        bo_cuc.Controls.Add(du_lieu_nhap, 1, dong);
    }

    // TƯ DUY: Nhận tên trường số, trả về bố cục cửa sổ tìm kiếm.
    private TableLayoutPanel TaoBoCuc(string so_tien_nhan)
    {
        // Bước 1: Bố trí lựa chọn từ khóa, số tiền và nút xác nhận theo hàng.
        var bo_cuc = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(14) };
        bo_cuc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        bo_cuc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        for (int dong = 0; dong < 6; dong++)
            bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        bo_cuc.Controls.Add(_dung_so_tien, 0, 0);
        ThemDong(bo_cuc, 1, "Kết hợp với từ khóa", _ghep);
        ThemDong(bo_cuc, 2, "Toán tử", _so_sanh);
        ThemDong(bo_cuc, 3, so_tien_nhan, _so_tien);
        bo_cuc.Controls.Add(_phu_dinh, 0, 4);
        bo_cuc.SetColumnSpan(_phu_dinh, 2);
        GanCacNut(bo_cuc);
        return bo_cuc;
    }

    // TƯ DUY: Nhận bố cục và gắn nút dùng hoặc xóa bộ lọc.
    private void GanCacNut(TableLayoutPanel bo_cuc)
    {
        // Bước 1: Đăng ký sự kiện và giữ nút Áp dụng là nút xác nhận mặc định.
        var ap_dung = new Button { Text = "Áp dụng", AutoSize = true };
        var dat_lai = new Button { Text = "Bỏ bộ lọc", AutoSize = true };
        ap_dung.Click += (_, _) =>
        {
            Loc = new("", _ghep.SelectedIndex == 0 ? CachGhepTimKiemLuong.TatCa : CachGhepTimKiemLuong.BatKy,
                _phu_dinh.Checked, CacPhepSoSanh[_so_sanh.SelectedIndex].GiaTri,
                _dung_so_tien.Checked ? _so_tien.Value : null);
            DialogResult = DialogResult.OK;
        };
        dat_lai.Click += (_, _) =>
        {
            Loc = new("", CachGhepTimKiemLuong.TatCa, false, ToanTuTimKiemLuong.Bang, null);
            DialogResult = DialogResult.OK;
        };
        bo_cuc.Controls.Add(dat_lai, 0, 5);
        bo_cuc.Controls.Add(ap_dung, 1, 5);
        AcceptButton = ap_dung;
    }
}
