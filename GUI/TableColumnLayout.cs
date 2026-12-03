namespace GUI;

// Giãn cột theo bề ngang bảng; giữ cột đủ rộng để đọc khi cửa sổ nhỏ.
internal static class TableColumnLayout
{
    public static void Apply(Control container)
    {
        if (container is DataGridView grid)
        {
            ConfigureGrid(grid);
            return;
        }

        if (container is ListView list_view && list_view.View == View.Details)
        {
            ConfigureList(list_view);
            return;
        }

        foreach (Control child in container.Controls)
            Apply(child);
    }

    private static void ConfigureGrid(DataGridView grid)
    {
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.DataBindingComplete += (_, _) => SizeGridColumns(grid);
        SizeGridColumns(grid);
    }

    private static void SizeGridColumns(DataGridView grid)
    {
        // Dùng nội dung và tiêu đề làm tỷ lệ: họ tên/email rộng hơn cột mã, ngày.
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (!column.Visible)
                continue;

            int header_width = TextRenderer.MeasureText(column.HeaderText, grid.Font).Width + 24;
            int content_width = column.GetPreferredWidth(DataGridViewAutoSizeColumnMode.DisplayedCells, true);
            column.MinimumWidth = Math.Clamp(header_width, 60, 180);
            column.FillWeight = Math.Clamp(Math.Max(content_width, header_width), 60, 400);
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }
    }

    private static void ConfigureList(ListView list_view)
    {
        int[] minimum_widths = list_view.Columns.Cast<ColumnHeader>()
            .Select(column => Math.Max(40, column.Width)).ToArray();
        bool resizing = false;

        void FitColumns()
        {
            if (resizing || list_view.IsDisposed || list_view.Columns.Count == 0)
                return;

            if (minimum_widths.Length != list_view.Columns.Count)
                minimum_widths = list_view.Columns.Cast<ColumnHeader>()
                    .Select(column => Math.Max(40, column.Width)).ToArray();

            int minimum_total = minimum_widths.Sum();
            int available_width = Math.Max(minimum_total, list_view.ClientSize.Width - 2);
            if (available_width <= 0)
                return;
            if (list_view.Columns.Cast<ColumnHeader>().Sum(column => column.Width) == available_width)
                return;

            resizing = true;
            list_view.BeginUpdate();
            try
            {
                int assigned_width = 0;
                for (int index = 0; index < minimum_widths.Length; index++)
                {
                    int width = index == minimum_widths.Length - 1
                        ? available_width - assigned_width
                        : (int)((long)available_width * minimum_widths[index] / minimum_total);
                    if (list_view.Columns[index].Width != width)
                        list_view.Columns[index].Width = width;
                    assigned_width += width;
                }
            }
            finally
            {
                list_view.EndUpdate();
                resizing = false;
            }
        }

        list_view.ClientSizeChanged += (_, _) => FitColumns();
        list_view.HandleCreated += (_, _) => FitColumns();
        list_view.Layout += (_, _) => FitColumns();
        FitColumns();
    }
}
