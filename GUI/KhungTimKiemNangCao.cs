using System.Globalization;
using System.Text.RegularExpressions;

namespace GUI;

// Các màn hình chỉ khai báo ô lọc; sự kiện tìm kiếm được chuyển cho BUS qua màn hình.
public sealed class KhungTimKiemNangCao : TableLayoutPanel
{
    private readonly TableLayoutPanel _cac_truong = new() { Dock = DockStyle.Fill, ColumnCount = 4, Margin = Padding.Empty };
    private readonly ComboBox _khop_o_nhap = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _loai_tru_o_nhap = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly List<Control> _cac_du_lieu_nhap = new();
    private readonly Label _goi_y_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Action tim_tu_phim;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string GoiYVanBan { get => _goi_y_nhan.Text; set => _goi_y_nhan.Text = value; }
    public bool KhopBatKy => _khop_o_nhap.SelectedIndex == 1;
    public bool LoaiTruKetQuaKhop => _loai_tru_o_nhap.Checked;
    public int KhungChieuCao => _cac_truong.RowCount * 36 + 74;
    public event EventHandler? TimKiemDuocYeuCau;
    public event EventHandler? XoaTrangDuocYeuCau;

    public KhungTimKiemNangCao(string goi_y = "Tìm kiếm nâng cao",ComboBox? khop=null,CheckBox? loai_tru=null,Button? nut_tim=null,Button? nut_xoa=null)
    {
        if(khop is not null)_khop_o_nhap=khop;
        if(loai_tru is not null)_loai_tru_o_nhap=loai_tru;
        tim_tu_phim=()=>{if(nut_tim is not null)nut_tim.PerformClick();else TimKiemDuocYeuCau?.Invoke(this,EventArgs.Empty);};
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        ColumnCount = 1;
        RowCount = 3;
        Padding = new Padding(4);
        RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        _goi_y_nhan.Text = goi_y;
        Controls.Add(_goi_y_nhan, 0, 0);
        _cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Controls.Add(_cac_truong, 0, 1);
        if(_khop_o_nhap.Items.Count==0)_khop_o_nhap.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        if(_khop_o_nhap.SelectedIndex<0)_khop_o_nhap.SelectedIndex = 0;
        _khop_o_nhap.Margin = new Padding(3, 5, 3, 3);
        var tim = nut_tim ?? new Button { Text = "Tìm kiếm", AutoSize = true, MinimumSize = new Size(80, 30) };
        tim.FlatStyle=FlatStyle.Flat;tim.BackColor=Color.FromArgb(22,128,96);tim.ForeColor=Color.White;
        tim.FlatAppearance.BorderSize = 0;
        var xoa_trang = nut_xoa ?? new Button { Text = "Xóa bộ lọc", AutoSize = true, MinimumSize = new Size(80, 30) };
        tim.Click += (_, _) => TimKiemDuocYeuCau?.Invoke(this, EventArgs.Empty);
        xoa_trang.Click += (_, _) => XoaTrangDuocYeuCau?.Invoke(this, EventArgs.Empty);
        var cac_thao_tac = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        cac_thao_tac.Controls.AddRange([_khop_o_nhap, _loai_tru_o_nhap, tim, xoa_trang]);
        Controls.Add(cac_thao_tac, 0, 2);
    }

    public void ThemTruong(string nhan, Control du_lieu_nhap)
    {
        int chi_so = _cac_du_lieu_nhap.Count, dong = chi_so / 2, cot = (chi_so % 2) * 2;
        if (dong >= _cac_truong.RowCount)
        {
            _cac_truong.RowCount = dong + 1;
            _cac_truong.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        }
        _cac_truong.Controls.Add(new Label { Text = nhan, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, cot, dong);
        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = new Padding(3, 4, 8, 3);
        _cac_truong.Controls.Add(du_lieu_nhap, cot + 1, dong);
        _cac_du_lieu_nhap.Add(du_lieu_nhap);
        void GanPhimEnter(Control o) => o.KeyDown += (_, tham_so) =>
        {
            if (tham_so.KeyCode != Keys.Enter) return;
            tham_so.SuppressKeyPress = true;
            tim_tu_phim();
        };
        void GanChoCacO(Control o)
        {
            GanPhimEnter(o);
            foreach (Control con in o.Controls) GanChoCacO(con);
        }
        GanChoCacO(du_lieu_nhap);
    }

    public void XoaTrangCacDuLieuNhap()
    {
        void Xoa(Control du_lieu_nhap)
        {
            switch (du_lieu_nhap)
            {
                case TextBox van_ban: van_ban.Clear(); break;
                case ComboBox lua_chon: lua_chon.SelectedIndex = lua_chon.Items.Count > 0 ? 0 : -1; break;
                case DateTimePicker ngay: ngay.Checked = false; break;
                default: foreach (Control con in du_lieu_nhap.Controls) Xoa(con); break;
            }
        }
        foreach (Control du_lieu_nhap in _cac_du_lieu_nhap) Xoa(du_lieu_nhap);
        _khop_o_nhap.SelectedIndex = 0;
        _loai_tru_o_nhap.Checked = false;
    }

    public static decimal? DocSo(TextBox du_lieu_nhap, string nhan)
    {
        if (string.IsNullOrWhiteSpace(du_lieu_nhap.Text)) return null;
        string chu=du_lieu_nhap.Text.Trim();
        var van_hoa=chu.Contains(',')||Regex.IsMatch(chu,@"^-?\d{1,3}(\.\d{3})+$")?CultureInfo.GetCultureInfo("vi-VN"):CultureInfo.InvariantCulture;
        if (decimal.TryParse(chu, NumberStyles.Number, van_hoa, out decimal gia_tri)) return gia_tri;
        du_lieu_nhap.Focus();
        throw new ArgumentException($"{nhan} phải là số hợp lệ.");
    }

    public static Control TaoKhoang(Control tu,Control den,string ten="")
    {
        var khung=new TableLayoutPanel {ColumnCount=3,RowCount=1,Margin=Padding.Empty,Name=ten};
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,24));
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        tu.Dock=den.Dock=DockStyle.Fill;tu.Margin=den.Margin=Padding.Empty;
        khung.Controls.Add(tu,0,0);khung.Controls.Add(new Label {Text="–",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter},1,0);khung.Controls.Add(den,2,0);
        return khung;
    }
}
