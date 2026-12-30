Imports System.Text.Json
Imports System.Threading.Tasks
Imports DiRT2VR.CustomTracks
Imports DiRT2VR.Multiplayer

' The player's choices for online leaderboards. Everything is off until they switch it on, and a file that can't be
' read counts as off.
Public Class OnlineSettings
    Public Property Schema As Integer = 1
    Public Property Online As Boolean
    Public Property ShareNew As Boolean
    Public Property ShareExternal As Boolean
    ' Only times driven after sharing was switched on are sent by themselves.
    Public Property ShareFrom As DateTime
    ' The same for External content: laps driven while it was left out stay out.
    Public Property ExternalFrom As DateTime
    Public Property DriverId As String = ""
    Public Property DriverName As String = ""
End Class

' What the launcher knew when a personal best was driven. Kept beside the lap files, which stay as they are.
Public Class LapEvidence
    Public Property CompletedUtc As DateTime
    Public Property Milliseconds As Long
    Public Property View As String = ""
    Public Property Details As TimeEvidence
End Class
Public Class LapEvidenceHistory
    Public Property Schema As Integer = 1
    Public Property Laps As New List(Of LapEvidence)
End Class
Public Module LapEvidenceStore
    Private Const Maximum As Integer = 5000
    Public Function HistoryPath(context As InstallContext) As String
        Return IO.Path.Combine(context.UserRoot, "leaderboard-evidence.json")
    End Function
    Public Function Load(context As InstallContext) As LapEvidenceHistory
        Dim filename = HistoryPath(context)
        If Not File.Exists(filename) Then Return New LapEvidenceHistory()
        Dim history = Files.ReadJson(Of LapEvidenceHistory)(filename)
        If history Is Nothing OrElse history.Schema <> 1 OrElse history.Laps Is Nothing OrElse history.Laps.Any(Function(l) l Is Nothing) Then Throw New IOException("Leaderboard details are invalid. The saved file has been kept.")
        Return history
    End Function
    ' Best effort, after the lap itself is saved: a problem here never costs the player a time.
    Public Sub Save(context As InstallContext, lap As BestLapRecord, microseconds As Long, number As Integer, headset As Boolean)
        Try
            Dim history = Load(context)
            history.Laps.Add(New LapEvidence With {.CompletedUtc = lap.CompletedUtc, .Milliseconds = lap.Milliseconds, .View = If(headset, "vr", "desktop"),
                .Details = New TimeEvidence(Microseconds:=microseconds, Lap:=number, Recorded:=BuildInfo.Version, Game:=HashOf(context, "dirt2_game.exe"), [Mod]:=HashOf(context, "d3d11.dll"),
                                            TrackPack:=PackHash(lap.LayoutId), CarPack:=If(lap.ExternalCarId Is Nothing, Nothing, CustomCars.ExternalCars.Find(lap.CarCode)?.ManifestHash))})
            If history.Laps.Count > Maximum Then history.Laps.RemoveRange(0, history.Laps.Count - Maximum)
            Files.SaveJson(HistoryPath(context), history)
        Catch ex As Exception
            Console.Error.WriteLine("Leaderboard details could not be saved: " & ex.Message)
        End Try
    End Sub
    Private Function HashOf(context As InstallContext, name As String) As String
        Dim filename = IO.Path.Combine(context.GameRoot, name)
        Return If(File.Exists(filename), Files.Hash(filename), Nothing)
    End Function
    Private Function PackHash(layoutId As String) As String
        Return If(TrackPacks.IsLayout(layoutId), TrackPacks.ForLayout(layoutId).External?.ManifestHash, Nothing)
    End Function
End Module

' One time that could be sent, with the words the preview shows for it.
Public Class ShareCandidate
    Public Property Time As SharedTime
    Public Property CompletedUtc As DateTime
    Public ReadOnly Property External As Boolean
        Get
            Return Time.Track.StartsWith("external-track-", StringComparison.Ordinal) OrElse Time.Car.StartsWith("external-car-", StringComparison.Ordinal)
        End Get
    End Property
    Public ReadOnly Property Key As String
        Get
            Return String.Join("|", Time.Track, Time.Version, Time.Car, Time.CarVersion, Time.Grade, Time.View, Time.Source)
        End Get
    End Property
