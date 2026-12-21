using System;
using System.Windows;
using System.Windows.Controls;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    public FrameworkElement Settings(ComboBox appearance,string gameRoot,ComboBox runtime,TextBox path,
        Func<string> detect,CommandButton browse,Notice layers,CommandButton manage,Flag[] options,Action help) {
        var grid=Columns();
        var general=Card(grid,0,"Launcher");
        var vr=Card(grid,2,"VR runtime");
        Field(general,"Launcher interface",appearance,"ModernInterface");
        Add(general,Hint("Save settings and reopen the launcher to switch. Classic uses the previous Modern layout."));
        var folder=new TextBox {Text=gameRoot,IsReadOnly=true,TextWrapping=TextWrapping.Wrap};
        Field(general,"Game folder",folder);
        Add(general,Styled(Text("Startup & diagnostics"),"CardTitle"));
        string[] labels={"Skip logos (single player)","Skip introduction (LAN)","Diagnostic logging"};
        for(int i=0;i<options.Length;i++) {
            options[i].Text=labels[i];
            options[i].Margin=new Thickness(0,12,0,4);
            Add(general,options[i]);
        }
        var detected=Hint(detect());
        runtime.DropDownOpened+=(_,_)=>detected.Text=detect();
        Field(vr,"Launch with",runtime);
        Add(vr,detected);
        void SyncRuntime() => path.IsEnabled=browse.IsEnabled=runtime.SelectedIndex!=1;
        runtime.SelectionChanged+=(_,_)=>SyncRuntime();
        SyncRuntime();
        Field(vr,"SteamVR runtime",path);
        Add(vr,browse);
        var title=Styled(Text("VR compatibility"),"CardTitle");
        title.Margin=new Thickness(0,20,0,6);
        Add(vr,title,layers,manage);
        var root=new StackPanel { MaxWidth=1280 };
        Add(root,grid,ActionButton("Instructions",help,"Quiet"));
        return Host("ModernSettings",Scroll(root),"Surface");
    }

    public FrameworkElement Protocol(ComboBox mode,Action help) {
        var header=new DockPanel {Margin=new Thickness(12,0,12,0)};
        var instructions=ActionButton("Multiplayer guide",help,"Quiet");
        DockPanel.SetDock(instructions,Dock.Right);
        var options=Row();
        var direct=Styled(new RadioButton {Name="DirectMode",Content="Direct",IsChecked=mode.SelectedIndex==1},"SubNav");
        var lan=Styled(new RadioButton {Name="GameLAN",Content="In-game LAN",IsChecked=mode.SelectedIndex==0},"SubNav");
        direct.Checked+=(_,_)=>mode.SelectedIndex=1;
        lan.Checked+=(_,_)=>mode.SelectedIndex=0;
        mode.SelectionChanged+=(_,_)=>{direct.IsChecked=mode.SelectedIndex==1;lan.IsChecked=mode.SelectedIndex==0;};
        mode.IsEnabledChanged+=(_,_)=>options.IsEnabled=mode.IsEnabled;
        Add(options,direct,lan,Hint("Super Experimental"));
        Add(header,instructions,options);
        return Host("ModernProtocol",header,"Surface");
    }
}
