Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports DiRT2VR.Multiplayer

Public Class DirectLobbyForm
    Inherits LauncherForm
    Private ReadOnly context As InstallContext
    Private ReadOnly packageRoot As String
    Private stockRoot As String
    Private Function ConfirmElevation() As Boolean
        Return MessageBox.Show(Me, "DiRT2VR is running as administrator. Continuing will also give DiRT 2 and all mods it loads administrator access for this session." & Environment.NewLine & Environment.NewLine &
                    "Normally only the separate file worker needs elevation." & Environment.NewLine & Environment.NewLine & "Continue anyway?",
                    "Run DiRT 2 as administrator?", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) = DialogResult.OK
    End Function
    Private ReadOnly stockFolder As New Button With {.Name = "DirectStockFolder", .Text = "Stock game folder…", .AutoSize = True}
    Private ReadOnly playerName As New TextBox With {.Name = "DirectName", .MaxLength = 32, .Width = 150, .Text = Environment.MachineName}
    Private ReadOnly address As New TextBox With {.Name = "DirectAddress", .Width = 140, .PlaceholderText = "Host LAN IPv4"}
    Private ReadOnly servers As DirectServers
    Private ReadOnly internet As New CheckBox With {.Name = "DirectInternet", .Text = "Internet", .AutoSize = True}
    Private ReadOnly online As FlowLayoutPanel
    Private ReadOnly rooms As LanServerList = DirectServers.LobbyList("DirectInternetRooms", "Track")
    Private ReadOnly refreshOnline As New Button With {.Name = "DirectInternetRefresh", .Text = "Refresh", .AutoSize = True}
    Private ReadOnly access As New ModernTabs With {.Name = "DirectAccess", .Dock = DockStyle.Fill, .Height = 410}
    Private ReadOnly roomCode As New TextBox With {.Name = "DirectRoomCode", .AccessibleName = "Room code", .MaxLength = 24, .Width = 172, .PlaceholderText = "XXXX-XXXX-XXXX", .CharacterCasing = CharacterCasing.Upper}
    Private ReadOnly byCode As New Button With {.Name = "DirectJoinCode", .Text = "Join by code", .AutoSize = True}
    Private ReadOnly hostPassword As New TextBox With {.Name = "DirectHostPassword", .MaxLength = 64, .Width = 190, .UseSystemPasswordChar = True, .AccessibleName = "Optional lobby password"}
    Private ReadOnly password As New TextBox With {.Name = "DirectPassword", .MaxLength = 64, .Width = 170, .UseSystemPasswordChar = True, .AccessibleName = "Lobby password"}
    Private ReadOnly invitation As New TextBox With {.Name = "DirectInvite", .ReadOnly = True, .Width = 162, .AccessibleName = "Private room code"}
    Private ReadOnly inviteRow As FlowLayoutPanel
    Private ReadOnly onlineStatus As Label = Caption("")
    Private ReadOnly raceControls As New List(Of Control)
    Private ReadOnly copy As New Button With {.Name = "DirectCopyCode", .Text = "Copy code", .AutoSize = True}
    Private ReadOnly roomLayout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(12), .ColumnCount = 1, .RowCount = 9, .AutoScroll = True}
    Friend Event BeforeConnect As Action
    Friend Event ActivityChanged As Action
    Friend ReadOnly Property ActiveRoom As Boolean
        Get
            Return room IsNot Nothing
        End Get
    End Property
    Private ReadOnly listing As New Label With {.Name = "DirectListing", .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(3, 8, 4, 3)}
    Private ReadOnly closingDirectory As New Threading.CancellationTokenSource()
    Private joinedHostSaved As Boolean
    Private ReadOnly host As New Button With {.Name = "DirectHost", .Text = "Host lobby", .AutoSize = True}
    Private ReadOnly join As New Button With {.Name = "DirectJoin", .Text = "Join lobby", .AutoSize = True}
    Private ReadOnly leaveRoom As New Button With {.Name = "DirectLeave", .AutoSize = True}
    Private ReadOnly status As New Label With {.Name = "DirectStatus", .AutoSize = True, .MaximumSize = New Size(610, 0)}
    Private ReadOnly retrySetup As New Button With {.Name = "DirectRetrySetup", .Text = "Check again", .AutoSize = True, .Visible = False}
    Private ReadOnly track As New ComboBox With {.Name = "DirectTrack", .DisplayMember = NameOf(RallycrossChoice.TrackLabel), .DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly laps As New NumericUpDown With {.Name = "DirectLaps", .Minimum = 1, .Maximum = 20, .Value = 3, .Width = 70}
    Private ReadOnly distance As Label = Caption("Laps")
    Private ReadOnly playerCollisions As New CheckBox With {.Name = "DirectPlayerCollisions", .Text = "Player collisions", .AutoSize = True}
    Private ReadOnly stationaryDq As New CheckBox With {.Name = "DirectStationaryDq", .Text = "Disqualify stationary drivers", .AutoSize = True}
    Private remoteCircuit As RallycrossChoice
    Private ReadOnly car As New ComboBox With {.Name = "DirectCar", .DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly roster As New Label With {.Name = "DirectPlayers", .AutoSize = True}
    Private ReadOnly capacity As New Label With {.Name = "DirectCapacity", .AutoSize = True}
    Private ReadOnly guests As New ComboBox With {.Name = "DirectGuests", .DropDownStyle = ComboBoxStyle.DropDownList, .Width = 160}
    Private ReadOnly removeGuest As New Button With {.Name = "DirectRemoveGuest", .Text = "Remove driver", .AutoSize = True}
    Private ReadOnly applicant As New Label With {.Name = "DirectApplicant", .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(3, 8, 4, 3)}
    Private ReadOnly allowJoin As New Button With {.Name = "DirectAllowJoin", .Text = "Allow", .AutoSize = True}
    Private ReadOnly driveNow As New Button With {.Name = "DirectDriveNow", .Text = "Allow racing now", .AutoSize = True}
    Private ReadOnly liveEntry As New CheckBox With {.Name = "DirectLiveEntry", .Text = "Mid-race driving (2-lap stock Rallycross)", .AutoSize = True}
    Private ReadOnly declineJoin As New Button With {.Name = "DirectDeclineJoin", .Text = "Decline", .AutoSize = True}
    Private ReadOnly ready As New Button With {.Name = "DirectReady", .Text = "Ready", .AutoSize = True}
    Private ReadOnly warmUp As New Button With {.Name = "DirectWarmUp", .Text = "Warm up", .AutoSize = True}
    Private ReadOnly warmUpStatus As New Label With {.Name = "DirectWarmUpStatus", .AutoSize = True, .UseMnemonic = False}
    Private ReadOnly warmUpGroup As FlowLayoutPanel = Row(warmUp)
    Private ReadOnly actions As VerticalStack = Stack()
    Private ReadOnly start As New Button With {.Name = "DirectStart", .Text = "Start race", .AutoSize = True}
    Private ReadOnly force As New Button With {.Name = "DirectForce", .Text = "Force start", .AutoSize = True}
    Private ReadOnly returnButton As New Button With {.Name = "DirectReturn", .Text = "Return to lobby", .AutoSize = True}
    Private ReadOnly saveLogs As New Button With {.Name = "DirectSaveLogs", .Text = "Save race logs…", .AutoSize = True}
    Private ReadOnly chatOverlay As New CheckBox With {.Name = "DirectChatOverlay", .Text = "In-game chat (Enter)", .AutoSize = True}
    Private ReadOnly lapLog As New CheckBox With {.Name = "DirectRecordLaps", .Text = "Record lap telemetry", .AutoSize = True}
    Private ReadOnly vr As New CheckBox With {.Name = "DirectVr", .Text = "Launch in VR on this PC", .AutoSize = True}
    Private ReadOnly log As New ListBox With {.Name = "DirectChatLog", .Dock = DockStyle.Fill, .HorizontalScrollbar = True, .IntegralHeight = False}
    Private ReadOnly message As New TextBox With {.Name = "DirectMessage", .MaxLength = 200, .Width = 375, .PlaceholderText = "Lobby chat"}
    Private ReadOnly send As New Button With {.Text = "Send", .AutoSize = True}
    Private room As DirectRoom
    Private updating As Boolean
    Private leaving As Boolean
    Private networkClosed As Boolean
    Private lastRunDirectory As String
    Private savingLogs As Boolean

    Public Sub New(value As InstallContext, Optional payloadRoot As String = Nothing)
        context = value
        packageRoot = If(payloadRoot, AppContext.BaseDirectory)
        stockRoot = context.GameRoot
        Name = "DirectLobby"
        Text = "Direct multiplayer (Super Experimental)"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(980, 720)
        MinimumSize = New Size(540, 430)
        For i = 0 To 8
            roomLayout.RowStyles.Add(If(i = 7, New RowStyle(SizeType.Percent, 100), New RowStyle(SizeType.AutoSize)))
        Next
        track.Items.AddRange(DirectStockCatalog.Tracks.Values.Cast(Of Object)().ToArray())
        If PrototypeTrack.Installed(RaceCatalog.Current.Track(PrototypeTrack.Id), context) Then track.Items.Add(DirectStockCatalog.Prototype)
        track.Items.AddRange(RallycrossCatalog.InstalledCircuits(context.GameRoot).Cast(Of Object)().ToArray())
        car.Items.AddRange(DirectStockCatalog.Cars.Values.Cast(Of Object)().ToArray())
        car.Items.AddRange(DirectCustomCar.Installed(context.GameRoot).Cast(Of Object)().ToArray())
        FitChoiceToItems(track) : FitChoiceToItems(car)
        track.SelectedItem = DirectStockCatalog.Tracks(143) : car.SelectedItem = DirectStockCatalog.Cars(88)
        Dim connect = Row(Caption("Player"), playerName, internet)
        NewFeatures.MarkIfNew(connect, internet)
        connect.Controls.AddRange({capacity, leaveRoom, saveLogs})
        roomLayout.Controls.Add(connect, 0, 0)
        servers = New DirectServers(context, address, packageRoot)
        online = Row(refreshOnline, onlineStatus)
        Dim joinPage As New TabPage("JOIN") With {.AutoScroll = True}
        Dim hostPage As New TabPage("HOST") With {.AutoScroll = True}
        access.TabPages.AddRange({joinPage, hostPage})
        Dim joinFields = Stack(), hostFields = Stack()
        joinPage.Controls.Add(joinFields) : hostPage.Controls.Add(hostFields)
        Dim passwordLabel = Caption("Password")
        Dim joinRow = Row(address, passwordLabel, password, join)
        Dim codeRow = Row(Caption("Internet room code"), roomCode, byCode)
        NewFeatures.MarkIfNew(codeRow, byCode)
        joinFields.Controls.AddRange({servers, online, servers.found, rooms, joinRow, codeRow,
            Caption("Joining lets the host start DiRT 2 on this PC even if you haven’t marked yourself ready.")})
        Dim hostHint = Caption("")
        hostHint.MaximumSize = New Size(680, 0)
        Dim protection = Row(Caption("Password (optional)"), hostPassword)
        NewFeatures.MarkIfNew(protection, hostPassword)
        hostFields.Controls.AddRange({hostHint, protection, Row(host)})
        AddHandler copy.Click, Sub()
                                   Try
                                       If invitation.Text <> "" Then Clipboard.SetText(invitation.Text)
                                   Catch ex As Runtime.InteropServices.ExternalException
                                       status.Text = "Select and copy the code manually."
                                   End Try
                               End Sub
        inviteRow = Row(Caption("Private code"), invitation, copy, listing)
        Dim connection = Stack()
        connection.Controls.AddRange({access, inviteRow})
        roomLayout.Controls.Add(connection, 0, 1)
        Dim updateAccess As Action = Sub()
            Dim useInternet = internet.Checked
            Dim locked = useInternet AndAlso CanJoinListing() AndAlso If(SelectedListing()?.Locked, False)
            join.Enabled = room Is Nothing AndAlso CanJoinListing()
            joinFields.Exclude(servers, useInternet)
            joinFields.Exclude(servers.found, useInternet)
            joinFields.Exclude(rooms, Not useInternet)
            joinFields.Exclude(online, Not useInternet)
            address.Visible = Not useInternet
            password.Visible = locked : passwordLabel.Visible = locked
            hostFields.Exclude(protection, Not useInternet)
            hostHint.Text = If(useInternet, "Forward TCP 39823 to this PC. Leave the password blank for an open lobby. A private room code also admits guests without the password.",
                              "Host on your private network. Select Internet above to list a room online.")
            password.Clear()
        End Sub
        AddHandler rooms.SelectedIndexChanged, Sub() updateAccess()
        AddHandler address.TextChanged, Sub() join.Enabled = room Is Nothing AndAlso CanJoinListing()
        AddHandler servers.SearchCompleted, Sub() join.Enabled = room Is Nothing AndAlso CanJoinListing()
        AddHandler internet.CheckedChanged, Sub()
                                                updateAccess()
                                                hostPassword.Clear()
                                                If room Is Nothing Then status.Text = If(internet.Checked, "Refresh to find rooms. Use a unique game password for protected rooms.", "Choose a LAN host or enter a private address.")
                                            End Sub
        updateAccess()
        AddHandler refreshOnline.Click, Async Sub() Await FindInternetRooms()
        AddHandler byCode.Click, Async Sub() Await OpenRoom(False, True)
        AddHandler roomCode.KeyDown, Sub(sender, e)
                                         If e.KeyCode <> Keys.Enter Then Return
                                         e.SuppressKeyPress = True
                                         byCode.PerformClick()
                                     End Sub
        AddHandler Disposed, Sub()
                                 If closingDirectory.IsCancellationRequested Then Return
                                 closingDirectory.Cancel()
                                 closingDirectory.Dispose()
                             End Sub
        roomLayout.Controls.Add(status, 0, 2)
        Dim trackRow = Row(Caption("Track"), track, distance, laps)
        NewFeatures.MarkIfNew(trackRow, laps)
        trackRow.Controls.Add(lapLog)
        NewFeatures.MarkIfNew(trackRow, lapLog)
        trackRow.Controls.Add(playerCollisions)
        NewFeatures.MarkIfNew(trackRow, playerCollisions)
        trackRow.Controls.Add(stationaryDq)
        NewFeatures.MarkIfNew(trackRow, stationaryDq)
        roomLayout.Controls.Add(trackRow, 0, 3)
        Dim playerRow = Row(Caption("Your car"), car, stockFolder, vr)
        NewFeatures.MarkIfNew(playerRow, vr)
        playerRow.Controls.Add(liveEntry)
        NewFeatures.MarkIfNew(playerRow, liveEntry)
        roomLayout.Controls.Add(playerRow, 0, 4)
        roomLayout.Controls.Add(roster, 0, 5)
        warmUpGroup.Dock = DockStyle.None : warmUpGroup.Margin = New Padding(0)
        NewFeatures.MarkIfNew(warmUpGroup, warmUp)
        Dim actionRow = Row(ready, start, force, warmUpGroup, retrySetup, returnButton, guests, removeGuest, applicant, driveNow, allowJoin, declineJoin)
        actionRow.Margin = New Padding(0)
        actions.Controls.AddRange({actionRow, warmUpStatus})
        roomLayout.Controls.Add(actions, 0, 6)
        roomLayout.Controls.Add(log, 0, 7)
        Dim chatRow = Row(message, send, chatOverlay)
        NewFeatures.MarkIfNew(chatRow, chatOverlay)
        roomLayout.Controls.Add(chatRow, 0, 8)
        raceControls.AddRange({trackRow, roster, actions, log, chatRow})
        AddHandler Disposed, Sub() room?.Dispose()
        AddHandler chatOverlay.CheckedChanged, Sub()
                                                   If room IsNot Nothing Then room.ChatOverlay = chatOverlay.Checked
                                               End Sub
        Controls.Add(roomLayout)
        AddHandler Shown, Async Sub() Await servers.SearchAsync()
        AddHandler host.Click, Async Sub() Await OpenRoom(True)
        AddHandler join.Click, Async Sub() Await OpenRoom(False)
        AddHandler allowJoin.Click, Sub() room?.AnswerJoin(True)
        AddHandler driveNow.Click, Sub() room?.InviteToRace()
        AddHandler declineJoin.Click, Sub() room?.AnswerJoin(False)
        AddHandler leaveRoom.Click, Sub()
                                        If room Is Nothing OrElse (room.Starting AndAlso Not room.WaitingForNextRace) Then Return
                                        status.Text = If(room.IsHost, "Lobby closed.", "Left the lobby.")
                                        leaveRoom.Enabled = False
                                        room.Dispose()
                                    End Sub
        AddHandler stockFolder.Click, Sub() ChooseStockFolder()
        AddHandler track.SelectedIndexChanged, AddressOf SelectionChanged
        AddHandler car.SelectedIndexChanged, AddressOf SelectionChanged
        AddHandler laps.ValueChanged, AddressOf SelectionChanged
        AddHandler playerCollisions.CheckedChanged, AddressOf SelectionChanged
        AddHandler stationaryDq.CheckedChanged, AddressOf SelectionChanged
        AddHandler removeGuest.Click, Sub()
                                          If room Is Nothing OrElse Not room.CanConfigure OrElse guests.SelectedIndex < 0 Then Return
                                          room.RemoveGuest(DirectCast(guests.SelectedValue, Integer))
                                      End Sub
        AddHandler ready.Click, Async Sub() Await Command(Function() room.ReadyAsync(Not LocalPlayer().Ready))
        AddHandler warmUp.Click, Async Sub() Await Command(Function() room.UseWarmupButton())
        AddHandler retrySetup.Click, Async Sub() Await Command(Function() room.RetrySetupAsync())
        AddHandler start.Click, Async Sub() Await Command(Function() room.StartAsync(False))
        AddHandler force.Click, Async Sub() Await Command(Function() room.StartAsync(True))
        AddHandler returnButton.Click, Async Sub() Await Command(Function() room.ReturnAsync())
        AddHandler saveLogs.Click, Async Sub() Await SaveRaceLogs()
        AddHandler lapLog.CheckedChanged, Sub()
                                             If room IsNot Nothing Then room.RecordLapTelemetry = lapLog.Checked
                                         End Sub
        AddHandler send.Click, Async Sub() Await SendChat()
        AddHandler message.KeyDown, Async Sub(sender, e)
                                        If e.KeyCode <> Keys.Enter Then Return
                                        e.SuppressKeyPress = True
                                        Await SendChat()
                                    End Sub
        RefreshRoom()
    End Sub

    Private Sub ChooseStockFolder()
        Using picker As New FolderBrowserDialog With {.Description = "Choose this PC's original DiRT 2 game folder", .UseDescriptionForTitle = True, .SelectedPath = stockRoot}
            If picker.ShowDialog(Me) = DialogResult.OK Then
                stockRoot = picker.SelectedPath
                status.Text = "Stock game files: " & stockRoot
            End If
        End Using
    End Sub

    Protected Overrides Sub OnLoad(e As EventArgs)
        If TopLevel Then
            Dim available = Screen.FromControl(If(Owner, Me)).WorkingArea.Size
            Size = New Size(Math.Min(Width, available.Width), Math.Min(Height, available.Height))
        End If
        MyBase.OnLoad(e)
    End Sub

    Private Shared Function Row(ParamArray children As Control()) As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill}
        panel.Controls.AddRange(children)
        Return panel
    End Function
    Private Shared Function Caption(value As String) As Label
        Return New Label With {.AutoSize = True, .Text = value, .Margin = New Padding(3, 8, 6, 3)}
    End Function
    Private Function LocalPlayer() As Player
        Return room.LocalPlayer
    End Function
    Private Function CarChoice(p As Player) As RallycrossChoice
        If p.CustomCar Is Nothing Then Return DirectStockCatalog.Cars(p.Car)
        Return car.Items.OfType(Of RallycrossChoice)().FirstOrDefault(Function(choice) Object.Equals(choice.CustomCar, p.CustomCar))
    End Function
    Private Function PlayerLine(p As Player) As String
        Dim choice = CarChoice(p)
        Dim model = If(choice Is Nothing, p.CustomCar.Code & " (matching custom car missing on this PC)", choice.Name)
        Dim state = If(p.Seat = 0, "Hosting", If(p.Ready, "Ready", "Choosing"))
        If Not p.Setup.GetValueOrDefault() Then state = If(p.Setup.HasValue, "Setup required", "Checking setup")
        state = If(room.RaceStatus(p.Seat), If(room.WarmupRole(p.Seat), state))
        Dim label = If(room.Grid.Drivers.Length > 2, If(p.Seat = 0, $"Host · {p.Name}", $"{p.Seat} · {p.Name}"), p.Name)
        Return $"{label}   ·   {model}   ·   {state}"
    End Function
    Private Shared Function CarFileStatus(grid As Grid) As String
        Dim missing = grid.Drivers.Where(Function(p) p.CarsMatch.HasValue AndAlso Not p.CarsMatch.Value).Select(Function(p) p.Name).ToArray()
        If missing.Length > 0 Then Return "Check the car pack and Stock game folder for " & String.Join(" and ", missing) & ", then reopen the lobby."
        If grid.Drivers.All(Function(p) p.CarsMatch.HasValue) Then Return "All PCs have matching custom car files."
        Return "Checking the selected custom car files…"
    End Function
    Private Sub AddChat(line As String)
        If log.Items.Count >= 150 Then log.Items.RemoveAt(0)
        log.Items.Add(line)
        log.TopIndex = log.Items.Count - 1
    End Sub
    Private Sub RefreshRoom()
        If IsDisposed Then Return
        If room IsNot Nothing AndAlso Not room.GameActive AndAlso room.LastRunDirectory IsNot Nothing Then
            lastRunDirectory = room.LastRunDirectory
        End If
        saveLogs.Enabled = Not savingLogs AndAlso lastRunDirectory IsNot Nothing AndAlso Not If(room?.GameActive, False)
        If leaving Then
            If room Is Nothing OrElse Not room.GameActive Then
                Dim shell = If(TopLevel, Me, Parent.FindForm())
                shell.BeginInvoke(Sub() shell.Close())
            End If
            Return
        End If
        If networkClosed AndAlso room IsNot Nothing AndAlso Not room.GameActive Then
            ReleaseRoom()
            Return
        End If
        updating = True
        Try
            Dim connected = room IsNot Nothing AndAlso room.Connected
            Dim editable = room IsNot Nothing AndAlso (connected OrElse room.CanConfigure) AndAlso Not room.Starting
            Dim checking = editable AndAlso room.IsHost AndAlso room.CheckingLayout
            Dim layoutReady = connected AndAlso editable AndAlso Not checking AndAlso room.SetupReady AndAlso room.Grid.CanStart
            retrySetup.Visible = connected AndAlso room.CanRetrySetup
            host.Enabled = room Is Nothing
            join.Enabled = host.Enabled AndAlso CanJoinListing()
            internet.Enabled = host.Enabled
            Dim connection = DirectCast(access.Parent, VerticalStack)
            connection.Exclude(access, room IsNot Nothing)
            connection.Exclude(inviteRow, room Is Nothing OrElse Not room.IsHost OrElse Not room.Internet)
            For Each c In raceControls
                c.Visible = room IsNot Nothing
            Next
            If room IsNot Nothing AndAlso room.IsHost AndAlso room.Internet Then
                invitation.Text = room.RoomCode
                listing.Text = room.DirectoryStatus & " · Code skips password"
            End If
            servers.Enabled = host.Enabled
            leaveRoom.Visible = room IsNot Nothing
            leaveRoom.Enabled = room IsNot Nothing AndAlso (Not room.Starting OrElse room.WaitingForNextRace)
            leaveRoom.Text = If(room IsNot Nothing AndAlso room.IsHost, "Close lobby", "Leave lobby")
            If connected AndAlso Not room.IsHost AndAlso Not room.Internet AndAlso Not joinedHostSaved Then
                joinedHostSaved = True
                servers.RememberJoined(address.Text.Trim())
            End If
            playerName.Enabled = host.Enabled : address.Enabled = host.Enabled
            stockFolder.Enabled = host.Enabled
            Dim warmUpOffered = room IsNot Nothing AndAlso room.WarmupOffered
            warmUpGroup.Visible = warmUpOffered
            ' Shown for the first time, it slips in front of a Force start that is still hidden.
            warmUpGroup.Parent.Controls.SetChildIndex(warmUpGroup, 3)
            If room IsNot Nothing Then
                Dim button = room.WarmupButton
                warmUp.Enabled = button.Enabled : warmUp.Text = button.Text
            End If
            warmUpStatus.Text = If(room?.WarmupStatus, "")
            ' A line of its own only while it says something: a full lobby needs the height for its chat.
            actions.Exclude(warmUpStatus, Not warmUpOffered OrElse warmUpStatus.Text = "")
            ready.Enabled = layoutReady : car.Enabled = editable AndAlso Not checking
            returnButton.Visible = room IsNot Nothing AndAlso room.Starting AndAlso Not room.WaitingForNextRace AndAlso (room.IsHost OrElse connected)
            returnButton.Enabled = room IsNot Nothing AndAlso room.CanRequestReturn
            lapLog.Enabled = room Is Nothing OrElse editable
            liveEntry.Enabled = room Is Nothing
            chatOverlay.Enabled = room Is Nothing OrElse Not room.Starting
            vr.Enabled = room Is Nothing OrElse Not room.Starting
            track.Enabled = editable AndAlso room.IsHost
            laps.Enabled = editable AndAlso room.IsHost AndAlso room.Grid.IsCircuit AndAlso Not checking
            message.Enabled = connected : send.Enabled = connected
            playerCollisions.Enabled = editable AndAlso room.IsHost AndAlso Not checking
            stationaryDq.Enabled = editable AndAlso room.IsHost AndAlso Not checking
            ready.Visible = room IsNot Nothing AndAlso Not room.IsHost
            start.Visible = room IsNot Nothing AndAlso room.IsHost
            start.Enabled = layoutReady AndAlso room.IsHost AndAlso room.GuestsReady
            force.Enabled = layoutReady AndAlso room.IsHost AndAlso Not room.GuestsReady
            force.Visible = force.Enabled
            capacity.Text = If(room IsNot Nothing AndAlso (room.IsHost OrElse connected), $"{room.OccupiedSeats} / {room.Grid.Capacity} drivers", "")
            Dim pending = room?.PendingDriver
            applicant.Visible = pending IsNot Nothing
            allowJoin.Visible = pending IsNot Nothing
            Dim canDrive = pending IsNot Nothing AndAlso room.CanInviteToRace
            driveNow.Visible = canDrive
            driveNow.Text = If(canDrive AndAlso room.JoiningSeat.HasValue, "Queue for this race", "Allow racing now")
            allowJoin.Text = If(canDrive, "Next race only", "Allow")
            declineJoin.Visible = pending IsNot Nothing
            applicant.Text = If(pending Is Nothing, "", If(canDrive, $"{pending} wants to drive", $"{pending} wants to join for the next race"))
            guests.Visible = connected AndAlso room.CanConfigure
            removeGuest.Visible = guests.Visible
            If room Is Nothing Then
                If status.Text = "" Then status.Text = "Up to eight drivers on a private LAN. Direct caches files as you race."
            Else
                status.Text = If(room.WaitingForNextRace AndAlso room.QueuedSeat = room.LocalSeat,
                                 "Queued for this race. Keep the launcher open while the games confirm a free car.",
                                 room.Status)
                If connected OrElse room.IsHost Then
                    Dim grid = room.Grid
                    If Not checking Then
                        Dim choice = If(grid.Layout IsNot Nothing, RallycrossCatalog.Circuit(grid.Layout),
                                        DirectStockCatalog.Track(grid.Track))
                        If remoteCircuit IsNot Nothing AndAlso Not remoteCircuit.Equals(choice) Then
                            track.Items.Remove(remoteCircuit) : remoteCircuit = Nothing
                        End If
                        If Not room.IsHost AndAlso Not track.Items.Contains(choice) Then
                            remoteCircuit = choice : track.Items.Add(choice)
                        End If
                        track.SelectedItem = choice
                    End If
                    car.SelectedItem = CarChoice(LocalPlayer())
                    distance.Text = If(grid.IsCircuit, "Laps", "Point-to-point · One run")
                    laps.Visible = grid.IsCircuit
                    laps.Value = grid.Laps
                    playerCollisions.Checked = grid.PlayerCollisions
                    stationaryDq.Checked = grid.StationaryDq
                    roster.Text = String.Join(vbCrLf, grid.Drivers.Select(Function(p) PlayerLine(p)))
                    For Each driver In room.Waiting
                        Dim activity = If(room.JoiningSeat.GetValueOrDefault(-1) = driver.Seat, "Joining race…",
                                          If(room.QueuedSeat = driver.Seat, "Queued for this race", "Waiting for next race"))
                        roster.Text &= vbCrLf & $"{driver.Seat} · {driver.Name}   ·   {activity}"
                    Next
                    If grid.Drivers.Length = 1 Then roster.Text &= vbCrLf & "Waiting for a player…"
                    If room.IsHost AndAlso connected AndAlso Not room.Starting Then
                        Dim prior = guests.SelectedValue
                        guests.DisplayMember = "Name" : guests.ValueMember = "Seat"
                        guests.DataSource = grid.Drivers.Skip(1).Select(Function(p) New With {.Seat = p.Seat, .Name = $"{p.Seat} · {p.Name}"}).ToList()
                        If prior IsNot Nothing Then guests.SelectedValue = prior
                        If guests.SelectedIndex < 0 Then guests.SelectedIndex = 0
                    End If
                    If connected AndAlso grid.HasCustomCars Then roster.Text &= vbCrLf & CarFileStatus(grid)
                    ready.Text = If(LocalPlayer().Ready, "Unready", "Ready")
                    If room.SetupStatus IsNot Nothing Then
                        status.Text = room.SetupStatus
                    ElseIf checking Then
                        status.Text = "Checking this PC’s track files…"
                    ElseIf connected AndAlso editable AndAlso grid.Layout IsNot Nothing AndAlso grid.Agreement = LayoutAgreement.Pending Then
                        status.Text = "Checking that all PCs have the same track files…"
                    ElseIf editable AndAlso grid.Layout IsNot Nothing AndAlso grid.Agreement = LayoutAgreement.Different Then
                        status.Text = RallycrossCatalog.Circuit(grid.Layout).Name & " files differ or are missing. Check the track pack and Stock game folder on all PCs, then select the layout again."
                    ElseIf editable AndAlso Not grid.SupportsRace Then
                        status.Text = If(grid.Track = DirectStockCatalog.PrototypeId, "The prototype supports desktop solo driving only.",
                            "The selected layout has no multiplayer race type.")
                    End If
                End If
            End If
        Finally
            updating = False
        End Try
    End Sub
    Private Async Function SaveRaceLogs() As Task
        Dim run = lastRunDirectory
        If run Is Nothing OrElse savingLogs Then Return
        Dim role = If(IO.Path.GetFileName(run).StartsWith("host-", StringComparison.Ordinal), "host", "client")
        Using picker As New SaveFileDialog With {.Title = "Save logs from your last Direct race", .Filter = "ZIP archive (*.zip)|*.zip",
                                                 .FileName = $"Direct-{role}-race-logs.zip", .DefaultExt = "zip", .AddExtension = True}
            If picker.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim destination = picker.FileName
            savingLogs = True
            saveLogs.Enabled = False
            Try
                Await Task.Run(Sub() DirectRaceLogs.Save(run, destination))
                If Not IsDisposed Then AddChat("Saved race logs to " & destination)
            Catch ex As Exception
                If Not IsDisposed Then MessageBox.Show(Me, ex.Message, "Save race logs", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                savingLogs = False
                If Not IsDisposed Then RefreshRoom()
            End Try
        End Using
    End Function
    Private Async Function ConfirmRoundAsync() As Task(Of Boolean)
        Dim current = room
        If current Is Nothing OrElse Not Program.ConfirmElevatedLaunch(IsElevated(), Environment.UserInteractive, False, AddressOf ConfirmElevation) Then Return False
        If room IsNot current OrElse Not (current.IsHost OrElse current.Connected) Then Return False
        Dim check = current.LaunchCheck
        current.ConfigureLocalVr = Nothing
        If Not vr.Checked Then Return True
        status.Text = "Checking this PC’s VR runtime and headset…"
        Dim configure = Await DirectVrLaunch.ChooseAsync(Me, context, packageRoot)
        If configure Is Nothing OrElse room IsNot current OrElse Not (current.IsHost OrElse current.Connected) OrElse Not check.HasValue OrElse Not Nullable.Equals(check, current.LaunchCheck) Then Return False
        current.ConfigureLocalVr = configure
        Return True
    End Function
    Private Function SelectedListing() As InternetListing
        Return If(rooms.SelectedItems.Count = 1, DirectCast(rooms.SelectedItems(0).Tag, InternetListing), Nothing)
    End Function
    Private Function CanJoinListing() As Boolean
        If Not internet.Checked Then Return servers.CanJoin()
        Dim selected = SelectedListing()
        Return selected IsNot Nothing AndAlso selected.VersionRequirement Is Nothing
    End Function
    Private Async Function FindInternetRooms() As Task
        If room IsNot Nothing OrElse Not internet.Checked OrElse Not refreshOnline.Enabled Then Return
        refreshOnline.Enabled = False
        Dim prior = SelectedListing()?.Id
        rooms.Items.Clear()
        onlineStatus.Text = "Searching…"
        Try
            Dim results = Await InternetRooms.BrowseAsync(packageRoot, closingDirectory.Token)
            If IsDisposed OrElse room IsNot Nothing Then Return
            For Each item In results
                Dim state = If(item.Racing, If(item.Live, "Mid-race", "Racing"), "Lobby") & If(item.Locked, " · Password", " · Open")
                Dim row = DirectServers.LobbyRow(item, item.Name, item.Track, $"{item.Players}/{item.Capacity}", state, item.VersionRequirement)
                rooms.Items.Add(row)
                row.Selected = item.VersionRequirement Is Nothing AndAlso (item.Id = prior OrElse (prior Is Nothing AndAlso results.Length = 1))
            Next
            onlineStatus.Text = If(results.Length = 0, "No open rooms found.", $"{results.Length} found.")
        Catch ex As Exception
            If Not IsDisposed AndAlso room Is Nothing Then
                onlineStatus.Text = "Directory unavailable. Try again later."
                status.Text = onlineStatus.Text
            End If
        Finally
            If Not IsDisposed Then refreshOnline.Enabled = True
        End Try
    End Function
    Private Async Function OpenRoom(asHost As Boolean, Optional viaCode As Boolean = False) As Task
        If room IsNot Nothing Then Return
        If Not asHost AndAlso Not viaCode AndAlso Not CanJoinListing() Then Return
        If viaCode AndAlso String.IsNullOrWhiteSpace(roomCode.Text) Then
            status.Text = "Enter the 12-character Internet room code." : Return
        End If
        If internet.Checked AndAlso asHost Then
            If MessageBox.Show(Me, $"List your name '{playerName.Text.Trim()}', track and driver count on the Internet? Joining players can see your public IP. {If(hostPassword.Text.Length = 0, "Anyone can join this open lobby.", "Players need your password or private room code.")}",
                               "Host Internet lobby", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
        End If
        joinedHostSaved = False
        networkClosed = False
        Try
            RaiseEvent BeforeConnect()
            room = New DirectRoom(asHost, stockRoot, context.UserRoot, playerName.Text.Trim(), packageRoot,
                                  AddressOf ConfirmRoundAsync, context.GameRoot) With {
                                      .LauncherVersion = BuildInfo.Version, .DownloadArena = ArenaDownload.Fetcher(context),
                                      .AllowJoinRequests = asHost, .LiveEntryEnabled = liveEntry.Checked,
                                      .Internet = internet.Checked OrElse viaCode,
                                      .Password = If(viaCode OrElse Not internet.Checked, "", If(asHost, hostPassword.Text, password.Text)),
                                      .SelectedRoom = If(asHost OrElse viaCode OrElse Not internet.Checked, Nothing, SelectedListing())}
            Dim target = If(viaCode, roomCode.Text, If(internet.Checked, "", address.Text.Trim()))
            password.Clear() : hostPassword.Clear() : roomCode.Clear()
            RaiseEvent ActivityChanged()
            log.Items.Clear()
            message.Clear()
            room.RecordLapTelemetry = lapLog.Checked
            room.ChatOverlay = chatOverlay.Checked
            AddHandler room.Changed, AddressOf RefreshRoom
            AddHandler room.Chat, AddressOf AddChat
            AddHandler room.LocalGameClosed, AddressOf ShowLobbyAfterGame
            RefreshRoom()
            Await room.OpenAsync(target)
            networkClosed = True
            If Not room.GameActive Then ReleaseRoom()
        Catch ex As Exception
            status.Text = ex.Message
            ReleaseRoom()
        End Try
    End Function
    Private Sub ShowLobbyAfterGame()
        If leaving OrElse IsDisposed OrElse Disposing Then Return
        Dim shell = If(TopLevel, Me, Parent.FindForm())
        If shell.WindowState = FormWindowState.Minimized Then shell.WindowState = FormWindowState.Normal
        shell.Activate()
    End Sub
    Private Sub ReleaseRoom()
        networkClosed = False
        If room IsNot Nothing Then
            RemoveHandler room.Changed, AddressOf RefreshRoom
            RemoveHandler room.Chat, AddressOf AddChat
            RemoveHandler room.LocalGameClosed, AddressOf ShowLobbyAfterGame
            room.Dispose() : room = Nothing
            invitation.Clear()
            listing.Text = ""
            If Not IsDisposed Then RaiseEvent ActivityChanged()
        End If
        If remoteCircuit IsNot Nothing Then
            track.Items.Remove(remoteCircuit) : remoteCircuit = Nothing
            track.SelectedItem = DirectStockCatalog.Tracks(143)
        End If
        If Not IsDisposed Then
            roster.Text = ""
            RefreshRoom()
        End If
    End Sub
    Private Async Function Command(action As Func(Of Task)) As Task
        If room Is Nothing Then Return
        Try
            Await action()
        Catch ex As Exception
            If Not IsDisposed Then status.Text = ex.Message
        End Try
    End Function
    Private Async Sub SelectionChanged(sender As Object, e As EventArgs)
        If updating OrElse room Is Nothing OrElse (Not room.Connected AndAlso Not room.CanConfigure) OrElse room.Starting Then Return
        If sender Is playerCollisions Then
            Await Command(Function() room.SetPlayerCollisionsAsync(playerCollisions.Checked))
            Return
        End If
        If sender Is stationaryDq Then
            Await Command(Function() room.SetStationaryDqAsync(stationaryDq.Checked))
            Return
        End If
        If sender Is laps Then
            Await Command(Function() room.SetLapsAsync(CInt(laps.Value)))
            Return
        End If
        Dim selectedCar = TryCast(car.SelectedItem, RallycrossChoice)
        If selectedCar Is Nothing Then Return
        If sender Is car Then
            Await Command(Function() room.SelectAsync(selectedCar.Id, room.Grid.Track, selectedCar.CustomCar))
            Return
        End If
        Dim selection = TryCast(track.SelectedItem, RallycrossChoice)
        If selection Is Nothing Then Return
        If room.IsHost AndAlso selection.LayoutId IsNot Nothing Then
            Try
                Await room.SelectLayoutAsync(selectedCar.Id, selection.LayoutId, selectedCar.CustomCar)
            Catch ex As OperationCanceledException
                ' A newer selection or a closed lobby cancelled this file check.
            Catch ex As Exception
                If Not IsDisposed Then status.Text = ex.Message
            End Try
        Else
            Await Command(Function() room.SelectAsync(selectedCar.Id, selection.Id, selectedCar.CustomCar))
        End If
    End Sub
    Private Async Function SendChat() As Task
        Dim value = message.Text.Trim()
        If value.Length = 0 Then Return
        message.Clear()
        Await Command(Function() room.ChatAsync(value))
    End Function
    Friend Sub RequestClose(e As FormClosingEventArgs)
        If room IsNot Nothing AndAlso room.GameActive Then
            e.Cancel = True : leaving = True
            status.Text = "Closing Direct. If the race is running, quit DiRT 2 to return."
        End If
        room?.Dispose()
    End Sub
    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        RequestClose(e)
        MyBase.OnFormClosing(e)
    End Sub
End Class
