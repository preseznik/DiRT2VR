using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    StackPanel Card(Grid parent,int column,string title) {
        var box=new StackPanel();
        var border=new Border { Background=Color("Panel"), BorderBrush=Color("LineSoft"),BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(8),Padding=new Thickness(20,16,20,20),Child=box,VerticalAlignment=VerticalAlignment.Top };
        Grid.SetColumn(border,column);
        parent.Children.Add(border);
        var heading=Styled(Text(title),"CardTitle");
        heading.Margin=new Thickness(0,0,0,12);
        box.Children.Add(heading);
        return box;
    }
    static Grid Columns() {
        var grid=new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(1.2,GridUnitType.Star)});
        grid.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(18)});
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        return grid;
    }
    static void Add(Panel parent,params UIElement[] children) {
        foreach(var c in children)parent.Children.Add(c);
    }
    TextBlock Hint(string text) {
        var hint=Styled(Text(text),"Hint");
        hint.Margin=new Thickness(0,6,0,10);
        return hint;
    }
    void Field(Panel panel,string title,FrameworkElement input,string? feature=null) {
        var label=Text(title);label.Foreground=Color("Muted");label.FontSize=13;
        label.Margin=new Thickness(0,4,0,5);
        input.Margin=new Thickness(0,0,0,10);
        System.Windows.Automation.AutomationProperties.SetName(input,title);
        var row=Row();
        Add(row,label);
        if(feature!=null)Add(row,NewMark(feature));
        Add(panel,row,input);
    }
    static ScrollViewer Scroll(FrameworkElement child) => new() { Content=child,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
        Padding=new Thickness(12,6,12,16),HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };

    // Mirror selections, not a second set of game defaults. The launcher owns filtering,
    // persistence, installed cars, the race grid limit and all launch validation.
    public FrameworkElement Drive(ComboBox[] sources,Slider opponents,Slider laps,Notice details,
        Func<bool> custom,Action setup,Action leaderboard) {
        var root=new StackPanel { MaxWidth=1280 };
        var grid=Columns();
        var eventBox=Card(grid,0,"Event selection");
        var race=Card(grid,2,"Race options");
        var titles=new[]{"Launch mode","Event","Track","Class","Car","Livery","Start","Difficulty","Opponent cars"};
        var choices=new List<ComboBox>();
        var edit=ActionButton("Vehicle setup",setup);
        var customInfo=Hint("Custom tracks are enabled. Open Race setup to choose a layout, car and options.");
        bool loading=false;
        for(int i=0;i<titles.Length;i++) {
            var source=sources[i];
            var choice=new ComboBox {Name="Quick"+i,MaxDropDownHeight=360};
            choices.Add(choice);
            Field(i<6?eventBox:race,titles[i],choice);
            choice.SelectionChanged+=(_,_)=>{
                if(loading || choice.SelectedIndex<0)return;
                source.SelectedIndex=choice.SelectedIndex;
                Refresh();
            };
        }
        void Number(Slider value,string title) {
            var choice=new ComboBox();
            void Sync() {
                choice.ItemsSource=Enumerable.Range((int)value.Minimum,(int)(value.Maximum-value.Minimum)+1).ToArray();
                choice.SelectedItem=(int)value.Value;
                choice.IsEnabled=value.IsEnabled;
            }
            Sync();
            choice.SelectionChanged+=(_,_)=>{ if(choice.SelectedItem is int n && value.Value!=n)value.Value=n; };
            value.ValueChanged+=(_,_)=>Sync();
            root.IsVisibleChanged+=(_,_)=>Sync();
            value.IsEnabledChanged+=(_,_)=>Sync();
            Field(race,title,choice);
        }
        Number(opponents,"AI opponents"); Number(laps,"Laps (circuits)");
        var summary=Hint(details.Text);
        details.TextChanged+=(_,_)=>summary.Text=details.Text;
        Add(race,summary);
        var tools=Row();
        var times=ActionButton("Leaderboards",leaderboard);
        times.Margin=new Thickness(8,0,0,0);
        Add(tools,edit,times);
        Add(eventBox,tools);
        var options=ActionButton("Race setup  ›",()=>Select("Setup"));
        var header=new DockPanel {Margin=new Thickness(0,0,0,14)};
        DockPanel.SetDock(options,Dock.Right);
        var title=Styled(Text("Quick drive"),"PageTitle");
        Add(header,options,title);
        Add(root,header,customInfo,grid);
        var host=Host("ModernDrive",Scroll(root),"Surface");
        void Refresh() {
            if(loading)return;
            loading=true;
            try {
                var external=custom();
                Show(grid,!external);Show(customInfo,external);
                if(external)return;
                edit.IsEnabled=sources[0].SelectedIndex>0;
                for(int i=0;i<sources.Length;i++) {
                    var source=sources[i];var target=choices[i];
                    var items=source.Items.Cast<object>().Select(item=>item.ToString() ?? "").ToArray();
                    if(target.ItemsSource is not string[] old || !old.SequenceEqual(items))target.ItemsSource=items;
                    target.SelectedIndex=source.SelectedIndex;
                    target.IsEnabled=source.IsEnabled;
                }
            } finally { loading=false; }
        }
        host.IsVisibleChanged+=(_,_)=>{if(host.IsVisible)Refresh();};
        Refresh();
        return host;
    }
}
