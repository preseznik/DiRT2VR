using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using F = System.Windows.Forms;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    // The caller supplies a private copy. Cancel and the window close button discard it.
    public bool? Vehicle(F.Form owner,bool enabled,int[] steps,string[] names,string[] low,string[] high) {
        var dialog=new Window {Title="DiRT2VR — Vehicle setup",Name="VehicleSetup",Resources=theme,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,Width=740,Height=536,
            MinWidth=560,MinHeight=390,FontSize=14,Background=Color("Surface"),Foreground=Color("Ink"),
            FontFamily=new FontFamily("Segoe UI"),UseLayoutRounding=true};
        new WindowInteropHelper(dialog).Owner=owner.Handle;
        var body=new DockPanel {Margin=new Thickness(20,14,20,16)};
        var actions=Row();actions.HorizontalAlignment=HorizontalAlignment.Right;
        DockPanel.SetDock(actions,Dock.Bottom);
        var page=new StackPanel();
        var use=new CheckBox {Name="UseSetup",IsChecked=enabled,Content="Use this setup for direct launches",
            Margin=new Thickness(0,12,0,14)};
        var table=new StackPanel {IsEnabled=enabled};
        use.Click+=(_,_)=>table.IsEnabled=use.IsChecked==true;
        Add(page,Styled(Text("Vehicle setup"),"PageTitle"),use,table);
        var choices=new RadioButton[steps.Length,5];
        for(int i=0;i<steps.Length;i++) {
            var row=new Grid {Margin=new Thickness(0,0,0,6)};
            foreach(int width in new[]{145,68,230,63})
                row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(width,GridUnitType.Star)});
            var name=Text(names[i]);name.FontWeight=FontWeights.SemiBold;
            var first=Text(low[i]);var last=Text(high[i]);last.TextAlignment=TextAlignment.Right;
            first.Foreground=last.Foreground=Color("Muted");
            var positions=new UniformGrid {Rows=1,Margin=new Thickness(6,0,6,0)};
            Grid.SetColumn(first,1);Grid.SetColumn(positions,2);Grid.SetColumn(last,3);
            int index=i;
            for(int j=0;j<5;j++) {
                int value=j;
                var button=Styled(new RadioButton {Name=$"Setup{i}Step{j}",Content=(j+1).ToString(),
                    IsChecked=steps[i]==j,Margin=new Thickness(2,0,2,0),MinHeight=34,Padding=new Thickness(4)},"Segment");
                System.Windows.Automation.AutomationProperties.SetName(button,$"{names[i]} {j+1} of 5, {low[i]} to {high[i]}");
                button.Checked+=(_,_)=>steps[index]=value;
                choices[i,j]=button;
                positions.Children.Add(button);
            }
            Add(row,name,first,positions,last);Add(table,row);
        }
        var apply=ActionButton("Apply",()=>dialog.DialogResult=true,"Primary");
        apply.IsDefault=true;apply.Margin=new Thickness(8,0,0,0);
        var cancel=ActionButton("Cancel",()=>dialog.DialogResult=false);cancel.IsCancel=true;
        var reset=ActionButton("Reset to centre",()=>{
            for(int i=0;i<steps.Length;i++)choices[i,2].IsChecked=true;
        });
        reset.Margin=new Thickness(0,0,8,0);reset.IsEnabled=enabled;
        use.Checked+=(_,_)=>reset.IsEnabled=true;use.Unchecked+=(_,_)=>reset.IsEnabled=false;
        Add(actions,reset,cancel,apply);
        Add(page,Hint("Applies to the next direct Practice or Race launch on desktop or in VR. Normal Launch uses the game’s setup."));
        Add(body,actions,Scroll(page));
        dialog.Content=body;
        return dialog.ShowDialog()==true?use.IsChecked:null;
    }
}
