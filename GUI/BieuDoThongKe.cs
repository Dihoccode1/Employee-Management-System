using System.Drawing.Drawing2D;
using System.Globalization;
using DAO;

namespace GUI;

// Biểu đồ GDI+ chỉ vẽ số liệu đã được BUS tổng hợp, không đọc SQL tại GUI.
internal sealed class BieuDoThongKe : Control
{
    private static readonly Color[] BangMau = [Color.FromArgb(17, 126, 96), Color.FromArgb(48, 113, 184),
        Color.FromArgb(238, 154, 63), Color.FromArgb(146, 87, 164), Color.FromArgb(36, 163, 168),
        Color.FromArgb(207, 91, 103), Color.FromArgb(125, 143, 72), Color.FromArgb(95, 119, 143)];
    private readonly bool _la_tron;
    private BangThongKe? _bang_thong_ke;
    private int _chi_tieu;

    public BieuDoThongKe(bool la_tron)
    {
        _la_tron = la_tron;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        DoubleBuffered = true;
        ResizeRedraw = true;
        AccessibleName = la_tron ? "Biểu đồ tỷ trọng theo kỳ" : "Biểu đồ ngân sách, phụ cấp và thưởng theo kỳ";
    }

    public void DatDuLieu(BangThongKe bang_thong_ke) { _bang_thong_ke = bang_thong_ke; Invalidate(); }
    public void DatChiTieu(int chi_tieu) { _chi_tieu = Math.Clamp(chi_tieu, 0, 2); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (ClientSize.Width < 150 || ClientSize.Height < 70) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_bang_thong_ke is null) { VeRong(e.Graphics, "Chưa tải số liệu"); return; }
        if (_la_tron) VeTron(e.Graphics, _bang_thong_ke); else VeCacCot(e.Graphics, _bang_thong_ke);
    }

    private void VeCacCot(Graphics do_hoa, BangThongKe bang_thong_ke)
    {
        using var tieu_de_phong = new Font(Font.FontFamily, Height < 210 ? 9.5f : 11, FontStyle.Bold);
        do_hoa.DrawString($"{bang_thong_ke.TieuDe} · {bang_thong_ke.KhoangTieuDe}", tieu_de_phong, Brushes.Black,
            new RectangleF(12, 7, Width - 24, 35));
        var dang_hoat_dong_cac_dong = bang_thong_ke.CacDong.Where(dong => dong.Dau != 0 || dong.ThuHai != 0 || dong.ThuBa != 0).ToList();
        if (dang_hoat_dong_cac_dong.Count == 0) { VeRong(do_hoa, "Không có số liệu trong khoảng ngày đã chọn"); return; }
        bool gioi_han = dang_hoat_dong_cac_dong.Count > 12;
        var cac_dong = bang_thong_ke.CacDong.Count <= 12 ? bang_thong_ke.CacDong : dang_hoat_dong_cac_dong.TakeLast(12).ToList();
        float toi_da = (float)cac_dong.Max(dong => Math.Max(dong.Dau, Math.Max(dong.ThuHai, dong.ThuBa)));
        if (toi_da <= 0) { VeRong(do_hoa, "Không có giá trị dương để vẽ biểu đồ"); return; }
        toi_da *= 1.12f;
        float vung_ve_tren = Height < 210 ? 38 : 55;
        var vung_ve = new RectangleF(74, vung_ve_tren, Math.Max(20, Width - 92), Math.Max(15, Height - vung_ve_tren - 65));
        using var bang_but_ve = new Pen(Color.FromArgb(225, 230, 235));
        using var nho_phong = new Font(Font.FontFamily, 8);
        using var phai_dinh_dang = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var giua_dinh_dang = new StringFormat { Alignment = StringAlignment.Center };
        int nhip_so_luong = Height < 210 ? 2 : 4;
        for (int nhip = 0; nhip <= nhip_so_luong; nhip++)
        {
            float y = vung_ve.Bottom - vung_ve.Height * nhip / nhip_so_luong;
            do_hoa.DrawLine(bang_but_ve, vung_ve.Left, y, vung_ve.Right, y);
            do_hoa.DrawString(NganTien(toi_da * nhip / nhip_so_luong), nho_phong, Brushes.DimGray, new RectangleF(0, y - 10, 67, 20), phai_dinh_dang);
        }
        float nhom_chieu_rong = vung_ve.Width / cac_dong.Count;
        float cot_chieu_rong = Math.Max(1, Math.Min(25, nhom_chieu_rong * .22f));
        for (int chi_so = 0; chi_so < cac_dong.Count; chi_so++)
        {
            var dong = cac_dong[chi_so];
            decimal[] cac_so_tien = dong.CacGiaTri;
            float giua = vung_ve.Left + nhom_chieu_rong * (chi_so + .5f);
            for (int chuoi = 0; chuoi < 3; chuoi++)
            {
                float chieu_cao = Math.Max(0, (float)cac_so_tien[chuoi] / toi_da * vung_ve.Height);
                using var co_ve = new SolidBrush(BangMau[chuoi]);
                do_hoa.FillRectangle(co_ve, giua + (chuoi - 1.5f) * cot_chieu_rong, vung_ve.Bottom - chieu_cao, cot_chieu_rong - .5f, chieu_cao);
            }
            // Thưa nhãn khi nhiều kỳ; bảng phía trên luôn giữ đầy đủ số liệu.
            if (chi_so % Math.Max(1, (int)Math.Ceiling(cac_dong.Count / Math.Max(1f, vung_ve.Width / 65))) == 0)
                do_hoa.DrawString(dong.Nhan, nho_phong, Brushes.DimGray, new RectangleF(giua - 43, vung_ve.Bottom + 5, 86, 29), giua_dinh_dang);
        }
        string[] cac_nhan = bang_thong_ke.CacCot;
        float chu_giai_chieu_rong = (Width - 24) / 3f;
        for (int chi_so = 0; chi_so < cac_nhan.Length; chi_so++)
        {
            using var co_ve = new SolidBrush(BangMau[chi_so]);
            float x = 12 + chi_so * chu_giai_chieu_rong;
            do_hoa.FillRectangle(co_ve, x, Height - 38, 10, 10);
            do_hoa.DrawString(cac_nhan[chi_so], nho_phong, Brushes.DimGray, new RectangleF(x + 15, Height - 41, chu_giai_chieu_rong - 16, 20));
        }
        string ghi_chu = gioi_han ? "Tối đa 12 nhóm có số liệu · Xem toàn bộ trong bảng"
            : bang_thong_ke.CacDong.Count > 12 ? $"Các nhóm có số liệu · Đơn vị: {bang_thong_ke.DonVi}" : $"Đơn vị: {bang_thong_ke.DonVi}";
        do_hoa.DrawString(ghi_chu, nho_phong, Brushes.Gray, 12, Height - 19);
    }

    private decimal ChiTieuGiaTri(DongBangThongKe dong) => dong.CacGiaTri[_chi_tieu];

    private void VeTron(Graphics do_hoa, BangThongKe bang_thong_ke)
    {
        var cac_lat_cat = bang_thong_ke.CacDong.Select(dong => (Ten: dong.Nhan, SoTien: ChiTieuGiaTri(dong)))
            .Where(dong => dong.SoTien > 0).OrderByDescending(dong => dong.SoTien).ToList();
        if (cac_lat_cat.Count == 0) { VeRong(do_hoa, "Không có giá trị dương trong kỳ đã chọn"); return; }
        bool xep_chong = Width < 380;
        int chu_giai_suc_chua = Math.Clamp((int)((xep_chong ? Height * .45f - 35 : Height - 55) / 17), 2, 8);
        if (cac_lat_cat.Count > chu_giai_suc_chua)
            cac_lat_cat = cac_lat_cat.Take(chu_giai_suc_chua - 1).Append((Ten: "Khác", SoTien: cac_lat_cat.Skip(chu_giai_suc_chua - 1).Sum(dong => dong.SoTien))).ToList();
        decimal tong = cac_lat_cat.Sum(dong => dong.SoTien);
        float duong_kinh = Math.Min(xep_chong ? Width - 35 : Width * .54f, xep_chong ? Height * .48f : Height - 48);
        if (duong_kinh < 35) return;
        var tron = new RectangleF(12, 12, duong_kinh, duong_kinh);
        if (xep_chong) tron.X = (Width - duong_kinh) / 2;
        float goc = -90;
        for (int chi_so = 0; chi_so < cac_lat_cat.Count; chi_so++)
        {
            float goc_quet = (float)(cac_lat_cat[chi_so].SoTien / tong * 360);
            using var co_ve = new SolidBrush(BangMau[chi_so]);
            do_hoa.FillPie(co_ve, tron.X, tron.Y, tron.Width, tron.Height, goc, goc_quet);
            goc += goc_quet;
        }
        using var nho_phong = new Font(Font.FontFamily, 8.5f);
        float chu_giai_x = xep_chong ? 10 : tron.Right + 15;
        float chu_giai_y = xep_chong ? tron.Bottom + 10 : 20;
        float dong_chieu_cao = Math.Min(23, Math.Max(13, (Height - chu_giai_y - 30) / cac_lat_cat.Count));
        for (int chi_so = 0; chi_so < cac_lat_cat.Count; chi_so++)
        {
            using var co_ve = new SolidBrush(BangMau[chi_so]);
            float y = chu_giai_y + chi_so * dong_chieu_cao;
            do_hoa.FillRectangle(co_ve, chu_giai_x, y + 3, 10, 10);
            do_hoa.DrawString($"{cac_lat_cat[chi_so].Ten}: {cac_lat_cat[chi_so].SoTien / tong:P1}", nho_phong, Brushes.DimGray,
                new RectangleF(chu_giai_x + 16, y, Width - chu_giai_x - 20, dong_chieu_cao));
        }
        do_hoa.DrawString($"Tổng: {tong.ToString(bang_thong_ke.SoDinhDang)} {bang_thong_ke.DonVi}", nho_phong, Brushes.DimGray, 12, Height - 21);
    }

    private void VeRong(Graphics do_hoa, string van_ban)
    {
        using var dinh_dang = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        do_hoa.DrawString(van_ban, Font, Brushes.Gray, new RectangleF(12, 40, Width - 24, Height - 50), dinh_dang);
    }

    private static string NganTien(float so_tien) => so_tien switch
    {
        >= 1_000_000_000 => (so_tien / 1_000_000_000).ToString("0.#", CultureInfo.CurrentCulture) + " tỷ",
        >= 1_000_000 => (so_tien / 1_000_000).ToString("0.#", CultureInfo.CurrentCulture) + " tr",
        >= 1_000 => (so_tien / 1_000).ToString("0.#", CultureInfo.CurrentCulture) + " nghìn",
        _ => so_tien.ToString("0", CultureInfo.CurrentCulture)
    };
}
