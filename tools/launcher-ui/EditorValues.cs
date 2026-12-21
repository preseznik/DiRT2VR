using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using F = System.Windows.Forms;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    // A few native data sources (list items, ranges and meters) have no change event.
    static readonly ConditionalWeakTable<F.Control,Action> updates=new();
    public static void Refresh(F.Control source) {
        if(updates.TryGetValue(source,out var refresh))refresh();
    }

    sealed partial class EditorView
    {
        static void Observe(F.Control source,Action refresh) {
            updates.Add(source,refresh);
            source.VisibleChanged+=(_,_)=>{if(source.Visible)refresh();};
            refresh();
        }

        static FrameworkElement Choice(F.ComboBox source) {
            var choice=new ComboBox { MinWidth=108, IsEditable=source.DropDownStyle!=F.ComboBoxStyle.DropDownList };
            if(choice.IsEditable) {
                choice.IsTextSearchEnabled=false;
                choice.SetBinding(ComboBox.TextProperty,new System.Windows.Data.Binding(nameof(source.Text)) {
                    Source=source,Mode=System.Windows.Data.BindingMode.TwoWay,
                    UpdateSourceTrigger=System.Windows.Data.UpdateSourceTrigger.PropertyChanged
                });
            }
            bool writing=false;
            void Sync() {
                if(writing || source.IsDisposed)return;
                writing=true;
                try {
                    var items=source.Items.Cast<object>().Select(o=>source.GetItemText(o)??"").ToArray();
                    if(choice.ItemsSource is not string[] old || !old.SequenceEqual(items))choice.ItemsSource=items;
                    if(choice.SelectedIndex!=source.SelectedIndex)choice.SelectedIndex=source.SelectedIndex;
                    if(choice.IsEditable && choice.Text!=source.Text)choice.Text=source.Text;
                } finally { writing=false; }
            }
            source.SelectedIndexChanged+=(_,_)=>Sync();
            source.TextChanged+=(_,_)=>Sync();
            choice.DropDownOpened+=(_,_)=>Sync();
            choice.SelectionChanged+=(_,_)=>{
                if(writing || choice.SelectedIndex<0)return;
                source.SelectedIndex=choice.SelectedIndex;
                Sync();
            };
            // Wheel gestures scroll the page until a list is explicitly opened.
            choice.PreviewMouseWheel+=(_,e)=>{
                if(choice.IsDropDownOpen)return;
                e.Handled=true;
                ((UIElement)choice.Parent).RaiseEvent(new MouseWheelEventArgs(e.MouseDevice,e.Timestamp,e.Delta) {
                    RoutedEvent=Mouse.MouseWheelEvent
                });
            };
            Observe(source,Sync);
            return choice;
        }

        static ListBox Options(F.ListBox source) {
            var list=new ListBox {MinHeight=95,MaxHeight=230};
            bool writing=false;
            void Sync() {
                if(writing)return;
                writing=true;
                try {
                    var items=source.Items.Cast<object>().Select(o=>source.GetItemText(o)??"").ToArray();
                    if(list.ItemsSource is not string[] old || !old.SequenceEqual(items))list.ItemsSource=items;
                    list.SelectedIndex=source.SelectedIndex;
                    if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);
                } finally { writing=false; }
            }
            source.SelectedIndexChanged+=(_,_)=>Sync();
            list.SelectionChanged+=(_,_)=>{if(!writing && list.SelectedIndex>=0)source.SelectedIndex=list.SelectedIndex;};
            Observe(source,Sync);
            return list;
        }

        FrameworkElement Value(F.Control source) {
            var track=(F.TrackBar)source.Controls[0].Controls[0];
            var slider=new Slider { IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,
                TickFrequency=1,SmallChange=1,LargeChange=track.LargeChange,
                Minimum=track.Minimum,Maximum=track.Maximum,Value=track.Value,
                VerticalAlignment=VerticalAlignment.Center,MinWidth=95 };
            var text=Text("");
            text.Foreground=shell.Color("Accent");text.MinWidth=50;text.TextAlignment=TextAlignment.Right;
            text.Margin=new Thickness(10,0,0,0);
            var row=new DockPanel {MinHeight=28};
            DockPanel.SetDock(text,Dock.Right);
            var scale=new Grid();
            Add(scale,slider);
            if(track.Tag is int recommended) {
                var mark=new Border {Width=3,Height=6,Background=shell.Color("Accent"),
                    HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom,
                    ToolTip=track.AccessibleDescription,IsHitTestVisible=false};
                slider.SizeChanged+=(_,_)=>{
                    double fraction=(double)(recommended-track.Minimum)/(track.Maximum-track.Minimum);
                    mark.Margin=new Thickness(6+Math.Max(0,slider.ActualWidth-14)*fraction,0,0,0);
                };
                Add(scale,mark);
            }
            row.IsEnabledChanged+=(_,_)=>row.Opacity=row.IsEnabled?1:.4;
            Add(row,text,scale);
            void Sync() {
                slider.Maximum=track.Maximum;
                slider.Value=track.Value;
                text.Text=source.AccessibleDescription;
            }
            track.ValueChanged+=(_,_)=>Sync();
            slider.ValueChanged+=(_,_)=>{
                int value=(int)Math.Round(slider.Value);
                if(value!=track.Value)track.Value=value;
            };
            Observe(source,Sync);
            return row;
        }

        ProgressBar Bar()=>new() {Height=7,MinWidth=140,Background=shell.Color("Line"),
            BorderThickness=new Thickness(0),Foreground=shell.Color("Accent")};

        ProgressBar Progress(F.ProgressBar source) {
            var progress=Bar();
            Observe(source,()=>{
                progress.Maximum=source.Maximum;
                progress.Value=source.Value;
                progress.IsIndeterminate=source.Style==F.ProgressBarStyle.Marquee;
            });
            return progress;
        }

        FrameworkElement Monitor(F.Control source) {
            var box=new StackPanel();
            var meters=new UniformGrid {Columns=2};
            Add(box,Build(source.Controls[0]),Build(source.Controls[1]),meters);
            foreach(F.Control child in source.Controls.Cast<F.Control>().Skip(2))
                Add(describe(child)==EditorPart.Meter?meters:box,Build(child));
            return box;
        }

        FrameworkElement Meter(F.Control source) {
            var panel=new StackPanel();
            var label=Text(source.AccessibleName??"");
            var scale=new Grid {Height=5,Background=shell.Color("Line")};
            scale.ColumnDefinitions.Add(new ColumnDefinition());
            scale.ColumnDefinitions.Add(new ColumnDefinition());
            scale.ColumnDefinitions.Add(new ColumnDefinition());
            var fill=new Border {Background=shell.Color("Accent")};
            Grid.SetColumn(fill,1);
            Add(scale,fill);Add(panel,label,scale);
            Show(scale,false);
            return panel;
        }

        FrameworkElement Gesture(F.Control source) {
            var icon=Text("");
            icon.FontSize=26;icon.FontWeight=FontWeights.Bold;icon.Foreground=shell.Color("Accent");
            Observe(source,()=>icon.Text=source.AccessibleName switch {
                "Steer Left"=>"↶","Steer Right"=>"↷","Accelerate"=>"↑","Brake"=>"↓",
                "Clutch"=>"⇅","Hand Brake"=>"⏸",_=>"◆"
            });
            return icon;
        }
    }

    public static void Reading(F.Control source,int percent,bool available,bool unipolar) {
        if(!views.TryGetValue(source,out var view) || view is not StackPanel panel)return;
        var scale=(Grid)panel.Children[1];
        double origin=unipolar?0:50;
        double target=origin+percent*(unipolar?1:.5);
        scale.ColumnDefinitions[0].Width=new GridLength(Math.Min(origin,target),GridUnitType.Star);
        scale.ColumnDefinitions[1].Width=new GridLength(Math.Abs(target-origin),GridUnitType.Star);
        scale.ColumnDefinitions[2].Width=new GridLength(100-Math.Max(origin,target),GridUnitType.Star);
        Show(scale,available);
        ((TextBlock)panel.Children[0]).Text=source.AccessibleName+"   "+source.AccessibleDescription;
    }
}
