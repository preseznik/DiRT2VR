Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice

Namespace Wpf
    Partial Public Class LauncherWindow
        Private Sub BuildMultiplayerTab()
            Dim page As New DockPanel()
            Dim lan As New StackPanel()
            Dim browser = Scroll(lan)
            Dim body As New ContentControl With {.Content = browser, .HorizontalContentAlignment = HorizontalAlignment.Stretch, .VerticalContentAlignment = VerticalAlignment.Stretch}
            Dim heading = Section(lan, "LAN servers")
            heading.Children.AddRange({TableList.Cells("Host", "Address", "Players", "Status"), serverList, Row(hostButton, joinButton, refreshServers), browserStatus})
            If BuildInfo.Channel = "Experimental" Then
                multiplayerMode.Items.AddRange({"XLLN (In-game LAN)", "Direct (Super Experimental)"})
                multiplayerMode.SelectedIndex = 0
                Dim protocol = shell.Protocol(multiplayerMode, Sub() ShowAbout("Multiplayer"))
                DockPanel.SetDock(protocol, Dock.Top)
                page.Children.Add(protocol)
                AddHandler multiplayerMode.SelectionChanged, Sub()
                                                                 If multiplayerMode.SelectedIndex = 1 Then
                                                                     If directLobby Is Nothing Then
                                                                         directLobby = New DirectLobby(context, shell)
                                                                         AddHandler directLobby.BeforeConnect, AddressOf SaveSettings
                                                                         AddHandler directLobby.ActivityChanged, Sub()
                                                                                                                     multiplayerMode.IsEnabled = Not directLobby.ActiveRoom
                                                                                                                     RefreshNavigation()
                                                                                                                     RefreshLaunchAvailability()
                                                                                                                 End Sub
                                                                         RefreshLaunchAvailability()
                                                                     End If
                                                                     body.Content = directLobby
                                                                 Else
                                                                     body.Content = browser
                                                                     RefreshServerList()
                                                                 End If
                                                             End Sub
            Else
                lan.Children.Add(HelpLink(Sub() ShowAbout("Multiplayer")))
            End If
            page.Children.Add(body)
            shell.Add("Drive", "Multiplayer", "Multiplayer", page)
            AddHandler refreshServers.Click, Sub() RefreshServerList()
            AddHandler serverList.SelectionChanged, Sub() joinButton.IsEnabled = hostButton.IsEnabled AndAlso If(SelectedHost()?.Joinable, False)
            AddHandler hostButton.Click, Sub() SafeAction(Sub()
                                                              LaunchMultiplayer()
                                                          End Sub)
            AddHandler joinButton.Click, Sub() SafeAction(Sub()
                                                              Dim host = SelectedHost()
                                                              If host Is Nothing OrElse Not host.Joinable Then Throw New IOException("Refresh and select an available LAN host.")
                                                              LaunchMultiplayer(host.Endpoint.ToString())
                                                          End Sub)
        End Sub
        Private Sub LaunchMultiplayer(Optional joinTarget As String = Nothing)
            Dim choice As New LanLaunchWindow(joinTarget IsNot Nothing)
            If Not choice.Prompt(Me) Then Return
            SaveSettings()
            Spawn(LanSession.LaunchArguments(choice.Headset, joinTarget))
        End Sub
        Private Function SelectedHost() As LanHost
            Return TryCast(serverList.SelectedData, LanHost)
        End Function
        Private Async Sub RefreshServerList()
            If scanning OrElse busy OrElse IsClosed OrElse multiplayerMode.SelectedIndex = 1 Then Return
            scanning = True : refreshServers.IsEnabled = False : browserStatus.Text = "Searching LAN…"
            Try
                Dim hosts = Await LanBrowser.ScanAsync(updateCancellation.Token)
                If IsClosed Then Return
                ' Read the selection after the search: a host picked while it ran must stay selected.
                Dim previous = SelectedHost()?.Endpoint.ToString()
                serverList.Items.Clear()
                For Each host In hosts
                    Dim players = If(host.HostGame, "—", host.Players & "/" & host.Capacity)
                    Dim status = If(host.HostGame, "HOST game running", If(host.Racing, "Racing", If(Not host.Joinable, "Full", If(host.Advertised, "Hosting", "Lobby"))))
                    Dim item = serverList.AddRow(host, host.Name, host.Endpoint.ToString(), players, status)
                    If host.Endpoint.ToString() = previous Then item.IsSelected = True
                Next
                browserStatus.Text = If(hosts.Count = 0, "No LAN hosts found. Launch with HOST on the other PC, then refresh.", hosts.Count & " LAN host(s). Refreshes automatically while this tab is open.")
            Catch ex As OperationCanceledException
            Catch ex As Exception
                If Not IsClosed Then
                    serverList.Items.Clear() : browserStatus.Text = "Discovery failed: " & ex.Message
                End If
            Finally
                scanning = False : nextScan = DateTime.UtcNow.AddSeconds(4)
                If Not IsClosed Then refreshServers.IsEnabled = Not busy
            End Try
        End Sub
    End Class

    Friend Class LanLaunchWindow
        Inherits EditorWindow
        Public Property Headset As Boolean
        Public Sub New(joining As Boolean)
            Dim desktop As New Button With {.Name = "ChooseDesktop", .Text = "Desktop"}
            Dim vr As New Button With {.Name = "ChooseVR", .Text = "VR"}
            Dim cancel As New Button With {.Text = "Cancel", .IsCancel = True}
            AddHandler desktop.Click, Sub() DialogResult = True
            AddHandler vr.Click, Sub()
                                     Headset = True
                                     DialogResult = True
                                 End Sub
            Layout(If(joining, "Join", "Host") & " — Launch mode", 510, 325,
                   Stack(New Label With {.Text = "How would you like to play?"},
                         New Label With {.Text = "VR uses your saved runtime, graphics and controls. Connect your headset and start your headset software before choosing VR."},
                         New Label With {.Text = "Multiplayer VR has not yet been tested."}), desktop, vr, cancel)
        End Sub
    End Class
End Namespace
