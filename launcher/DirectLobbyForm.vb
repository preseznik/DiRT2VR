Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports DiRT2VR.Multiplayer

Public Class DirectLobbyForm
    Inherits LauncherForm
    Private ReadOnly context As InstallContext
    Private ReadOnly packageRoot As String
    Private stockRoot As String
    Private ReadOnly stockFolder As New Button With {.Name = "DirectStockFolder", .Text = "Stock game folder…", .AutoSize = True}
    Private ReadOnly playerName As New TextBox With {.Name = "DirectName", .MaxLength = 32, .Width = 150, .Text = Environment.MachineName}
    Private ReadOnly address As New TextBox With {.Name = "DirectAddress", .Width = 140, .PlaceholderText = "Host LAN IPv4"}
    Private ReadOnly servers As DirectServers
    Private ReadOnly internet As New CheckBox With {.Name = "DirectInternet", .Text = "Internet", .AutoSize = True}
    Private ReadOnly online As FlowLayoutPanel
    Private ReadOnly rooms As New ComboBox With {.Name = "DirectInternetRooms", .AccessibleName = "Internet lobbies", .Width = 410, .DropDownWidth = 570, .DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly refreshOnline As New Button With {.Name = "DirectInternetRefresh", .Text = "Refresh", .AutoSize = True}
    Private ReadOnly roomCode As New TextBox With {.Name = "DirectRoomCode", .AccessibleName = "Room code", .MaxLength = 12, .Width = 140, .PlaceholderText = "Room code", .CharacterCasing = CharacterCasing.Upper}
    Private ReadOnly codeLabel As Label = Caption("Room code")
    Private ReadOnly listing As New Label With {.Name = "DirectListing", .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(3, 8, 4, 3)}
    Private ReadOnly closingDirectory As New Threading.CancellationTokenSource()
    Private joinedHostSaved As Boolean
    Private ReadOnly host As New Button With {.Name = "DirectHost", .Text = "Host lobby", .AutoSize = True}
    Private ReadOnly join As New Button With {.Name = "DirectJoin", .Text = "Join lobby", .AutoSize = True}
    Private ReadOnly leaveRoom As New Button With {.Name = "DirectLeave", .AutoSize = True}
    Private ReadOnly status As New Label With {.Name = "DirectStatus", .AutoSize = True, .MaximumSize = New Size(610, 0)}
    Private ReadOnly retrySetup As New Button With {.Name = "DirectRetrySetup", .Text = "Check again", .AutoSize = True, .Visible = False}
    Private ReadOnly track As New ComboBox With {.Name = "DirectTrack", .DropDownStyle = ComboBoxStyle.DropDownList}
    Private ReadOnly laps As New NumericUpDown With {.Name = "DirectLaps", .Minimum = 1, .Maximum = 20, .Value = 3, .Width = 70}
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
        Text = "Direct multiplayer (Super Experimental)"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(980, 720)
        MinimumSize = New Size(540, 430)
        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(12), .ColumnCount = 1, .RowCount = 9, .AutoScroll = True}
        For i = 0 To 8
            layout.RowStyles.Add(If(i = 7, New RowStyle(SizeType.Percent, 100), New RowStyle(SizeType.AutoSize)))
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
        connect.Controls.AddRange({host, address, join, capacity, leaveRoom})
        layout.Controls.Add(connect, 0, 0)
        servers = New DirectServers(context, address)
        online = Row(rooms, refreshOnline, codeLabel, roomCode, listing)
        online.Visible = False
        layout.Controls.Add(Row(servers, online), 0, 1)
        AddHandler internet.CheckedChanged, Sub()
                                                servers.Visible = Not internet.Checked
                                                address.Visible = Not internet.Checked
                                                online.Visible = internet.Checked
                                                roomCode.Clear()
                                                status.Text = If(internet.Checked, "Refresh to find compatible rooms. Ask the host for the room code. Only play with people you trust.", "")
                                                RefreshRoom()
                                            End Sub
        AddHandler refreshOnline.Click, Async Sub() Await FindInternetRooms()
        AddHandler rooms.SelectionChangeCommitted, Sub() roomCode.Clear()
        AddHandler Disposed, Sub()
                                 If closingDirectory.IsCancellationRequested Then Return
                                 closingDirectory.Cancel()
                                 closingDirectory.Dispose()
                             End Sub
        layout.Controls.Add(status, 0, 2)
        Dim trackRow = Row(Caption("Track"), track, Caption("Laps"), laps)
        NewFeatures.MarkIfNew(trackRow, laps)
        trackRow.Controls.Add(lapLog)
        NewFeatures.MarkIfNew(trackRow, lapLog)
        trackRow.Controls.Add(liveEntry)
        NewFeatures.MarkIfNew(trackRow, liveEntry)
        layout.Controls.Add(trackRow, 0, 3)
        Dim playerRow = Row(Caption("Your car"), car, stockFolder, vr)
        NewFeatures.MarkIfNew(playerRow, vr)
        layout.Controls.Add(playerRow, 0, 4)
        layout.Controls.Add(roster, 0, 5)
        layout.Controls.Add(Row(ready, start, force, retrySetup, returnButton, saveLogs, guests, removeGuest, applicant, driveNow, allowJoin, declineJoin), 0, 6)
        layout.Controls.Add(log, 0, 7)
        Dim chatRow = Row(message, send, chatOverlay)
        NewFeatures.MarkIfNew(chatRow, chatOverlay)
        layout.Controls.Add(chatRow, 0, 8)
        AddHandler chatOverlay.CheckedChanged, Sub()
                                                   If room IsNot Nothing Then room.ChatOverlay = chatOverlay.Checked
                                               End Sub
        Controls.Add(layout)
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
        AddHandler stockFolder.Click, Sub()
            Using picker As New FolderBrowserDialog With {.Description = "Choose this PC's original DiRT 2 game folder", .UseDescriptionForTitle = True, .SelectedPath = stockRoot}
                If picker.ShowDialog(Me) = DialogResult.OK Then
                    stockRoot = picker.SelectedPath
                    status.Text = "Stock game files: " & stockRoot
                End If
            End Using
        End Sub
        AddHandler track.SelectedIndexChanged, AddressOf SelectionChanged
        AddHandler car.SelectedIndexChanged, AddressOf SelectionChanged
        AddHandler laps.ValueChanged, AddressOf SelectionChanged
        AddHandler removeGuest.Click, Sub()
                                          If room Is Nothing OrElse Not room.CanConfigure OrElse guests.SelectedIndex < 0 Then Return
                                          room.RemoveGuest(DirectCast(guests.SelectedValue, Integer))
                                      End Sub
        AddHandler ready.Click, Async Sub() Await Command(Function() room.ReadyAsync(Not LocalPlayer().Ready))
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

    Protected Overrides Sub OnLoad(e As EventArgs)
        Dim available = Screen.FromControl(If(Owner, Me)).WorkingArea.Size
        Size = New Size(Math.Min(Width, available.Width), Math.Min(Height, available.Height))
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
        Dim state = If(Not p.Setup.HasValue, "Checking setup", If(Not p.Setup.Value, "Setup required", If(p.Ready, "Ready", "Choosing")))
        state = If(room.RaceStatus(p.Seat), state)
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
        If room IsNot Nothing AndAlso Not room.WorkerActive AndAlso room.LastRunDirectory IsNot Nothing Then
            lastRunDirectory = room.LastRunDirectory
        End If
        saveLogs.Enabled = Not savingLogs AndAlso lastRunDirectory IsNot Nothing AndAlso Not If(room?.WorkerActive, False)
        If leaving Then
            If room Is Nothing OrElse Not room.WorkerActive Then BeginInvoke(Sub() Close())
            Return
        End If
        If networkClosed AndAlso room IsNot Nothing AndAlso Not room.WorkerActive Then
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
            host.Enabled = room Is Nothing : join.Enabled = host.Enabled
            internet.Enabled = host.Enabled
            rooms.Visible = room Is Nothing
            refreshOnline.Visible = room Is Nothing
            roomCode.Visible = room Is Nothing OrElse room.IsHost
            codeLabel.Visible = room Is Nothing OrElse room.IsHost
            roomCode.ReadOnly = room IsNot Nothing
            If room IsNot Nothing AndAlso room.Internet Then
                If room.IsHost Then roomCode.Text = room.RoomCode
                listing.Text = If(room.IsHost, room.DirectoryStatus & " · Share this code privately", "Internet lobby")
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
            start.Enabled = layoutReady AndAlso room.IsHost AndAlso room.Grid.AllReady
            force.Enabled = layoutReady AndAlso room.IsHost AndAlso room.Grid.CanStart AndAlso Not room.Grid.AllReady
            capacity.Text = If(room IsNot Nothing AndAlso (room.IsHost OrElse connected), $"{room.OccupiedSeats} / {room.Grid.Capacity} drivers", "")
            Dim pending = room?.PendingDriver
            applicant.Visible = pending IsNot Nothing
            allowJoin.Visible = pending IsNot Nothing
            driveNow.Visible = pending IsNot Nothing AndAlso room.CanInviteToRace
            driveNow.Text = If(driveNow.Visible AndAlso room.JoiningSeat.HasValue, "Queue for this race", "Allow racing now")
            allowJoin.Text = If(driveNow.Visible, "Next race only", "Allow")
            declineJoin.Visible = pending IsNot Nothing
            applicant.Text = If(pending Is Nothing, "", If(driveNow.Visible, $"{pending} wants to drive", $"{pending} wants to join for the next race"))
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
                    laps.Value = grid.RequiredLaps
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
        If current IsNot Nothing AndAlso current.Internet AndAlso Not current.IsHost Then
            If MessageBox.Show(Me, "Start DiRT 2 for this Internet race?", "Confirm Internet race", MessageBoxButtons.YesNo,
                               MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return False
            If current IsNot room Then Return False
        End If
        If current Is Nothing OrElse Not CheckLaunchElevation(Environment.UserInteractive, False, Me) Then Return False
        If room IsNot current OrElse Not current.Connected Then Return False
        Dim revision = current.Grid.Revision
        current.ConfigureLocalVr = Nothing
        If Not vr.Checked Then Return True
        status.Text = "Checking this PC’s VR runtime and headset…"
        Dim configure = Await DirectVrLaunch.ChooseAsync(Me, context, packageRoot)
        If configure Is Nothing OrElse room IsNot current OrElse Not current.Connected OrElse Not current.Starting OrElse current.Grid.Revision <> revision Then Return False
        current.ConfigureLocalVr = configure
        Return True
    End Function
    Private Async Function FindInternetRooms() As Task
        If room IsNot Nothing OrElse Not internet.Checked OrElse Not refreshOnline.Enabled Then Return
        refreshOnline.Enabled = False
        Dim prior = TryCast(rooms.SelectedItem, InternetListing)?.Id
        rooms.Items.Clear()
        listing.Text = "Searching…"
        Try
            Dim results = Await InternetRooms.BrowseAsync(packageRoot, closingDirectory.Token)
            If IsDisposed OrElse room IsNot Nothing Then Return
            rooms.Items.AddRange(results.Cast(Of Object)().ToArray())
            rooms.SelectedIndex = Array.FindIndex(results, Function(r) r.Id = prior)
            If rooms.SelectedIndex < 0 Then roomCode.Clear()
            listing.Text = If(results.Length = 0, "No compatible rooms.", $"{results.Length} found.")
        Catch ex As Exception
            If Not IsDisposed AndAlso room Is Nothing Then listing.Text = "Directory unavailable. Try again later."
        Finally
            If Not IsDisposed Then refreshOnline.Enabled = True
        End Try
    End Function
    Private Async Function OpenRoom(asHost As Boolean) As Task
        If room IsNot Nothing Then Return
        If internet.Checked AndAlso asHost Then
            If MessageBox.Show(Me, $"List your name '{playerName.Text.Trim()}', track and driver count on the Internet? Joining players can see your public IP. Forward TCP 39823 to this PC and share the room code only with trusted players.",
                               "Host Internet lobby", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
        End If
        joinedHostSaved = False
        networkClosed = False
        Try
            room = New DirectRoom(asHost, stockRoot, context.UserRoot, playerName.Text.Trim(), packageRoot,
                                  AddressOf ConfirmRoundAsync, context.GameRoot) With {
                                      .AllowJoinRequests = asHost, .LiveEntryEnabled = liveEntry.Checked,
                                      .Internet = internet.Checked, .SelectedRoom = TryCast(rooms.SelectedItem, InternetListing)}
            log.Items.Clear()
            message.Clear()
            room.RecordLapTelemetry = lapLog.Checked
            room.ChatOverlay = chatOverlay.Checked
            AddHandler room.Changed, AddressOf RefreshRoom
            AddHandler room.Chat, AddressOf AddChat
            AddHandler room.LocalGameClosed, AddressOf ShowLobbyAfterGame
            RefreshRoom()
            Await room.OpenAsync(If(internet.Checked, roomCode.Text.Trim(), address.Text.Trim()))
            networkClosed = True
            If Not room.WorkerActive Then ReleaseRoom()
        Catch ex As Exception
            status.Text = ex.Message
            ReleaseRoom()
        End Try
    End Function
    Private Sub ShowLobbyAfterGame()
        If leaving OrElse IsDisposed OrElse Disposing Then Return
        If WindowState = FormWindowState.Minimized Then WindowState = FormWindowState.Normal
        Activate()
    End Sub
    Private Sub ReleaseRoom()
        networkClosed = False
        If room IsNot Nothing Then
            RemoveHandler room.Changed, AddressOf RefreshRoom
            RemoveHandler room.Chat, AddressOf AddChat
            RemoveHandler room.LocalGameClosed, AddressOf ShowLobbyAfterGame
            room.Dispose() : room = Nothing
            roomCode.Clear()
            listing.Text = ""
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
    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If room IsNot Nothing AndAlso room.WorkerActive Then
            e.Cancel = True : leaving = True
            status.Text = "Closing Direct. If the race is running, quit DiRT 2 to return."
        End If
        room?.Dispose()
        MyBase.OnFormClosing(e)
    End Sub
End Class
