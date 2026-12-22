using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DiRT2VR.Multiplayer;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    // One instance per inline lobby. Both presentations call the same open, search
    // and close paths. The room code action never uses a selected listing.
    public FrameworkElement Browser(TextBox player,TextBox address,Flag internet,IReadOnlyList<InternetListing> rooms,
        IReadOnlyList<DiscoveredLobby> found,ComboBox favorites,Notice feedback,Notice status,Flag vr,Flag live,
        Func<Task> onlineSearch,Func<Task> lanSearch,Action<bool> favorite,Action stockFolder,
        Action<bool,bool,string,string,InternetListing?> connect,Action saveLogs,CommandButton logs) {
        var root=new StackPanel { MaxWidth=1260 };
        var tabs=Row();
        var join=Styled(new RadioButton {Name="JoinTab",Content="JOIN",IsChecked=true,GroupName="Action",MinWidth=90},"Segment");
        var host=Styled(new RadioButton {Name="HostTab",Content="HOST",GroupName="Action",MinWidth=90},"Segment");
        var network=Styled(new CheckBox {Name="Online",Content="Internet",IsChecked=internet.IsOn,Margin=new Thickness(22,0,6,0)},"Switch");
        var name=new TextBox {Name="Player",Text=player.Text,MaxLength=32,Width=178,Margin=new Thickness(10,0,0,0)};
        name.TextChanged+=(_,_)=>player.Text=name.Text;
        Add(tabs,join,host,network,NewMark("DirectInternet"));
        var heading=new DockPanel { Margin=new Thickness(0,0,0,16) };
        var who=Row();Add(who,Text("Player"),name);DockPanel.SetDock(who,Dock.Right);
        Add(heading,who,tabs);
        var browse=new StackPanel();
        var invite=new WrapPanel {Margin=new Thickness(0,12,0,0)};
        var code=new TextBox { Name="RoomCode",CharacterCasing=CharacterCasing.Upper,MaxLength=24,Width=178,Margin=new Thickness(10,0,8,0) };
        System.Windows.Automation.AutomationProperties.SetName(code,"Room code");
        var codeButton=ActionButton("Join by code",()=>connect(false,true,code.Text,"",null));
        codeButton.Name="JoinCode";
        code.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;connect(false,true,code.Text,"",null);}};
        Add(invite,Text("Room code"),NewMark("DirectJoinCode"),code,codeButton,
            Hint("   A private code joins an Internet lobby without a password."));
        var servers=new TableList {Name="AvailableRooms",Height=244,MaxHeight=540};
        System.Windows.Automation.AutomationProperties.SetName(servers,"Available lobbies");
        var headers=new ContentControl {HorizontalContentAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(11,0,24,0)};
        var empty=Hint("");
        empty.HorizontalAlignment=HorizontalAlignment.Center;
        empty.VerticalAlignment=VerticalAlignment.Center;
        empty.IsHitTestVisible=false;
        var results=new System.Windows.Controls.Grid();
        Add(results,servers,empty);
        var search=new TextBox {Name="FilterRooms",Width=208,Margin=new Thickness(8,0,12,0)};
        System.Windows.Automation.AutomationProperties.SetName(search,"Filter lobbies");
        var ip=address;
        var saved=favorites;
        saved.Name="SavedHosts";
        saved.MinWidth=125;
        var lan=new WrapPanel();
        ip.Width=150;
        ip.Margin=new Thickness(8,0,16,0);
        System.Windows.Automation.AutomationProperties.SetName(ip,"Host LAN address");
        saved.Margin=new Thickness(8,0,4,0);
        saved.SelectionChanged+=(_,_)=>{if(saved.SelectedItem is string value)ip.Text=value;};
        Add(lan,Text("Host LAN address"),ip,Text("Favorites"),saved,ActionButton("+",()=>favorite(true)),ActionButton("−",()=>favorite(false)));
        var passwordArea=Row();
        var password=new PasswordBox { Name="RoomPassword",MaxLength=64,Width=200,Margin=new Thickness(8,0,0,0) };
        System.Windows.Automation.AutomationProperties.SetName(password,"Lobby password");
        Add(passwordArea,Text("Lobby password"),password);
        var summary=Hint("");
        var buttons=new WrapPanel {Margin=new Thickness(0,10,0,0)};
        var joinButton=ActionButton("Join lobby",()=>{
            connect(false,false,"",password.Password,servers.SelectedData as InternetListing);
            password.Clear();
        },"Primary");
        joinButton.Name="JoinLobby";
        joinButton.Margin=new Thickness(0,0,10,0);
        var refresh=new Button {Content="Refresh"};
        refresh.Name="RefreshRooms";
        refresh.Click+=async (_,_)=>{
            refresh.IsEnabled=false;
            try {
                if(internet.IsOn)await onlineSearch();
                else await lanSearch();
                ReloadServers();
            } finally {refresh.IsEnabled=true;}
        };
        var toolbar=new WrapPanel();
        refresh.Margin=new Thickness(0,0,12,0);
        Add(toolbar,refresh,Text("Filter"),search,summary);
        Add(buttons,joinButton,lan,passwordArea);
        Add(browse,toolbar,headers,results,buttons,invite);

        var hosting=Columns();
        var create=Card(hosting,0,"Host a lobby");
        var info=Card(hosting,2,"Who can join");
        var protect=new StackPanel();
        var secret=new PasswordBox {Name="OptionalPassword",MaxLength=64};
        Field(protect,"Password (optional)",secret,"DirectHostPassword");
        var hostInfo=Hint("");var accessInfo=Hint("");
        var allow=live;
        allow.Text="Mid-race driving";
        var open=ActionButton("Host lobby",()=>{
            connect(true,false,"",internet.IsOn?secret.Password:"",null);
            secret.Clear();
        },"Primary");
        open.Name="HostLobby";
        Add(create,hostInfo,protect,allow,Hint("Available in two-lap stock Rallycross races."),open);
        Add(info,accessInfo);
        var activity=Hint("");
        status.TextChanged+=(_,_)=>{
            activity.Text=status.Text;
            Show(activity,status.Text.Length>0);
        };
        var options=new WrapPanel {Margin=new Thickness(0,14,0,4)};
        var headset=new CheckBox {Content="Launch in VR on this PC",VerticalAlignment=VerticalAlignment.Center,IsChecked=vr.IsOn};
        headset.Checked+=(_,_)=>vr.IsOn=true;
        headset.Unchecked+=(_,_)=>vr.IsOn=false;
        vr.Toggled+=(_,_)=>headset.IsChecked=vr.IsOn;
        var folder=ActionButton("Stock game folder…",stockFolder);
        folder.Margin=new Thickness(16,0,8,0);
        var export=ActionButton("Save race logs…",saveLogs);
        export.IsEnabled=logs.IsEnabled;
        logs.IsEnabledChanged+=(_,_)=>export.IsEnabled=logs.IsEnabled;
        Add(options,headset,folder,export);
        var autoStart=Hint("Joining lets the host start DiRT 2 on this PC, even if you haven’t marked yourself ready.");
        Add(root,heading,browse,hosting,activity,autoStart,options);

        void Describe() {
            bool online=internet.IsOn;
            var selected=servers.SelectedData as InternetListing;
            bool joinable=online ? selected is {VersionRequirement:null} : DiscoveredLobby.CanJoin(found,ip.Text);
            Show(passwordArea,online && joinable && selected?.Locked==true);
            joinButton.IsEnabled=joinable;
            summary.Text=online ? (joinable && selected?.Locked==true ? "Enter the lobby password below." :
                servers.Items.Count>0 ? $"{servers.Items.Count} found" : "") : feedback.Text;
            empty.Text=search.Text.Length>0?"No matching lobbies.":online?"Refresh to find Internet lobbies.":"Refresh to find LAN lobbies, or enter a host address below.";
            Show(empty,servers.Items.Count==0);
        }
        void SetCompatibility(ListBoxItem row,string? requirement) {
            if(requirement==null)return;
            row.IsEnabled=false;
            row.Opacity=0.64;
            row.ToolTip=requirement;
            ToolTipService.SetShowOnDisabled(row,true);
        }
        void ReloadServers() {
            var previous=servers.SelectedData;
            var filter=search.Text.Trim();
            servers.Items.Clear();
            if(internet.IsOn) {
                headers.Content=TableList.Cells("Host","Track","Drivers","Status","Access","Region");
                foreach(var room in rooms) {
                    if(!room.ToString().Contains(filter,StringComparison.OrdinalIgnoreCase))continue;
                    var row=servers.AddRow(room,room.Name,room.Track,$"{room.Players}/{room.Capacity}",
                        room.VersionRequirement ?? (room.Racing ? room.Live?"Mid-race":"Racing" : "Lobby"),room.Locked?"Password":"Open",room.Region??"—");
                    SetCompatibility(row,room.VersionRequirement);
                    if(row.IsEnabled && previous is InternetListing old && old.Id==room.Id)row.IsSelected=true;
                }
            } else {
                headers.Content=TableList.Cells("Host","LAN address","Drivers","Status");
                foreach(var host in found) {
                    if(!host.ToString().Contains(filter,StringComparison.OrdinalIgnoreCase))continue;
                    var row=servers.AddRow(host,host.Name,host.Address.ToString(),$"{host.Players}/{host.Capacity}",host.VersionRequirement ?? (host.Racing?"Racing":"Lobby"));
                    SetCompatibility(row,host.VersionRequirement);
                    if(row.IsEnabled && host.Address.ToString()==ip.Text.Trim())row.IsSelected=true;
                }
            }
            if(servers.Items.Count==1 && servers.Items[0] is ListBoxItem {IsEnabled:true} &&
               previous==null && (internet.IsOn || string.IsNullOrWhiteSpace(ip.Text)))
                servers.SelectedIndex=0;
            Describe();
        }
        search.TextChanged+=(_,_)=>ReloadServers();
        ip.TextChanged+=(_,_)=>{
            if(servers.SelectedData is DiscoveredLobby local && local.Address.ToString()!=ip.Text.Trim())
                servers.SelectedIndex=-1;
            Describe();
        };
        servers.SelectionChanged+=(_,_)=>{
            password.Clear();
            if(servers.SelectedData is DiscoveredLobby local)ip.Text=local.Address.ToString();
            Describe();
        };
        feedback.TextChanged+=(_,_)=>{if(!internet.IsOn)Describe();};
        void Display() {
            bool online=network.IsChecked==true, making=host.IsChecked==true;
            internet.IsOn=online;
            Show(autoStart,!making);
            search.Clear();
            Show(browse,!making);Show(hosting,making);Show(lan,!online);Show(protect,online);
            secret.Clear();password.Clear();
            hostInfo.Text=online?"Forward TCP 39823 to this PC. Choose the track and laps once the room opens.":"Host for drivers on your private network.";
            accessInfo.Text=online?"Leave the password empty for an open lobby. A private room code can admit a guest even when a password is set. Share it only with trusted players.":"Guests can select your room or enter your private IPv4 address. For room codes, select Internet first.";
            Show(activity,false);
            ReloadServers();
        }
        host.Checked+=(_,_)=>Display();join.Checked+=(_,_)=>Display();
        network.Checked+=(_,_)=>Display();
        network.Unchecked+=(_,_)=>Display();
        var view=Host("DirectWelcome",Scroll(root),"Surface");
        view.SizeChanged+=(_,e)=>servers.Height=Math.Clamp(e.NewSize.Height-325,220,540);
        view.IsVisibleChanged+=(_,_)=>{
            if(view.IsVisible) {
                code.Clear();password.Clear();secret.Clear();
                network.IsChecked=internet.IsOn;
                Show(lan,!internet.IsOn);Show(protect,internet.IsOn);
                ReloadServers();
            }
        };
        Display();
        return view;
    }
}
