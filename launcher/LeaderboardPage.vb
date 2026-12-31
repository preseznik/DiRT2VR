Imports System.Text.Json
Imports System.Threading.Tasks
Imports DiRT2VR.CustomTracks
Imports DiRT2VR.Multiplayer

' Words shared by the Modern and Classic Leaderboards pages. A class, so that its short names stay its own.
Public NotInheritable Class LeaderboardText
    Public Const Toggle As String = "Online leaderboards"
    Public Const Off As String = "Off: this PC contacts no leaderboard service and nothing is sent. On: shows other players' times. Your own times are still only sent after you join and choose to share them."
    ' One line for Best times, where the table needs the room.
    Public Shared Function State(online As Boolean) As String
        Return If(online, "On: shows other players' times. Your own are only sent if you join and choose that under Leaderboards.", "Off: this PC contacts no leaderboard service and nothing is sent.")
    End Function
    Public Const Consent As String = "Joining makes your nickname public. A time you share shows the track, car, grade, desktop or VR and the day. " &
        "Also sent, not shown: the exact time of the lap and check data (launcher version, and fingerprints of the game, mod and track files). " &
        "Your save file, Windows name, email address and PC details are never sent. You can delete single times, or everything, at any time."
    Public Const ShareNew As String = "Share new best times by themselves"
    Public Const ShareNewDetail As String = "Sends each new personal best from Direct practice, from now on. Nothing is sent while you drive."
    Public Const ShareExternal As String = "Include External tracks and cars"
    Public Const ShareExternalDetail As String = "Their names then appear in the online list. Leave this off if you test packs that are not public yet."
    Public Const Sync As String = "Choose which saved times to send. The list is made on this PC; nothing is sent until you press Send."
    Public Const Career As String = "Include best laps from the career selected under Profile"
    Public Const CareerDetail As String = "The game keeps one best lap per stock track and car class, without a date. Only those times are read and sent, never the save file."
    Public Shared Function Problem(reason As String) As String
        Select Case reason
            Case "offline" : Return "No answer from the leaderboards. Check your internet connection."
            Case "unavailable" : Return "The leaderboards are not available at the moment. Try again later."
            Case "paused" : Return "The leaderboards are closed for maintenance. Try again later."
            Case "busy" : Return "Too many requests. Wait a minute, then try again."
            Case "full-today" : Return "The leaderboards have reached today's limit. Try again tomorrow."
            Case "name" : Return "Use 2 to 24 letters and numbers for your nickname. Spaces, dots, hyphens and apostrophes are fine between them."
            Case "name-taken" : Return "Another driver already uses this nickname."
            Case "renamed-today" : Return "You can change your nickname once a day."
            Case "code" : Return "This code is not valid. A code works once, for a day."
            Case "too-many-pcs" : Return "This driver is already linked to 8 PCs."
            Case "already-joined" : Return "This PC has already joined. Leave first to use another driver."
            Case "last-key" : Return "This is your only linked PC. Leave and delete everything instead, or link another PC first."
            Case "not-joined" : Return "This PC is no longer joined. Join again to share times."
            Case "blocked" : Return "This driver can't share times. Leaving still deletes everything."
            Case "unknown-time" : Return "This time was already deleted."
            Case "key" : Return "Windows could not use this PC's leaderboard key."
            Case Else : Return "The leaderboards gave an unexpected answer. A newer launcher may be needed."
        End Select
    End Function
    ' Why the service did not take a single time.
    Public Shared Function Refusal(reason As String) As String
        Select Case reason
            Case "unknown-track" : Return "track not in the online list"
            Case "unknown-car" : Return "car not in the online list"
            Case "clock" : Return "the lap's date lies in the future: check this PC's clock"
            Case "removed" : Return "removed by the moderator before"
            Case "too-many" : Return "this driver has too many times online"
            Case Else : Return "not a valid time"
        End Select
    End Function
    Public Shared Function View(value As String) As String
        Return If(value = "vr", "VR", If(value = "desktop", "Desktop", "—"))
    End Function
    Public Shared Function Grade(value As String) As String
        Return If(CarGrades.Values.Contains(value), CarGrades.GradeLabel(value), "—")
    End Function
    Public Shared Function Day(seconds As Long) As String
        Return If(seconds <= 0, "—", DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime.ToString("yyyy-MM-dd"))
    End Function
    Public Shared Function Car(id As String) As String
        If Not id.StartsWith("external-car-", StringComparison.Ordinal) Then Return PracticeTimes.CarName(id)
        Dim pack = TrackPacks.External.FirstOrDefault(Function(p) p.Kind = "car" AndAlso p.Ready AndAlso p.Id = id)
        Return If(pack?.Name, id.Substring("external-car-".Length)) & " — External"
    End Function
    Public Shared Function Track(id As String, Optional version As String = "") As String
        Dim name = PracticeTimes.TrackName(id)
        If name = id AndAlso id.StartsWith("external-track-", StringComparison.Ordinal) Then name = id.Substring("external-track-".Length).Replace("/", " / ") & " — External"
        Return name & If(version = "", "", " · " & version)
    End Function
