using DAO;

namespace GUI;

internal sealed partial class PayrollForm
{
    private static readonly Color missing_data_background=Color.FromArgb(235,238,241);
    private static readonly Color missing_data_foreground=Color.FromArgb(101,111,122);
    private static readonly Dictionary<string,Func<CompanyPayrollRow,decimal?>> company_numeric_values=new()
    {
        [nameof(Payroll.WorkDays)]=row=>row.WorkDays,
        [nameof(Payroll.BaseSalary)]=row=>row.BaseSalary,
        [nameof(Payroll.HolidayBonus)]=row=>row.HolidayBonus,
        [nameof(Payroll.ProjectBonus)]=row=>row.ProjectBonus,
        [nameof(Payroll.SeniorityAllowance)]=row=>row.SeniorityAllowance,
        [nameof(Payroll.ProjectAllowance)]=row=>row.ProjectAllowance,
        [nameof(Payroll.NetSalary)]=row=>row.NetSalary,
        [nameof(Payroll.PositionAllowance)]=row=>row.PositionAllowance,
        [nameof(Payroll.Penalty)]=row=>row.Penalty
    };
    private sealed record MissingCompanyColumn(Func<CompanyPayrollRow,decimal?> Value,string Message,bool EntireColumn);
    private readonly Dictionary<DataGridViewColumn,MissingCompanyColumn> _company_missing_columns=[];

    private void InitializeCompanyMissingData()
    {
        _grid.DataBindingComplete+=(_,_)=>UpdateCompanyMissingData();
        _grid.CellFormatting+=(_,e)=>
        {
            if(!IsAddMode || e.RowIndex<0 || e.ColumnIndex<0
                || _grid.Rows[e.RowIndex].DataBoundItem is not CompanyPayrollRow row
                || !company_numeric_values.TryGetValue(_grid.Columns[e.ColumnIndex].DataPropertyName,out var value)
                || value(row) is not null)return;
            e.CellStyle!.BackColor=e.CellStyle.SelectionBackColor=missing_data_background;
            e.CellStyle.ForeColor=e.CellStyle.SelectionForeColor=missing_data_foreground;
            e.CellStyle.NullValue="";
        };
        _grid.CellToolTipTextNeeded+=(_,e)=>
        {
            if(IsAddMode && e.RowIndex>=0 && e.ColumnIndex>=0
                && _grid.Rows[e.RowIndex].DataBoundItem is CompanyPayrollRow row
                && _company_missing_columns.TryGetValue(_grid.Columns[e.ColumnIndex],out var column)
                && column.Value(row) is null)
                e.ToolTipText=column.Message+(row.Note.Length>0?"\n"+row.Note:"");
        };
        _grid.Paint+=(_,e)=>PaintCompanyMissingData(e.Graphics);
        _grid.Scroll+=(_,_)=>_grid.Invalidate();
        _grid.SizeChanged+=(_,_)=>_grid.Invalidate();
        _grid.ColumnWidthChanged+=(_,_)=>_grid.Invalidate();
        _grid.ColumnDisplayIndexChanged+=(_,_)=>_grid.Invalidate();
    }

    private void UpdateCompanyMissingData()
    {
        _company_missing_columns.Clear();
        if(IsAddMode && _grid.DataSource is IEnumerable<CompanyPayrollRow> source)
        {
            var rows=source.ToList();
            if(rows.Count>0)
                foreach(DataGridViewColumn column in _grid.Columns)
                {
                    if(!company_numeric_values.TryGetValue(column.DataPropertyName,out var value))continue;
                    var missing=rows.Where(row=>value(row) is null).ToList();
                    if(missing.Count==0)continue;
                    string basis=missing.All(row=>row.MissingMonthlyAttendance)?"chưa có công tháng":"chưa đủ dữ liệu";
                    string message=$"Hiện {basis} để tính {column.HeaderText.ToLowerInvariant()}.";
                    _company_missing_columns[column]=new(value,message,missing.Count==rows.Count);
                }
        }
        _grid.Invalidate();
    }

    private void PaintCompanyMissingData(Graphics graphics)
    {
        if(!IsAddMode || _grid.Rows.Count==0 || _company_missing_columns.Count==0)return;
        int header=_grid.ColumnHeadersVisible?_grid.ColumnHeadersHeight:0;
        int horizontal=_grid.Controls.OfType<HScrollBar>().FirstOrDefault(bar=>bar.Visible)?.Height??0;
        int vertical=_grid.Controls.OfType<VScrollBar>().FirstOrDefault(bar=>bar.Visible)?.Width??0;
        var viewport=new Rectangle(1,header+1,Math.Max(0,_grid.ClientSize.Width-vertical-2),
            Math.Max(0,_grid.ClientSize.Height-header-horizontal-2));
        using var background=new SolidBrush(missing_data_background);
        using var border=new Pen(Color.FromArgb(205,211,217));
        foreach(var (column,missing) in _company_missing_columns)
        {
            if(!column.Visible)continue;
            var position=_grid.GetColumnDisplayRectangle(column.Index,false);
            if(position.Width<=0 || position.Right<=viewport.Left || position.Left>=viewport.Right)continue;
            if(missing.EntireColumn)
            {
                DrawBlock(new Rectangle(position.Left,viewport.Top,position.Width,viewport.Height),missing.Message);
                continue;
            }
            // Khi cột có cả dữ liệu thật và ô thiếu, chỉ phủ vùng ô thiếu đang hiển thị.
            Rectangle block=Rectangle.Empty;
            for(int index=_grid.Rows.GetFirstRow(DataGridViewElementStates.Displayed);index>=0;
                index=_grid.Rows.GetNextRow(index,DataGridViewElementStates.Displayed))
            {
                var row=_grid.Rows[index];
                if(row.DataBoundItem is CompanyPayrollRow item && missing.Value(item) is null)
                {
                    var area=_grid.GetRowDisplayRectangle(index,false);
                    var cell=new Rectangle(position.Left,area.Top,position.Width,area.Height);
                    block=block.IsEmpty?cell:Rectangle.Union(block,cell);
                }
                else if(!block.IsEmpty){DrawBlock(block,missing.Message);block=Rectangle.Empty;}
            }
            if(!block.IsEmpty)DrawBlock(block,missing.Message);
        }

        void DrawBlock(Rectangle area,string message)
        {
            var visible=Rectangle.Intersect(area,viewport);
            if(visible.IsEmpty)return;
            var state=graphics.Save();
            try
            {
                graphics.SetClip(visible,System.Drawing.Drawing2D.CombineMode.Intersect);
                graphics.FillRectangle(background,visible);
                graphics.DrawLine(border,area.Right-1,visible.Top,area.Right-1,visible.Bottom);
                // Canh giữa phần đang nhìn thấy để thông báo vẫn ở trong cột khi cuộn xuống.
                var text_area=new Rectangle(area.Left+5,visible.Top+3,Math.Max(1,area.Width-10),Math.Max(1,visible.Height-6));
                TextRenderer.DrawText(graphics,visible.Height<70?"Chưa có dữ liệu":message,_grid.Font,text_area,
                    missing_data_foreground,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter
                    |TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping);
            }
            finally{graphics.Restore(state);}
        }
    }
}
