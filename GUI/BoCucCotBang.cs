namespace GUI;

// Giãn cột theo bề ngang bảng; giữ cột đủ rộng để đọc khi cửa sổ nhỏ.
internal static class BoCucCotBang
{
    public static void ApDung(Control bo_chua)
    {
        if (bo_chua is DataGridView bang)
        {
            CauHinhBang(bang);
            return;
        }

        if (bo_chua is ListView danh_sach_khung_nhin && danh_sach_khung_nhin.View == View.Details)
        {
            CauHinhDanhSach(danh_sach_khung_nhin);
            return;
        }

        foreach (Control con in bo_chua.Controls)
            ApDung(con);
    }

    private static void CauHinhBang(DataGridView bang)
    {
        bang.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        bang.DataBindingComplete += (_, _) => KichThuocBangCacCot(bang);
        KichThuocBangCacCot(bang);
    }

    private static void KichThuocBangCacCot(DataGridView bang)
    {
        // Dùng nội dung và tiêu đề làm tỷ lệ: họ tên/email rộng hơn cột mã, ngày.
        foreach (DataGridViewColumn cot in bang.Columns)
        {
            if (!cot.Visible)
                continue;

            int tieu_de_chieu_rong = TextRenderer.MeasureText(cot.HeaderText, bang.Font).Width + 24;
            int noi_dung_chieu_rong = cot.GetPreferredWidth(DataGridViewAutoSizeColumnMode.DisplayedCells, true);
            cot.MinimumWidth = Math.Clamp(tieu_de_chieu_rong, 60, 180);
            cot.FillWeight = Math.Clamp(Math.Max(noi_dung_chieu_rong, tieu_de_chieu_rong), 60, 400);
            cot.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }
    }

    private static void CauHinhDanhSach(ListView danh_sach_khung_nhin)
    {
        int[] toi_thieu_cac_chieu_rong = danh_sach_khung_nhin.Columns.Cast<ColumnHeader>()
            .Select(cot => Math.Max(40, cot.Width)).ToArray();
        bool dang_doi_co = false;

        void CanChinhCacCot()
        {
            if (dang_doi_co || danh_sach_khung_nhin.IsDisposed || danh_sach_khung_nhin.Columns.Count == 0)
                return;

            if (toi_thieu_cac_chieu_rong.Length != danh_sach_khung_nhin.Columns.Count)
                toi_thieu_cac_chieu_rong = danh_sach_khung_nhin.Columns.Cast<ColumnHeader>()
                    .Select(cot => Math.Max(40, cot.Width)).ToArray();

            int toi_thieu_tong = toi_thieu_cac_chieu_rong.Sum();
            int kha_dung_chieu_rong = Math.Max(toi_thieu_tong, danh_sach_khung_nhin.ClientSize.Width - 2);
            if (kha_dung_chieu_rong <= 0)
                return;
            if (danh_sach_khung_nhin.Columns.Cast<ColumnHeader>().Sum(cot => cot.Width) == kha_dung_chieu_rong)
                return;

            dang_doi_co = true;
            danh_sach_khung_nhin.BeginUpdate();
            try
            {
                int duoc_giao_chieu_rong = 0;
                for (int chi_so = 0; chi_so < toi_thieu_cac_chieu_rong.Length; chi_so++)
                {
                    int chieu_rong = chi_so == toi_thieu_cac_chieu_rong.Length - 1
                        ? kha_dung_chieu_rong - duoc_giao_chieu_rong
                        : (int)((long)kha_dung_chieu_rong * toi_thieu_cac_chieu_rong[chi_so] / toi_thieu_tong);
                    if (danh_sach_khung_nhin.Columns[chi_so].Width != chieu_rong)
                        danh_sach_khung_nhin.Columns[chi_so].Width = chieu_rong;
                    duoc_giao_chieu_rong += chieu_rong;
                }
            }
            finally
            {
                danh_sach_khung_nhin.EndUpdate();
                dang_doi_co = false;
            }
        }

        danh_sach_khung_nhin.ClientSizeChanged += (_, _) => CanChinhCacCot();
        danh_sach_khung_nhin.HandleCreated += (_, _) => CanChinhCacCot();
        danh_sach_khung_nhin.Layout += (_, _) => CanChinhCacCot();
        CanChinhCacCot();
    }
}
