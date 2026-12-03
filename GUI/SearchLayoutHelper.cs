using DAO;

namespace GUI;

internal static class SearchLayoutHelper
{
    public static ComboBox CreateList()
    {
        var o=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,BindingContext=new BindingContext(),DropDownWidth=400};
        Load(o,[]);return o;
    }
    public static string Value(ComboBox o)=>o.SelectedValue as string ?? "";
    public static void Load(ComboBox o,IEnumerable<string> source)
    {
        string old=Value(o);
        var items=source.Select(s=>s.Trim()).Where(s=>s.Length>0).Append(old).Where(s=>s.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList();
        o.DisplayMember=nameof(LookupItem.Name);o.ValueMember=nameof(LookupItem.Id);
        o.DataSource=new List<LookupItem> {new() {Id="",Name="Tất cả"}}.Concat(items.Select(s=>new LookupItem {Id=s,Name=s})).ToList();
        o.SelectedValue=old;
    }
    public static void LoadLookups(ComboBox o,IEnumerable<LookupItem> source)
    {
        string old=Value(o);var selected=o.SelectedItem as LookupItem;
        var items=source.GroupBy(m=>m.Id,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).OrderBy(m=>m.Name).ToList();
        if(old.Length>0&&!items.Any(m=>m.Id==old))items.Add(selected ?? new() {Id=old,Name=old});
        o.DisplayMember=nameof(LookupItem.Name);o.ValueMember=nameof(LookupItem.Id);
        o.DataSource=new List<LookupItem> {new() {Id="",Name="Tất cả"}}.Concat(items).ToList();o.SelectedValue=old;
    }
    public static void SetColumnSpan(TableLayoutPanel outside,AdvancedSearchPanel panel,Label result)
    {
        outside.Controls.Clear();outside.RowStyles.Clear();outside.ColumnStyles.Clear();outside.ColumnCount=1;outside.RowCount=2;outside.Padding=Padding.Empty;
        outside.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        outside.RowStyles.Add(new RowStyle(SizeType.Percent,100));outside.RowStyles.Add(new RowStyle(SizeType.Absolute,22));
        outside.Controls.Add(panel,0,0);outside.Controls.Add(result,0,1);
    }
}
