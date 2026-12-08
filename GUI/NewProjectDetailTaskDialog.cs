using BUS;
using DAO;

namespace GUI;

// Chỉ xem mã dự kiến khi mở; chi tiết và công việc được tạo cùng giao dịch lúc lưu.
internal sealed class NewProjectDetailTaskDialog : Form
{
    private readonly Project _project;
    private readonly ProjectTaskBUS _tasks;
    private readonly TextBox _detail_code=new() {ReadOnly=true,TabStop=false},_task_code=new() {ReadOnly=true,TabStop=false};
    private readonly TextBox _name=new() {MaxLength=200},_description=new() {MaxLength=2000},_type=new() {MaxLength=100},
        _priority=new() {MaxLength=50},_status=new() {MaxLength=50,Text="Chưa bắt đầu"},_notes=new() {MaxLength=2000};
    private readonly DateTimePicker _start=DateBox(),_deadline=DateBox(),_completed=DateBox(true);
    private readonly NumericUpDown _hours=new() {Maximum=99999999.99m,DecimalPlaces=2},_progress=new() {Maximum=100,DecimalPlaces=2};
    private readonly Button _save=new() {Text="Lưu chi tiết & công việc mới",AutoSize=true,Enabled=false},
        _cancel=new() {Text="Hủy",AutoSize=true,DialogResult=DialogResult.Cancel};
    private readonly TableLayoutPanel _fields=new() {Dock=DockStyle.Top,AutoSize=true,ColumnCount=4,Padding=new Padding(14)};
    private bool _busy;
    private readonly ProjectTask? _editing;
    public string? CreatedDetailId {get;private set;}

    public NewProjectDetailTaskDialog(Project project,ProjectDetailBUS details,ProjectTaskBUS tasks,ProjectTask? editing=null)
    {
        _project=project;_tasks=tasks;_editing=editing;
        Text=$"Thêm chi tiết & công việc mới — {project.Id}";
        Name="NewProjectDetailTask";ClientSize=new Size(1020,570);MinimumSize=new Size(800,510);
        Font=new Font("Segoe UI",9.5f);StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;ShowInTaskbar=false;
        var layout=new TableLayoutPanel {Dock=DockStyle.Fill,RowCount=3,ColumnCount=1};
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,68));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,54));
        layout.Controls.Add(new Label {Text=$"{project.Id} — {project.Name}\nMã chi tiết mới sẽ được tạo tự động cùng công việc khi lưu.",
            Dock=DockStyle.Fill,Padding=new Padding(18,12,12,8),BackColor=Color.FromArgb(36,58,79),ForeColor=Color.White},0,0);
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,125));_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,125));_fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        int index=0;
        void Field(string label,Control input)
        {
            int row=index/2,column=index%2*2;
            if(_fields.RowStyles.Count<=row)_fields.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
            _fields.Controls.Add(new Label {Text=label,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},column,row);
            input.Dock=DockStyle.Fill;input.Margin=new Padding(3,6,10,6);_fields.Controls.Add(input,column+1,row);index++;
        }
        Field("Mã chi tiết mới",_detail_code);Field("Mã công việc mới",_task_code);
        Field("Tên công việc",_name);Field("Loại công việc",_type);
        Field("Mô tả",_description);Field("Mức độ ưu tiên",_priority);
        Field("Ngày bắt đầu",_start);Field("Hạn hoàn thành",_deadline);
        Field("Ngày hoàn thành",_completed);Field("Số giờ dự kiến",_hours);
        Field("Tiến độ (%)",_progress);Field("Trạng thái",_status);Field("Ghi chú",_notes);
        var scroll=new Panel {Dock=DockStyle.Fill,AutoScroll=true};scroll.Controls.Add(_fields);layout.Controls.Add(scroll,0,1);
        var footer=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(12,8,12,8)};
        footer.Controls.Add(_cancel);footer.Controls.Add(_save);layout.Controls.Add(footer,0,2);Controls.Add(layout);
        CancelButton=_cancel;
        if(editing is not null)
        {
            Text=$"Sửa công việc — {editing.Id}";_save.Text="Lưu công việc";
            ((Label)layout.GetControlFromPosition(0,0)!).Text=$"{project.Id} — {project.Name}\nSửa công việc thuộc chi tiết {editing.ProjectDetailId}";
            _detail_code.Text=editing.ProjectDetailId;_task_code.Text=editing.Id;
            _name.Text=editing.Name;_description.Text=editing.Description;_type.Text=editing.Type;
            _priority.Text=editing.Priority;_status.Text=editing.Status;_notes.Text=editing.Notes;
            _start.Value=editing.StartDate;_deadline.Value=editing.Deadline;
            _completed.Value=editing.CompletedDate??editing.Deadline;_completed.Checked=editing.CompletedDate.HasValue;
            _hours.Value=editing.EstimatedHours;_progress.Value=editing.CompletionPercentage;
            _save.Enabled=true;
        }
        Shown+=async (_,_)=>
        {
            try
            {
                if(_editing is not null)return;
                string detail_code=await details.GetNextIdPreviewAsync();
                if(IsDisposed)return;
                string task_code=await tasks.GetNextIdPreviewAsync();
                if(IsDisposed)return;
                _detail_code.Text=detail_code;_task_code.Text=task_code;_save.Enabled=true;
            }
            catch(Exception error){if(!IsDisposed)MessageBox.Show(this,error.Message,"Không đọc được mã mới",MessageBoxButtons.OK,MessageBoxIcon.Error);}
        };
        _save.Click+=async (_,_)=>await SaveAsync();
        FormClosing+=(_,args)=>{if(_busy)args.Cancel=true;};
    }

    private async Task SaveAsync()
    {
        if(_busy)return;
        _busy=true;_save.Enabled=false;_cancel.Enabled=false;_fields.Enabled=false;UseWaitCursor=true;
        try
        {
            var item=new ProjectTask {Name=_name.Text,Description=_description.Text,Type=_type.Text,Priority=_priority.Text,
                StartDate=_start.Value.Date,Deadline=_deadline.Value.Date,CompletedDate=_completed.Checked?_completed.Value.Date:null,
                EstimatedHours=_hours.Value,CompletionPercentage=_progress.Value,Status=_status.Text,Notes=_notes.Text};
            if(_editing is null)await _tasks.AddWithNewDetailAsync(_project.Id,item);
            else
            {
                item.Id=_editing.Id;item.ProjectDetailId=_editing.ProjectDetailId;
                await _tasks.SaveAsync(item);
            }
            CreatedDetailId=item.ProjectDetailId;
            _busy=false;DialogResult=DialogResult.OK;Close();
        }
        catch(Exception error){MessageBox.Show(this,error.Message,"Chưa lưu được chi tiết và công việc",MessageBoxButtons.OK,MessageBoxIcon.Error);}
        finally
        {
            _busy=false;
            if(!IsDisposed){UseWaitCursor=false;_save.Enabled=true;_cancel.Enabled=true;_fields.Enabled=true;}
        }
    }

    private static DateTimePicker DateBox(bool optional=false)=>new() {Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy",ShowCheckBox=optional,Checked=!optional};
}