End Class
Public Class SentTime
    Public Property Milliseconds As Long
    Public Property Status As String = ""
    Public Property Reason As String = ""
End Class
Public Class SentTimes
    Public Property Schema As Integer = 1
    Public Property DriverId As String = ""
    Public Property Times As New Dictionary(Of String, SentTime)
End Class
Public Class ShareSummary
    Public Saved As Integer, Kept As Integer, Waiting As Integer, Refused As Integer
    Public ReadOnly Reasons As New HashSet(Of String)
    Public ReadOnly Property Total As Integer
        Get
            Return Saved + Kept + Waiting + Refused
        End Get
    End Property
    Public Overrides Function ToString() As String
        Dim parts As New List(Of String)
        If Saved > 0 Then parts.Add(Saved & " added")
        If Waiting > 0 Then parts.Add(Waiting & " waiting for a check")
        If Kept > 0 Then parts.Add(Kept & " already there or slower")
        If Refused > 0 Then parts.Add(Refused & " not accepted" & If(Reasons.Count = 0, "", " (" & String.Join("; ", Reasons.Select(AddressOf LeaderboardText.Refusal).Distinct()) & ")"))
        Return If(parts.Count = 0, "Nothing was sent.", String.Join(", ", parts) & ".")
    End Function
End Class

Public Module TimeSharing
    Private Function Unix(value As DateTime) As Long
        Return New DateTimeOffset(value).ToUnixTimeSeconds()
    End Function
    ' The fastest time per track version, car, grade and desktop or VR, from the times saved on this PC.
    Public Function FromPractice(context As InstallContext) As List(Of ShareCandidate)
        Dim details As New Dictionary(Of (Long, Long), LapEvidence)
        Try
            For Each lap In LapEvidenceStore.Load(context).Laps : details((lap.CompletedUtc.Ticks, lap.Milliseconds)) = lap : Next
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            ' The times are still good without them.
        End Try
        Dim result As New List(Of ShareCandidate)
        For Each lap In PracticeTimes.AllEntries(context)
            Dim known As LapEvidence = Nothing
            details.TryGetValue((lap.CompletedUtc.Ticks, lap.Milliseconds), known)
            Dim track = BestLapStore.TimedLayout(lap.LayoutId)
            Dim version = If(track = "nordschleife-standard" AndAlso BestLapStore.CompatibleVersion(lap.LayoutId, lap.PackVersion, "1.0.1"), "1.0.1", lap.PackVersion)
            result.Add(New ShareCandidate With {.CompletedUtc = lap.CompletedUtc, .Time = New SharedTime(track, version, If(lap.ExternalCarId, lap.CarCode),
                If(lap.ExternalCarVersion, lap.CarConversionVersion), lap.CarGrade, If(known?.View, ""), "practice", lap.Milliseconds, Unix(lap.CompletedUtc), known?.Details)})
        Next
        Return Fastest(result)
    End Function
    ' The game's own personal bests in the career selected in the launcher: one per stock track and car class. The
    ' career file is only read, and only these rows of it.
    Public Function FromCareer(context As InstallContext) As List(Of ShareCandidate)
        Dim save = New ProfileService(context).SelectedSave()
        If save Is Nothing OrElse Not Directory.Exists(save) Then Return New List(Of ShareCandidate)
        Return FromCareer(Profiles.ProfileDetails.BestLaps(save))
    End Function
    Public Function FromCareer(laps As IEnumerable(Of Profiles.ProfileBestLap)) As List(Of ShareCandidate)
        Dim result As New List(Of ShareCandidate)
        For Each lap In laps
            Dim track = lap.Track.ToString(Globalization.CultureInfo.InvariantCulture)
            Dim car = RaceCatalog.Current.Cars.FirstOrDefault(Function(c) c.Liveries.Any(Function(l) l.Id = lap.Livery))
            If car Is Nothing OrElse Not RaceCatalog.Current.Tracks.Any(Function(t) t.Id = track) Then Continue For
            result.Add(New ShareCandidate With {.Time = New SharedTime(track, "", car.Code, "", CarGrades.Values(3 - lap.Grade), "", "profile",
                lap.Microseconds \ 1000, 0, New TimeEvidence(Microseconds:=lap.Microseconds))})
        Next
        Return Fastest(result)
    End Function
    Private Function Fastest(values As IEnumerable(Of ShareCandidate)) As List(Of ShareCandidate)
        Return values.GroupBy(Function(c) c.Key).Select(Function(g) g.OrderBy(Function(c) c.Time.Milliseconds).ThenBy(Function(c) c.CompletedUtc).First()).
            OrderBy(Function(c) c.Time.Track, StringComparer.Ordinal).ThenBy(Function(c) c.Time.Milliseconds).ToList()
    End Function
