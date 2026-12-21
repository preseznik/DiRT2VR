using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using F = System.Windows.Forms;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    public F.Control Settings(F.CheckBox modern,string gameRoot,F.ComboBox runtime,F.TextBox path,
        Func<string> detect,Action browse,F.Label layers,Action manage,F.CheckBox[] options,Action help) {
        var grid=Columns();
        var general=Card(grid,0,"Launcher");
        var vr=Card(grid,2,"VR runtime");
        var appearance=new ComboBox { Name="Interface", ItemsSource=new[]{"Modern","Classic"}, SelectedIndex=modern.Checked?0:1 };
        appearance.SelectionChanged+=(_,_)=>modern.Checked=appearance.SelectedIndex==0;
        Field(general,"Launcher interface",appearance,"ModernInterface");
        Add(general,Hint("Save settings and reopen the launcher to switch. Classic uses the previous Modern layout."));
        var folder=new TextBox {Text=gameRoot,IsReadOnly=true,TextWrapping=TextWrapping.Wrap};
        Field(general,"Game folder",folder);
        Add(general,Styled(Text("Startup & diagnostics"),"CardTitle"));
        string[] labels={"Skip logos (single player)","Skip introduction (LAN)","Diagnostic logging"};
        for(int i=0;i<options.Length;i++) {
            var source=options[i];
            var toggle=Styled(new CheckBox {Name=source.Name,Content=labels[i],Margin=new Thickness(0,12,0,4),IsChecked=source.Checked},"Switch");
            toggle.Click+=(_,_)=>source.Checked=toggle.IsChecked==true;
            Add(general,toggle);
        }
        var picker=new ComboBox { Name="RuntimeChoice", ItemsSource=runtime.Items.Cast<object>().ToArray(),SelectedIndex=runtime.SelectedIndex };
        var detected=Hint(detect());
        picker.DropDownOpened+=(_,_)=>detected.Text=detect();
        picker.SelectionChanged+=(_,_)=>runtime.SelectedIndex=picker.SelectedIndex;
        runtime.SelectedIndexChanged+=(_,_)=>picker.SelectedIndex=runtime.SelectedIndex;
        Field(vr,"Launch with",picker);Add(vr,detected);
        var steam=new TextBox { Name="SteamVr",Text=path.Text };
        steam.TextChanged+=(_,_)=>{if(steam.Text!=path.Text)path.Text=steam.Text;};
        path.TextChanged+=(_,_)=>{if(steam.Text!=path.Text)steam.Text=path.Text;};
        var find=ActionButton("Browse…",browse);
        steam.IsEnabled=find.IsEnabled=path.Enabled;
        path.EnabledChanged+=(_,_)=>steam.IsEnabled=find.IsEnabled=path.Enabled;
        Field(vr,"SteamVR runtime",steam);Add(vr,find);
        var info=Hint(layers.Text);
        layers.TextChanged+=(_,_)=>info.Text=layers.Text;
        var title=Styled(Text("VR compatibility"),"CardTitle");
        title.Margin=new Thickness(0,20,0,6);
        Add(vr,title,info,ActionButton("Manage layer bypasses…",manage));
        var root=new StackPanel { MaxWidth=1280 };
        Add(root,grid,ActionButton("Instructions",help,"Quiet"));
        return Host("ModernSettings",Scroll(root),"Surface");
    }

    public F.Control Protocol(F.ComboBox mode,Action help) {
        var header=new DockPanel {Margin=new Thickness(12,0,12,0)};
        var instructions=ActionButton("Multiplayer guide",help,"Quiet");
        DockPanel.SetDock(instructions,Dock.Right);
        var options=Row();
        var direct=Styled(new RadioButton {Name="DirectMode",Content="Direct",IsChecked=mode.SelectedIndex==1},"SubNav");
        var lan=Styled(new RadioButton {Name="GameLAN",Content="In-game LAN",IsChecked=mode.SelectedIndex==0},"SubNav");
        direct.Click+=(_,_)=>mode.SelectedIndex=1;
        lan.Click+=(_,_)=>mode.SelectedIndex=0;
        mode.SelectedIndexChanged+=(_,_)=>{direct.IsChecked=mode.SelectedIndex==1;lan.IsChecked=mode.SelectedIndex==0;};
        mode.EnabledChanged+=(_,_)=>options.IsEnabled=mode.Enabled;
        Add(options,direct,lan,Hint("Super Experimental"));
        Add(header,instructions,options);
        return Host("ModernProtocol",header,"Surface");
    }
}
