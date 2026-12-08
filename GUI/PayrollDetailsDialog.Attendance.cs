using BUS;
using DAO;

namespace GUI;

internal sealed partial class PayrollDetailsDialog
{
    private Control CreateAttendanceEditor(MonthlyAttendance original,Action<MonthlyAttendance> apply,BangLuongBUS service)
    {
        var layout=new TableLayoutPanel {Name="PayrollAttendanceEditor",Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,
            Margin=new Padding(0,8,0,8)};
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,57));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,43));
        var card=new TableLayoutPanel {AutoSize=true,Dock=DockStyle.Top,ColumnCount=2,Padding=new Padding(10),
            BackColor=Color.FromArgb(237,246,242),Margin=new Padding(0,0,12,0)};
        layout.Controls.Add(card,0,0);
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
        var title=new Label {Text=$"CÔNG THÁNG {original.Month:00}/{original.Year} · {original.Id}",AutoSize=true,Font=new Font(Font,FontStyle.Bold),Margin=new Padding(0,0,0,8)};
        card.Controls.Add(title,0,0);card.SetColumnSpan(title,2);
        (string Name,decimal Value,decimal Max)[] fields=[("Đi làm",original.ActualWorkDays,31),("Nghỉ hưởng lương",original.PaidLeaveDays,31),
            ("Nghỉ không lương",original.UnpaidLeaveDays,31),("Nghỉ có phép (gồm nghỉ hưởng lương)",original.ApprovedLeaveDays,31),
            ("Nghỉ không phép",original.UnapprovedLeaveDays,31),("Giờ tăng ca",original.OvertimeHours,744)];
        var inputs=new List<NumericUpDown>();
        var summary=new Label {AutoSize=true,Margin=new Padding(0,8,0,8)};
        for(int index=0;index<fields.Length;index++)
        {
            var field=fields[index];
            card.Controls.Add(new Label {Text=field.Name,AutoSize=true,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,index+1);
            var input=new NumericUpDown {Maximum=field.Max,DecimalPlaces=2,Increment=0.5m,Value=field.Value,Dock=DockStyle.Top,Margin=new Padding(4),TextAlign=HorizontalAlignment.Right};
            card.Controls.Add(input,1,index+1);inputs.Add(input);
            input.ValueChanged+=(_,_)=>ShowSummary();
        }
        void ShowSummary()=>summary.Text=$"Công chuẩn: {MonthlyAttendanceBUS.CalculateStandardWorkDays(original.Month,original.Year)} ngày · Công tính lương: {Number(inputs[0].Value+inputs[1].Value)} ngày\nĐi làm + nghỉ hưởng lương + nghỉ không lương phải bằng công chuẩn.";
        ShowSummary();card.Controls.Add(summary,0,7);card.SetColumnSpan(summary,2);
        var update=new Button {Text="Cập nhật công tháng",AutoSize=true,BackColor=Color.FromArgb(22,128,96),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
        card.Controls.Add(update,0,8);card.SetColumnSpan(update,2);
        update.Click+=(_,_)=>
        {
            try
            {
                var item=MonthlyAttendanceBUS.ValidateManualEntry(original with {ActualWorkDays=inputs[0].Value,PaidLeaveDays=inputs[1].Value,
                    UnpaidLeaveDays=inputs[2].Value,ApprovedLeaveDays=inputs[3].Value,UnapprovedLeaveDays=inputs[4].Value,OvertimeHours=inputs[5].Value});
                var changes=fields.Select((field,index)=>(field,index)).Where(pair=>pair.field.Value!=inputs[pair.index].Value)
                    .Select(pair=>$"• {pair.field.Name}: {Number(pair.field.Value)} → {Number(inputs[pair.index].Value)}").ToArray();
                if(changes.Length==0){layout.Visible=false;return;}
                if(MessageBox.Show(this,"Bạn có chắc muốn thay đổi công tháng?\n\n"+string.Join("\n",changes),"Xác nhận thay đổi",
                    MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                apply(item);layout.Visible=false;
            }
            catch(Exception error){MessageBox.Show(this,error.Message,"Công tháng chưa hợp lệ",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        };
        layout.Controls.Add(CreateLeaveDaysPanel(original,service),1,0);
        return layout;
    }

    private Control CreateLeaveDaysPanel(MonthlyAttendance original,BangLuongBUS service)
    {
        var panel=new TableLayoutPanel {Name="PayrollLeavePanel",Dock=DockStyle.Top,AutoSize=true,ColumnCount=1,
            Padding=new Padding(10),Margin=Padding.Empty,BackColor=Color.FromArgb(246,249,251)};
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        AddItem(panel,new Label {Text=$"NGÀY NGHỈ THÁNG {original.Month:00}/{original.Year}",AutoSize=true,
            Font=new Font(Font,FontStyle.Bold),Margin=new Padding(0,0,0,8)});
        var notice=new Label {Name="PayrollLeaveNotice",Text="Đang tải ngày nghỉ...",AutoSize=true,Margin=new Padding(0,0,0,8)};
        AddItem(panel,notice);
        var grid=new DataGridView {Name="PayrollLeaveDays",Height=220,Dock=DockStyle.Top,ReadOnly=true,
            AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=false,
            BackgroundColor=Color.White,BorderStyle=BorderStyle.None,EnableHeadersVisualStyles=false,
            ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
            DefaultCellStyle=new DataGridViewCellStyle {WrapMode=DataGridViewTriState.True,Padding=new Padding(5)},
            ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle {BackColor=Color.FromArgb(233,239,244),Padding=new Padding(5)},
            AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle {BackColor=Color.FromArgb(246,249,251)}};
        grid.Columns.Add(new DataGridViewTextBoxColumn {Name="LeaveDate",HeaderText="Ngày nghỉ",FillWeight=29,MinimumWidth=85});
        grid.Columns.Add(new DataGridViewTextBoxColumn {Name="LeaveReason",HeaderText="Lý do / trạng thái nghỉ",FillWeight=71,MinimumWidth=150});
        AddItem(panel,grid);
        var note=new Label {Name="PayrollLeaveSourceNote",Text="Theo bảng chấm công ngày. Mô tả là loại nghỉ; chưa có lý do cá nhân cụ thể. Công tháng nhập riêng có thể khác dữ liệu ngày.",
            AutoSize=true,ForeColor=Color.FromArgb(85,100,115),Margin=new Padding(0,8,0,0)};
        AddItem(panel,note);
        var retry=new Button {Name="ReloadPayrollLeave",Text="Tải lại ngày nghỉ",AutoSize=true,Visible=false};
        AddItem(panel,retry);
        panel.SizeChanged+=(_,_)=>
        {
            int width=Math.Max(150,panel.ClientSize.Width-panel.Padding.Horizontal);
            notice.MaximumSize=note.MaximumSize=new Size(width,0);
        };
        bool loading=false;
        async Task LoadAsync()
        {
            if(loading || panel.IsDisposed || IsDisposed)return;
            loading=true;retry.Enabled=false;
            try
            {
                var details=await service.LayNgayNghiAsync(original.EmployeeId,original.Month,original.Year);
                if(panel.IsDisposed || IsDisposed)return;
                grid.Rows.Clear();
                foreach(var day in details.Days)
                {
                    string reason=string.IsNullOrWhiteSpace(day.Status)?"Chưa ghi trạng thái nghỉ.":day.Status.Trim();
                    if(!string.IsNullOrWhiteSpace(day.StatusDescription))reason+="\n"+day.StatusDescription;
                    if(day.CheckIn!=day.CheckOut)reason+=$"\nCó làm việc trong ngày: {day.CheckIn:hh\\:mm}–{day.CheckOut:hh\\:mm}.";
                    grid.Rows.Add(day.WorkDate.ToString("dd/MM/yyyy"),reason);
                }
                notice.Text=details.DailyRecordCount==0
                    ? "Chưa có chấm công ngày trong tháng; chưa xác định được ngày nghỉ cụ thể."
                    :details.Days.Count==0?"Không có ngày nghỉ được ghi nhận trong tháng."
                    :$"Có {details.Days.Count} ngày ghi nhận nghỉ; không hiển thị ngày đi làm.";
                grid.Visible=details.Days.Count>0;
                retry.Visible=false;
            }
            catch(Exception)
            {
                if(!panel.IsDisposed && !IsDisposed)
                {notice.Text="Chưa tải được ngày nghỉ. Bấm Tải lại ngày nghỉ để thử lại.";retry.Visible=true;}
            }
            finally{loading=false;if(!retry.IsDisposed)retry.Enabled=true;}
        }
        retry.Click+=async (_,_)=>await LoadAsync();
        panel.HandleCreated+=async (_,_)=>await LoadAsync();
        return panel;
    }
}
