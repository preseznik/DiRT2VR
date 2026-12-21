using System;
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
    public FrameworkElement Browser(TextBox player,TextBox address,Flag internet,ComboBox rooms,
        ComboBox found,ComboBox favorites,Notice feedback,Notice status,Flag vr,Flag live,
        Func<Task> onlineSearch,Func<Task> lanSearch,Action<bool> favorite,Action stockFolder,
        Action<bool,bool,string,string> connect,Action saveLogs,CommandButton logs) {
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
        var browse=Columns();
        var list=Card(browse,0,"Find a lobby");
        var invite=Card(browse,2,"Join by code");
        var code=new TextBox { Name="RoomCode",CharacterCasing=CharacterCasing.Upper,MaxLength=24 };
        var codeButton=ActionButton("Join by code",()=>connect(false,true,code.Text,""),"Primary");
        codeButton.Name="JoinCode";
        code.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;connect(false,true,code.Text,"");}};
        Add(invite,Hint("Enter the private code from your host. It finds the Internet room and admits you without a password."));
        Field(invite,"Room code",code,"DirectJoinCode");Add(invite,codeButton);
        var servers=new ComboBox {Name="AvailableRooms",MaxDropDownHeight=300};
        var ip=address;
        var saved=favorites;
        saved.Name="SavedHosts";
        saved.MinWidth=125;
        var lan=new StackPanel();
        Field(lan,"Host LAN address",ip);
        var bookmarks=new WrapPanel();
        var label=Text("Favorites");label.Margin=new Thickness(0,0,12,0);
        saved.SelectionChanged+=(_,_)=>{if(saved.SelectedItem is string value)ip.Text=value;};
        Add(bookmarks,label,saved,ActionButton("+",()=>favorite(true)),ActionButton("−",()=>favorite(false)));
        Add(lan,bookmarks);
        var passwordArea=new StackPanel();
        var password=new PasswordBox { Name="RoomPassword",MaxLength=64 };
        Field(passwordArea,"Lobby password",password);
        var summary=Hint("");
        var buttons=Row();
        var joinButton=ActionButton("Join lobby",()=>{
            rooms.SelectedItem=servers.SelectedItem as InternetListing;
            connect(false,false,"",password.Password);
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
        Add(buttons,joinButton,refresh);
        Add(list,servers,summary,lan,passwordArea,buttons);
        buttons.Margin=new Thickness(0,14,0,0);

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
            connect(true,false,"",internet.IsOn?secret.Password:"");
            secret.Clear();
        },"Primary");
        open.Name="HostLobby";
        Add(create,hostInfo,protect,allow,Hint("Available in two-lap stock Rallycross races."),open);
        Add(info,accessInfo);
        var activity=Hint(status.Text);
        status.TextChanged+=(_,_)=>activity.Text=status.Text;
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
        Add(root,heading,browse,hosting,options,activity);

        void Describe() {
            bool online=internet.IsOn;
            var selected=servers.SelectedItem as InternetListing;
            Show(passwordArea,online && selected?.Locked==true);
            joinButton.IsEnabled=!online || selected!=null;
            summary.Text=online ? selected!=null ?
                $"{selected.Players} of {selected.Capacity} drivers   ·   {(selected.Locked?"Password required":"Open lobby")}" :
                servers.Items.Count==0?"Refresh to find compatible Internet lobbies.":"Choose a room from the list."
                : feedback.Text;
        }
        void ReloadServers() {
            var previous=servers.SelectedItem;
            servers.ItemsSource=(internet.IsOn?rooms:found).Items.Cast<object>().ToArray();
            servers.SelectedItem=internet.IsOn && previous is InternetListing prior
                ? servers.Items.OfType<InternetListing>().FirstOrDefault(r=>r.Id==prior.Id) : previous;
            if(servers.Items.Count==1 && servers.SelectedIndex<0) servers.SelectedIndex=0;
            Describe();
        }
        servers.SelectionChanged+=(_,_)=>{
            password.Clear();
            if(servers.SelectedItem is DiscoveredLobby local)ip.Text=local.Address.ToString();
            Describe();
        };
        feedback.TextChanged+=(_,_)=>{if(!internet.IsOn)ReloadServers();};
        void Display() {
            bool online=network.IsChecked==true, making=host.IsChecked==true;
            internet.IsOn=online;
            Show(browse,!making);Show(hosting,making);Show(lan,!online);Show(protect,online);
            secret.Clear();password.Clear();
            hostInfo.Text=online?"Forward TCP 39823 to this PC. Choose the track and laps once the room opens.":"Host for drivers on your private network.";
            accessInfo.Text=online?"Leave the password empty for an open lobby. A private room code can admit a guest even when a password is set. Share it only with trusted players.":"Guests can select your room or enter your private IPv4 address. For room codes, select Internet first.";
            activity.Text="";
            ReloadServers();
        }
        host.Checked+=(_,_)=>Display();join.Checked+=(_,_)=>Display();
        network.Checked+=(_,_)=>Display();
        network.Unchecked+=(_,_)=>Display();
        var view=Host("DirectWelcome",Scroll(root),"Surface");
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
