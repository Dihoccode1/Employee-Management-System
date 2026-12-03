using System.Globalization;
using BUS;
using DAO;

namespace GUI;

// Xem số liệu của bản ghi đã lưu, không tính lại hoặc thay đổi bảng lương.
internal sealed class HopThoaiChiTietBangLuong : Form
{
    private static readonly CultureInfo van_hoa = CultureInfo.GetCultureInfo("vi-VN");
    private readonly BaoCaoChiTietBangLuong bao_cao;

    public HopThoaiChiTietBangLuong(BangLuong bl, IReadOnlyList<GiaiThichKhoanLuong> cac_nguon)
    {
        bao_cao = new() { BangLuong = bl, CacNguon = cac_nguon };
        Text = $"Chi tiết bảng lương {bl.Ma} - {bl.TenNhanVien}";
        Name = "ChiTietBangLuong";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1320, 780);
        MinimumSize = new Size(1000, 620);
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;

        var noi_dung = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1,
            Padding = new Padding(22, 18, 22, 14), Margin = Padding.Empty
        };
        noi_dung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ThemMuc(noi_dung, new Label
        {
            Text = "BẢNG LƯƠNG CHI TIẾT", AutoSize = true,
            Font = new Font(Font.FontFamily, 15f, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 68, 92), Margin = new Padding(0, 0, 0, 14)
        });
        ThemMuc(noi_dung, new Label
        {
            Text = "Mã chứng từ, dự án và lý do được ghi ngay cạnh từng khoản. Cuộn xuống để xem đầy đủ.",
            AutoSize = true, Margin = new Padding(0, 0, 0, 12), ForeColor = Color.FromArgb(44, 85, 119)
        });

        var thong_tin = TaoBang(150);
        ThemDong(thong_tin, "Nhân viên", bl.TenNhanVien, "TenNhanVien");
        ThemDong(thong_tin, "Mã nhân viên", bl.MaNhanVien, "MaNhanVien");
        ThemDong(thong_tin, "Mã bảng lương", bl.Ma, "MaBangLuong");
        ThemDong(thong_tin, "Kỳ lương", $"Tháng {bl.ThangLuong:00}/{bl.NamLuong} - Quý {bl.QuyLuong}", "KyLuong");
        ThemDong(thong_tin, "Chấm công tháng", bl.MaChamCongThang, "MaChamCongThang");
        ThemDong(thong_tin, "Ngày công", bl.NgayCong.ToString("N2", van_hoa), "NgayCong");
        ThemDong(thong_tin, "Lương cơ bản", Tien(bl.LuongCoBan), "LuongCoBan");
        ThemDong(thong_tin, "Trạng thái", bl.TrangThai, "TrangThai");
        if (bl.TienPhat > 0)
            ThemDong(thong_tin, "Lý do phạt", string.IsNullOrWhiteSpace(bl.LyDoPhat) ? "Chưa có lý do được lưu." : bl.LyDoPhat, "LyDoPhat");
        ThemMuc(noi_dung, thong_tin);

        // Suy ra phần lương theo công từ các khoản đã lưu, không dùng công/lương hồ sơ mới.
        decimal thuong_phu_cap = bl.ThuongLeTet + bl.ThuongDuAn + bl.PhuCapChucVu
            + bl.PhuCapThamNien + bl.PhuCapDuAn;
        decimal tong_thu_nhap = bl.LuongThucNhan + bl.TienPhat;
        decimal luong_theo_cong = tong_thu_nhap - thuong_phu_cap;

        var nguon_theo_khoan = cac_nguon.ToDictionary(k => k.ThuocTinh);
        GiaiThichKhoanLuong? Nguon(string thuoc_tinh) => nguon_theo_khoan.GetValueOrDefault(thuoc_tinh);
        var ghi_chu_nguon = cac_nguon.FirstOrDefault()?.GhiChuNguon ?? "Chưa có thông tin nguồn.";
        // Ghi chú nguồn dùng trong báo cáo xuất; từng khoản giữ thông tin đối chiếu.
        int vi_tri_canh_bao = ghi_chu_nguon.IndexOf(" Tổng nguồn", StringComparison.Ordinal);
        if (vi_tri_canh_bao >= 0) ghi_chu_nguon = ghi_chu_nguon[..vi_tri_canh_bao];
        bao_cao.GhiChuNguon = ghi_chu_nguon;
        var cac_khoan = TaoBangKhoanLuong();
        cac_khoan.Margin = new Padding(0, 16, 0, 12);
        VeDongKhoan(cac_khoan, "KHOẢN LƯƠNG", "NỘI DUNG / LÝ DO", "SỐ TIỀN", dam: true, nen: Color.FromArgb(233, 239, 244));
        var nguon_thuc_nhan = Nguon(nameof(BangLuong.LuongThucNhan));
        string cach_tinh_cong = nguon_thuc_nhan?.CacDong.FirstOrDefault()?.ElementAtOrDefault(1)?.ToString()
            ?? "Phần lương theo công được suy ra từ các khoản đã lưu.";
        string doi_chieu_cong = $"Ngày công tính lương: {So(bl.NgayCong)} ngày (chưa có thông tin công chuẩn).";
        if (Nguon(nameof(BangLuong.NgayCong))?.CacDong.FirstOrDefault()?.ElementAtOrDefault(1) is decimal cong_chuan && cong_chuan > 0)
        {
            doi_chieu_cong = $"Ngày công tính lương: {So(bl.NgayCong)} / {So(cong_chuan)} ngày chuẩn";
            cach_tinh_cong = $"{Tien(bl.LuongCoBan)} × {So(bl.NgayCong)} / {So(cong_chuan)} ngày công chuẩn";
        }
        ThemKhoan(cac_khoan, "Lương theo ngày công", $"{doi_chieu_cong}{Environment.NewLine}Chấm công: {bl.MaChamCongThang}{Environment.NewLine}Lương cơ bản: {Tien(bl.LuongCoBan)}{Environment.NewLine}Cách tính: {cach_tinh_cong}", luong_theo_cong, "LuongTheoNgayCong");
        ThemKhoan(cac_khoan, "Thưởng lễ/Tết và khác", MoTaNguon(Nguon(nameof(BangLuong.ThuongLeTet))), bl.ThuongLeTet, "ThuongLeTet");
        ThemKhoan(cac_khoan, "Thưởng dự án", MoTaNguon(Nguon(nameof(BangLuong.ThuongDuAn))), bl.ThuongDuAn, "ThuongDuAn");
        ThemKhoan(cac_khoan, "Phụ cấp chức vụ", MoTaNguon(Nguon(nameof(BangLuong.PhuCapChucVu))), bl.PhuCapChucVu, "PhuCapChucVu");
        ThemKhoan(cac_khoan, "Phụ cấp thâm niên", MoTaNguon(Nguon(nameof(BangLuong.PhuCapThamNien))), bl.PhuCapThamNien, "PhuCapThamNien");
        ThemKhoan(cac_khoan, "Phụ cấp dự án", MoTaNguon(Nguon(nameof(BangLuong.PhuCapDuAn))), bl.PhuCapDuAn, "PhuCapDuAn");
        ThemKhoan(cac_khoan, "Tổng thu nhập", $"Lương theo công: {Tien(luong_theo_cong)}{Environment.NewLine}Thưởng và phụ cấp: +{Tien(thuong_phu_cap)}", tong_thu_nhap, "TongThuNhap", dam: true);
        string ly_do_phat = bl.TienPhat == 0 ? "Kỳ này không có tiền phạt."
            : $"Bảng lương: {bl.Ma}{Environment.NewLine}Lý do: " + (string.IsNullOrWhiteSpace(bl.LyDoPhat)
                ? "Chưa có lý do phạt được lưu. Cần bổ sung lý do thực tế ở màn hình Sửa bảng lương." : bl.LyDoPhat);
        var quy_dinh_phat = bl.NguonChiTiet?.QuyDinhPhat ?? bl.QuyDinhPhat;
        if (quy_dinh_phat is not null)
            ly_do_phat = $"Quy định: {quy_dinh_phat.Ma} — {quy_dinh_phat.Ten}{Environment.NewLine}"
                + $"Mức theo quy định: {Tien(quy_dinh_phat.SoTienPhat)}{Environment.NewLine}" + ly_do_phat;
        ThemKhoan(cac_khoan, "Tiền phạt (trừ)", ly_do_phat, bl.TienPhat, "TienPhat");
        ThemMuc(noi_dung, cac_khoan);

        var thuc_nhan = TaoBangKhoanLuong();
        thuc_nhan.Font = new Font(Font.FontFamily, 12f, FontStyle.Bold);
        ThemKhoan(thuc_nhan, "LƯƠNG THỰC NHẬN", $"{Tien(tong_thu_nhap)} − {Tien(bl.TienPhat)}", bl.LuongThucNhan, "LuongThucNhan",
            dam: true, nen: Color.FromArgb(226, 242, 235));
        thuc_nhan.ForeColor = Color.FromArgb(17, 112, 81);
        ThemMuc(noi_dung, thuc_nhan);

        var vung_cuon = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        vung_cuon.Controls.Add(noi_dung);
        var cac_tab = new TabControl { Name = "CacTabChiTietLuong", Dock = DockStyle.Fill };
        var tong_quan = new TabPage("Tổng quan") { Name = "TongQuan", BackColor = Color.White };
        tong_quan.Controls.Add(vung_cuon);
        cac_tab.TabPages.Add(tong_quan);
        cac_tab.TabPages.Add(TaoTabNguon(bl, cac_nguon));
        var dong = new Button
        {
            Text = "Đóng", Name = "DongChiTiet", DialogResult = DialogResult.Cancel,
            AutoSize = true, MinimumSize = new Size(100, 34), Margin = new Padding(4)
        };
        var cac_nut = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(14, 6, 14, 6), BackColor = Color.FromArgb(245, 247, 249)
        };
        cac_nut.Controls.Add(dong);
        foreach (bool la_pdf in new[] { false, true })
        {
            var nut = new Button
            {
                Text = la_pdf ? "Xuất PDF" : "Xuất Excel", Name = la_pdf ? "XuatPDF" : "XuatExcel",
                AutoSize = true, MinimumSize = new Size(115, 34), Margin = new Padding(4)
            };
            nut.Click += (_, _) => XuatBaoCao(la_pdf);
            cac_nut.Controls.Add(nut);
        }
        AcceptButton = CancelButton = dong;
        Controls.Add(cac_tab);
        Controls.Add(cac_nut);
    }

    private void XuatBaoCao(bool la_pdf)
    {
        var bl = bao_cao.BangLuong;
        using var hop_thoai = new SaveFileDialog
        {
            Title = la_pdf ? "Xuất bảng lương ra PDF" : "Xuất bảng lương ra Excel",
            Filter = la_pdf ? "PDF (*.pdf)|*.pdf" : "Excel (*.xlsx)|*.xlsx",
            DefaultExt = la_pdf ? "pdf" : "xlsx", AddExtension = true,
            FileName = $"BangLuong_{bl.Ma}_{bl.MaNhanVien}_{bl.NamLuong}_{bl.ThangLuong:00}"
        };
        if (hop_thoai.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            UseWaitCursor = true;
            var xuat = new XuatChiTietBangLuongBUS();
            if (la_pdf) xuat.XuatPDF(hop_thoai.FileName, bao_cao);
            else xuat.XuatExcel(hop_thoai.FileName, bao_cao);
            MessageBox.Show(this, $"Đã xuất bảng lương {bl.Ma}.\n{hop_thoai.FileName}", "Xuất bảng lương",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Không thể xuất bảng lương", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { UseWaitCursor = false; }
    }

    private TabPage TaoTabNguon(BangLuong bl, IReadOnlyList<GiaiThichKhoanLuong> cac_nguon)
    {
        var tab = new TabPage("Nguồn từng khoản") { Name = "NguonTungKhoan", BackColor = Color.White, Padding = new Padding(12) };
        var bo_cuc = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        bo_cuc.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 295));
        bo_cuc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var nhan = new Label
        {
            Text = $"{bl.TenNhanVien} | {bl.Ma} | Kỳ {bl.ThangLuong:00}/{bl.NamLuong} — Chọn khoản bên trái để xem nguồn.",
            Name = "NhanNguonBangLuong", Dock = DockStyle.Fill, Padding = new Padding(4)
        };
        bo_cuc.Controls.Add(nhan, 0, 0);
        bo_cuc.SetColumnSpan(nhan, 2);
        var chon = new ListBox
        {
            Name = "ChonKhoanLuong", Dock = DockStyle.Fill, IntegralHeight = false,
            DisplayMember = nameof(GiaiThichKhoanLuong.TieuDe), DataSource = cac_nguon.ToList(),
            BackColor = Color.FromArgb(240, 245, 249), HorizontalScrollbar = true
        };
        var chi_tiet = new Panel { Name = "NoiDungNguonKhoan", Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };
        void HienNguon()
        {
            foreach (Control cu in chi_tiet.Controls.Cast<Control>().ToArray()) cu.Dispose();
            if (chon.SelectedItem is not GiaiThichKhoanLuong nguon) return;
            var khung = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            khung.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
            khung.Controls.Add(new Label
            {
                Name = "TieuDeNguonKhoan", Text = $"{nguon.TieuDe}\nSố đã lưu: {nguon.SoDaLuu.ToString("N2", van_hoa)} {nguon.DonVi}",
                Dock = DockStyle.Fill, ForeColor = Color.FromArgb(44, 68, 92), Font = new Font(Font, FontStyle.Bold)
            }, 0, 0);
            khung.Controls.Add(new Label { Text = nguon.DienGiai, Dock = DockStyle.Fill, Padding = new Padding(4) }, 0, 1);
            khung.Controls.Add(HopThoaiGiaiThichKhoanLuong.TaoBangChungTu(nguon), 0, 2);
            bool can_doi_chieu = !nguon.NguonDaLuu || nguon.TongNguon is decimal tong && tong != nguon.SoDaLuu;
            khung.Controls.Add(new TextBox
            {
                Name = "DoiChieuNguon", Text = HopThoaiGiaiThichKhoanLuong.DoiChieu(nguon),
                Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0), ReadOnly = true, Multiline = true,
                ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, TabStop = false,
                ForeColor = can_doi_chieu ? Color.FromArgb(139, 83, 0) : Color.FromArgb(17, 112, 81),
                BackColor = can_doi_chieu ? Color.FromArgb(255, 248, 229) : Color.FromArgb(232, 246, 237)
            }, 0, 3);
            chi_tiet.Controls.Add(khung);
        }
        chon.SelectedIndexChanged += (_, _) => HienNguon();
        bo_cuc.Controls.Add(chon, 0, 1);
        bo_cuc.Controls.Add(chi_tiet, 1, 1);
        tab.Controls.Add(bo_cuc);
        HienNguon();
        return tab;
    }

    private static string So(decimal gia_tri) => gia_tri.ToString(gia_tri == decimal.Truncate(gia_tri) ? "N0" : "N2", van_hoa);
    private static string Tien(decimal gia_tri) => So(gia_tri) + " đ";

    private static string MoTaNguon(GiaiThichKhoanLuong? nguon)
    {
        if (nguon is null) return "Chưa có thông tin nguồn của khoản này.";
        string NoiGiaTri(object? gia_tri) => gia_tri switch
        {
            null => "",
            DateTime ngay => ngay == default ? "Chưa ghi ngày" : ngay.ToString("dd/MM/yyyy"),
            decimal so => So(so),
            _ => gia_tri.ToString() ?? ""
        };
        var cac_dong = nguon.CacDong.Select(dong =>
        {
            object? GiaTri(string cot)
            {
                int vi_tri = nguon.CacCot.IndexOf(cot);
                return vi_tri < 0 ? null : dong.ElementAtOrDefault(vi_tri);
            }
            string Chu(string cot) => NoiGiaTri(GiaTri(cot));
            string Ghep(params string[] chu) => string.Join(" — ", chu.Where(c => !string.IsNullOrWhiteSpace(c)));
            string TienCot(string cot) => GiaTri(cot) is decimal so ? Tien(so) : Chu(cot);
            var cac_dong_chu = new List<string>();
            void Them(string nhan, string chu)
            {
                if (!string.IsNullOrWhiteSpace(chu)) cac_dong_chu.Add($"{nhan}: {chu}");
            }
            bool co_du_an = !string.IsNullOrWhiteSpace(Chu("Mã dự án"));
            switch (nguon.ThuocTinh)
            {
                case nameof(BangLuong.ThuongLeTet):
                case nameof(BangLuong.ThuongDuAn):
                    if (co_du_an) Them("Dự án", Ghep(Chu("Mã dự án"), Chu("Dự án")));
                    Them(Chu("Quy định thưởng") is { Length: > 0 } ten_thuong ? ten_thuong : "Tiền thưởng", TienCot("Số tiền (đ)"));
                    Them("Chứng từ", Chu("Mã thưởng") + (Chu("Mã quy định").Length > 0 ? $" (quy định {Chu("Mã quy định")})" : ""));
                    Them("Ngày thưởng", Chu("Ngày thưởng"));
                    Them("Lý do", Chu("Lý do"));
                    break;
                case nameof(BangLuong.PhuCapThamNien):
                case nameof(BangLuong.PhuCapDuAn):
                    if (co_du_an) Them("Dự án", Ghep(Chu("Mã dự án"), Chu("Dự án")));
                    Them(Chu("Quy định phụ cấp") is { Length: > 0 } ten_phu_cap ? ten_phu_cap : "Phụ cấp", TienCot("Số tiền (đ)"));
                    Them("Chứng từ", Chu("Mã phụ cấp") + (Chu("Mã quy định").Length > 0 ? $" (quy định {Chu("Mã quy định")})" : ""));
                    Them("Áp dụng", Chu("Đến ngày").Length > 0 ? $"{Chu("Từ ngày")} → {Chu("Đến ngày")}" : $"Từ {Chu("Từ ngày")}");
                    Them("Lý do", Chu("Lý do"));
                    break;
                case nameof(BangLuong.PhuCapChucVu):
                    Them("Chức vụ", Ghep(Chu("Mã chức vụ"), Chu("Chức vụ")));
                    Them("Mức theo chức vụ", TienCot("Mức theo chức vụ (đ)"));
                    if (GiaTri("Mức theo chức vụ (đ)") is decimal muc && GiaTri("Số tiền đã lưu (đ)") is decimal da_luu && muc != da_luu)
                        Them("Mức áp dụng", Tien(da_luu));
                    Them("Ghi chú", Chu("Lý do / ghi chú"));
                    break;
                default:
                    for (int cot = 0; cot < nguon.CacCot.Count; cot++) Them(nguon.CacCot[cot], NoiGiaTri(dong.ElementAtOrDefault(cot)));
                    break;
            }
            return string.Join(Environment.NewLine, cac_dong_chu);
        });
        string mo_ta = string.Join(Environment.NewLine + Environment.NewLine, cac_dong);
        if (mo_ta.Length == 0) mo_ta = nguon.SoDaLuu == 0
            ? "Không có chứng từ phát sinh khoản này trong kỳ."
            : "Chưa tìm thấy chứng từ nguồn phù hợp với số tiền đã lưu.";
        if (nguon.TongNguon is decimal tong && tong != nguon.SoDaLuu)
            mo_ta += $"{Environment.NewLine}Lưu ý: tổng chứng từ nguồn {So(tong)} {nguon.DonVi} khác số đã lưu. Dữ liệu nguồn có thể đã thay đổi.";
        return mo_ta;
    }

    private static TableLayoutPanel TaoBangKhoanLuong()
    {
        var bang = new TableLayoutPanel
        {
            Name = "BangKhoanLuongTongQuan", Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3,
            Margin = Padding.Empty, GrowStyle = TableLayoutPanelGrowStyle.AddRows
        };
        foreach (float rong in new[] { 21f, 61f, 18f })
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, rong));
        // Giới hạn chiều ngang để mã, tên dự án và lý do dài tự xuống dòng.
        bang.SizeChanged += (_, _) =>
        {
            foreach (Control o in bang.Controls)
            {
                int cot = bang.GetColumn(o);
                o.MaximumSize = new Size(Math.Max(1, (int)(bang.ClientSize.Width * bang.ColumnStyles[cot].Width / 100)), 0);
            }
        };
        return bang;
    }

    private void ThemKhoan(TableLayoutPanel bang, string nhan, string nguon, decimal so_tien,
        string ten = "", bool dam = false, Color? nen = null)
    {
        bao_cao.CacKhoan.Add(new(nhan, nguon, so_tien, dam));
        VeDongKhoan(bang, nhan, nguon, Tien(so_tien), ten, dam, nen);
    }

    private static void VeDongKhoan(TableLayoutPanel bang, string nhan, string nguon, string so_tien,
        string ten = "", bool dam = false, Color? nen = null)
    {
        int dong = bang.RowCount++;
        bang.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var chu = new[] { nhan, nguon, so_tien };
        for (int cot = 0; cot < chu.Length; cot++)
        {
            var o = new Label
            {
                Text = chu[cot], AutoSize = true, Dock = DockStyle.Fill,
                Name = ten.Length == 0 ? "" : cot == 1 ? "Nguon" + ten : cot == 2 ? ten : "Nhan" + ten,
                Padding = new Padding(8, 8, 8, 8), Margin = Padding.Empty,
                BackColor = nen ?? (dong % 2 == 0 ? Color.FromArgb(246, 249, 251) : Color.White),
                TextAlign = cot == 2 ? ContentAlignment.TopRight : ContentAlignment.TopLeft
            };
            if (dam || cot == 0) o.Font = new Font(bang.Font, FontStyle.Bold);
            bang.Controls.Add(o, cot, dong);
        }
    }

    private static TableLayoutPanel TaoBang(int? rong_nhan = null)
    {
        var bang = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2,
            Margin = Padding.Empty, GrowStyle = TableLayoutPanelGrowStyle.AddRows
        };
        bang.ColumnStyles.Add(rong_nhan.HasValue
            ? new ColumnStyle(SizeType.Absolute, rong_nhan.Value)
            : new ColumnStyle(SizeType.Percent, 60));
        bang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, rong_nhan.HasValue ? 100 : 40));
        return bang;
    }

    private static void ThemMuc(TableLayoutPanel noi_dung, Control muc)
    {
        int dong = noi_dung.RowCount++;
        noi_dung.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        muc.Dock = DockStyle.Top;
        noi_dung.Controls.Add(muc, 0, dong);
    }

    private static void ThemDong(TableLayoutPanel bang, string nhan, string gia_tri,
        string ten = "", bool dam = false, Color? nen = null)
    {
        int dong = bang.RowCount++;
        bang.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        foreach (var (chu, cot) in new[] { (nhan, 0), (gia_tri, 1) })
        {
            var o = new Label
            {
                Text = chu, AutoSize = true, Dock = DockStyle.Fill,
                Name = cot == 1 ? ten : "", Padding = new Padding(8, 6, 8, 6),
                Margin = Padding.Empty, BackColor = nen ?? Color.White,
                TextAlign = cot == 1 && bang.ColumnStyles[0].SizeType == SizeType.Percent
                    ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft
            };
            if (dam) o.Font = new Font(bang.Font, FontStyle.Bold);
            bang.Controls.Add(o, cot, dong);
        }
    }
}
