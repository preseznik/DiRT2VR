using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;

namespace DiRT2VR.Modern;

public partial class Theme : ResourceDictionary
{
    public Theme() { InitializeComponent(); }
}

public sealed partial class Shell
{
    readonly ResourceDictionary theme;
    readonly StackPanel groups=Row(), pages=Row();
    readonly Dictionary<string,FrameworkElement> routes=new();
    public ContentControl Page { get; }=new() {HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};
    public string Current {get; private set;}="";
    public event Action<string>? Navigated;
    readonly Dictionary<string,string> last=new();
    readonly List<(string Group,string Title,string Key)> entries=new();
    readonly TextBlock notice=new() { TextWrapping=TextWrapping.Wrap, VerticalAlignment=VerticalAlignment.Center };
    readonly StackPanel launches=Row();
    readonly Button update=new();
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
    FrameworkElement Host(string name,FrameworkElement child,string background="Base") =>
        new Border { Name=name,Background=Color(background),Child=child };

    readonly Func<string,bool> isNew;
    public Shell(ResourceDictionary theme,Func<string,bool> isNew) { this.theme=theme;this.isNew=isNew; }

    TextBlock NewMark(string feature) {
        var mark=Text("new");
        mark.Foreground=Color("Good");
        mark.FontSize=12;
        mark.Margin=new Thickness(6,0,0,0);
        Show(mark,isNew(feature));
        return mark;
    }

    public void Add(string group,string title,string key,FrameworkElement view) {
        routes.Add(key,view);
        entries.Add((group,title,key));
        last.TryAdd(group,key);
    }

    public void Select(string key) {
        if(!groups.IsEnabled || Current==key)return;
        var entry=entries.Single(e=>e.Key==key);
        Current=key;
        Page.Content=routes[key];
        Navigated?.Invoke(key);
        last[entry.Group]=entry.Key;
        foreach(RadioButton b in groups.Children)b.IsChecked=(string)b.Tag==entry.Group;
        // Keyboard and accessibility selection can check a tab without clicking it.
        // Keep the focused tab alive while moving between pages in the same group.
        if(!Equals(pages.Tag,entry.Group)) {
            pages.Tag=entry.Group;
            pages.Children.Clear();
            foreach(var page in entries.Where(e=>e.Group==entry.Group)) {
                var b=Styled(new RadioButton {Name="Page"+page.Key,Content=page.Title,Tag=page.Key},"SubNav");
                b.Checked+=(_,_)=>Select(page.Key);
                pages.Children.Add(b);
            }
        }
        foreach(RadioButton b in pages.Children)b.IsChecked=(string)b.Tag==key;
        Show(launches,entry.Key is not ("Multiplayer" or "Replays"));
    }

    public FrameworkElement Header(ImageSource icon,string build,Action help) {
        var layout=new StackPanel();
        var top=new DockPanel { Height=46,Margin=new Thickness(16,0,14,0) };
        var brand=Row();
        var logo=new Image {Source=icon,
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
            b.Checked+=(_,_)=>Select(last[group]);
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
        return Host("ModernHeader",layout);
    }

    public FrameworkElement Footer(CommandButton[] tools,CommandButton desktop,CommandButton vr) {
        var dock=new DockPanel {Margin=new Thickness(20,8,20,12)};
        DockPanel.SetDock(launches,Dock.Right);
        dock.Children.Add(launches);
        var left=Row();
        dock.Children.Add(left);
        foreach(var source in tools.Concat(new[]{desktop,vr})) {
            bool play=source==desktop || source==vr;
            var b=source;
            if(play)Styled(b,source==vr?"LaunchPrimary":"Launch");
            b.Margin=play?new Thickness(8,0,0,0):new Thickness(0,0,8,0);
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

    public void Hint(CommandButton source,string reason) {
        source.ToolTip=reason.Length>0?reason:null;
        ToolTipService.SetShowOnDisabled(source,true);
    }
}
