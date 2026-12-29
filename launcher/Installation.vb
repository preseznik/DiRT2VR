Public Class PackageManifest
    Public Property Version As String = ""
    Public Property Channel As String = "Stable"
    Public Property Files As New Dictionary(Of String, String)
End Class
Public Class InstallationReceipt
    Public Property Version As Integer = 1
    Public Property ProxyHash As String = ""
End Class
Public Class Installation
    Private ReadOnly context As InstallContext
    Public Sub New(value As InstallContext)
        context = value
    End Sub
    Public Function PayloadHash() As String
        Dim manifest = Files.ReadJson(Of PackageManifest)(IO.Path.Combine(context.ModRoot, "package.json"))
        Const relative As String = "DiRT2VR/payload/d3d11.dll"
        If manifest Is Nothing OrElse manifest.Files Is Nothing OrElse Not manifest.Files.ContainsKey(relative) Then Throw New IOException("Package manifest is missing the VR proxy.")
        Dim payload = IO.Path.Combine(context.GameRoot, relative)
        Files.NoLinks(payload)
        If Files.Hash(payload) <> manifest.Files(relative) Then Throw New IOException("The packaged proxy is damaged. Extract the complete package again.")
        Return manifest.Files(relative)
    End Function
    Public Sub Check()
        context.ValidateGame() : context.RequireClosed()
        Files.NoLinks(context.ModRoot)
        Dim expected = PayloadHash()
        Dim target = IO.Path.Combine(context.GameRoot, "d3d11.dll")
        Files.NoLinks(target)
        If File.Exists(target) Then
            Dim current = Files.Hash(target)
            Dim receiptPath = IO.Path.Combine(context.ModRoot, "installation.json")
            Dim receipt = If(File.Exists(receiptPath), Files.ReadJson(Of InstallationReceipt)(receiptPath), Nothing)
            If current <> expected AndAlso (receipt Is Nothing OrElse receipt.Version <> 1 OrElse current <> receipt.ProxyHash) Then Throw New IOException("Another or modified d3d11.dll already exists in the game folder. DiRT2VR will not overwrite it. Remove that mod using its own instructions first.")
        End If
    End Sub
    Public Sub Setup()
        Check()
        Dim target = IO.Path.Combine(context.GameRoot, "d3d11.dll")
        Dim expected = PayloadHash()
        If Not File.Exists(target) OrElse Files.Hash(target) <> expected Then Files.AtomicWrite(target, File.ReadAllBytes(IO.Path.Combine(context.ModRoot, "payload\d3d11.dll")))
        Files.SaveJson(IO.Path.Combine(context.ModRoot, "installation.json"), New InstallationReceipt With {.ProxyHash = expected})
    End Sub
    Public Sub RemoveProxy()
        context.RequireClosed()
        Call (New PikesCollisionTransaction(context)).Recover()
        Call (New LargeAddressAware(context)).Recover()
        Call (New DesktopSeatTransaction(context)).Recover()
        Call (New DepthOfFieldTransaction(context)).Recover()
        Call (New BloomTransaction(context)).Recover()
        Call (New FilterTransaction(context)).Recover()
        Call (New RoadSheenTransaction(context)).Recover()
        Call (New DirectMenus(context)).Recover()
        Call (New StartupMovies(context)).Recover()
        Call (New LanTransaction(context)).Recover()
        Call (New AssetTransaction(context)).Recover()
        CustomTracks.ExternalSession.Recover(context.GameRoot)
        Dim receiptPath = IO.Path.Combine(context.ModRoot, "installation.json")
        Dim target = IO.Path.Combine(context.GameRoot, "d3d11.dll")
        Files.NoLinks(target) : Files.NoLinks(receiptPath)
        If File.Exists(target) Then
            If Not File.Exists(receiptPath) Then Throw New IOException("The proxy has no ownership receipt. It was preserved.")
            Dim receipt = Files.ReadJson(Of InstallationReceipt)(receiptPath)
            If receipt Is Nothing OrElse receipt.Version <> 1 OrElse Files.Hash(target) <> receipt.ProxyHash Then Throw New IOException("The installed proxy changed outside DiRT2VR. It was preserved.")
            CustomTracks.SafeFiles.DeleteOwned(target)
        End If
        If File.Exists(receiptPath) Then CustomTracks.SafeFiles.DeleteOwned(receiptPath)
    End Sub
