using System;
using System.Windows;
using System.Windows.Controls;

namespace DiRT2VR.Modern;

public class EditorWindow : Window
{
    public bool IsClosed { get; private set; }

    public EditorWindow() {
        Resources=Application.Current?.MainWindow?.Resources is Theme theme ? theme : new Theme();
        Background=(System.Windows.Media.Brush)Resources["Surface"];
        Foreground=(System.Windows.Media.Brush)Resources["Ink"];
        FontSize=14;
        UseLayoutRounding=true;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Closed+=(_,_)=>IsClosed=true;
        PreviewMouseWheel+=(_,e)=>{
            // A closed picker should let the settings page scroll without changing a selection.
            for(var p=e.OriginalSource as System.Windows.Media.Visual; p!=null;
                p=System.Windows.Media.VisualTreeHelper.GetParent(p) as System.Windows.Media.Visual) {
                if(p is ComboBox {IsDropDownOpen:false} combo) {
                    e.Handled=true;
                    (combo.Parent as UIElement)?.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(e.MouseDevice,e.Timestamp,e.Delta) {
                        RoutedEvent=MouseWheelEvent
                    });
                    break;
                }
            }
        };
    }

    public void Layout(string title,double width,double height,FrameworkElement body,params UIElement[] commands) {
        Title=title;
        Width=Math.Min(width,SystemParameters.WorkArea.Width);
        Height=Math.Min(height,SystemParameters.WorkArea.Height);
        MinWidth=Math.Min(440,Width);
        MinHeight=Math.Min(320,Height);
        var root=new DockPanel {Margin=new Thickness(18)};
        var footer=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        foreach(var command in commands)footer.Children.Add(command);
        DockPanel.SetDock(footer,Dock.Bottom);
        root.Children.Add(footer);
        root.Children.Add(new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Content=root;
    }

    public bool Prompt(DependencyObject? parent=null) {
        var owner=parent==null ? Application.Current?.MainWindow : GetWindow(parent);
        if(owner is {IsVisible:true} && owner!=this)Owner=owner;
        else WindowStartupLocation=WindowStartupLocation.CenterScreen;
        return ShowDialog()==true;
    }
}

public sealed class Columns : Grid
{
    public StackPanel Left {get;}=new();
    public StackPanel Right {get;}=new();
    public double WideAt {get;set;}=890;
    public Columns() {
        RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
        RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition());
        Children.Add(Left);
        Children.Add(Right);
        SizeChanged+=(_,_)=>ArrangeColumns();
        ArrangeColumns();
    }
    void ArrangeColumns() {
        bool wide=ActualWidth>=WideAt;
        SetColumn(Right,wide?1:0);
        SetRow(Right,wide?0:1);
        ColumnDefinitions[1].Width=wide ? new GridLength(1,GridUnitType.Star) : new GridLength(0);
        Left.Margin=new Thickness(0,0,wide?7:0,0);
        Right.Margin=new Thickness(wide?7:0,0,0,0);
    }
}
