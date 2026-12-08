using BUS;
using DAO;

namespace GUI;

internal sealed partial class PayrollDetailsDialog
{
    private bool _saving_changes,_pending_changes;
    public bool SavedChanges {get;private set;}

    public void EnableEditing(BangLuongBUS service)
    {
        var original=report.Payroll;
        if(string.IsNullOrWhiteSpace(original.Id) || period_tabs is null)return;
        var page=period_tabs.TabPages[0];
        var inputs=new Dictionary<string,NumericUpDown>();
        Action? finishActive=null;
        bool finishing=false;
        MonthlyAttendance? original_attendance=null,edited_attendance=null;
        Control? attendance_editor=null;
        var originalTexts=new[]{"LuongTheoNgayCong","TongThuNhap","NetSalary","SourceLuongTheoNgayCong","SourceTongThuNhap","SourceNetSalary","WorkDays"}
            .ToDictionary(name=>name,name=>page.Controls.Find(name,true).OfType<Label>().FirstOrDefault()?.Text??"");
        ComboBox? statusInput=null;
        var exports=Controls.Find("ExportPdf",true).Concat(Controls.Find("ExportExcel",true)).ToArray();
        var footer=Controls.OfType<FlowLayoutPanel>().First();
        var save=new Button {Text="Lưu thay đổi",Name="SavePayrollDetails",AutoSize=true,MinimumSize=new Size(125,34),
            Margin=new Padding(4),BackColor=Color.FromArgb(22,128,96),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Enabled=false};
        footer.Controls.Add(save);
        decimal standard=original.SourceDetails?.MonthlyAttendance?.StandardWorkDays
            ?? report.Sources.FirstOrDefault(source=>source.Property==nameof(Payroll.WorkDays))?.Rows.FirstOrDefault()?.ElementAtOrDefault(1) as decimal? ?? 0;
        decimal original_standard=standard;
        void SetText(string name,string text)
        {
            if(page.Controls.Find(name,true).FirstOrDefault() is Label label)label.Text=text;
        }
        Payroll Edited()=>original with {
            BaseSalary=inputs[nameof(Payroll.BaseSalary)].Value,
            HolidayBonus=inputs[nameof(Payroll.HolidayBonus)].Value,ProjectBonus=inputs[nameof(Payroll.ProjectBonus)].Value,
            PositionAllowance=inputs[nameof(Payroll.PositionAllowance)].Value,SeniorityAllowance=inputs[nameof(Payroll.SeniorityAllowance)].Value,
            ProjectAllowance=inputs[nameof(Payroll.ProjectAllowance)].Value,Penalty=inputs[nameof(Payroll.Penalty)].Value,
            Status=statusInput?.Text??original.Status,WorkDays=edited_attendance?.PayrollWorkDays??original.WorkDays};
        void Preview()
        {
            var item=Edited();
            _pending_changes=item!=original || edited_attendance is not null;save.Enabled=_pending_changes;
            foreach(var export in exports)export.Enabled=!_pending_changes;
            for(int index=1;index<period_tabs.TabPages.Count;index++)period_tabs.TabPages[index].Enabled=!_pending_changes;
            if(!_pending_changes)
            {
                foreach(var (name,text) in originalTexts)SetText(name,text);
                return;
            }
            try
            {
                decimal net=BangLuongBUS.CalculateEditedNetSalary(item,standard);
                decimal rewards=item.HolidayBonus+item.ProjectBonus+item.PositionAllowance+item.SeniorityAllowance+item.ProjectAllowance;
                decimal total=net+item.Penalty,wage=total-rewards;
                SetText("LuongTheoNgayCong",Amount(wage));SetText("TongThuNhap",Amount(total));SetText("NetSalary",Amount(net));
                SetText("SourceLuongTheoNgayCong",$"Ngày công tính lương: {Number(item.WorkDays)} / {Number(standard)} ngày chuẩn\nChấm công: {item.MonthlyAttendanceId}\nLương cơ bản: {Amount(item.BaseSalary)}\nCách tính: {Amount(item.BaseSalary)} × {Number(item.WorkDays)} / {Number(standard)} ngày công chuẩn");
                SetText("SourceTongThuNhap",$"Lương theo công: {Amount(wage)}\nThưởng và phụ cấp: +{Amount(rewards)}");
                SetText("SourceNetSalary","");
                SetText("WorkDays",Number(item.WorkDays));
            }
            catch(InvalidOperationException){SetText("NetSalary","Chưa có ngày công chuẩn hợp lệ");}
        }
        void AddEditor(string name,decimal value,decimal maximum)
        {
            if(page.Controls.Find(name,true).FirstOrDefault() is not Label label || label.Parent is not TableLayoutPanel table)return;
            var position=table.GetPositionFromControl(label);
            if(table.ColumnCount==2)
            {
                table.ColumnCount=3;table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,168));
            }
            var input=new NumericUpDown {Name="Edit"+name,Maximum=maximum,DecimalPlaces=2,ThousandsSeparator=true,Value=value,
                TextAlign=HorizontalAlignment.Right,Dock=DockStyle.Top,Margin=new Padding(8),Visible=false};
            inputs.Add(name,input);
            var edit=new Button {Text="Sửa",Name="EditButton"+name,AutoSize=false,Height=27,Font=new Font("Segoe UI",9f),FlatStyle=FlatStyle.Flat,ForeColor=Color.FromArgb(22,128,96),
                Dock=DockStyle.Top,Margin=new Padding(3,3,3,2)};
            var slot=new Panel {Dock=DockStyle.Fill,Size=new Size(180,30),MinimumSize=new Size(180,30),MaximumSize=new Size(0,30),Margin=Padding.Empty,BackColor=label.BackColor};
            table.SuspendLayout();
            table.Controls.Remove(label);label.MaximumSize=Size.Empty;label.AutoSize=false;label.Dock=DockStyle.Fill;
            label.AutoEllipsis=true;slot.Controls.Add(label);slot.Controls.Add(input);
            table.Controls.Add(slot,position.Column,position.Row);table.Controls.Add(edit,table.ColumnCount-1,position.Row);
            table.ResumeLayout(true);
            decimal accepted=value;
            string caption=table.Controls.Find("Label"+name,false).OfType<Label>().FirstOrDefault()?.Text
                ?? name switch {nameof(Payroll.BaseSalary)=>"Lương cơ bản",_=>name};
            string buttonCaption=name switch
            {
                nameof(Payroll.BaseSalary)=>"Sửa lương cơ bản",
                nameof(Payroll.HolidayBonus)=>"Sửa thưởng lễ/Tết",
                nameof(Payroll.ProjectBonus)=>"Sửa thưởng dự án",
                nameof(Payroll.PositionAllowance)=>"Sửa phụ cấp chức vụ",
                nameof(Payroll.SeniorityAllowance)=>"Sửa phụ cấp thâm niên",
                nameof(Payroll.ProjectAllowance)=>"Sửa phụ cấp dự án",
                nameof(Payroll.Penalty)=>"Sửa tiền phạt",
                _=>"Sửa "+caption.ToLower(culture)
            };
            edit.Text=buttonCaption;edit.AccessibleName=buttonCaption;
            edit.TextAlign=ContentAlignment.MiddleLeft;
            void Finish()
            {
                if(finishing || !input.Visible)return;
                finishing=true;
                try
                {
                    decimal updated=input.Value;
                    string Format(decimal number)=>Amount(number);
                    if(updated!=accepted)
                    {
                        if(MessageBox.Show(this,$"Bạn có chắc muốn thay đổi {caption} từ {Format(accepted)} thành {Format(updated)}?",
                            "Xác nhận thay đổi",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                        {
                            accepted=updated;
                            label.Text=Amount(accepted);
                        }
                        else input.Value=accepted;
                        Preview();
                    }
                    input.Visible=false;label.Visible=true;label.BringToFront();finishActive=null;
                }
                finally{finishing=false;}
            }
            edit.Click+=(_,_)=>{finishActive?.Invoke();finishActive=Finish;label.Visible=false;input.Visible=true;input.BringToFront();input.Focus();input.Select(0,input.Text.Length);};
            input.Leave+=(_,_)=>Finish();
            input.ValueChanged+=(_,_)=>Preview();
        }
        AddEditor(nameof(Payroll.BaseSalary),original.BaseSalary,9999999999999999.99m);
        foreach(var (name,value) in new (string,decimal)[] {
            (nameof(Payroll.HolidayBonus),original.HolidayBonus),(nameof(Payroll.ProjectBonus),original.ProjectBonus),
            (nameof(Payroll.PositionAllowance),original.PositionAllowance),(nameof(Payroll.SeniorityAllowance),original.SeniorityAllowance),
            (nameof(Payroll.ProjectAllowance),original.ProjectAllowance),(nameof(Payroll.Penalty),original.Penalty)})
            AddEditor(name,value,9999999999999999.99m);
        if(page.Controls.Find("SourceLuongTheoNgayCong",true).FirstOrDefault() is Label attendance_source
            && attendance_source.Parent is TableLayoutPanel attendance_table)
        {
            int component_row=attendance_table.GetRow(attendance_source);
            var edit_attendance=new Button {Name="EditAttendanceDetails",Text="Sửa ngày công",AccessibleName="Sửa ngày công",
                Height=27,Dock=DockStyle.Top,Margin=new Padding(3),FlatStyle=FlatStyle.Flat,TextAlign=ContentAlignment.MiddleLeft,
                ForeColor=Color.FromArgb(22,128,96),Font=new Font("Segoe UI",9f)};
            attendance_table.Controls.Add(edit_attendance,attendance_table.ColumnCount-1,component_row);
            edit_attendance.Click+=async (_,_)=>
            {
                finishActive?.Invoke();
                if(attendance_editor is {Visible:true}){attendance_editor.Visible=false;return;}
                edit_attendance.Enabled=false;
                try
                {
                    original_attendance??=await service.LayCongThangTheoMaAsync(original.MonthlyAttendanceId)
                        ??throw new InvalidOperationException("Không tìm thấy công tháng của bảng lương này.");
                    if(IsDisposed || page.IsDisposed)return;
                    if(attendance_editor is not null)
                    {attendance_table.Controls.Remove(attendance_editor);attendance_editor.Dispose();attendance_editor=null;}
                    else
                    {
                        int insert_row=component_row+1;
                        attendance_table.SuspendLayout();
                        attendance_table.RowCount++;
                        foreach(Control child in attendance_table.Controls.Cast<Control>().OrderByDescending(attendance_table.GetRow).ToArray())
                            if(attendance_table.GetRow(child)>=insert_row)attendance_table.SetRow(child,attendance_table.GetRow(child)+1);
                        attendance_table.RowStyles.Insert(insert_row,new RowStyle(SizeType.AutoSize));
                        attendance_table.ResumeLayout(true);
                    }
                    attendance_editor=CreateAttendanceEditor(edited_attendance??original_attendance,updated=>
                    {
                        edited_attendance=updated==original_attendance?null:updated;
                        standard=edited_attendance?.StandardWorkDays??original_standard;
                        Preview();
                    },service);
                    attendance_table.Controls.Add(attendance_editor,1,component_row+1);
                    attendance_table.SetColumnSpan(attendance_editor,attendance_table.ColumnCount-1);
                }
                catch(Exception error)
                {if(!IsDisposed)MessageBox.Show(this,error.Message,"Chưa mở được công tháng",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                finally{if(!edit_attendance.IsDisposed)edit_attendance.Enabled=true;}
            };
        }
        if(page.Controls.Find("Status",true).FirstOrDefault() is Label statusLabel && statusLabel.Parent is TableLayoutPanel statusTable)
        {
            var position=statusTable.GetPositionFromControl(statusLabel);
            var slot=new Panel {Dock=DockStyle.Fill,Size=new Size(180,30),MinimumSize=new Size(180,30),MaximumSize=new Size(0,30),Margin=Padding.Empty};
            statusInput=new ComboBox {MaxLength=50,Text=original.Status,Dock=DockStyle.Top,Visible=false,Margin=new Padding(8)};
            statusInput.Items.AddRange(["Chờ chi trả","Đã chi trả"]);
            var edit=new Button {Text="Sửa trạng thái",AutoSize=false,Height=27,Font=new Font("Segoe UI",9f),FlatStyle=FlatStyle.Flat,Dock=DockStyle.Top,Margin=new Padding(3,3,3,2),TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.FromArgb(22,128,96)};
            statusTable.SuspendLayout();
            statusTable.Controls.Remove(statusLabel);statusLabel.MaximumSize=Size.Empty;statusLabel.AutoSize=false;statusLabel.Dock=DockStyle.Fill;
            slot.Controls.Add(statusLabel);slot.Controls.Add(statusInput);
            statusTable.Controls.Add(slot,position.Column,position.Row);statusTable.Controls.Add(edit,statusTable.ColumnCount-1,position.Row);
            statusTable.ResumeLayout(true);
            string accepted=original.Status;
            void FinishStatus()
            {
                if(finishing || !statusInput.Visible)return;
                finishing=true;
                try
                {
                    string updated=statusInput.Text.Trim();
                    if(updated!=accepted)
                    {
                        if(updated.Length>0 && MessageBox.Show(this,$"Bạn có chắc muốn thay đổi Trạng thái từ “{accepted}” thành “{updated}”?",
                            "Xác nhận thay đổi",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                            accepted=updated;
                        else statusInput.Text=accepted;
                        Preview();
                    }
                    statusLabel.Text=accepted;statusInput.Visible=false;statusLabel.Visible=true;statusLabel.BringToFront();finishActive=null;
                }
                finally{finishing=false;}
            }
            edit.Click+=(_,_)=>{finishActive?.Invoke();finishActive=FinishStatus;statusLabel.Visible=false;statusInput.Visible=true;statusInput.BringToFront();statusInput.Focus();};
            statusInput.Leave+=(_,_)=>FinishStatus();
            statusInput.TextChanged+=(_,_)=>Preview();
        }
        save.Click+=async (_,_)=>
        {
            if(_saving_changes)return;
            finishActive?.Invoke();
            if(!_pending_changes)return;
            _saving_changes=true;page.Enabled=save.Enabled=false;UseWaitCursor=true;
            try
            {
                await service.SuaCaKyAsync([original],[Edited()],original_attendance,edited_attendance);
                SavedChanges=true;_pending_changes=false;_saving_changes=false;
                DialogResult=DialogResult.Retry;Close();
            }
            catch(Exception error){MessageBox.Show(this,error.Message,"Chưa lưu được bảng lương",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            finally{_saving_changes=false;if(!IsDisposed){page.Enabled=save.Enabled=true;UseWaitCursor=false;}}
        };
        FormClosing+=(_,args)=>
        {
            if(_saving_changes){args.Cancel=true;return;}
            finishActive?.Invoke();
            if(_pending_changes && MessageBox.Show(this,"Bỏ các thay đổi chưa lưu và đóng?","Bảng lương",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)args.Cancel=true;
        };
        void HookOutsideClick(Control control)
        {
            control.MouseDown+=(_,_)=>
            {
                if(control is NumericUpDown or ComboBox || inputs.Values.Any(input=>input==control || input.Contains(control))
                    || statusInput is not null && (statusInput==control || statusInput.Contains(control)))return;
                finishActive?.Invoke();
            };
            foreach(Control child in control.Controls)HookOutsideClick(child);
        }
        HookOutsideClick(this);
    }
}
