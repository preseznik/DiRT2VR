using System.Windows;
using System.Windows.Controls;

namespace DiRT2VR.Modern;

public sealed class TableList : ListBox
{
    public TableList() {
        SetResourceReference(StyleProperty,typeof(ListBox));
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        ScrollViewer.SetHorizontalScrollBarVisibility(this,ScrollBarVisibility.Disabled);
        MaxHeight=360;
    }

    public static Grid Cells(params string[] values) {
        var grid=new Grid();
        for(int i=0;i<values.Length;i++) {
            grid.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(i==0?1.5:1,GridUnitType.Star)});
            var cell=new Notice {Text=values[i],Margin=new Thickness(4)};
            Grid.SetColumn(cell,i);
            grid.Children.Add(cell);
        }
        return grid;
    }

    public ListBoxItem AddRow(object? data,params string[] values) {
        var row=new ListBoxItem {Tag=data,Content=Cells(values),HorizontalContentAlignment=HorizontalAlignment.Stretch};
        Items.Add(row);
        return row;
    }
    public object? SelectedData => (SelectedItem as ListBoxItem)?.Tag;
}
