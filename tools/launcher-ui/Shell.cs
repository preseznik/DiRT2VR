using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using F = System.Windows.Forms;

namespace DiRT2VR.Modern;

public partial class Theme : ResourceDictionary
{
    public Theme() { InitializeComponent(); }
}

public sealed partial class Shell
{
    readonly ResourceDictionary theme=new Theme();
    readonly StackPanel groups=Row(), pages=Row();
    readonly F.TabControl? navigation;
    F.TabControl tabs=>navigation??throw new InvalidOperationException("This dialog has no launcher tabs.");
    readonly Dictionary<string,(int Tab,F.TabControl? Inner,int Page)> routes=new();
    readonly Dictionary<string,string> last=new();
    readonly List<(string Group,string Title,string Key)> entries=new();
    readonly TextBlock notice=new() { TextWrapping=TextWrapping.Wrap, VerticalAlignment=VerticalAlignment.Center };
    readonly StackPanel launches=Row();
    readonly Button update=new();
    readonly Dictionary<F.Button,Button> actions=new();
    bool navigating;

    Brush Color(string key) => (Brush)theme[key];
    T Styled<T>(T control,string key) where T:FrameworkElement {
        control.Style=(Style)theme[key];
        return control;
    }
    static StackPanel Row() => new() { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center };
    static TextBlock Text(string text) => new() { Text=text,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap };
    Button ActionButton(string caption,Action run,string? style=null) {
        var b=new Button { Content=caption, VerticalAlignment=VerticalAlignment.Center };
        if(style!=null) Styled(b,style);
        b.Click+=(_,_)=>run();
        return b;
    }
    static void Show(UIElement control,bool show)=>control.Visibility=show?Visibility.Visible:Visibility.Collapsed;
    ElementHost Host(string name,FrameworkElement child,string background="Base") {
        var content=new UserControl { Resources=theme,Content=child,FontFamily=new FontFamily("Segoe UI"),
            FontSize=14,UseLayoutRounding=true,Foreground=Color("Ink"),Background=Color(background) };
        TextOptions.SetTextFormattingMode(content,TextFormattingMode.Display);
        return new ElementHost { Name=name,Child=content,Dock=F.DockStyle.Fill,Margin=F.Padding.Empty };
    }

    readonly Func<string,bool> isNew;
    public Shell(F.TabControl? tabs,Func<string,bool> isNew) { navigation=tabs; this.isNew=isNew; }

    TextBlock NewMark(string feature) {
        var mark=Text("new");
        mark.Foreground=Color("Good");
        mark.FontSize=12;
        mark.Margin=new Thickness(6,0,0,0);
        Show(mark,isNew(feature));
        return mark;
    }

    public void Add(string group,string title,string key,int tab,F.TabControl? inner=null,int page=0) {
        routes.Add(key,(tab,inner,page));
        entries.Add((group,title,key));
        last.TryAdd(group,key);
    }

    public void Select(string key) {
        if(navigating || !tabs.Enabled)return;
        navigating=true;
        try {
            var route=routes[key];
            tabs.SelectedIndex=route.Tab;
            if(tabs.SelectedIndex==route.Tab && route.Inner!=null) route.Inner.SelectedIndex=route.Page;
        } finally { navigating=false; }
        SyncNavigation();
    }

    void SyncNavigation() {
        if(navigating)return;
        var entry=entries.FirstOrDefault(e=>{
            var r=routes[e.Key];
            return tabs.SelectedIndex==r.Tab && (r.Inner==null || r.Inner.SelectedIndex==r.Page);
        });
        if(entry.Key==null)return;
        last[entry.Group]=entry.Key;
        foreach(RadioButton b in groups.Children)b.IsChecked=(string)b.Tag==entry.Group;
        pages.Children.Clear();
        foreach(var page in entries.Where(e=>e.Group==entry.Group)) {
            var b=Styled(new RadioButton {Name="Page"+page.Key,Content=page.Title,IsChecked=page.Key==entry.Key},"SubNav");
            b.Click+=(_,_)=>Select(page.Key);
            pages.Children.Add(b);
        }
        Show(launches,entry.Key is not ("Multiplayer" or "Replays"));
    }

