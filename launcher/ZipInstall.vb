Imports DiRT2VR.CustomCars
Imports DiRT2VR.CustomTracks
Imports System.Threading.Tasks

Public Enum ZipInstallStep
    Checking
    Review
    Installing
    Finished
End Enum

' Installs tracks and cars from ZIPs that the player chose or dropped on the launcher: look into them, ask, extract
' and install. The windows of both interfaces show what this says and pass on the clicks.
Public NotInheritable Class ZipInstall
    Private ReadOnly context As InstallContext
    Private ReadOnly archives As String()
    Private ReadOnly progress As IProgress(Of TrackProgress)
    Private ReadOnly done As New List(Of PackOffer)
    Private cancellation As CancellationTokenSource
    Private current As PackOffer
    Public Event Changed As EventHandler    ' Another step, or its texts.
    Public Event Progressed As EventHandler ' Percent, Message and CanStop only.
    Public Property Offers As PackOffer() = Array.Empty(Of PackOffer)()
    Public Property [Step] As ZipInstallStep = ZipInstallStep.Checking
    Public Property Percent As Integer
    Public Property Message As String = ""
    Public Property CanStop As Boolean = True
    ' Why the last attempt didn't install everything.
    Public Property Notice As String = ""

    ' On the window's own thread, where the events then arrive.
    Public Sub New(context As InstallContext, archives As IEnumerable(Of String))
        Me.context = context : Me.archives = archives.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        progress = New Progress(Of TrackProgress)(Sub(value)
                                                      If [Step] <> ZipInstallStep.Installing OrElse Stopping Then Return
                                                      Percent = value.Percent : Message = value.Message : CanStop = value.CanCancel
                                                      RaiseEvent Progressed(Me, EventArgs.Empty)
                                                  End Sub)
    End Sub
    Private ReadOnly Property Stopping As Boolean
        Get
            Return cancellation Is Nothing OrElse cancellation.IsCancellationRequested
        End Get
    End Property
    Public ReadOnly Property Installed As IReadOnlyList(Of PackOffer)
        Get
            Return done
        End Get
    End Property
    Public ReadOnly Property Remaining As PackOffer()
        Get
            Return Offers.Where(Function(o) o.CanInstall AndAlso Not done.Contains(o)).ToArray()
        End Get
    End Property

    Public Async Function CheckAsync() As Task
        Await Attempt(ZipInstallStep.Checking, If(archives.Length = 1, IO.Path.GetFileName(archives(0)), archives.Length.ToString() & " files"),
                      Async Function(token)
                          Offers = Await Task.Run(Function() PackImport.Inspect(archives, context.GameRoot, BuildInfo.Version, OriginalFilesInPlace(), token))
                      End Function)
    End Function
    ' A session's own files stand in for the originals until it is restored: a pack's needs can't be judged then.
    Private Function OriginalFilesInPlace() As Boolean
        Return Not (context.GameRunning() OrElse CustomTrackService.RecoveryPending(context) OrElse New AssetTransaction(context).Pending OrElse New GraphicsTransaction(context).Pending)
    End Function
    Public Async Function InstallAsync() As Task
        Await Attempt(ZipInstallStep.Installing, "Preparing…",
                      Async Function(token)
                          For Each offer In Remaining
                              current = offer : RaiseEvent Changed(Me, EventArgs.Empty)
                              Await Task.Run(Sub() CustomTrackService.WithSessionLock(Sub() Install(offer, token)))
                              done.Add(offer)
                          Next
                      End Function)
    End Function
    Public Sub [Stop]()
        If Stopping OrElse Not CanStop Then Return
        cancellation.Cancel() : CanStop = False : Message = "Stopping…"
        RaiseEvent Progressed(Me, EventArgs.Empty)
    End Sub
    Private Async Function Attempt(work As ZipInstallStep, first As String, action As Func(Of CancellationToken, Task)) As Task
        cancellation = New CancellationTokenSource()
        [Step] = work : Percent = 0 : Message = first : CanStop = True : Notice = ""
        RaiseEvent Changed(Me, EventArgs.Empty)
        Try
            Await action(cancellation.Token)
        Catch ex As OperationCanceledException
            Notice = "Stopped. " & If(done.Count = 0, "Nothing was installed or changed.", "What was already installed stays.")
        Catch ex As Exception
            Notice = ex.Message
        Finally
            cancellation.Dispose() : cancellation = Nothing
        End Try
        [Step] = If(done.Count > 0 AndAlso Remaining.Length = 0, ZipInstallStep.Finished, ZipInstallStep.Review)
        RaiseEvent Changed(Me, EventArgs.Empty)
    End Function
    Private Sub Install(offer As PackOffer, cancel As CancellationToken)
        If context.GameRunning() Then Throw New IOException("Close DiRT 2 first, then try again.")
        context.ValidateGame()
        Dim id = Guid.NewGuid().ToString("N"), stage = CustomTrackService.Staging(context, id)
        RequireSpace(stage, offer)
        Directory.CreateDirectory(stage)
        Try
            PackImport.Extract(offer, IO.Path.Combine(stage, "conversion/install"), BuildInfo.Version, Sub(value) progress.Report(value), cancel)
            cancel.ThrowIfCancellationRequested()
            progress.Report(New TrackProgress(100, "Copying it into the DiRT 2 folder — please wait.", False))
            Worker.Invoke(context, "install-pack", workId:=id)
        Finally
            Try
                SafeFiles.DeleteWorkTree(context.UserRoot, "custom-track-builds/" & id)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                ' A file in use: the launcher's cache cleanup removes it later.
            End Try
        End Try
    End Sub
    ' The extracted files, and the new copy beside the installed one. A built track or car also keeps a rollback copy.
    Private Sub RequireSpace(stage As String, offer As PackOffer)
        Dim user = IO.Path.GetPathRoot(IO.Path.GetFullPath(stage)), game = IO.Path.GetPathRoot(IO.Path.GetFullPath(context.GameRoot))
        Dim beside = offer.Bytes * If(offer.External, 1, 2)
        For Each need In {(Drive:=user, Bytes:=offer.Bytes), (Drive:=game, Bytes:=beside)}.GroupBy(Function(n) n.Drive, StringComparer.OrdinalIgnoreCase)
            Dim bytes = need.Sum(Function(n) n.Bytes) + 67108864L
            If New DriveInfo(need.Key).AvailableFreeSpace < bytes Then Throw New IOException("Not enough free space on " & need.Key & ". Free at least " & Size(bytes) & ", then try again.")
        Next
    End Sub

    Public ReadOnly Property Heading As String
        Get
            Select Case [Step]
                Case ZipInstallStep.Checking
                    Return If(archives.Length = 1, "Checking the ZIP…", "Checking the ZIPs…")
                Case ZipInstallStep.Installing
                    Return "Installing " & If(current?.Name, "") & "…"
                Case ZipInstallStep.Finished
                    Return If(done.Count = 1, done(0).Name & " is installed", done.Count.ToString() & " packs are installed")
            End Select
            Dim left = Remaining
            If left.Length = 0 Then Return If(archives.Length = 1, "This file can't be installed", "These files can't be installed")
            If left.Length > 1 Then Return "Install these " & left.Length.ToString() & " packs?"
            Return Verb(left(0)) & " this " & left(0).Kind & "?"
        End Get
    End Property
    Public ReadOnly Property InstallLabel As String
        Get
            Dim left = Remaining
            Return If(left.Length = 1, Verb(left(0)), "Install " & left.Length.ToString() & " packs")
        End Get
    End Property
    Private Shared Function Verb(offer As PackOffer) As String
        If offer.InstalledVersion Is Nothing Then Return "Install"
        If offer.SameContents OrElse offer.InstalledVersion = "" Then Return "Reinstall"
        Return If(offer.Older OrElse offer.InstalledVersion = offer.Version, "Replace", "Update")
    End Function
    ' "Track · Version 1.0.5 · by GoRacer · 6 layouts · 212 MB"
    Public Shared Function Facts(offer As PackOffer) As String
        If offer.Kind = "" Then Return If(offer.Name = IO.Path.GetFileName(offer.Archive), "", IO.Path.GetFileName(offer.Archive))
        Return String.Join(" · ", {If(offer.Kind = "car", "Car", "Track"), If(offer.Version = "", "", "Version " & offer.Version), If(offer.Author = "", "", "by " & offer.Author),
            If(offer.Layouts = 0, "", offer.Layouts.ToString() & If(offer.Layouts = 1, " layout", " layouts")), If(offer.Bytes = 0, "", Size(offer.Bytes))}.Where(Function(part) part <> ""))
    End Function
    ' What installing it changes for the player.
    Public Function Effect(offer As PackOffer) As String
        If done.Contains(offer) Then Return "Installed" & If(offer.Folder = "", ".", " in " & offer.Folder.Replace("/"c, "\"c) & ".")
        If Not offer.CanInstall OrElse offer.InstalledVersion Is Nothing Then Return ""
        If offer.InstalledVersion = "" Then Return "Your installed copy is damaged. This replaces it."
        If offer.SameContents Then Return "You already have this version. Installing it again restores its files."
        Dim text = If(offer.Older, "You have the newer version " & offer.InstalledVersion & ". This replaces it with " & offer.Version & ".",
            If(offer.InstalledVersion = offer.Version, "You have version " & offer.Version & " with different files. This replaces it.",
                "Updates your version " & offer.InstalledVersion & " to " & offer.Version & "."))
        If offer.Kind = "car" Then Return text
        If Not offer.External Then Return text & " Its layouts that aren't in this ZIP stay."
        Return text & " Replays saved with your version need that version, and your best times on the track may start again."
    End Function
    Private Shared Function Size(bytes As Long) As String
        Return If(bytes >= 1000000000L, (bytes / 1000000000.0).ToString("0.0", Globalization.CultureInfo.InvariantCulture) & " GB", Math.Max(1L, CLng(Math.Ceiling(bytes / 1000000.0))).ToString(Globalization.CultureInfo.InvariantCulture) & " MB")
    End Function
End Class
