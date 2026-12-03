using BUS;
using DAO;

namespace GUI;

// Dựng ô lọc theo đúng cấu hình của bảng; nghiệp vụ lọc và kiểm tra nằm ở BUS.
internal sealed class SalaryFilterBuilder<T>
{
    private readonly IReadOnlyList<SalaryFilterField> fields=SalaryInfoSearchBUS.Fields<T>();
    private readonly Dictionary<string,Control> cells=[];
    private readonly Dictionary<string,Control> upper_bound_inputs=[];

    public SalaryFilterBuilder(AdvancedSearchPanel panel)
    {
        panel.HintText="Tìm kiếm nâng cao";
        foreach(var t in fields)
        {
            Control o;
            switch(t.Type)
            {
                case SalaryFilterFieldType.Items:
                case SalaryFilterFieldType.Month:
                    var selection=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,BindingContext=new BindingContext(),DropDownWidth=450};
                    BindChoices(selection,[new() {Id="",Name="Tất cả"}]);
                    if(t.Type==SalaryFilterFieldType.Month)
                        BindChoices(selection,[new() {Id="",Name="Tất cả tháng"},..Enumerable.Range(1,12).Select(n=>new LookupItem {Id=n.ToString(),Name="Tháng "+n})]);
                    o=selection;break;
                case SalaryFilterFieldType.DateRange:
                    o=Day();upper_bound_inputs[t.Id]=Day();break;
                default:o=new TextBox {PlaceholderText=t.Example};break;
            }
            cells[t.Id]=o;o.Name="Filter"+t.Id;
            if(t.Type is SalaryFilterFieldType.NumberRange or SalaryFilterFieldType.DateRange)
            {
                if(t.Type==SalaryFilterFieldType.NumberRange)
                {
                    ((TextBox)o).PlaceholderText="Từ; "+t.Example;
                    upper_bound_inputs[t.Id]=new TextBox {PlaceholderText="Đến; "+t.Example};
                }
                o.Name+="From";upper_bound_inputs[t.Id].Name="Filter"+t.Id+"To";
                panel.AddField(t.Label+" từ/đến:",AdvancedSearchPanel.AddField(o,upper_bound_inputs[t.Id],"Interval"+t.Id));
            }
            else panel.AddField(t.Label+":",o);
        }
    }

    private static DateTimePicker Day()=>new() {Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy",ShowCheckBox=true,Checked=false};
    private static void BindChoices(ComboBox o,List<LookupItem> items)
    {
        o.DisplayMember=nameof(LookupItem.Name);o.ValueMember=nameof(LookupItem.Id);o.DataSource=items;o.SelectedValue="";
    }

    public void LoadChoices(IReadOnlyList<T> source)
    {
        foreach(var t in fields.Where(t=>t.Type==SalaryFilterFieldType.Items))
        {
            var o=(ComboBox)cells[t.Id];string selected=o.SelectedValue as string ?? "";
            string old_name=(o.SelectedItem as LookupItem)?.Name ?? selected;
            var value=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var id_property=typeof(T).GetProperty(t.Id)!;
            var name_property=t.DisplayName is null ? null : typeof(T).GetProperty(t.DisplayName);
            foreach(var item in source)
            {
                string id=id_property.GetValue(item)?.ToString()?.Trim() ?? "";
                if(id.Length==0)continue;
                string name=name_property?.GetValue(item)?.ToString() ?? id;
                value[id]=name==id||name.StartsWith(id+" - ",StringComparison.OrdinalIgnoreCase)?name:$"{id} - {name}";
            }
            if(t.Id=="ProjectId")value[SalaryInfoSearchBUS.NoProject]="Không gắn dự án";
            if(selected.Length>0&&!value.ContainsKey(selected))value[selected]=old_name;
            BindChoices(o,[new() {Id="",Name="Tất cả"},..value.Select(p=>new LookupItem {Id=p.Key,Name=p.Value})]);
            o.SelectedValue=selected;
        }
    }

    public SalaryInfoSearchFilter Read(bool match_any,bool negate)
    {
        var items=new List<SalaryFilterCondition>();
        foreach(var t in fields)
        {
            var o=cells[t.Id];var condition=new SalaryFilterCondition {Field=t.Id};
            if(t.Type==SalaryFilterFieldType.NumberRange)
                condition=condition with {From=AdvancedSearchPanel.ReadNumber((TextBox)o,t.Label+" từ"),To=AdvancedSearchPanel.ReadNumber((TextBox)upper_bound_inputs[t.Id],t.Label+" đến")};
            else if(t.Type==SalaryFilterFieldType.DateRange)
                condition=condition with {FromDate=((DateTimePicker)o).Checked?((DateTimePicker)o).Value.Date:null,
                    ToDate=((DateTimePicker)upper_bound_inputs[t.Id]).Checked?((DateTimePicker)upper_bound_inputs[t.Id]).Value.Date:null};
            else condition=condition with {Text=o is ComboBox selection?selection.SelectedValue as string ?? "":o.Text};
            items.Add(condition);
        }
        return new() {Conditions=items,MatchAny=match_any,Negate=negate};
    }
}