    public F.Control Header(System.Drawing.Icon icon,string build,Action help) {
        var layout=new StackPanel();
        var top=new DockPanel { Height=46,Margin=new Thickness(16,0,14,0) };
        var brand=Row();
        using var badge=new System.Drawing.Icon(icon,64,64);
        var logo=new Image {Source=Imaging.CreateBitmapSourceFromHIcon(badge.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions()),
            Width=38,Height=38,Margin=new Thickness(0,0,8,0)};
        RenderOptions.SetBitmapScalingMode(logo,BitmapScalingMode.HighQuality);
        var title=new TextBlock {FontFamily=(FontFamily)theme["DisplayFont"],FontSize=20,FontWeight=FontWeights.Bold,
            FontStyle=FontStyles.Italic,VerticalAlignment=VerticalAlignment.Center};
        title.Inlines.Add("DiRT 2 ");
        title.Inlines.Add(new System.Windows.Documents.Run("VR") {Foreground=Color("Accent")});
        Add(brand,logo,title);
        var version=Text(build);
        version.Foreground=Color("Muted");version.FontSize=12;version.Margin=new Thickness(10,2,24,0);
        brand.Children.Add(version);
        top.Children.Add(brand);
        var tools=Row();
        Styled(update,"Badge");update.Click+=(_,_)=>help();Show(update,false);
        tools.Children.Add(update);
        tools.Children.Add(ActionButton("Help",help,"Quiet"));
        DockPanel.SetDock(tools,Dock.Right);top.Children.Add(tools);
        top.Children.Add(groups);
        foreach(var group in last.Keys) {
            var b=Styled(new RadioButton {Name="Group"+group,Tag=group,Height=46,Content=group.ToUpperInvariant()},"Nav");
            b.Click+=(_,_)=>Select(last[group]);
            groups.Children.Add(b);
        }
        top.SizeChanged+=(_,_)=>Show(version,top.ActualWidth>950);
        layout.Children.Add(top);
        var second=new DockPanel {Margin=new Thickness(18,4,20,10),Height=34};
        second.Children.Add(pages);
        notice.FontSize=12.5;notice.Foreground=Color("Muted");notice.TextAlignment=TextAlignment.Right;
        notice.Margin=new Thickness(12,0,0,0);
        second.Children.Add(notice);
        layout.Children.Add(second);
        tabs.SelectedIndexChanged+=(_,_)=>SyncNavigation();
        foreach(var inner in routes.Values.Select(r=>r.Inner).OfType<F.TabControl>().Distinct())
            inner.SelectedIndexChanged+=(_,_)=>SyncNavigation();
        SyncNavigation();
        return Host("ModernHeader",layout);
    }

    public F.Control Footer(F.Button[] tools,F.Button desktop,F.Button vr,Action<F.Button> run) {
        var dock=new DockPanel {Margin=new Thickness(20,8,20,12)};
        DockPanel.SetDock(launches,Dock.Right);
        dock.Children.Add(launches);
        var left=Row();
        dock.Children.Add(left);
        foreach(var source in tools.Concat(new[]{desktop,vr})) {
            bool play=source==desktop || source==vr;
            var b=ActionButton(source==desktop?"Launch desktop":source.Text,()=>run(source),
                source==vr?"LaunchPrimary":play?"Launch":null);
            b.Name="Modern"+source.Name;
            b.Margin=play?new Thickness(8,0,0,0):new Thickness(0,0,8,0);
            b.IsEnabled=source.Enabled;
            source.EnabledChanged+=(_,_)=>b.IsEnabled=source.Enabled;
            actions.Add(source,b);
            (play?launches:left).Children.Add(b);
        }
        return Host("ModernFooter",dock);
    }

    public void Status(string text,string updateText,bool canNavigate) {
        if(notice.Text!=text){ notice.Text=text;notice.ToolTip=text; }
        update.Content=updateText;
        Show(update,updateText.Length>0);
        groups.IsEnabled=pages.IsEnabled=canNavigate;
    }

    public void Hint(F.Button source,string reason) {
        if(actions.TryGetValue(source,out var button)){
            button.ToolTip=reason.Length>0?reason:null;
            ToolTipService.SetShowOnDisabled(button,true);
        }
    }
}
