using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace DiRT2VR.Modern;

public sealed class CommandButton : Button
{
    public CommandButton() {
        SetResourceReference(StyleProperty,typeof(Button));
        Margin=new Thickness(0,3,7,3);
    }
    public string Text {get=>Content?.ToString()??"";set=>Content=value;}
}

public sealed class Flag : CheckBox
{
    public Flag() {
        SetResourceReference(StyleProperty,"Switch");
        Margin=new Thickness(0,5,8,5);
        Checked+=Changed;
        Unchecked+=Changed;
    }
    void Changed(object sender,RoutedEventArgs e)=>Toggled?.Invoke(this,e);
    public event EventHandler? Toggled;
    public string Text {get=>Content?.ToString()??"";set=>Content=value;}
    public bool IsOn {get=>IsChecked==true;set=>IsChecked=value;}
}

public sealed class Notice : TextBlock
{
    public Notice() {
        SetResourceReference(StyleProperty,typeof(TextBlock));
        TextWrapping=TextWrapping.Wrap;
        VerticalAlignment=VerticalAlignment.Center;
        Margin=new Thickness(0,4,0,4);
    }
    public event EventHandler? TextChanged;
    static Notice() {
        TextProperty.OverrideMetadata(typeof(Notice),new FrameworkPropertyMetadata("",(d,e)=>
            ((Notice)d).TextChanged?.Invoke(d,EventArgs.Empty)));
    }
}

public sealed class ValueSlider : DockPanel
{
    public Slider SliderControl {get;}
    public int Value {get=>(int)SliderControl.Value;set=>SliderControl.Value=value;}
    public int Maximum {get=>(int)SliderControl.Maximum;set=>SliderControl.Maximum=value;}
    public int Minimum => (int)SliderControl.Minimum;
    public event EventHandler? ValueChanged;
    public ValueSlider(string controlName,int low,int high,int initial,string unit="",decimal displayDivisor=1,
                       string[]? valueLabels=null,int? recommendedValue=null) {
        Name=controlName;
        IsEnabledChanged+=(_,_)=>Opacity=IsEnabled?1:0.55;
        var readout=new Notice {MinWidth=56,TextAlignment=TextAlignment.Right,Margin=new Thickness(10,2,0,2)};
        SetDock(readout,Dock.Right);
        Children.Add(readout);
        SliderControl=new Slider {Name=controlName+"Slider",Minimum=low,Maximum=high,Value=initial,
            IsSnapToTickEnabled=true,TickFrequency=1,SmallChange=1,LargeChange=1,VerticalAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(SliderControl,controlName);
        if(recommendedValue!=null) {
            var mark=new Border {Width=3,Height=4,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom,
                ToolTip=$"{recommendedValue}{unit} recommended"};
            mark.SetResourceReference(BackgroundProperty,"Accent");
            var grid=new Grid();
            grid.Children.Add(SliderControl);
            grid.Children.Add(mark);
            grid.SizeChanged+=(_,_)=>mark.Margin=new Thickness(7+Math.Max(0,grid.ActualWidth-17)*(recommendedValue.Value-low)/(high-low),0,0,0);
            Children.Add(grid);
        } else Children.Add(SliderControl);
        void Refresh() {
            readout.Text=valueLabels==null?(Value/displayDivisor).ToString(displayDivisor==1?"0":"0.0")+unit:valueLabels[Value-low];
            AutomationProperties.SetHelpText(SliderControl,readout.Text);
        }
        Refresh();
        SliderControl.ValueChanged+=(_,_)=>{Refresh();ValueChanged?.Invoke(this,EventArgs.Empty);};
    }
}