End Module

' Online leaderboards for one installation, shared by every window of this launcher so that they always agree. Used on
' the window's thread; files, signing and the network run beside it. The program that runs the game never uses this.
Public Class OnlineTimes
    Private Shared ReadOnly instances As New Dictionary(Of String, OnlineTimes)(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly context As InstallContext
    Private ReadOnly settings As OnlineSettings
    Private running As Boolean
    Private sending As Boolean
    Private failures As Integer
    Private nextAttempt As DateTime = DateTime.MinValue
    Private seen As String = ""
    Public Event Changed As EventHandler
    Public Property Client As New LeaderboardClient()
    ' The last word about sharing by itself; empty when there is nothing to say.
    Public Property SharingStatus As String = ""

    Public Shared Function [For](context As InstallContext) As OnlineTimes
        Dim result As OnlineTimes = Nothing
        If Not instances.TryGetValue(context.UserRoot, result) Then
            result = New OnlineTimes(context) : instances.Add(context.UserRoot, result)
        End If
        Return result
    End Function
    Private Sub New(value As InstallContext)
        context = value
        Try
            If File.Exists(SettingsPath) Then settings = Files.ReadJson(Of OnlineSettings)(SettingsPath)
            If settings IsNot Nothing AndAlso (settings.Schema <> 1 OrElse settings.DriverId Is Nothing OrElse settings.DriverName Is Nothing) Then settings = Nothing
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
        End Try
        If settings Is Nothing Then settings = New OnlineSettings()
    End Sub
    Private ReadOnly Property SettingsPath As String
        Get
            Return IO.Path.Combine(context.UserRoot, "leaderboard.json")
        End Get
    End Property
    Private ReadOnly Property SentPath As String
        Get
            Return IO.Path.Combine(context.UserRoot, "leaderboard-sent.json")
        End Get
    End Property
    Private Sub Save()
        Files.SaveJson(SettingsPath, settings)
        RaiseEvent Changed(Me, EventArgs.Empty)
    End Sub

    Public ReadOnly Property Online As Boolean
        Get
            Return settings.Online
        End Get
    End Property
    Public ReadOnly Property ShareNew As Boolean
        Get
            Return settings.Online AndAlso settings.ShareNew AndAlso Joined
        End Get
    End Property
    Public ReadOnly Property ShareExternal As Boolean
        Get
            Return settings.ShareExternal
        End Get
    End Property
    Public ReadOnly Property Joined As Boolean
        Get
            Return settings.DriverId <> ""
        End Get
    End Property
    Public ReadOnly Property DriverId As String
        Get
            Return settings.DriverId
        End Get
    End Property
    Public ReadOnly Property DriverName As String
        Get
            Return settings.DriverName
        End Get
    End Property
    ' Switching the leaderboards off also stops sharing, so switching them on again later never sends anything by itself.
    Public Sub SetOnline(value As Boolean)
        If settings.Online = value Then Return
        settings.Online = value
        If Not value Then settings.ShareNew = False : SharingStatus = ""
        Save()
    End Sub
    Public Sub SetShareNew(value As Boolean)
        If value AndAlso Not (settings.Online AndAlso Joined) Then Throw New InvalidOperationException("Join before sharing times.")
        If settings.ShareNew = value Then Return
        settings.ShareNew = value : settings.ShareFrom = DateTime.UtcNow
        failures = 0 : nextAttempt = DateTime.MinValue : seen = "" : SharingStatus = ""
        Save()
    End Sub
    Public Sub SetShareExternal(value As Boolean)
        If settings.ShareExternal = value Then Return
        settings.ShareExternal = value : settings.ExternalFrom = DateTime.UtcNow : seen = ""
        Save()
    End Sub

    Private Sub Remember(driver As BoardDriver)
        If settings.DriverId = driver.Id AndAlso settings.DriverName = driver.Name Then Return
        settings.DriverId = driver.Id : settings.DriverName = driver.Name
        Save()
    End Sub
    Private Sub ForgetDriver()
        settings.DriverId = "" : settings.DriverName = "" : settings.ShareNew = False : SharingStatus = ""
        If File.Exists(SentPath) Then File.Delete(SentPath)
        Save()
    End Sub
    ' Who this PC drives as, or Nothing. A key without a name is a player who joined from another DiRT 2 folder.
    Public Async Function RefreshDriverAsync() As Task(Of BoardDriver)
        Dim current = Client
        If Not Joined AndAlso Not Await Task.Run(Function() current.HasKey) Then Return Nothing
        Try
            Dim driver = Await current.Driver()
            Remember(driver) : Return driver
        Catch ex As LeaderboardException When ex.Reason = "not-joined"
            If Joined Then ForgetDriver()
            Return Nothing
        End Try
    End Function
    Public Async Function JoinAsync(name As String) As Task
        Remember(Await Client.Join(name))
    End Function
    Public Async Function LinkAsync(code As String) As Task
        Remember(Await Client.Link(New String(code.ToUpperInvariant().Where(AddressOf Char.IsAsciiLetterOrDigit).ToArray())))
    End Function
    Public Async Function LeaveAsync(everywhere As Boolean) As Task
        If everywhere Then Await Client.Leave() Else Await Client.Unlink()
        ForgetDriver()
    End Function

    Private Function LoadSent() As SentTimes
        Dim sent As SentTimes = Nothing
        Try
            If File.Exists(SentPath) Then sent = Files.ReadJson(Of SentTimes)(SentPath)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            ' Sending a time twice changes nothing online.
        End Try
        If sent Is Nothing OrElse sent.Schema <> 1 OrElse sent.DriverId <> settings.DriverId OrElse sent.Times Is Nothing Then sent = New SentTimes With {.DriverId = settings.DriverId}
        Return sent
    End Function
    Private Shared Function Unsent(candidates As IEnumerable(Of ShareCandidate), sent As SentTimes) As List(Of ShareCandidate)
        Return candidates.Where(Function(c)
                                    Dim earlier As SentTime = Nothing
                                    Return Not sent.Times.TryGetValue(c.Key, earlier) OrElse c.Time.Milliseconds < earlier.Milliseconds
                                End Function).ToList()
    End Function
    ' Everything the player could send now, and how many times were sent before. Reads files only.
    Public Function PreviewAsync(career As Boolean) As Task(Of (Times As List(Of ShareCandidate), Sent As Integer, Problem As String))
        Return Task.Run(Function()
                            Dim all = TimeSharing.FromPractice(context), problem = ""
                            If career Then
                                Try
                                    all.AddRange(TimeSharing.FromCareer(context))
                                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is InvalidDataException OrElse TypeOf ex Is UnauthorizedAccessException
                                    problem = "The selected career's times could not be read."
                                End Try
                            End If
                            Dim unsentTimes = Unsent(all, LoadSent())
                            Return (unsentTimes, all.Count - unsentTimes.Count, problem)
                        End Function)
    End Function
    ' Sends exactly these. The service takes ten requests a minute, so a long list is sent slowly.
    Public Async Function SendAsync(times As IReadOnlyList(Of ShareCandidate), Optional progress As Action(Of Integer) = Nothing, Optional cancel As CancellationToken = Nothing) As Task(Of ShareSummary)
        If Not settings.Online OrElse Not Joined Then Throw New InvalidOperationException("Join before sharing times.")
        If sending Then Throw New LeaderboardException("busy")
        sending = True
        Try
            Dim summary As New ShareSummary(), driver = settings.DriverId
            Dim batches = times.Chunk(LeaderboardClient.Batch).ToArray()
            For i = 0 To batches.Length - 1
                If i > 0 AndAlso batches.Length > 8 Then Await Task.Delay(6500, cancel)
                Dim batch = batches(i)
                Dim results = Await Client.Submit(BuildInfo.Version, batch.Select(Function(c) c.Time).ToArray(), cancel)
                If settings.DriverId <> driver Then Exit For
                Await Task.Run(Sub() Note(batch, results))
                For Each result In results
                    Select Case result.Status
                        Case "saved" : summary.Saved += 1
                        Case "waiting" : summary.Waiting += 1
                        Case "kept" : summary.Kept += 1
                        Case Else : summary.Refused += 1 : summary.Reasons.Add(result.Reason)
                    End Select
                Next
                progress?.Invoke(summary.Total)
            Next
            Return summary
        Finally
            sending = False
        End Try
    End Function
    Private Sub Note(batch As ShareCandidate(), results As SharedResult())
        Dim sent = LoadSent()
        For i = 0 To batch.Length - 1
            sent.Times(batch(i).Key) = New SentTime With {.Milliseconds = batch(i).Time.Milliseconds, .Status = results(i).Status, .Reason = results(i).Reason}
        Next
        Files.SaveJson(SentPath, sent)
    End Sub

    ' Sharing by itself, started and stopped with the launcher window. It looks once a minute whether the lap files
    ' changed, waits while a game runs, and after a problem waits longer each time, up to an hour.
    Public Async Sub Start(cancel As CancellationToken)
        If running Then Return
        running = True
        Try
            Do
                Await Task.Delay(TimeSpan.FromSeconds(If(seen = "", 5, 60)), cancel)
                Await ShareNewAsync(cancel)
            Loop
        Catch ex As OperationCanceledException
        Finally
            running = False
        End Try
    End Sub
    Public Async Function ShareNewAsync(Optional cancel As CancellationToken = Nothing) As Task
        If Not ShareNew OrElse sending OrElse DateTime.UtcNow < nextAttempt Then Return
        Dim from = settings.ShareFrom, external = settings.ShareExternal, externalFrom = settings.ExternalFrom, before = SharingStatus
        Try
            Dim stamp = Await Task.Run(Function() If(context.GameRunning(), seen, LapFiles()))
            If stamp = seen Then Return
            Dim times = Await Task.Run(Function() Unsent(TimeSharing.FromPractice(context).Where(Function(c) c.CompletedUtc >= from AndAlso (Not c.External OrElse external AndAlso c.CompletedUtc >= externalFrom)), LoadSent()))
            If times.Count > 0 AndAlso ShareNew Then
                Dim summary = Await SendAsync(times, cancel:=cancel)
                SharingStatus = "Last shared " & DateTime.Now.ToString("t") & ": " & summary.ToString()
            End If
            seen = stamp : failures = 0
        Catch ex As LeaderboardException When ex.Reason = "not-joined"
            ForgetDriver() : SharingStatus = LeaderboardText.Problem(ex.Reason)
        Catch ex As LeaderboardException
            failures += 1
            nextAttempt = DateTime.UtcNow.AddMinutes(Math.Min(60, 2 ^ Math.Min(failures - 1, 6)))
            SharingStatus = LeaderboardText.Problem(ex.Reason) & " New times will be sent later."
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            nextAttempt = DateTime.UtcNow.AddMinutes(60)
            SharingStatus = "Times could not be shared. " & ex.Message
        End Try
        If SharingStatus <> before Then RaiseEvent Changed(Me, EventArgs.Empty)
    End Function
    Private Function LapFiles() As String
        Return String.Join("|", {PracticeTimes.HistoryPath(context), ExternalCarTimes.HistoryPath(context)}.Select(
            Function(p) If(File.Exists(p), File.GetLastWriteTimeUtc(p).Ticks.ToString(), "-")))
    End Function
End Class
