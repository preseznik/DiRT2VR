using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DiRT2VR.Multiplayer;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    public sealed class Lobby
    {
        public FrameworkElement View {get;}
        readonly Dictionary<string,Button> actions=new();
        readonly List<Action> sync=new();
        readonly TextBlock capacity=Text(""), roster=Text(""), note=Text(""), applicant=Text("");
        readonly StackPanel invitation=Row();
        readonly TextBox code=new(){IsReadOnly=true,Width=178,Margin=new Thickness(0,0,8,0)};
        readonly TextBlock directory=Text("");
        readonly ComboBox guests;
        readonly StackPanel circuit=new();
        readonly TextBlock stage;
        readonly FrameworkElement warmup;
        readonly TextBlock warmupState=Text("");
        readonly TextBox message=new(){ MaxLength=200,Name="ChatMessage",Margin=new Thickness(0,0,6,0) };
        readonly ListBox chat=new(){Height=155,Name="ChatLog"};
        bool refreshing;

        public Lobby(Shell shell,CommandButton[] commands,ComboBox tracks,ComboBox cars,
            ComboBox drivers,ComboBox laps,Flag[] rules,Flag[] options,Action<string> post) {
            var root=new StackPanel { MaxWidth=1280 };
            var header=new DockPanel {Margin=new Thickness(0,0,0,10)};
            foreach(var command in commands) {
                var b=command;
                if(command.Name is "DirectReady" or "DirectStart")shell.Styled(b,"Primary");
                b.Margin=new Thickness(0,3,8,3);
                actions.Add(command.Name,b);
            }
            var leave=actions["DirectLeave"];
            DockPanel.SetDock(leave,Dock.Right);
            Add(header,leave,shell.Styled(capacity,"CardTitle"));
            Add(invitation,code,actions["DirectCopyCode"],directory);
            var grid=Columns();
            var setup=shell.Card(grid,0,"Race setup");
            var lobby=shell.Card(grid,2,"Drivers");
            shell.Field(setup,"Track",tracks);
            shell.Field(circuit,"Laps",laps);
            stage=shell.Hint("");
            stage.Name="DirectStageDistance";
            Add(setup,circuit,stage);
            foreach(var rule in rules) {
                var row=Row();
                Add(row,rule,shell.NewMark(rule.Name));
                Add(setup,row);
            }
            shell.Field(setup,"Your car",cars);
            var flags=new WrapPanel();
            foreach(var flag in options) {
                flag.Margin=new Thickness(0,4,14,4);
                Add(flags,flag);
            }
            Add(setup,flags);
            guests=drivers;
            guests.MinWidth=145;guests.Margin=new Thickness(0,3,8,3);
            var manage=new WrapPanel {Margin=new Thickness(0,10,0,0)};
            Add(manage,guests,actions["DirectRemoveGuest"]);
            var requests=new WrapPanel();
            Add(requests,actions["DirectDriveNow"],actions["DirectAllowJoin"],actions["DirectDeclineJoin"]);
            Add(lobby,roster,manage,applicant,requests);
            var buttons=new WrapPanel {Margin=new Thickness(0,6,0,10)};
            foreach(var key in new[]{"DirectReady","DirectStart","DirectForce","DirectRetrySetup","DirectReturn","DirectSaveLogs"})
                Add(buttons,actions[key]);
            note.Margin=new Thickness(0,6,0,6);note.Foreground=shell.Color("Muted");
            var typing=new DockPanel {Margin=new Thickness(0,6,0,0)};
            void Send(){
                if(!message.IsEnabled || string.IsNullOrWhiteSpace(message.Text))return;
                var text=message.Text;
                message.Clear();
                post(text);
            }
            message.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Send();}};
            var send=shell.ActionButton("Send",Send);
            DockPanel.SetDock(send,Dock.Right);
            sync.Add(()=>send.IsEnabled=message.IsEnabled);
            Add(typing,send,message);
            chat.Margin=new Thickness(0,12,0,0);
            warmup=WarmUp(shell);
            Add(root,header,invitation,note,buttons,warmup,grid,chat,typing);
            View=shell.Host("ModernGrid",Scroll(root),"Surface");
        }
        // The arena beside the race: its picture fades into the card behind the words.
        FrameworkElement WarmUp(Shell shell) {
            var picture=new Border {
                Background=new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/LauncherUI;component/warm-up.jpg"))) {Stretch=Stretch.UniformToFill},
                Width=312,HorizontalAlignment=HorizontalAlignment.Right,CornerRadius=new CornerRadius(0,5,5,0),
                OpacityMask=new LinearGradientBrush(Colors.Transparent,Colors.Black,new Point(0,0),new Point(.5,0))
            };
            var title=Row();
            Add(title,shell.Styled(Text("Warm-up arena"),"CardTitle"),shell.NewMark("DirectWarmUp"));
            var about=Text("Drive the scrapyard bowl together until the race starts. The race takes everyone along, from the arena and from this lobby.");
            about.Foreground=shell.Color("Muted");
            about.Margin=new Thickness(0,4,0,8);
            var button=actions["DirectWarmUp"];
            button.VerticalAlignment=VerticalAlignment.Center;
            var line=new DockPanel();
            Add(line,button,warmupState);
            var words=new StackPanel {Margin=new Thickness(14,10,330,10),VerticalAlignment=VerticalAlignment.Center};
            Add(words,title,about,line);
            var layers=new System.Windows.Controls.Grid();
            Add(layers,picture,words);
            return new Border {Name="WarmUpCard",Background=shell.Color("Panel"),BorderBrush=shell.Color("LineSoft"),BorderThickness=new Thickness(1),
                CornerRadius=(CornerRadius)shell.theme["RadiusCard"],MinHeight=140,Margin=new Thickness(0,0,0,12),Child=layers};
        }
        public void Clear() {
            chat.Items.Clear();message.Clear();code.Clear();directory.Text="";
        }
        public void Chat(string line) {
            if(chat.Items.Count>=150)chat.Items.RemoveAt(0);
            chat.Items.Add(line);chat.ScrollIntoView(line);
        }
        public void Refresh(DirectRoom room,string state,string drivers,string request) {
            if(refreshing)return;
            refreshing=true;
            try {
                capacity.Text=(room.Internet?"Internet":"LAN")+" lobby   ·   "+room.OccupiedSeats+" / "+room.Grid.Capacity+" drivers";
                note.Text=state;roster.Text=drivers;applicant.Text=request;
                message.IsEnabled=room.Connected;
                Show(warmup,room.Connected && !room.Starting && !room.WaitingForNextRace);
                warmupState.Text=room.WarmupStatus;
                Show(warmupState,warmupState.Text.Length>0);
                Show(circuit,room.Grid.IsCircuit);
                Show(stage,!room.Grid.IsCircuit);
                stage.Text=room.IsHost ? "Point-to-point · One run. Choose Rallycross or Landrush for multiple laps." :
                    "Point-to-point · One run";
                foreach(var apply in sync)apply();
                Show(invitation,room.Internet && room.IsHost);
                code.Text=room.RoomCode??"";
                directory.Text=room.DirectoryStatus+"   ·   This private code skips the password.";
                Show(guests,room.CanConfigure && room.Connected);
                Show(actions["DirectRemoveGuest"],room.CanConfigure && room.Connected);
                Show(actions["DirectReady"],!room.IsHost);
                Show(actions["DirectStart"],room.IsHost);
                Show(actions["DirectForce"],room.IsHost && actions["DirectForce"].IsEnabled);
                Show(actions["DirectRetrySetup"],room.Connected && room.CanRetrySetup);
                Show(actions["DirectReturn"],room.Starting && !room.WaitingForNextRace && (room.IsHost || room.Connected));
                Show(actions["DirectDriveNow"],room.PendingDriver!=null && room.CanInviteToRace);
                Show(actions["DirectAllowJoin"],room.PendingDriver!=null);
                Show(actions["DirectDeclineJoin"],room.PendingDriver!=null);
            } finally {refreshing=false;}
        }
    }
}