End Class

Public Class LeaderboardChoice
    Public ReadOnly Id As String
    Public ReadOnly Version As String
    Private ReadOnly label As String
    Public Sub New(id As String, label As String, Optional version As String = "")
        Me.Id = id : Me.label = label : Me.Version = version
    End Sub
    Public Overrides Function ToString() As String
        Return label
    End Function
End Class
Public Class LeaderboardLine
    Public Property Cells As String()
    ' The player's own line stands out.
    Public Property Mine As Boolean
    ' 1 to 3: gold, silver or bronze. Only on the board of one track; places on different tracks don't compare.
    Public Property Medal As Integer
    ' A track of the overview, which opens its board.
    Public Property Opens As LeaderboardChoice
    ' An online time of the player, which can be deleted.
    Public Property TimeId As Long
End Class

' What the Leaderboards page shows, for both looks. Used on the window's thread; an answer that arrives after the
' player has moved on is dropped.
Public Class LeaderboardPage
    Public Shared ReadOnly Views As String() = {"Online", "You only", "This PC"}
    Public Shared ReadOnly Headsets As String() = {"Desktop and VR", "Desktop", "VR"}
    Private Shared ReadOnly HeadsetValues As String() = {Nothing, "desktop", "vr"}
    Private Const LocalPage As Integer = 50
    Private ReadOnly context As InstallContext
    Public ReadOnly Account As OnlineTimes
    Private request As CancellationTokenSource
    Private boards As BoardTrack() = {}
    Private boardsRead As DateTime = DateTime.MinValue
    Private localTimes As New List(Of ShareCandidate)
    Private wasOnline As Boolean
    Private entered As Boolean
    Public Event Changed As EventHandler
    Public Property ViewIndex As Integer
    Public Property Track As String = ""
    Public Property Version As String = ""
    Public Property Car As String = ""
    ' 0 is every grade.
    Public Property GradeIndex As Integer
    Public Property HeadsetIndex As Integer
    Public Property Page As Integer = 1
    Public Property Pages As Integer = 1
    Public Property Loading As Boolean
    Public Property Status As String = ""
    Public Property Columns As String() = {}
    Public Property Lines As New List(Of LeaderboardLine)
    Public Property Driver As BoardDriver
    ' Joining, sharing and the other actions: one at a time, each with a line about how it went.
    Public Property Working As Boolean
    Public Property DriverMessage As String = ""
    Public Property ShareMessage As String = ""
    Public Property Offered As List(Of ShareCandidate)

    Public Sub New(value As InstallContext)
        context = value : Account = OnlineTimes.For(context) : wasOnline = Account.Online
        ViewIndex = If(wasOnline, 0, 2)
        AddHandler Account.Changed, AddressOf AccountChanged
    End Sub
    ' The same switch exists in Best times.
    Private Async Sub AccountChanged(sender As Object, e As EventArgs)
        If wasOnline <> Account.Online Then
            wasOnline = Account.Online : ViewIndex = If(wasOnline, 0, 2) : Page = 1 : Offered = Nothing : DriverMessage = "" : ShareMessage = ""
            If entered Then
                Await EnterAsync()
                Return
            End If
        End If
        If Not Account.Joined Then Driver = Nothing
        RaiseEvent Changed(Me, EventArgs.Empty)
    End Sub
    ' The player opened the page: the board, and who this PC drives as.
    Public Async Function EnterAsync() As Task
        entered = True
        Await LoadAsync()
        If Not Account.Online OrElse Working Then Return
        Try
            Driver = Await Account.RefreshDriverAsync()
            RaiseEvent Changed(Me, EventArgs.Empty)
        Catch ex As LeaderboardException
            ' The board above already says when the service can't be reached.
        End Try
    End Function
    Private Async Function AttemptAsync(action As Func(Of Task(Of String)), tell As Action(Of String)) As Task
        If Working Then Return
        Working = True : tell("One moment…")
        RaiseEvent Changed(Me, EventArgs.Empty)
        Dim message As String
        Try
            message = Await action()
        Catch ex As LeaderboardException
            message = LeaderboardText.Problem(ex.Reason)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            message = "This did not work. " & ex.Message
        End Try
        Working = False : tell(message)
        RaiseEvent Changed(Me, EventArgs.Empty)
    End Function
    Private Function ForDriver(action As Func(Of Task(Of String))) As Task
        Return AttemptAsync(action, Sub(text) DriverMessage = text)
    End Function
    Public Function JoinAsync(name As String) As Task
        Return ForDriver(Async Function()
                             Dim renamed = Account.Joined
                             Await Account.JoinAsync(name)
                             Driver = Await Account.RefreshDriverAsync()
                             Return If(renamed, "Your nickname is now " & Account.DriverName & ".", "Welcome, " & Account.DriverName & ". Nothing has been sent yet: choose below what to share.")
                         End Function)
    End Function
    Public Function LinkAsync(code As String) As Task
        Return ForDriver(Async Function()
                             Await Account.LinkAsync(code)
                             Driver = Await Account.RefreshDriverAsync()
                             Return "This PC now drives as " & Account.DriverName & "."
                         End Function)
    End Function
    Public Function NewCodeAsync() As Task
        Return ForDriver(Async Function()
                             Dim code = Await Account.Client.NewCode()
                             Return "On the other PC, enter this code within a day: " & code.Substring(0, 4) & "-" & code.Substring(4, 4) & "-" & code.Substring(8) & ". It works once. Give it to nobody else."
                         End Function)
    End Function
    Public Async Function LeaveAsync(everywhere As Boolean) As Task
        Await ForDriver(Async Function()
                            Await Account.LeaveAsync(everywhere)
                            Offered = Nothing : ShareMessage = ""
                            Return If(everywhere, "You have left. Your nickname and all your online times are deleted. Times saved on this PC are unchanged.", "This PC is no longer linked. Your online times stay.")
                        End Function)
        If Not Account.Joined Then Page = 1 : Await LoadAsync()
    End Function
    Public Async Function DeleteAsync(time As Long) As Task
        Dim gone As Boolean
        Await ForDriver(Async Function()
                            Await Account.Client.Remove(time)
                            gone = True
                            Return "The time is deleted online. It stays saved on this PC."
                        End Function)
        If gone Then Await LoadAsync()
    End Function
    Public Function OfferAsync(career As Boolean) As Task
        Offered = Nothing
        Return AttemptAsync(Async Function()
                                Dim preview = Await Account.PreviewAsync(career)
                                Offered = preview.Times
                                Return If(preview.Times.Count = 0, "There is nothing new to send.", preview.Times.Count & If(preview.Times.Count = 1, " time", " times") & " to choose from. Nothing has been sent.") &
                                    If(preview.Sent = 0, "", " " & preview.Sent & " sent before.") & If(preview.Problem = "", "", " " & preview.Problem)
                            End Function, Sub(text) ShareMessage = text)
    End Function
    Public Async Function SendAsync(chosen As IReadOnlyList(Of ShareCandidate)) As Task
        If chosen.Count = 0 Then
            ShareMessage = "Select the times to send." : RaiseEvent Changed(Me, EventArgs.Empty) : Return
        End If
        Dim done = False
        Await AttemptAsync(Async Function()
                               Dim summary = Await Account.SendAsync(chosen, Sub(count)
                                                                                 ShareMessage = "Sent " & count & " of " & chosen.Count & "…"
                                                                                 RaiseEvent Changed(Me, EventArgs.Empty)
                                                                             End Sub)
                               Offered = Nothing : done = True : DriverMessage = ""
                               Driver = Await Account.RefreshDriverAsync()
                               Return "Done: " & summary.ToString()
                           End Function, Sub(text) ShareMessage = text)
        If done Then Await LoadAsync()
    End Function
    Public ReadOnly Property Overview As Boolean
        Get
            Return ViewIndex = 0 AndAlso Track = ""
        End Get
    End Property
    Public ReadOnly Property CanFind As Boolean
        Get
            Return ViewIndex = 0 AndAlso Track <> "" AndAlso Account.Online AndAlso Account.Joined
        End Get
    End Property

    ' Stock and built-in tracks, installed External tracks, and whatever has times here or online.
    Public Function TrackChoices() As List(Of LeaderboardChoice)
        Dim known As New Dictionary(Of (String, String), LeaderboardChoice)
        Dim add = Sub(id As String, version As String)
                      If Not known.ContainsKey((id, version)) Then known((id, version)) = New LeaderboardChoice(id, LeaderboardText.Track(id, version), version)
                  End Sub
        For Each item In RaceCatalog.Current.Tracks.Where(Function(t) BestLapStore.Timed(t.Id)) : add(item.Id, "") : Next
        For Each pack In TrackPacks.All
            Try
                Dim receipt = If(File.Exists(SafeFiles.Inside(context.GameRoot, pack.Receipt)), pack.Read(context.GameRoot, False), Nothing)
                For Each layout In pack.Layouts : add(BestLapStore.TimedLayout(layout.Id), BestLapStore.TrackVersion(context, layout.Id, receipt)) : Next
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is JsonException OrElse TypeOf ex Is UnauthorizedAccessException
                ' A pack that needs repair keeps its times under the version they were driven with.
            End Try
        Next
        For Each board In boards : add(board.Track, board.Version) : Next
        For Each saved In localTimes : add(saved.Time.Track, saved.Time.Version) : Next
        If Track <> "" Then add(Track, Version)
        Return {New LeaderboardChoice("", "All tracks")}.Concat(known.Values.OrderBy(Function(c) c.ToString(), StringComparer.CurrentCultureIgnoreCase)).ToList()
    End Function
    Public Function CarChoices() As List(Of LeaderboardChoice)
        Dim ids = RaceCatalog.Current.Cars.Select(Function(c) c.Code).Concat({CustomCars.CarPack.Code}).
            Concat(TrackPacks.External.Where(Function(p) p.Kind = "car" AndAlso p.Ready).Select(Function(p) p.Id)).
            Concat(boards.Select(Function(b) b.Leader.Car)).Concat(localTimes.Select(Function(t) t.Time.Car)).Concat({Car}).Where(Function(id) id <> "").Distinct()
        Return {New LeaderboardChoice("", "All cars")}.Concat(ids.Select(Function(id) New LeaderboardChoice(id, LeaderboardText.Car(id))).
            OrderBy(Function(c) c.ToString(), StringComparer.CurrentCultureIgnoreCase)).ToList()
    End Function

    ' A layout as the launcher's lists name it, with the version its times are kept under now.
    Public Sub SelectTrack(layoutId As String)
        ViewIndex = If(Account.Online, 0, 2)
        Try
            Version = BestLapStore.TrackVersion(context, layoutId) : Track = BestLapStore.TimedLayout(layoutId)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is JsonException OrElse TypeOf ex Is UnauthorizedAccessException
            Track = "" : Version = ""
        End Try
        ' A pack that needs repair or is gone has no version, so there is no board to choose: all tracks.
        If Version = "" AndAlso Not RaceCatalog.Current.Tracks.Any(Function(t) t.Id = Track) Then Track = ""
    End Sub
    Private Sub Show(columns As String(), lines As IEnumerable(Of LeaderboardLine), status As String)
        Me.Columns = columns : Me.Lines = lines.ToList() : Me.Status = status
    End Sub
    Private Function Filter() As BoardFilter
        Return New BoardFilter(Track, Version, Car, If(GradeIndex = 0, Nothing, CarGrades.Values(GradeIndex - 1)), HeadsetValues(HeadsetIndex))
    End Function
    Public Sub Close()
        request?.Cancel()
    End Sub

    Public Async Function LoadAsync(Optional find As Boolean = False) As Task
        request?.Cancel()
        Dim current As New CancellationTokenSource() : request = current
        Loading = True : Status = If(ViewIndex = 2, "", "Loading…")
        If ViewIndex <> 2 Then Lines = New List(Of LeaderboardLine)
        RaiseEvent Changed(Me, EventArgs.Empty)
        Dim outcome As Action
        Try
            outcome = Await PrepareAsync(find, current.Token)
        Catch ex As OperationCanceledException
            Return
        Catch ex As LeaderboardException
            outcome = Sub() Show({}, {}, LeaderboardText.Problem(ex.Reason) & If(ex.Reason = "offline" OrElse ex.Reason = "unavailable", " Times saved on this PC are under This PC.", ""))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            outcome = Sub() Show({}, {}, "Times unavailable. " & ex.Message)
        End Try
        If request IsNot current OrElse current.IsCancellationRequested Then Return
        outcome()
        Loading = False
        RaiseEvent Changed(Me, EventArgs.Empty)
    End Function
    Private Async Function PrepareAsync(find As Boolean, cancel As CancellationToken) As Task(Of Action)
        If ViewIndex = 2 Then
            localTimes = Await Task.Run(Function() TimeSharing.FromPractice(context), cancel)
            Return AddressOf ShowLocal
        End If
        If Not Account.Online Then Return Sub()
                                              Pages = 1
                                              Show({}, {}, "Online leaderboards are off. Switch them on above, or see your own times under This PC.")
                                          End Sub
        If ViewIndex = 1 Then
            Driver = Await Account.RefreshDriverAsync()
            If Driver Is Nothing Then Return Sub()
                                                 Pages = 1
                                                 Show({}, {}, "You haven't joined yet. Choose a nickname under Your driver to share times.")
                                             End Sub
            Dim own = Await Account.Client.Own(Filter(), Page, cancel)
            Return Sub() ShowOwn(own)
        End If
        If boardsRead < DateTime.UtcNow.AddMinutes(-1) OrElse Track = "" Then
            Dim read = Await Account.Client.Tracks(If(Track = "", Car, ""), cancel)
            ' The names in the track list come from the board of all cars.
            If Track <> "" OrElse Car = "" Then boards = read : boardsRead = DateTime.UtcNow
            If Track = "" Then Return Sub() ShowOverview(read)
        End If
        Dim result = Await Account.Client.Board(Filter(), Page, If(find, Account.DriverId, ""), Account.DriverId, cancel)
        Return Sub() ShowBoard(result, find)
    End Function

    Private Sub ShowOverview(tracks As BoardTrack())
        Page = 1 : Pages = 1
        Show({"Track", "Fastest", "Driver", "Car", "Drivers"}, tracks.OrderBy(Function(t) LeaderboardText.Track(t.Track, t.Version), StringComparer.CurrentCultureIgnoreCase).
            Select(Function(t) New LeaderboardLine With {.Opens = New LeaderboardChoice(t.Track, LeaderboardText.Track(t.Track, t.Version), t.Version), .Mine = Account.Joined AndAlso t.Leader.Driver = Account.DriverId,
                .Cells = {LeaderboardText.Track(t.Track, t.Version), BestLapStore.Time(t.Leader.Milliseconds), t.Leader.Name, LeaderboardText.Car(t.Leader.Car), t.Drivers.ToString()}}),
            If(tracks.Length = 0, "No online times yet" & If(Car = "", ".", " with this car."), tracks.Length & If(tracks.Length = 1, " track has", " tracks have") & " online times. Select one and choose Open to see its board. The number of drivers can be a few minutes old."))
    End Sub
    Private Sub ShowBoard(board As BoardPage, find As Boolean)
        Page = board.Page : Pages = board.Pages
        Dim words As New List(Of String)
        If board.Total = 0 Then
            words.Add("No times here yet with these filters.")
        Else
            words.Add(board.Total & If(board.Total = 1, " driver.", " drivers."))
            If find AndAlso Not board.Found Then
                words.Add("You have no time here with these filters.")
            ElseIf board.Me IsNot Nothing Then
                words.Add("You: place " & board.Me.Place & ", " & BestLapStore.Time(board.Me.Milliseconds) & If(board.Me.Milliseconds > board.Best, " (+" & BestLapStore.Time(board.Me.Milliseconds - board.Best) & ")", "") & ".")
            End If
        End If
        Show({"Place", "Driver", "Time", "Gap", "Car", "Grade", "Driven in", "Day"}, board.Rows.Select(Function(r) New LeaderboardLine With {.Mine = Account.Joined AndAlso r.Driver = Account.DriverId, .Medal = MedalFor(r.Place),
            .Cells = {r.Place.ToString(), r.Name, BestLapStore.Time(r.Milliseconds), If(r.Milliseconds = board.Best, "—", "+" & BestLapStore.Time(r.Milliseconds - board.Best)), CarOf(r),
                LeaderboardText.Grade(r.Grade), If(r.Source = "profile", "Career", LeaderboardText.View(r.View)), LeaderboardText.Day(r.Driven)}}), String.Join(" ", words))
    End Sub
    Private Function MedalFor(place As Integer) As Integer
        Return If(Track <> "" AndAlso place <= 3, place, 0)
    End Function
    Private Shared Function CarOf(row As BoardRow) As String
        Return LeaderboardText.Car(row.Car) & If(row.CarVersion = "", "", " · " & row.CarVersion)
    End Function
    Private Sub ShowOwn(board As BoardPage)
        Page = board.Page : Pages = board.Pages
        ' The rows of a track start with the fastest. A driver counts once on a board, so only the best time with each car has a medal.
        Dim best = board.Rows.Where(Function(r) Not r.Waiting).GroupBy(Function(r) r.Car).Select(Function(g) g.First().Id).ToHashSet()
        Show({"Track", "Place with this car", "Time", "Car", "Grade", "Driven in", "Day"}, board.Rows.Select(Function(r) New LeaderboardLine With {.TimeId = r.Id, .Medal = If(best.Contains(r.Id), MedalFor(r.Place), 0),
            .Cells = {LeaderboardText.Track(r.Track, r.Version), If(r.Waiting, "Waiting for a check", r.Place.ToString()), BestLapStore.Time(r.Milliseconds), CarOf(r),
                LeaderboardText.Grade(r.Grade), If(r.Source = "profile", "Career", LeaderboardText.View(r.View)), LeaderboardText.Day(r.Driven)}}),
            If(board.Total = 0, "None of your times are online with these filters.", board.Total & If(board.Total = 1, " time is", " times are") & " online as " & Account.DriverName & "." &
               If(Driver.Waiting > 0, " " & Driver.Waiting & " unusually fast; shown to others after a check.", "")))
    End Sub
    Private Sub ShowLocal()
        Dim shown = localTimes.Where(Function(t) (Track = "" OrElse t.Time.Track = Track AndAlso t.Time.Version = Version) AndAlso (Car = "" OrElse t.Time.Car = Car) AndAlso
            (GradeIndex = 0 OrElse t.Time.Grade = CarGrades.Values(GradeIndex - 1)) AndAlso (HeadsetIndex = 0 OrElse t.Time.View = HeadsetValues(HeadsetIndex))).
            OrderBy(Function(t) LeaderboardText.Track(t.Time.Track, t.Time.Version), StringComparer.CurrentCultureIgnoreCase).ThenBy(Function(t) t.Time.Milliseconds).ToArray()
        Pages = Math.Max(1, (shown.Length + LocalPage - 1) \ LocalPage) : Page = Math.Clamp(Page, 1, Pages)
        Show({"Track", "Time", "Car", "Grade", "Driven in", "Recorded"}, shown.Skip((Page - 1) * LocalPage).Take(LocalPage).Select(Function(t) New LeaderboardLine With {
            .Medal = MedalFor(1 + shown.Count(Function(o) o.Time.Milliseconds < t.Time.Milliseconds)),
            .Cells = {LeaderboardText.Track(t.Time.Track, t.Time.Version), BestLapStore.Time(t.Time.Milliseconds), LeaderboardText.Car(t.Time.Car) & If(t.Time.CarVersion = "", "", " · " & t.Time.CarVersion),
                LeaderboardText.Grade(t.Time.Grade), LeaderboardText.View(t.Time.View), t.CompletedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm")}}),
            If(shown.Length = 0, "No saved results match these filters. Times are saved after completed laps in Direct practice.", shown.Length & " best time(s) saved on this PC."))
    End Sub

    ' "Driving as" and what is online, for the driver section.
    Public Function DriverSummary() As String
        If Not Account.Joined Then Return "You haven't joined. You can look at every leaderboard without joining."
        Return "You drive as " & Account.DriverName & "." & If(Driver Is Nothing OrElse Driver.Id <> Account.DriverId, "",
            " Online: " & Driver.Times & If(Driver.Times = 1, " time", " times") & If(Driver.Waiting > 0, ", " & Driver.Waiting & " waiting for a check", "") & ". Linked PCs: " & Driver.Pcs & ".")
    End Function
    Public Shared Function Describe(item As ShareCandidate) As String()
        Return {LeaderboardText.Track(item.Time.Track, item.Time.Version), BestLapStore.Time(item.Time.Milliseconds), LeaderboardText.Car(item.Time.Car), LeaderboardText.Grade(item.Time.Grade),
            If(item.Time.Source = "profile", "Career", LeaderboardText.View(item.Time.View)), If(item.CompletedUtc = DateTime.MinValue, "—", item.CompletedUtc.ToLocalTime().ToString("yyyy-MM-dd"))}
    End Function
    ' A column's share of the table's width: car and driver names need more than times.
    Public Shared Function Share(column As String) As Double
        Select Case column
            Case "Place", "Drivers" : Return 0.55
            Case "Time", "Gap", "Fastest", "Grade", "Driven in" : Return 0.8
            Case "Driver" : Return 1.4
            Case "Track", "Car" : Return 1.7
            Case Else : Return 1.1
        End Select
    End Function
    Public Shared ReadOnly ShareColumns As String() = {"Track", "Time", "Car", "Grade", "Driven in", "Day"}
End Class
