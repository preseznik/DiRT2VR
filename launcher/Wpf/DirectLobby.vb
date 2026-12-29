Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag
Imports Control = System.Windows.FrameworkElement
Imports Microsoft.Win32
Imports System.Net
Imports System.Net.Sockets
Imports DiRT2VR.Multiplayer

Namespace Wpf
    Friend Class DirectLobby
        Inherits System.Windows.Controls.Grid
        Private isClosed As Boolean
        Private ReadOnly context As InstallContext
        Private ReadOnly packageRoot As String
        Private stockRoot As String
        Private ReadOnly playerName As New TextBox With {.Name = "DirectName", .MaxLength = 32, .Width = 150, .Text = Environment.MachineName}
        Private ReadOnly address As New TextBox With {.Name = "LanAddress", .MaxLength = 15}
        Private ReadOnly servers As DirectServers
        Private ReadOnly internet As New CheckBox With {.Name = "DirectInternet", .Text = "Internet"}
        Private ReadOnly rooms As New List(Of InternetListing)
        Private welcome As Control
        Private board As Modern.Shell.Lobby
        Private ReadOnly copy As New Button With {.Name = "DirectCopyCode", .Text = "Copy code"}
        Friend Event BeforeConnect As Action
        Friend Event ActivityChanged As Action
        Friend ReadOnly Property ActiveRoom As Boolean
            Get
                Return room IsNot Nothing
            End Get
        End Property
        Private ReadOnly closingDirectory As New System.Threading.CancellationTokenSource()
        Private joinedHostSaved As Boolean
        Private ReadOnly leaveRoom As New Button With {.Name = "DirectLeave"}
        Private ReadOnly status As New Label With {.Name = "DirectStatus"}
        Private ReadOnly retrySetup As New Button With {.Name = "DirectRetrySetup", .Text = "Check again", .Visibility = Visibility.Collapsed}
        Private ReadOnly track As New ComboBox With {.Name = "DirectTrack", .DisplayMemberPath = NameOf(RallycrossChoice.TrackLabel)}
        Private ReadOnly laps As New ComboBox With {.Name = "DirectLaps", .ItemsSource = Enumerable.Range(1, 20)}
        Private ReadOnly playerCollisions As New CheckBox With {.Name = "DirectPlayerCollisions", .Text = "Player collisions"}
        Private ReadOnly stationaryDq As New CheckBox With {.Name = "DirectStationaryDq", .Text = "Disqualify stationary drivers"}
        Private remoteCircuit As RallycrossChoice
        Private ReadOnly car As New ComboBox With {.Name = "DirectCar"}
        Private ReadOnly roster As New Label With {.Name = "DirectPlayers"}
        Private ReadOnly guests As New ComboBox With {.Name = "DirectGuests", .MaxWidth = 290, .SelectedValuePath = "Seat"}

        Private Class GuestChoice
            Public Property Seat As Integer
            Public Property Name As String
            Public Overrides Function ToString() As String
                Return $"{Seat} · {Name}"
            End Function
        End Class
        Private ReadOnly removeGuest As New Button With {.Name = "DirectRemoveGuest", .Text = "Remove driver"}
        Private ReadOnly applicant As New Label With {.Name = "DirectApplicant"}
        Private ReadOnly allowJoin As New Button With {.Name = "DirectAllowJoin", .Text = "Allow"}
        Private ReadOnly driveNow As New Button With {.Name = "DirectDriveNow", .Text = "Allow racing now"}
        Private ReadOnly liveEntry As New CheckBox With {.Name = "DirectLiveEntry", .Text = "Mid-race driving (2-lap stock Rallycross)"}
        Private ReadOnly declineJoin As New Button With {.Name = "DirectDeclineJoin", .Text = "Decline"}
        Private ReadOnly ready As New Button With {.Name = "DirectReady", .Text = "Ready"}
        Private ReadOnly warmUp As New Button With {.Name = "DirectWarmUp", .Text = "Warm up"}
        Private ReadOnly start As New Button With {.Name = "DirectStart", .Text = "Start race"}
        Private ReadOnly force As New Button With {.Name = "DirectForce", .Text = "Force start"}
        Private ReadOnly returnButton As New Button With {.Name = "DirectReturn", .Text = "Return to lobby"}
        Private ReadOnly saveLogs As New Button With {.Name = "DirectSaveLogs", .Text = "Save race logs…"}
        Private ReadOnly chatOverlay As New CheckBox With {.Name = "DirectChatOverlay", .Text = "In-game chat (Enter)"}
        Private ReadOnly lapLog As New CheckBox With {.Name = "DirectRecordLaps", .Text = "Record lap telemetry"}
        Private ReadOnly vr As New CheckBox With {.Name = "DirectVr", .Text = "Launch in VR on this PC"}
        Private ReadOnly send As New Button With {.Text = "Send"}
        Private room As DirectRoom
        Private updating As Boolean
        Private leaving As Boolean
        Private networkClosed As Boolean
        Private lastRunDirectory As String
        Private savingLogs As Boolean

        Public Sub New(value As InstallContext, shell As Modern.Shell, Optional payloadRoot As String = Nothing)
            context = value
            packageRoot = If(payloadRoot, AppContext.BaseDirectory)
            stockRoot = context.GameRoot
            Name = "DirectLobby"
            track.Items.AddRange(DirectStockCatalog.Tracks.Values.Cast(Of Object)().ToArray())
            If PrototypeTrack.Installed(RaceCatalog.Current.Track(PrototypeTrack.Id), context) Then track.Items.Add(DirectStockCatalog.Prototype)
            track.Items.AddRange(RallycrossCatalog.InstalledCircuits(context.GameRoot).Cast(Of Object)().ToArray())
            car.Items.AddRange(DirectStockCatalog.Cars.Values.Cast(Of Object)().ToArray())
            car.Items.AddRange(DirectCustomCar.Installed(context.GameRoot).Cast(Of Object)().ToArray())
            track.SelectedItem = DirectStockCatalog.Tracks(143) : car.SelectedItem = DirectStockCatalog.Cars(88)
            servers = New DirectServers(context, address, packageRoot)
            AddHandler copy.Click, Sub()
                                       Try
                                           If Not String.IsNullOrEmpty(room?.RoomCode) Then Clipboard.SetText(room.RoomCode)
                                       Catch ex As Runtime.InteropServices.ExternalException
                                           status.Text = "Select and copy the code manually."
                                       End Try
                                   End Sub
            AddHandler chatOverlay.Toggled, Sub()
                                                If room IsNot Nothing Then room.ChatOverlay = chatOverlay.IsOn
                                            End Sub
            AddHandler allowJoin.Click, Sub() room?.AnswerJoin(True)
            AddHandler driveNow.Click, Sub() room?.InviteToRace()
            AddHandler declineJoin.Click, Sub() room?.AnswerJoin(False)
            AddHandler leaveRoom.Click, Sub()
                                            If room Is Nothing OrElse (room.Starting AndAlso Not room.WaitingForNextRace) Then Return
                                            status.Text = If(room.IsHost, "Lobby closed.", "Left the lobby.")
                                            leaveRoom.IsEnabled = False
                                            room.Dispose()
                                        End Sub
            AddHandler track.SelectionChanged, AddressOf SelectionChanged
            AddHandler car.SelectionChanged, AddressOf SelectionChanged
            AddHandler laps.SelectionChanged, AddressOf SelectionChanged
            AddHandler playerCollisions.Toggled, AddressOf SelectionChanged
            AddHandler stationaryDq.Toggled, AddressOf SelectionChanged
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
            AddHandler lapLog.Toggled, Sub()
                                           If room IsNot Nothing Then room.RecordLapTelemetry = lapLog.IsOn
                                       End Sub
            welcome = shell.Browser(playerName, address, internet, rooms, servers.found, servers.favorites,
                servers.feedback, status, vr, liveEntry, AddressOf FindInternetRooms, AddressOf servers.SearchAsync,
                AddressOf servers.ChangeFavorite, AddressOf ChooseStockFolder,
                Async Sub(asHost, viaCode, code, secret, selected)
                    If room IsNot Nothing Then Return
                    Await OpenRoom(asHost, viaCode, code, secret, selected)
                End Sub, Async Sub() Await SaveRaceLogs(), saveLogs)
            board = New Modern.Shell.Lobby(shell,
                {leaveRoom, copy, ready, warmUp, start, force, retrySetup, returnButton, saveLogs, removeGuest, driveNow, allowJoin, declineJoin},
                track, car, guests, laps, {playerCollisions, stationaryDq}, {lapLog, vr, chatOverlay},
                Async Sub(text) Await Command(Function() room.ChatAsync(text.Trim())))
            SetShown(board.View, False)
            Children.AddRange({welcome, board.View})
            RefreshRoom()
        End Sub

        Friend Sub Shutdown()
            If isClosed Then Return
            isClosed = True
            closingDirectory.Cancel()
            closingDirectory.Dispose()
            servers.Shutdown()
            room?.Dispose()
        End Sub
        Private Sub ChooseStockFolder()
            Dim picker As New OpenFolderDialog With {.Title = "Choose this PC's original DiRT 2 game folder", .InitialDirectory = stockRoot}
            If picker.ShowDialog(OwnerOf(Me)) = True Then
                stockRoot = picker.FolderName
                status.Text = "Stock game files: " & stockRoot
            End If
        End Sub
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
        Private Shared Function CarFileStatus(grid As DiRT2VR.Multiplayer.Grid) As String
            Dim missing = grid.Drivers.Where(Function(p) p.CarsMatch.HasValue AndAlso Not p.CarsMatch.Value).Select(Function(p) p.Name).ToArray()
            If missing.Length > 0 Then Return "Check the car pack and Stock game folder for " & String.Join(" and ", missing) & ", then reopen the lobby."
            If grid.Drivers.All(Function(p) p.CarsMatch.HasValue) Then Return "All PCs have matching custom car files."
            Return "Checking the selected custom car files…"
        End Function
        Private Sub AddChat(line As String)
            board?.Chat(line)
        End Sub
        Private Sub RefreshRoom()
            If IsClosed Then Return
            If room IsNot Nothing AndAlso Not room.GameActive AndAlso room.LastRunDirectory IsNot Nothing Then
                lastRunDirectory = room.LastRunDirectory
            End If
            saveLogs.IsEnabled = Not savingLogs AndAlso lastRunDirectory IsNot Nothing AndAlso Not If(room?.GameActive, False)
            If leaving Then
                If room Is Nothing OrElse Not room.GameActive Then
                    Dim shell = OwnerOf(Me)
                    Dispatcher.BeginInvoke(New Action(Sub() shell.Close()))
                End If
                Return
            End If
            If networkClosed AndAlso room IsNot Nothing AndAlso Not room.GameActive Then
                ReleaseRoom()
                Return
            End If
            updating = True
            Try
                If welcome IsNot Nothing Then
                    SetShown(board.View, room IsNot Nothing)
                    SetShown(welcome, room Is Nothing)
                End If
                Dim connected = room IsNot Nothing AndAlso room.Connected
                Dim editable = room IsNot Nothing AndAlso (connected OrElse room.CanConfigure) AndAlso Not room.Starting
                Dim checking = editable AndAlso room.IsHost AndAlso room.CheckingLayout
                Dim layoutReady = connected AndAlso editable AndAlso Not checking AndAlso room.SetupReady AndAlso room.Grid.CanStart
                SetShown(retrySetup, connected AndAlso room.CanRetrySetup)
                SetShown(leaveRoom, room IsNot Nothing)
                leaveRoom.IsEnabled = room IsNot Nothing AndAlso (Not room.Starting OrElse room.WaitingForNextRace)
                leaveRoom.Text = If(room IsNot Nothing AndAlso room.IsHost, "Close lobby", "Leave lobby")
                If connected AndAlso Not room.IsHost AndAlso Not room.Internet AndAlso Not joinedHostSaved Then
                    joinedHostSaved = True
                    servers.RememberJoined(address.Text.Trim())
                End If
                If room IsNot Nothing Then
                    Dim button = room.WarmupButton
                    warmUp.IsEnabled = button.Enabled : warmUp.Text = button.Text
                End If
                ready.IsEnabled = layoutReady : car.IsEnabled = editable AndAlso Not checking
                SetShown(returnButton, room IsNot Nothing AndAlso room.Starting AndAlso Not room.WaitingForNextRace AndAlso (room.IsHost OrElse connected))
                returnButton.IsEnabled = room IsNot Nothing AndAlso room.CanRequestReturn
                lapLog.IsEnabled = room Is Nothing OrElse editable
                liveEntry.IsEnabled = room Is Nothing
                chatOverlay.IsEnabled = room Is Nothing OrElse Not room.Starting
                vr.IsEnabled = room Is Nothing OrElse Not room.Starting
                track.IsEnabled = editable AndAlso room.IsHost
                laps.IsEnabled = editable AndAlso room.IsHost AndAlso room.Grid.IsCircuit AndAlso Not checking
                playerCollisions.IsEnabled = editable AndAlso room.IsHost AndAlso Not checking
                stationaryDq.IsEnabled = editable AndAlso room.IsHost AndAlso Not checking
                start.IsEnabled = layoutReady AndAlso room.IsHost AndAlso room.GuestsReady
                force.IsEnabled = layoutReady AndAlso room.IsHost AndAlso Not room.GuestsReady
                Dim pending = room?.PendingDriver
                SetShown(applicant, pending IsNot Nothing)
                SetShown(allowJoin, pending IsNot Nothing)
                Dim canDrive = pending IsNot Nothing AndAlso room.CanInviteToRace
                SetShown(driveNow, canDrive)
                driveNow.Text = If(canDrive AndAlso room.JoiningSeat.HasValue, "Queue for this race", "Allow racing now")
                allowJoin.Text = If(canDrive, "Next race only", "Allow")
                SetShown(declineJoin, pending IsNot Nothing)
                applicant.Text = If(pending Is Nothing, "", If(canDrive, $"{pending} wants to drive", $"{pending} wants to join for the next race"))
                SetShown(guests, connected AndAlso room.CanConfigure)
                SetShown(removeGuest, guests.Visibility = Visibility.Visible)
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
                        laps.SelectedItem = grid.Laps
                        playerCollisions.IsOn = grid.PlayerCollisions
                        stationaryDq.IsOn = grid.StationaryDq
                        roster.Text = String.Join(vbCrLf, grid.Drivers.Select(Function(p) PlayerLine(p)))
                        For Each driver In room.Waiting
                            Dim activity = If(room.JoiningSeat.GetValueOrDefault(-1) = driver.Seat, "Joining race…",
                                              If(room.QueuedSeat = driver.Seat, "Queued for this race", "Waiting for next race"))
                            roster.Text &= vbCrLf & $"{driver.Seat} · {driver.Name}   ·   {activity}"
                        Next
                        If grid.Drivers.Length = 1 Then roster.Text &= vbCrLf & "Waiting for a player…"
                        If room.IsHost AndAlso connected AndAlso Not room.Starting Then
                            Dim prior = guests.SelectedValue
                            guests.ItemsSource = grid.Drivers.Skip(1).Select(Function(p) New GuestChoice With {.Seat = p.Seat, .Name = p.Name}).ToList()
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
                If room IsNot Nothing Then board?.Refresh(room, status.Text, roster.Text, applicant.Text)
            Finally
                updating = False
            End Try
        End Sub
        Private Async Function SaveRaceLogs() As Task
            Dim run = lastRunDirectory
            If run Is Nothing OrElse savingLogs Then Return
            Dim role = If(IO.Path.GetFileName(run).StartsWith("host-", StringComparison.Ordinal), "host", "client")
            Dim picker As New SaveFileDialog With {.Title = "Save logs from your last Direct race", .Filter = "ZIP archive (*.zip)|*.zip",
                                                     .FileName = $"Direct-{role}-race-logs.zip", .DefaultExt = "zip", .AddExtension = True}
            If picker.ShowDialog(OwnerOf(Me)) <> True Then Return
            Dim destination = picker.FileName
            savingLogs = True
            saveLogs.IsEnabled = False
            Try
                Await Task.Run(Sub() DirectRaceLogs.Save(run, destination))
                If Not IsClosed Then AddChat("Saved race logs to " & destination)
            Catch ex As Exception
                If Not IsClosed Then Confirm(Me, ex.Message, "Save race logs", MessageBoxButton.OK, MessageBoxImage.Error)
            Finally
                savingLogs = False
                If Not IsClosed Then RefreshRoom()
            End Try
        End Function
        Private Async Function ConfirmRoundAsync() As Task(Of Boolean)
            Dim current = room
            If current Is Nothing OrElse Not CheckLaunchElevation(Environment.UserInteractive, False, OwnerOf(Me)) Then Return False
            If room IsNot current OrElse Not (current.IsHost OrElse current.Connected) Then Return False
            Dim check = current.LaunchCheck
            current.ConfigureLocalVr = Nothing
            If Not vr.IsOn Then Return True
            status.Text = "Checking this PC’s VR runtime and headset…"
            Dim owner = OwnerOf(Me)
            Dim configure = Await DirectVrLaunch.ChooseAsync(context, packageRoot, True, Function() isClosed,
                Function(request) Dispatcher.Invoke(Function() If(isClosed, Nothing, LayerWindow.Confirm(request, owner))))
            If configure Is Nothing OrElse room IsNot current OrElse Not (current.IsHost OrElse current.Connected) OrElse Not check.HasValue OrElse Not Nullable.Equals(check, current.LaunchCheck) Then Return False
            current.ConfigureLocalVr = configure
            Return True
        End Function
        Private Async Function FindInternetRooms() As Task
            If room IsNot Nothing OrElse Not internet.IsOn Then Return
            rooms.Clear()
            status.Text = "Searching…"
            Try
                Dim results = Await InternetRooms.BrowseAsync(packageRoot, closingDirectory.Token)
                If IsClosed OrElse room IsNot Nothing Then Return
                rooms.AddRange(results)
                status.Text = If(results.Length = 0, "No open rooms found.", $"{results.Length} found.")
            Catch ex As Exception
                If Not IsClosed AndAlso room Is Nothing Then
                    status.Text = "Directory unavailable. Try again later."
                End If
            End Try
        End Function
        Private Async Function OpenRoom(asHost As Boolean, viaCode As Boolean, code As String, secret As String, selected As InternetListing) As Task
            If room IsNot Nothing Then Return
            If viaCode AndAlso String.IsNullOrWhiteSpace(code) Then
                status.Text = "Enter the 12-character Internet room code." : Return
            End If
            If Not asHost AndAlso Not viaCode AndAlso If(internet.IsOn,
                selected Is Nothing OrElse selected.VersionRequirement IsNot Nothing,
                Not DiscoveredLobby.CanJoin(servers.found, address.Text)) Then Return
            If internet.IsOn AndAlso asHost Then
                If Confirm(Me, $"List your name '{playerName.Text.Trim()}', track and driver count on the Internet? Joining players can see your public IP. {If(secret.Length = 0, "Anyone can join this open lobby.", "Players need your password or private room code.")}",
                                   "Host Internet lobby", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) <> MessageBoxResult.Yes Then Return
            End If
            joinedHostSaved = False
            networkClosed = False
            Try
                RaiseEvent BeforeConnect()
                room = New DirectRoom(asHost, stockRoot, context.UserRoot, playerName.Text.Trim(), packageRoot,
                                      AddressOf ConfirmRoundAsync, context.GameRoot) With {
                                          .LauncherVersion = BuildInfo.Version, .DownloadArena = ArenaDownload.Fetcher(context),
                                          .AllowJoinRequests = asHost, .LiveEntryEnabled = liveEntry.IsOn,
                                          .Internet = internet.IsOn OrElse viaCode,
                                          .Password = If(viaCode OrElse Not internet.IsOn, "", secret),
                                          .SelectedRoom = selected}
                Dim target = If(viaCode, code, If(internet.IsOn, "", address.Text.Trim()))
                RaiseEvent ActivityChanged()
                board?.Clear()
                room.RecordLapTelemetry = lapLog.IsOn
                room.ChatOverlay = chatOverlay.IsOn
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
            If leaving OrElse IsClosed Then Return
            Dim shell = OwnerOf(Me)
            If shell.WindowState = WindowState.Minimized Then shell.WindowState = WindowState.Normal
            shell.Activate()
        End Sub
        Private Sub ReleaseRoom()
            networkClosed = False
            If room IsNot Nothing Then
                RemoveHandler room.Changed, AddressOf RefreshRoom
                RemoveHandler room.Chat, AddressOf AddChat
                RemoveHandler room.LocalGameClosed, AddressOf ShowLobbyAfterGame
                room.Dispose() : room = Nothing
                board?.Clear()
                If Not IsClosed Then RaiseEvent ActivityChanged()
            End If
            If remoteCircuit IsNot Nothing Then
                track.Items.Remove(remoteCircuit) : remoteCircuit = Nothing
                track.SelectedItem = DirectStockCatalog.Tracks(143)
            End If
            If Not IsClosed Then
                roster.Text = ""
                RefreshRoom()
            End If
        End Sub
        Private Async Function Command(action As Func(Of Task)) As Task
            If room Is Nothing Then Return
            Try
                Await action()
            Catch ex As Exception
                If Not IsClosed Then status.Text = ex.Message
            End Try
        End Function
        Private Async Sub SelectionChanged(sender As Object, e As EventArgs)
            If updating OrElse room Is Nothing OrElse (Not room.Connected AndAlso Not room.CanConfigure) OrElse room.Starting Then Return
            If sender Is playerCollisions Then
                Await Command(Function() room.SetPlayerCollisionsAsync(playerCollisions.IsOn))
                Return
            End If
            If sender Is stationaryDq Then
                Await Command(Function() room.SetStationaryDqAsync(stationaryDq.IsOn))
                Return
            End If
            If sender Is laps Then
                If laps.SelectedIndex >= 0 Then Await Command(Function() room.SetLapsAsync(CInt(laps.SelectedItem)))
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
                    If Not IsClosed Then status.Text = ex.Message
                End Try
            Else
                Await Command(Function() room.SelectAsync(selectedCar.Id, selection.Id, selectedCar.CustomCar))
            End If
        End Sub
        Friend Sub RequestClose(e As ComponentModel.CancelEventArgs)
            If room IsNot Nothing AndAlso room.GameActive Then
                e.Cancel = True : leaving = True
                status.Text = "Closing Direct. If the race is running, quit DiRT 2 to return."
            End If
            room?.Dispose()
        End Sub
    End Class

    Friend Class DirectServers
        Private ReadOnly packageRoot As String
        Private ReadOnly entry As TextBox
        Private ReadOnly directoryName As String
        Friend ReadOnly favorites As New ComboBox With {.Name = "DirectFavorites", .Width = 145}
        Friend ReadOnly found As New List(Of DiscoveredLobby)
        Private searching As Boolean
        Friend ReadOnly feedback As New Label With {.Name = "DirectDiscoveryStatus"}
        Private ReadOnly closing As New CancellationTokenSource()

        Public Sub New(context As InstallContext, address As TextBox, package As String)
            packageRoot = package
            entry = address
            directoryName = Path.Combine(context.UserRoot, "direct-servers")
            Try
                ReloadFavorites()
                Dim last = Path.Combine(directoryName, "last-host.txt")
                If File.Exists(last) Then entry.Text = LocalAddress(File.ReadAllText(last))
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                feedback.Text = "Could not read saved hosts."
            End Try
        End Sub
        Private Shared Function LocalAddress(value As String) As String
            Dim ip As IPAddress = Nothing
            If Not IPAddress.TryParse(value, ip) OrElse Not LobbyConnection.IsPrivate(ip) Then Return ""
            Return ip.ToString()
        End Function

        Private Sub ReloadFavorites()
            favorites.Items.Clear()
            If Not Directory.Exists(directoryName) Then Return
            For Each filename In Directory.EnumerateFiles(directoryName, "*.favorite").OrderBy(Function(f) f)
                Dim ip = LocalAddress(Path.GetFileNameWithoutExtension(filename))
                If ip <> "" Then favorites.Items.Add(ip)
            Next
        End Sub

        Friend Sub ChangeFavorite(adding As Boolean)
            Dim ip = LocalAddress(If(adding, entry.Text.Trim(), TryCast(favorites.SelectedItem, String)))
            If ip = "" Then
                feedback.Text = If(adding, "Enter a private host IPv4 address first.", "Select a favorite to remove.")
                Return
            End If
            Try
                Dim filename = Path.Combine(directoryName, ip & ".favorite")
                If adding Then
                    Directory.CreateDirectory(directoryName)
                    Files.AtomicWrite(filename, Array.Empty(Of Byte)())
                Else
                    File.Delete(filename)
                End If
                ReloadFavorites()
                If adding Then favorites.SelectedItem = ip
                feedback.Text = If(adding, "Favorite saved.", "Favorite removed.")
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                feedback.Text = "Could not update favorites."
            End Try
        End Sub

        Public Sub RememberJoined(host As String)
            Dim ip = LocalAddress(host)
            If ip = "" Then Return
            Try
                Directory.CreateDirectory(directoryName)
                Files.AtomicWrite(Path.Combine(directoryName, "last-host.txt"), System.Text.Encoding.ASCII.GetBytes(ip))
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                feedback.Text = "Could not save the last joined host."
            End Try
        End Sub

        Public Async Function SearchAsync() As Task
            If searching OrElse closing.IsCancellationRequested Then Return
            searching = True
            feedback.Text = "Searching…"
            Try
                Dim hosts = Await DirectDiscovery.FindAsync(LanBrowser.Targets().Select(Function(target) target.Address), closing.Token, packageRoot)
                If closing.IsCancellationRequested Then Return
                found.Clear()
                found.AddRange(hosts)
                feedback.Text = If(hosts.Length = 0, "No open lobbies found.", $"{hosts.Length} found.")
            Catch ex As OperationCanceledException When closing.IsCancellationRequested
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is SocketException OrElse TypeOf ex Is Net.NetworkInformation.NetworkInformationException
                If Not closing.IsCancellationRequested Then feedback.Text = "LAN search unavailable. Enter the host IP to join."
            Finally
                If Not closing.IsCancellationRequested Then searching = False
            End Try
        End Function

        Friend Sub Shutdown()
            closing.Cancel()
            closing.Dispose()
        End Sub
    End Class
End Namespace
