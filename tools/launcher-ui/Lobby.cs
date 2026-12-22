using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
            Add(root,header,invitation,note,buttons,grid,chat,typing);
            View=shell.Host("ModernGrid",Scroll(root),"Surface");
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
