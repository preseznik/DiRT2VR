using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DiRT2VR.Multiplayer;
using F = System.Windows.Forms;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    public sealed class Lobby
    {
        public F.Control View {get;}
        readonly Dictionary<string,Button> actions=new();
        readonly List<Action> sync=new();
        readonly TextBlock capacity=Text(""), roster=Text(""), note=Text(""), applicant=Text("");
        readonly StackPanel invitation=Row();
        readonly TextBox code=new(){IsReadOnly=true,Width=178,Margin=new Thickness(0,0,8,0)};
        readonly TextBlock directory=Text("");
        readonly ComboBox guests;
        readonly TextBox message=new(){ MaxLength=200,Name="ChatMessage",Margin=new Thickness(0,0,6,0) };
        readonly ListBox chat=new(){Height=155,Name="ChatLog"};
        bool refreshing;

        public Lobby(Shell shell,F.Button[] commands,Action<F.Button> run,F.ComboBox tracks,F.ComboBox cars,
            F.ComboBox drivers,F.NumericUpDown count,F.CheckBox[] options,Action<string> post) {
            var root=new StackPanel { MaxWidth=1280 };
            var header=new DockPanel {Margin=new Thickness(0,0,0,10)};
            foreach(var command in commands) {
                var b=shell.ActionButton(command.Text,()=>run(command),
                    command.Name is "DirectReady" or "DirectStart" ? "Primary" : null);
                b.Name=command.Name;
                b.Margin=new Thickness(0,3,8,3);
                command.EnabledChanged+=(_,_)=>b.IsEnabled=command.Enabled;
                command.TextChanged+=(_,_)=>b.Content=command.Text;
                actions.Add(command.Name,b);
                sync.Add(()=>{b.Content=command.Text;b.IsEnabled=command.Enabled;});
            }
            var leave=actions["DirectLeave"];
            DockPanel.SetDock(leave,Dock.Right);
            Add(header,leave,shell.Styled(capacity,"CardTitle"));
            Add(invitation,code,actions["DirectCopyCode"],directory);
            var grid=Columns();
            var setup=shell.Card(grid,0,"Race setup");
            var lobby=shell.Card(grid,2,"Drivers");
            ComboBox Picker(F.ComboBox source) {
                var picker=new ComboBox {Name=source.Name};
                sync.Add(()=>{
                    var items=source.Items.Cast<object>().Select(o=>source.GetItemText(o)??"").ToArray();
                    if(picker.ItemsSource is not string[] old || !old.SequenceEqual(items))picker.ItemsSource=items;
                    picker.SelectedIndex=source.SelectedIndex;
                    picker.IsEnabled=source.Enabled;
                });
                picker.SelectionChanged+=(_,_)=>{if(!refreshing && picker.SelectedIndex>=0)source.SelectedIndex=picker.SelectedIndex;};
                return picker;
            }
            shell.Field(setup,"Track",Picker(tracks));
            var laps=new ComboBox {Name="DirectLaps",ItemsSource=Enumerable.Range(1,20)};
            laps.SelectionChanged+=(_,_)=>{if(!refreshing && laps.SelectedItem is int n)count.Value=n;};
            sync.Add(()=>{laps.SelectedItem=(int)count.Value;laps.IsEnabled=count.Enabled;});
            shell.Field(setup,"Laps",laps);
            shell.Field(setup,"Your car",Picker(cars));
            var flags=new WrapPanel();
            foreach(var source in options) {
                var flag=new CheckBox {Name=source.Name,Content=source.Text,Margin=new Thickness(0,4,14,4)};
                flag.Click+=(_,_)=>source.Checked=flag.IsChecked==true;
                sync.Add(()=>{flag.IsEnabled=source.Enabled;flag.IsChecked=source.Checked;});
                Add(flags,flag);
            }
            Add(setup,flags);
            guests=Picker(drivers);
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
                foreach(var apply in sync)apply();
                Show(invitation,room.Internet && room.IsHost);
                code.Text=room.RoomCode??"";
                directory.Text=room.DirectoryStatus+"   ·   This private code skips the password.";
                Show(guests,room.CanConfigure && room.Connected);
                Show(actions["DirectRemoveGuest"],room.CanConfigure && room.Connected);
                Show(actions["DirectStart"],room.IsHost);
                Show(actions["DirectForce"],room.IsHost);
                Show(actions["DirectRetrySetup"],room.Connected && room.CanRetrySetup);
                Show(actions["DirectReturn"],room.Starting && !room.WaitingForNextRace && (room.IsHost || room.Connected));
                Show(actions["DirectDriveNow"],room.PendingDriver!=null && room.CanInviteToRace);
                Show(actions["DirectAllowJoin"],room.PendingDriver!=null);
                Show(actions["DirectDeclineJoin"],room.PendingDriver!=null);
            } finally {refreshing=false;}
        }
    }
}