End Class

Public Module Worker
    Public Sub Run(context As InstallContext, operation As String, Optional carCode As String = "sti", Optional trackId As String = Nothing, Optional opponents As Integer = 0, Optional opponentCars As String = "same", Optional workId As String = Nothing, Optional postProcessTest As String = Nothing, Optional filterSnapshot As String = Nothing, Optional replayId As String = Nothing, Optional roadSheen As Integer = -1, Optional carGrade As String = "rookie", Optional raceStart As String = "auto")
        DirectRaceStart.Validate(raceStart)
        postProcessTest = If(postProcessTest, If(operation = "prepare" OrElse operation = "prepare-desktop", ButtermilkPostProcess.DefaultProfile(trackId), "normal"))
        ButtermilkPostProcess.Validate(postProcessTest, trackId)
        context.ValidateGame() : context.RequireClosed()
        Select Case operation
            Case "prepare-laa"
                Call (New LargeAddressAware(context)).Prepare()
            Case "setup" : Call (New Installation(context)).Setup()
            Case "install-car"
                Run(context, "recover")
                CustomCars.CarInstallation.Install(context.GameRoot, IO.Path.Combine(CustomCarService.Staging(context, workId), "conversion/install"))
            Case "install-pack"
                Run(context, "recover")
                CustomCars.PackImport.Install(context.GameRoot, IO.Path.Combine(CustomTrackService.Staging(context, workId), "conversion/install"), BuildInfo.Version)
            Case "remove-car"
                Run(context, "recover")
                CustomCars.CarInstallation.Uninstall(context.GameRoot)
            Case "prepare", "prepare-desktop"
                If CustomCars.CarPack.IsCustom(carCode) Then
                    CustomCars.CarPack.RequireMode(trackId, operation <> "prepare-desktop", If(opponents = 0, "practice", "race"), opponents)
                    Run(context, "recover")
                End If
                ' The administrator retry starts from the original files, not from what the first attempt left.
                If CustomTracks.ExternalSession.Pending(context.GameRoot) Then Run(context, "recover")
                CustomTracks.TrackPacks.DiscoverExternal(context.GameRoot, BuildInfo.Version)
                CarGrades.Validate(carGrade)
                Dim preparedConfig As Byte() = Nothing
                If trackId IsNot Nothing AndAlso CarGrades.IsStock(carCode) Then
                    If replayId Is Nothing Then
                        preparedConfig = RaceCatalog.Current.Config(trackId, carCode, opponents, opponentCars, context, carGrade, raceStart)
                    Else
                        Dim savedReplay = ReplaySession.ReadPrepared(context, replayId)
                        carGrade = savedReplay.CarGrade
                        Dim document = savedReplay.EventConfig()
                        CarGrades.ValidateGrid(context, document, carCode, carGrade)
                        preparedConfig = Text.Encoding.UTF8.GetBytes(document.ToString())
                    End If
                End If
                Dim external = If(CustomTracks.TrackPacks.IsLayout(trackId), CustomTracks.TrackPacks.ForLayout(trackId).External, Nothing)
                Dim externalCar = CustomCars.ExternalCars.Find(carCode)
                Dim prepareCar As Action = Nothing
                If external IsNot Nothing OrElse externalCar IsNot Nothing Then
                    Run(context, "recover")
                    If external IsNot Nothing Then
                        CustomTracks.TrackPacks.ForLayout(trackId).RequireMode(trackId, operation <> "prepare-desktop", If(opponents = 0, "practice", "race"), carCode, opponents, 1, raceStart)
                        ReplayContent.RequireTrackSupport(context, trackId, replayId IsNot Nothing)
                        external.Verify() : external.RequireDependencies(context.GameRoot)
                    End If
                    If externalCar IsNot Nothing Then
                        CustomCars.ExternalCars.RequireMode(externalCar, operation <> "prepare-desktop", If(opponents = 0, "practice", "race"), replayId IsNot Nothing OrElse ReplayPreferences.Load(context).RecordFullReplay)
                        Dim progress As Func(Of Byte(), Byte()) = Nothing
                        If CustomTracks.TrackPacks.Nordschleife.IsLayout(trackId) Then progress = AddressOf NordschleifeProgress.Patch
                        prepareCar = CustomCars.ExternalCars.Plan(context.GameRoot, externalCar, trackId, progress)
                    ElseIf CustomCars.CarPack.IsCustom(carCode) Then
                        prepareCar = CustomCars.CarSession.Plan(context.GameRoot, trackId)
                    End If
                    CustomTracks.ExternalSession.PrepareContent(context.GameRoot, external, trackId, externalCar, race:=opponents > 0, raceStart:=raceStart, vr:=operation <> "prepare-desktop")
                End If
                If CustomTracks.TrackPacks.IsLayout(trackId) Then
                    CustomTracks.TrackPacks.ForLayout(trackId).RequireMode(trackId, operation <> "prepare-desktop", If(opponents = 0, "practice", "race"), carCode, opponents, 1, raceStart)
                    RecoverCustomContent(context)
                    RaceCatalog.Current.ValidateInstalled(context, trackId, carCode)
                    Dim receipt = CustomTracks.TrackPacks.ForLayout(trackId).Read(context.GameRoot, False)
                    CustomTrackService.RequireLauncher(receipt)
                    If opponents > 0 AndAlso Not CustomTracks.TrackPacks.ForLayout(trackId).SupportsRace(receipt, trackId) Then Throw New IOException("Rebuild " & CustomTracks.TrackPacks.ForLayout(trackId).Name & " to update its AI driving paths before starting a Race. Direct practice is still available.")
                End If
                If prepareCar Is Nothing AndAlso CustomCars.CarPack.IsCustom(carCode) Then
                    Dim progress As Func(Of Byte(), Byte()) = Nothing
                    If CustomTracks.TrackPacks.Nordschleife.IsLayout(trackId) Then progress = AddressOf NordschleifeProgress.Patch
                    ' Verify the installed car before the VR transaction adjusts its camera.
                    prepareCar = CustomCars.CarSession.Plan(context.GameRoot, trackId, progress, If(opponents > 0 AndAlso CustomTracks.TrackPacks.Pikes.IsLayout(trackId), raceStart, Nothing))
                End If
                Dim prepareContent As Action = prepareCar
                If prepareContent Is Nothing AndAlso CustomTracks.TrackPacks.IsLayout(trackId) AndAlso external Is Nothing Then
                    Dim progressPatch As Func(Of Byte(), Byte()) = Nothing
                    If CustomTracks.TrackPacks.Nordschleife.IsLayout(trackId) Then progressPatch = AddressOf NordschleifeProgress.Patch
                    prepareContent = Sub() CustomTracks.SessionFiles.Prepare(context.GameRoot, trackId, progressPatch, pikesRaceStart:=If(opponents > 0 AndAlso CustomTracks.TrackPacks.Pikes.IsLayout(trackId), raceStart, Nothing))
                End If
                ' Pikes supplies effects.xml: install it after validation but before
                ' VR modifies it. Other content keeps its existing preparation order.
                Dim contentBeforeVr = operation = "prepare" AndAlso CustomTracks.TrackPacks.Pikes.IsLayout(trackId)
                Dim transaction As New AssetTransaction(context)
                Dim settings = VrSettings.Load(context)
                transaction.Recover() : transaction.Prepare(carCode:=carCode, trackId:=trackId, configOnly:=operation = "prepare-desktop", opponents:=opponents, opponentCars:=opponentCars, preserveChase:=PhotoModeLaunch.PreserveChase(context, settings, operation = "prepare", replayId IsNot Nothing), replay:=If(replayId Is Nothing, Nothing, ReplaySession.ReadPrepared(context, replayId)), captureReplay:=replayId Is Nothing AndAlso Not CustomCars.CarPack.IsCustom(carCode), recordReplay:=ReplayPreferences.Load(context).RecordFullReplay AndAlso Not CustomCars.CarPack.IsCustom(carCode), carGrade:=carGrade, preparedConfig:=preparedConfig, raceStart:=raceStart, prepareContent:=If(contentBeforeVr, prepareContent, Nothing))
                If Not contentBeforeVr Then prepareContent?.Invoke()
                ' Layer exposure after VR motion-blur changes; recover in the reverse order.
                If CustomTracks.TrackPacks.IsLayout(trackId) Then Call (New ButtermilkPostProcess(context)).Prepare(postProcessTest, trackId)
            Case "prepare-lan"
                Call (New LanTransaction(context)).Prepare()
            Case "prepare-road-sheen"
                Call (New RoadSheenTransaction(context)).Prepare(trackId, roadSheen)
            Case "prepare-pikes"
                Call (New PikesCollisionTransaction(context)).Prepare(trackId)
            Case "prepare-dof"
                ' Loading settings validates the selected track, which may be an External layout.
                CustomTracks.TrackPacks.DiscoverExternal(context.GameRoot, BuildInfo.Version)
                Call (New DepthOfFieldTransaction(context)).PrepareForCar(trackId, carCode, VrSettings.Load(context).TrackDepthOfField)
            Case "prepare-bloom"
                Call (New BloomTransaction(context)).Prepare()
            Case "prepare-seat"
                CustomTracks.TrackPacks.DiscoverExternal(context.GameRoot, BuildInfo.Version)
                Call (New DesktopSeatTransaction(context)).Prepare()
            Case "prepare-filter"
                FilterLaunch.Prepare(context, filterSnapshot)
            Case "prepare-profile"
                Call (New LanTransaction(context)).Prepare(offlineProfile:=True)
            Case "prepare-movies"
                Call (New StartupMovies(context)).Prepare()
            Case "prepare-direct-menus", "prepare-direct-menus-movies", "prepare-direct-photo-menus", "prepare-direct-photo-menus-movies", "prepare-photo-menus", "prepare-photo-menus-movies"
                ' Assets were verified during event preparation; custom-session
                ' overlays (e.g. Nordschleife progress) are already active here.
                If replayId IsNot Nothing Then
                    ' The replay's race start is checked against its track, which may be an External layout.
                    CustomTracks.TrackPacks.DiscoverExternal(context.GameRoot, BuildInfo.Version)
                    ReplaySession.ReadPrepared(context, replayId, verifyContent:=False)
                End If
                Dim directSession = operation.StartsWith("prepare-direct-", StringComparison.Ordinal)
                Call (New DirectMenus(context)).Prepare(operation.EndsWith("-movies", StringComparison.Ordinal), savedReplay:=replayId IsNot Nothing, recordReplay:=If(directSession, ReplaySession.RecordingEnabled(context), True), directSession:=directSession, photoMode:=operation.Contains("photo", StringComparison.Ordinal))
            Case "recover"
                Call (New PikesCollisionTransaction(context)).Recover()
                Call (New LargeAddressAware(context)).Recover()
                Call (New DesktopSeatTransaction(context)).Recover()
                Call (New DepthOfFieldTransaction(context)).Recover()
                Call (New BloomTransaction(context)).Recover()
                Call (New FilterTransaction(context)).Recover()
                Call (New RoadSheenTransaction(context)).Recover()
                Call (New ButtermilkPostProcess(context)).Recover()
                RecoverCustomContent(context)
                CustomTracks.PackInstallation.Recover(context.GameRoot)
                CustomCars.CarInstallation.Recover(context.GameRoot)
                Call (New DirectMenus(context)).Recover()
                Call (New StartupMovies(context)).Recover()
                Call (New LanTransaction(context)).Recover()
                Call (New AssetTransaction(context)).Recover()
                CustomTracks.ExternalSession.Recover(context.GameRoot)
            Case "install-custom"
                If CustomTracks.ExternalSession.Pending(context.GameRoot) Then Throw New IOException("Restore original files before installing a track; external content recovery is pending.")
                CustomCars.CarInstallation.Recover(context.GameRoot)
                Call (New DesktopSeatTransaction(context)).Recover()
                Call (New DepthOfFieldTransaction(context)).Recover()
                Call (New BloomTransaction(context)).Recover()
                Call (New FilterTransaction(context)).Recover()
                Call (New RoadSheenTransaction(context)).Recover()
                Call (New ButtermilkPostProcess(context)).Recover()
                RecoverCustomContent(context)
                CustomTracks.PackInstallation.Install(context.GameRoot, IO.Path.Combine(CustomTrackService.Staging(context, workId), "conversion/install"), BuildInfo.Version)
            Case "remove-custom"
                If CustomTracks.ExternalSession.Pending(context.GameRoot) Then Throw New IOException("Restore original files before removing a track; external content recovery is pending.")
                CustomCars.CarInstallation.Recover(context.GameRoot)
                Call (New DesktopSeatTransaction(context)).Recover()
                Call (New DepthOfFieldTransaction(context)).Recover()
                Call (New BloomTransaction(context)).Recover()
                Call (New FilterTransaction(context)).Recover()
                Call (New RoadSheenTransaction(context)).Recover()
                Call (New ButtermilkPostProcess(context)).Recover()
                RecoverCustomContent(context)
                CustomTracks.PackInstallation.Uninstall(context.GameRoot, If(trackId, CustomTracks.AspenPack.Id))
            Case "remove"
                CustomCars.CarInstallation.Recover(context.GameRoot)
                Call (New DesktopSeatTransaction(context)).Recover()
                Call (New DepthOfFieldTransaction(context)).Recover()
                Call (New BloomTransaction(context)).Recover()
                Call (New FilterTransaction(context)).Recover()
                Call (New RoadSheenTransaction(context)).Recover()
                Call (New ButtermilkPostProcess(context)).Recover()
                RecoverCustomContent(context)
                Call (New Installation(context)).RemoveProxy()
            Case Else : Throw New ArgumentException("Unknown file operation.")
        End Select
    End Sub
    Private Sub RecoverCustomContent(context As InstallContext)
        Call (New AssetTransaction(context)).RecoverBeforeCustomContent()
        CustomTracks.SessionFiles.Recover(context.GameRoot)
    End Sub
    Public Sub Invoke(context As InstallContext, operation As String, Optional carCode As String = "sti", Optional trackId As String = Nothing, Optional opponents As Integer = 0, Optional opponentCars As String = "same", Optional quiet As Boolean = False, Optional workId As String = Nothing, Optional postProcessTest As String = Nothing, Optional filterSnapshot As String = Nothing, Optional replayId As String = Nothing, Optional roadSheen As Integer = -1, Optional carGrade As String = "rookie", Optional raceStart As String = "auto")
        Dim start As New ProcessStartInfo(Environment.ProcessPath) With {.UseShellExecute = False, .CreateNoWindow = True}
        For Each arg In {"--worker", operation, "--game", context.GameRoot, "--owner-base", IO.Path.GetDirectoryName(context.UserRoot)}
            start.ArgumentList.Add(arg)
        Next
        If replayId IsNot Nothing Then
            ' The menus steps come after the session's own track files are in place: only the first step checks the originals.
            ReplaySession.ReadPrepared(context, replayId, verifyContent:=Not operation.StartsWith("prepare-direct-", StringComparison.Ordinal))
            start.ArgumentList.Add("--replay-id") : start.ArgumentList.Add(replayId)
        End If
        If workId IsNot Nothing Then
            If operation = "install-car" Then
                CustomCarService.Staging(context, workId)
            Else
                CustomTrackService.Staging(context, workId)
            End If
            start.ArgumentList.Add("--track-work") : start.ArgumentList.Add(workId)
        End If
        If operation = "prepare-road-sheen" Then
            If Not Nordschleife.RoadSheen.Supports(trackId) OrElse roadSheen < 0 OrElse roadSheen > 100 Then Throw New ArgumentException("Invalid road sheen request.")
            start.ArgumentList.Add("--track") : start.ArgumentList.Add(trackId)
            start.ArgumentList.Add("--road-sheen") : start.ArgumentList.Add(roadSheen.ToString(Globalization.CultureInfo.InvariantCulture))
        End If
        If operation = "prepare-filter" Then
            FilterLaunch.SnapshotPath(context, filterSnapshot)
            start.ArgumentList.Add("--filter-snapshot") : start.ArgumentList.Add(filterSnapshot)
        End If
        If operation = "prepare-dof" OrElse operation = "prepare-pikes" Then
            If Not DepthOfFieldTransaction.Supports(trackId) Then Throw New ArgumentException("Invalid Pikes track.")
            start.ArgumentList.Add("--track") : start.ArgumentList.Add(trackId)
            If operation = "prepare-dof" Then
                start.ArgumentList.Add("--car") : start.ArgumentList.Add(carCode)
            End If
        End If
        If operation = "prepare" OrElse operation = "prepare-desktop" Then
            DirectRaceStart.Validate(raceStart)
            start.ArgumentList.Add("--race-start") : start.ArgumentList.Add(raceStart)
            postProcessTest = If(postProcessTest, If(operation = "prepare" OrElse operation = "prepare-desktop", ButtermilkPostProcess.DefaultProfile(trackId), "normal"))
            ButtermilkPostProcess.Validate(postProcessTest, trackId)
            start.ArgumentList.Add("--postprocess-test") : start.ArgumentList.Add(postProcessTest)
            CarGrades.Validate(carGrade)
            start.ArgumentList.Add("--car-grade") : start.ArgumentList.Add(carGrade)
            start.ArgumentList.Add("--opponent-cars") : start.ArgumentList.Add(opponentCars)
            start.ArgumentList.Add("--opponents") : start.ArgumentList.Add(opponents.ToString(Globalization.CultureInfo.InvariantCulture))
            start.ArgumentList.Add("--car") : start.ArgumentList.Add(carCode)
            If trackId IsNot Nothing Then
                start.ArgumentList.Add("--track") : start.ArgumentList.Add(trackId)
            End If
        End If
        If operation = "remove-custom" AndAlso trackId IsNot Nothing Then
            CustomTracks.TrackPacks.Get(trackId)
            start.ArgumentList.Add("--track") : start.ArgumentList.Add(trackId)
        End If
        If quiet OrElse Environment.GetCommandLineArgs().Contains("--quiet") Then start.ArgumentList.Add("--quiet")
        Dim token = Guid.NewGuid().ToString("N")
        Dim resultPath = WorkerFailure.ResultPath(context, token)
        start.ArgumentList.Add("--worker-result") : start.ArgumentList.Add(token)
        Dim attempts As New List(Of WorkerFailure)
        Try
            For Each elevated In {False, True}
                ' Pre-create under the owning user; the elevated worker replaces only this result.
                Files.SaveJson(resultPath, New WorkerFailure)
                If elevated Then
                    ' Only this fixed-purpose worker elevates; it never starts the game.
                    start.UseShellExecute = True : start.Verb = "runas" : start.WindowStyle = ProcessWindowStyle.Hidden
                    start.ArgumentList.Add("--worker-elevated")
                End If
                Dim exitCode As Integer
                Try
                    Using child = Process.Start(start)
                        child.WaitForExit() : exitCode = child.ExitCode
                    End Using
                Catch ex As ComponentModel.Win32Exception
                    Dim failure = WorkerFailure.FromException(operation, elevated, ex)
                    failure.ExitCode = ex.NativeErrorCode : attempts.Add(failure)
                    Throw New IOException(WorkerFailure.FailureMessage(context, attempts), ex)
                End Try
                If exitCode = 0 Then Return
                attempts.Add(WorkerFailure.ReadResult(resultPath, operation, elevated, exitCode))
                If elevated OrElse exitCode <> 5 Then Throw New IOException(WorkerFailure.FailureMessage(context, attempts))
            Next
        Finally
            Try
                File.Delete(resultPath)
            Catch
                ' Preserve the operation's result if temporary-report cleanup fails.
            End Try
        End Try
    End Sub
End Module
