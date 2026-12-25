Imports System.IO.MemoryMappedFiles

Public Class SessionStatus
    Public Property State As String = ""
    Public Property Message As String = ""
    Public Property ProcessId As Integer
    Public Property StartupFocus As String = ""
    Public Property DisplayWarning As String = ""
    Public Property UpdatedUtc As DateTime = DateTime.UtcNow
    Public Property ErrorDetails As String = ""
    Public Property StartupMessage As String = ""
    Public Property GameWindowReady As Boolean
    Public Sub Save(path As String)
        Files.NoLinks(path)
        Directory.CreateDirectory(IO.Path.GetDirectoryName(path))
        Dim temporary = path & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            Using stream As New FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                System.Text.Json.JsonSerializer.Serialize(stream, Me, Files.JsonOptions)
                stream.Flush(True)
            End Using
            ' Move-overwrite can fail with an open reader even when it shares deletion.
            ' Replace supports polling readers and preserves the existing file's ACL.
            If File.Exists(path) Then
                File.Replace(temporary, path, Nothing)
            Else
                File.Move(temporary, path)
            End If
        Finally
            If File.Exists(temporary) Then File.Delete(temporary)
        End Try
    End Sub
    Public Shared Function Read(path As String) As SessionStatus
        Try
            ' Readers must allow the session's atomic rename while polling on Windows.
            Using stream As New FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                Return System.Text.Json.JsonSerializer.Deserialize(Of SessionStatus)(stream, Files.JsonOptions)
            End Using
        Catch ex As FileNotFoundException
            Return Nothing
        Catch ex As DirectoryNotFoundException
            Return Nothing
        Catch ex As IOException When (ex.HResult And &HFFFF) = 32 OrElse (ex.HResult And &HFFFF) = 33
            ' Replace briefly holds the new file exclusively; try again next poll.
            Return Nothing
        End Try
    End Function
    Public Function FailureDescription(gameRunning As Boolean) As String
        ' Older sessions embedded a process-state claim in their saved error message.
        Dim detail = Message.Replace("DiRT 2 is still running. Close it, then use Restore original files.", "").Trim()
        Return "Previous launch failed: " & detail & If(gameRunning, Environment.NewLine & "DiRT 2 is running. Close it before restoring original files.", "")
    End Function
End Class
Public Class HeadsetStatus
    Public Property RefreshHz As String = ""
    ' Recommended per-eye size, the basis of VR render scale.
    Public Property EyeWidth As Integer
    Public Property EyeHeight As Integer
    Public Property UpdatedUtc As DateTime = DateTime.UtcNow
    Public Shared Function LastEye(context As InstallContext) As Drawing.Size
        Try
            Dim status = Files.ReadJson(Of HeadsetStatus)(IO.Path.Combine(context.UserRoot, "headset.json"))
            If status IsNot Nothing AndAlso status.EyeWidth > 0 AndAlso status.EyeHeight > 0 Then Return New Drawing.Size(status.EyeWidth, status.EyeHeight)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is Text.Json.JsonException
        End Try
        Return Drawing.Size.Empty
    End Function
End Class
Public Class Session
    Private ReadOnly context As InstallContext
    Private ReadOnly settings As VrSettings
    Private ReadOnly driving As DrivingControls
    Private ReadOnly replayControls As ReplayControls
    Private ReadOnly lanJoinTarget As String
    Private focusStatus As String = ""
    Private displayWarning As String = ""
    Private startupMessage As String = ""
    Private gameWindowReady As Boolean
    Private desktopBounds As Drawing.Rectangle?
    Private customTrack As Boolean
    Private postProcessTest As String = "normal"
    Private chosenEvent As NextEvent
    Private profile As ProfileSession
    Private filterSnapshot As String
    ' Controller rumble's telemetry for this launch (GraphicsTransaction.Telemetry).
    Private rumbleTelemetry As RumbleTelemetry
    Private ReadOnly replayId As String
    Private preparedReplay As PreparedReplay
    Private ReadOnly vrLayerBypasses As New List(Of VrLayerBypass)()
    Public Sub New(value As InstallContext, Optional multiplayer As Boolean = False, Optional joinTarget As String = Nothing, Optional savedReplayId As String = Nothing)
        context = value
        CustomTracks.TrackPacks.DiscoverExternal(context.GameRoot, BuildInfo.Version)
        settings = VrSettings.Load(context)
        Dim custom = CustomTrackPreferences.Load(context)
        If custom.Enabled AndAlso savedReplayId Is Nothing Then
            If multiplayer OrElse joinTarget IsNot Nothing Then Throw New IOException("Turn CUSTOM tracks off before starting LAN multiplayer.")
            customTrack = True
            custom.ApplyTo(settings)
            postProcessTest = If(custom.ForPack(custom.SelectedPackId).PostProcessTest, ButtermilkPostProcess.DefaultProfile(settings.TrackId))
        End If
        If savedReplayId Is Nothing AndAlso CustomCarPreferences.Load(context).Enabled Then
            If multiplayer OrElse joinTarget IsNot Nothing Then Throw New IOException("Turn CUSTOM cars off before starting LAN multiplayer.")
            settings.CarCode = CustomCarService.SelectedCode(context)
        End If
        If savedReplayId Is Nothing Then settings.CarLivery = CarLiveries.ChosenFor(context, settings.CarCode) : settings.AiLiverySeed = CarLiveries.NewSeed()
        replayId = savedReplayId
        If replayId IsNot Nothing Then
            Dim library As New ReplayLibrary(context)
            Dim replay = library.RequireOwned(library.PathFor(replayId))
            settings.TrackId = replay.Content.TrackId : settings.CarCode = replay.Content.Cars(0)
            Dim opponents = CarLiveries.OpponentCount(replay.EventConfig())
            settings.LaunchMode = If(opponents = 0, "practice", "race")
            ' A practice drive keeps the saved number, as a live one does: settings allow only one to seven.
            If opponents > 0 Then settings.Opponents = opponents
            settings.Laps = replay.Laps
            settings.RaceStart = replay.RaceStart
            settings.CarGrade = replay.CarGrade
            settings.CarLivery = If(replay.CarLivery, "")
            settings.AiLiverySeed = If(replay.AiLiverySeed, 0)
            customTrack = CustomTracks.TrackPacks.IsLayout(settings.TrackId)
            postProcessTest = ButtermilkPostProcess.DefaultProfile(settings.TrackId)
        End If
        replayControls = ReplayControls.Load(context)
        driving = replayControls.Combined(DrivingControls.Load(context))
        If joinTarget IsNot Nothing Then lanJoinTarget = LanBrowser.ParseEndpoint(joinTarget).ToString()
        If multiplayer OrElse joinTarget IsNot Nothing Then settings.LaunchMode = "lan"
    End Sub
    Private Sub Status(state As String, Optional message As String = "", Optional failure As Exception = Nothing)
        Dim value As New SessionStatus With {.State = state, .Message = message & If(displayWarning = "", "", " " & displayWarning), .ProcessId = Environment.ProcessId, .StartupFocus = focusStatus, .DisplayWarning = displayWarning, .ErrorDetails = If(settings.LoggingEnabled AndAlso failure IsNot Nothing, failure.ToString(), ""), .StartupMessage = startupMessage, .GameWindowReady = gameWindowReady}
        value.Save(IO.Path.Combine(context.UserRoot, "session.json"))
    End Sub
    Private Sub Progress(message As String, Optional state As String = "Preparing")
        startupMessage = message
        Status(state, message)
    End Sub
    Public Sub Run(Optional vr As Boolean = True, Optional lanVr As Boolean = False)
        DirectRaceStart.Resolve(settings) ' Reject unsupported explicit choices before preparing any files.
        If customTrack Then CustomTracks.TrackPacks.ForLayout(settings.TrackId).RequireMode(settings.TrackId, vr, settings.LaunchMode, settings.CarCode, settings.GridOpponents, settings.SessionLaps, DirectRaceStart.Resolve(settings))
        If settings.DirectMode Then ReplayContent.RequireTrackSupport(context, settings.TrackId, replayId IsNot Nothing)
        If CustomCars.CarPack.IsCustom(settings.CarCode) Then
            CustomCars.CarPack.RequireMode(settings.TrackId, vr, settings.LaunchMode, settings.GridOpponents)
            If replayId IsNot Nothing Then Throw New IOException("Custom-car replay playback is not yet supported.")
        End If
        Dim externalCar = CustomCars.ExternalCars.Find(settings.CarCode)
        If externalCar IsNot Nothing Then CustomCars.ExternalCars.RequireMode(externalCar, vr, settings.LaunchMode, replayId IsNot Nothing OrElse ReplayPreferences.Load(context).RecordFullReplay)
        ButtermilkPostProcess.Validate(postProcessTest, settings.TrackId)
        Using guard As New Mutex(False, "Global\DiRT2VR.Session")
            Dim held As Boolean
            Try
                held = guard.WaitOne(0)
            Catch ex As AbandonedMutexException
                held = True
            End Try
            If Not held Then Throw New IOException("A DiRT2VR session or recovery is already running.")
            Dim graphics As New GraphicsTransaction(context)
            Try
                Progress("Checking the game installation…", "Checking")
                Dim runtime As VrRuntimeInfo = Nothing
                If vr AndAlso (settings.LaunchMode <> "lan" OrElse lanVr) Then
                    context.ValidateGame() : context.RequireClosed()
                    Progress(If(settings.RuntimeMode = "ask", "Choose a VR runtime to continue…", "Finding the selected VR runtime…"), "Choosing runtime")
                    runtime = VrRuntime.Choose(context, settings)
                    If runtime Is Nothing Then
                        Status("Ready", "VR launch cancelled")
                        Return
                    End If
                    ' Keep the effective runtime in this session's diagnostic snapshot.
                    ' Remember() writes only the saved choice, never these temporary settings.
                    settings.Runtime = runtime.ManifestPath : settings.RuntimeMode = runtime.Mode
                End If
                If replayId IsNot Nothing Then
                    Progress("Checking replay cars and track…", "Checking")
                    Dim library As New ReplayLibrary(context)
                    preparedReplay = library.Prepare(library.PathFor(replayId))
                    Files.SaveJson(IO.Path.Combine(preparedReplay.Folder, "event.json"), preparedReplay.Manifest)
                End If
                Progress("Checking the player profile…", "Checking")
                profile = New ProfileSession(context)
                Progress("Checking graphics settings…", "Checking")
                filterSnapshot = FilterLaunch.Create(context, settings, vr AndAlso (settings.LaunchMode <> "lan" OrElse lanVr))
                Do
                    Progress("Checking the game installation and selected content…", "Checking")
                    context.ValidateGame() : context.RequireClosed()
                    If settings.DirectMode Then PrototypeTrack.ValidateMode(settings.TrackId, settings.LaunchMode, vr)
                    ' Preserve desktop behavior for older LAN quick-launch commands; VR is an explicit choice.
                    If settings.LaunchMode = "lan" Then vr = vr AndAlso lanVr
                    desktopBounds = Nothing
                    If Not vr Then
                        Progress("Restoring files from any interrupted session…", "Restoring")
                        graphics.Recover() : Worker.Invoke(context, "recover")
                        Progress("Checking graphics files…", "Checking")
                        FilterLaunch.ValidateFiles(context, filterSnapshot)
                        Dim size = DesktopResolutions.Parse(settings.DesktopResolution)
                        Dim modes As List(Of DisplayMode) = Nothing
                        If settings.BorderlessDesktop Then
                            desktopBounds = New Drawing.Rectangle(0, 0, GetSystemMetrics(0), GetSystemMetrics(1))
                            If desktopBounds.Value.IsEmpty Then Throw New IOException("The primary display is unavailable.")
                            size = desktopBounds.Value.Size
                        ElseIf Not size.IsEmpty Then
                            modes = DesktopResolutions.Modes()
                            If Not DesktopResolutions.Offered(modes, DesktopResolutions.Desktop()).Contains(size) Then
                                displayWarning = $"Your main display doesn't offer {size.Width} × {size.Height}, so the game's own resolution is used. Choose another under Graphics → Main → Desktop."
                                size = Drawing.Size.Empty
                            End If
                        End If
                        rumbleTelemetry = Nothing
                        If File.Exists(context.GraphicsPath) OrElse settings.BorderlessDesktop Then
                            Progress("Applying desktop graphics settings…")
                            graphics.PrepareDesktop(size.Width, size.Height, settings.DesktopVSync, settings, modes)
                            rumbleTelemetry = graphics.Telemetry
                        Else
                            ' Let a first Normal Launch create its graphics file; apply the preference on the next session.
                            displayWarning = "Run the game once to create graphics settings; desktop VSync and resolution will apply on your next launch."
                        End If
                        Dim returnToMenus = RunDesktop()
                        Status("Restoring") : graphics.Recover() : Worker.Invoke(context, "recover")
                        If returnToMenus Then
                            PrepareReturn()
                            Continue Do
                        End If
                        Status("Ready", "Desktop session ended")
                        Return
                    End If
                    If Not File.Exists(context.GraphicsPath) Then Throw New IOException("Run DiRT 2 normally once to create graphics settings.")
                    Progress("Restoring files from any interrupted session…", "Restoring")
                    graphics.Recover() : Worker.Invoke(context, "recover")
                    Progress("Checking graphics files…", "Checking")
                    FilterLaunch.ValidateFiles(context, filterSnapshot)
                    Progress("Preparing VR support…")
                    Worker.Invoke(context, "setup")
                    settings.HeadsetEye = HeadsetStatus.LastEye(context)
                    Dim logFolder = CreateSessionLog(True)
                    If Not ProbeRuntime(logFolder, runtime) Then
                        Progress("Restoring session files…", "Restoring")
                        graphics.Recover() : Worker.Invoke(context, "recover")
                        Status("Ready", "VR launch cancelled")
                        Return
                    End If
                    Dim channel = "Local\DiRT2VR.Input." & Guid.NewGuid().ToString("N")
                    Using mapping = MemoryMappedFile.CreateNew(channel, 16), view = mapping.CreateViewAccessor(), seat As New SeatChannel(context, settings)
                        view.Write(0, &H32565244) : view.Write(4, 1) : view.Write(8, 0UI) : view.Write(12, 0UI)
                        Dim start = VrStartInfo(context, settings, channel, logFolder, lanJoinTarget, vrLayerBypasses)
                        start.Environment("DIRT2VR_SEAT_CHANNEL") = seat.Name
                        DirectRaceDifficulty.Configure(start, settings)
                        DirectRaceStart.Configure(start, settings)
                        CarSetup.Configure(start, settings)
                        CarGrades.Configure(start, settings)
                        Progress(If(settings.DirectMode, "Preparing the selected track and cars…", "Preparing game files…"))
                        If settings.DirectMode Then
                            Worker.Invoke(context, "prepare", settings.CarCode, settings.TrackId, settings.GridOpponents, settings.OpponentCars, postProcessTest:=postProcessTest, replayId:=PreparedReplayId(), carGrade:=settings.CarGrade, raceStart:=DirectRaceStart.Resolve(settings))
                            start.ArgumentList.Add("-demo")
                            start.ArgumentList.Add(New AssetTransaction(context).PracticeConfig())
                            start.Environment("DIRT2VR_DIRECT_PRACTICE") = "1"
                            start.Environment("DIRT2VR_LAPS") = settings.SessionLaps.ToString(Globalization.CultureInfo.InvariantCulture)
                        ElseIf settings.LaunchMode = "lan" Then
                            ' The LAN race start checks game files: keep them original and
                            ' remove motion blur and head camera shake in memory (ProJict 8ac0f636).
                            start.Environment("DIRT2VR_LAN_MEMORY") = "1"
                        Else
                            Worker.Invoke(context, "prepare")
                        End If
                        ' After preparation, as on desktop: an external car's livery rows exist only in the session database.
                        CarLiveries.Configure(start, context, settings)
                        CarLiveries.ConfigureOpponents(start, context, settings)
                        Progress("Applying VR graphics settings…")
                        graphics.Prepare(settings, rumble:=True)
                        rumbleTelemetry = graphics.Telemetry
                        Progress("Preparing the player profile…")
                        profile.Configure(start, settings.LaunchMode = "lan")
                        profile.Prepare(settings.LaunchMode = "lan")
                        ' LAN validates states.bin against the game's original checksum.
                        PrepareMenus(True)
                        Dim returnToMenus As Boolean
                        Using input As New ControllerInput(context), machine As New BindingMachine(settings.Bindings)
                            Dim counts As UInteger() = {0UI, 0UI}
                            AddHandler input.StateChanged, Sub(sample)
                                For Each action In machine.Update(sample)
                                    If action > 1 OrElse Not ControllerInput.GameFocused() OrElse seat.ConsumesShortcut(sample, action) Then Continue For
                                    counts(action) = CUInt((CLng(counts(action)) + 1) And &HFFFFFFFFL)
                                    view.Write(8 + action * 4, counts(action))
                                Next
                            End Sub
                            returnToMenus = WaitForGame(start, Sub()
                                input.Poll()
                                seat.Poll(input.Snapshot(), ControllerInput.GameFocused())
                            End Sub)
                            profile.ConfirmStartup(settings.LaunchMode = "lan")
                        End Using
                        Status("Restoring")
                        graphics.Recover() : Worker.Invoke(context, "recover")
                        If returnToMenus Then
                            PrepareReturn()
                            Continue Do
                        End If
                    End Using
                    Status("Ready", "Original files restored")
                    Exit Do
                Loop
            Catch ex As Exception
                Dim message = ex.Message
                If Not context.GameRunning() Then
                    Try : Progress("Restoring session files after a startup error…", "Restoring")
                    Catch
                        ' A progress-write failure must not prevent recovery.
                    End Try
                    Try
                        graphics.Recover()
                    Catch recovery As Exception
                        message &= Environment.NewLine & recovery.Message
                    End Try
                    Try
                        Worker.Invoke(context, "recover")
                    Catch recovery As Exception
                        message &= Environment.NewLine & recovery.Message
                    End Try
                Else
                    message &= Environment.NewLine & "DiRT 2 is still running. Close it, then use Restore original files."
                End If
                Status("Failed", message, ex)
                Throw New IOException(message, ex)
            Finally
                If preparedReplay IsNot Nothing AndAlso Not context.GameRunning() Then
                    Try : preparedReplay.Dispose()
                    Catch cleanup As Exception : Console.Error.WriteLine("Replay temporary files retained: " & cleanup.Message)
                    End Try
                End If
                If filterSnapshot IsNot Nothing Then
                    Try
                        File.Delete(FilterLaunch.SnapshotPath(context, filterSnapshot))
                    Catch ex As IOException
                        ' An interrupted snapshot is harmless; never obscure recovery errors.
                    Catch ex As UnauthorizedAccessException
                    End Try
                End If
                guard.ReleaseMutex()
            End Try
        End Using
    End Sub
    ' VR particles need Large Address Aware: without it, fake-headset races with particles ran the 32-bit game
    ' down to a 31 MB largest free block and crashed (ProJict fdb66f62), so they apply it for that session.
    ' 3D cinematic replays too: replays then start on the cinematic cameras, and fake-headset replays fell
    ' to a 23 MB block and the GPU hung once (DEVICE_HUNG), against about 50 MB starting in the chase view.
    Public Shared Function UsesLargeAddressAware(settings As VrSettings, vr As Boolean) As Boolean
        Return settings.ExperimentalLaa OrElse (vr AndAlso (settings.VrParticles OrElse ReplayCameraLaunch.Trackside(settings, vr)))
    End Function
    Public Shared Function VrStartInfo(context As InstallContext, settings As VrSettings, channel As String, logFolder As String, Optional joinTarget As String = Nothing, Optional layerBypasses As IReadOnlyList(Of VrLayerBypass) = Nothing) As ProcessStartInfo
        ' Both factories clear inherited experiments before setting their explicit launch flags.
        Dim start = If(settings.LaunchMode = "lan", LanSession.StartInfo(context, settings.SkipIntroduction, joinTarget), DesktopStartInfo(context, Nothing, Nothing))
        CustomCarService.ConfigureProcess(start, settings)
        ConfigureVrRenderer(start, settings, channel, logFolder, layerBypasses)
        Return start
    End Function
    Friend Shared Sub ConfigureVrRenderer(start As ProcessStartInfo, settings As VrSettings, channel As String, logFolder As String, layerBypasses As IReadOnlyList(Of VrLayerBypass))
        For Each name In {"ACTIVE", "REPLAY_PROBE", "INNER_REPLAY", "CONTINUOUS_REPLAY", "HEADSET", "INTERACTIVE", "WIDE_VISIBILITY", "AUTO_COCKPIT"}
            start.Environment("DIRT2VR_" & name) = "1"
        Next
        start.Environment("DIRT2VR_CAPTURE_DIAGNOSTICS") = "0"
        start.Environment("DIRT2VR_CAPTURE_REQUESTS") = If(Environment.GetCommandLineArgs().Contains("--diagnostic-capture"), "1", "0")
        start.Environment("DIRT2VR_TEST_MESSAGES") = If(Environment.GetCommandLineArgs().Contains("--diagnostic-capture"), "1", "0")
        start.Environment("DIRT2VR_WATER_REFLECTIONS") = "1"
        start.Environment("DIRT2VR_SHADOWS") = If(settings.VrShadows, "1", "0")
        start.Environment("DIRT2VR_SHADOW_DETAIL_DISTANCE") = settings.VrShadowDetailDistance.ToString(Globalization.CultureInfo.InvariantCulture)
        DesktopShadows.Configure(start, settings)
        SteeringAnimationLaunch.Configure(start, settings)
        ChaseCameraLaunch.Configure(start, settings)
        BackgroundPlayLaunch.Configure(start, settings)
        start.Environment("DIRT2VR_EXTENDED_VIEWS") = If(settings.VrExtendedViews, "1", "0")
        start.Environment("DIRT2VR_TRAILER_MENUS") = If(settings.VrTrailerMenus, "1", "0")
        start.Environment("DIRT2VR_PERFORMANCE_DISPLAY") = If(settings.VrPerformanceDisplay, "1", "0")
        start.Environment("DIRT2VR_PADDOCK_ZOOM") = If(settings.VrTrailerMenus AndAlso settings.VrPaddockZoom, "1", "0")
        ReplayCameraLaunch.Configure(start, settings)
        start.Environment("DIRT2VR_TRACE_LIGHTS") = "0"
        start.Environment("DIRT2VR_WORLD_SCALE") = "1"
        ' The headset image always uses the runtime's recommended size (ProJict ec0902fe).
        start.Environment("DIRT2VR_HEADSET_SCALE") = "1"
        start.Environment("DIRT2VR_SCENE_SIZE") = $"{settings.RenderWidth}x{settings.RenderHeight}"
        start.Environment("DIRT2VR_FOV_SCALE") = (settings.FieldOfView / 100.0).ToString(Globalization.CultureInfo.InvariantCulture)
        start.Environment("DIRT2VR_HUD_FOLLOW") = If(settings.HudFollowView, "1", "0")
        start.Environment("DIRT2VR_HUD_DISTANCE") = settings.HudDistance.ToString(Globalization.CultureInfo.InvariantCulture)
        start.Environment("DIRT2VR_HUD_HIDE") = settings.HiddenHudElements.ToString(Globalization.CultureInfo.InvariantCulture)
        start.Environment("DIRT2VR_HEAD_SOUND") = If(settings.VrHeadSound, "1", "0")
        ConfigureLogging(start, logFolder)
        If Not String.IsNullOrEmpty(channel) Then start.Environment("DIRT2VR_INPUT_CHANNEL") = channel
        start.Environment("DIRT2VR_KEYS") = $"{settings.ToggleKey}:{settings.ToggleModifiers},{settings.RecenterKey}:{settings.RecenterModifiers}"
        start.Environment("XR_RUNTIME_JSON") = settings.Runtime
        If layerBypasses IsNot Nothing Then VrApiLayers.Configure(start, layerBypasses)
    End Sub
    ' Return to menus, or start the event chosen with Next event in the game.
    Private Sub PrepareReturn()
        customTrack = False
        If chosenEvent Is Nothing Then
            settings.LaunchMode = "menus"
        Else
            chosenEvent.ApplyTo(settings) : chosenEvent = Nothing
            settings.CarLivery = CarLiveries.ChosenFor(context, settings.CarCode) : settings.AiLiverySeed = CarLiveries.NewSeed()
            postProcessTest = "normal"
        End If
    End Sub
    Private Function RunDesktop() As Boolean
        AnisotropicFiltering.RequireDesktopRenderer(context, settings)
        DesktopShadows.RequireDesktopRenderer(context, settings)
        FlashbackLaunch.RequireDesktopRenderer(context, settings)
        SteeringAnimationLaunch.RequireDesktopRenderer(context, settings)
        ChaseCameraLaunch.RequireDesktopRenderer(context, settings)
        BackgroundPlayLaunch.RequireDesktopRenderer(context, settings)
        If PhotoModeLaunch.Eligible(context, settings, False, replayId IsNot Nothing) OrElse driving.RequiresNativeHooks OrElse FlashbackLaunch.Enabled(settings) OrElse settings.VrSteeringAnimation OrElse settings.ChaseFreeLook OrElse settings.KeepRunningUnfocused OrElse settings.DesktopAnisotropy <> 0 OrElse settings.DesktopShadowDistance <> 0 Then
            Progress("Preparing game support…")
            Worker.Invoke(context, "setup")
        End If
        If settings.LaunchMode = "lan" Then
            Progress("Preparing LAN multiplayer…")
            Dim lanStart = LanSession.StartInfo(context, settings.SkipIntroduction, lanJoinTarget)
            ConfigureLogging(lanStart, CreateSessionLog(False))
            Progress("Preparing the player profile…")
            profile.Configure(lanStart, True)
            profile.Prepare(True)
            WaitForGame(lanStart)
            profile.ConfirmStartup(True)
            Return False
        End If
        Dim config As String = Nothing
        Dim logFolder As String = CreateSessionLog(False)
        If settings.DirectMode Then
            ' Human control is enabled by the DX11 proxy; desktop rendering settings
            ' stay untouched rather than silently running an AI-driven DX9 session.
            If Not File.Exists(context.GraphicsPath) Then Throw New IOException("Run DiRT 2 normally once before using Direct practice or Race.")
            Dim document = XmlPatches.Read(File.ReadAllBytes(context.GraphicsPath))
            Dim dx = TryCast(document.SelectSingleNode("/hardware_settings_config/graphics_card/directx"), Xml.XmlElement)
            If dx Is Nothing OrElse Not String.Equals(dx.GetAttribute("forcedx9"), "false", StringComparison.OrdinalIgnoreCase) Then Throw New IOException("Desktop Direct practice and Race require the game's DX11 renderer (forcedx9=false). Use Game menus for normal DX9 play.")
            Progress("Preparing game support…")
            Worker.Invoke(context, "setup")
            Progress("Preparing the selected track and cars…")
            Worker.Invoke(context, "prepare-desktop", settings.CarCode, settings.TrackId, settings.GridOpponents, settings.OpponentCars, postProcessTest:=postProcessTest, replayId:=PreparedReplayId(), carGrade:=settings.CarGrade, raceStart:=DirectRaceStart.Resolve(settings))
            config = New AssetTransaction(context).PracticeConfig()
        End If
        Dim start = DesktopStartInfo(context, config, logFolder)
        CustomCarService.ConfigureProcess(start, settings)
        If FlashbackLaunch.Enabled(settings) OrElse settings.VrSteeringAnimation Then ConfigureLogging(start, logFolder)
        Progress("Preparing the player profile…")
        profile.Configure(start, False)
        profile.Prepare(False)
        PrepareMenus(False)
        If config IsNot Nothing Then start.Environment("DIRT2VR_LAPS") = settings.SessionLaps.ToString(Globalization.CultureInfo.InvariantCulture)
        DirectRaceDifficulty.Configure(start, settings)
        DirectRaceStart.Configure(start, settings)
        CarSetup.Configure(start, settings)
        CarGrades.Configure(start, settings)
        CarLiveries.Configure(start, context, settings)
        CarLiveries.ConfigureOpponents(start, context, settings)
        ' Direct sessions run the DLL, so the seat panel can adjust the desktop cockpit.
        Using seat = If(config IsNot Nothing, New SeatChannel(context, settings, desktopMode:=True), Nothing), input = If(config IsNot Nothing, New ControllerInput(context), Nothing)
            If seat IsNot Nothing Then
                start.Environment("DIRT2VR_SEAT_CHANNEL") = seat.Name : start.Environment("DIRT2VR_DESKTOP_SEAT") = "1"
            End If
            Dim returnToMenus = WaitForGame(start, If(seat Is Nothing, Nothing, Sub()
                                                                               input.Poll()
                                                                               seat.Poll(input.Snapshot(), ControllerInput.GameFocused())
                                                                           End Sub))
            profile.ConfirmStartup(False)
            Return returnToMenus
        End Using
    End Function
    Private Function PreparedReplayId() As String
        Return If(settings.DirectMode AndAlso preparedReplay IsNot Nothing, IO.Path.GetFileName(preparedReplay?.Folder), Nothing)
    End Function
    Private Sub PrepareMenus(vr As Boolean)
        Dim photoMode = PhotoModeLaunch.Eligible(context, settings, vr, replayId IsNot Nothing)
        If settings.DirectMode Then
            Progress("Preparing game menus…")
            Dim operation = If(photoMode, "prepare-direct-photo-menus", "prepare-direct-menus") & If(settings.SkipStartupMovies, "-movies", "")
            Worker.Invoke(context, operation, replayId:=PreparedReplayId())
        ElseIf photoMode Then
            Progress("Preparing game menus…")
            Worker.Invoke(context, If(settings.SkipStartupMovies, "prepare-photo-menus-movies", "prepare-photo-menus"))
        ElseIf settings.SkipStartupMovies AndAlso settings.LaunchMode <> "lan" Then
            Progress("Preparing startup movies…")
            Worker.Invoke(context, "prepare-movies")
        End If
    End Sub
    Public Shared Function DesktopStartInfo(context As InstallContext, config As String, logFolder As String) As ProcessStartInfo
        Dim start As New ProcessStartInfo(IO.Path.Combine(context.GameRoot, "dirt2.exe")) With {.UseShellExecute = False, .WorkingDirectory = context.GameRoot}
        For Each name In start.Environment.Keys.Where(Function(k) k.StartsWith("DIRT2VR_", StringComparison.OrdinalIgnoreCase)).ToArray()
            start.Environment.Remove(name)
        Next
        start.Environment("DIRT2VR_ACTIVE") = "0"
        If config IsNot Nothing Then
            start.ArgumentList.Add("-demo") : start.ArgumentList.Add(config)
            start.Environment("DIRT2VR_ACTIVE") = "1"
            start.Environment("DIRT2VR_DESKTOP_PRACTICE") = "1"
            start.Environment("DIRT2VR_DIRECT_PRACTICE") = "1"
            start.Environment("DIRT2VR_CAPTURE_DIAGNOSTICS") = "0"
            start.Environment("DIRT2VR_CAPTURE_REQUESTS") = If(Environment.GetCommandLineArgs().Contains("--diagnostic-capture"), "1", "0")
            start.Environment("DIRT2VR_AUTO_COCKPIT") = If(Environment.GetCommandLineArgs().Contains("--diagnostic-cockpit"), "1", "0")
            start.Environment.Remove("DIRT2VR_PIKES_GRID_RACE")
            ConfigureLogging(start, logFolder)
        End If
        Return start
    End Function
    Private Function WaitForGame(start As ProcessStartInfo, Optional poll As Action = Nothing) As Boolean
        ' Last effect layer for every launch path, LAN included, and on return to
        ' menus. LAN's race start checks 56 game files, none of them the effect,
        ' camera or executable files changed here (ProJict 72e4ce74).
        If filterSnapshot IsNot Nothing Then
            Progress("Applying graphics filters…")
            Worker.Invoke(context, "prepare-filter", filterSnapshot:=filterSnapshot)
        End If
        If Not BloomTransaction.Enabled(settings, start) Then
            Progress("Applying bloom settings…")
            Worker.Invoke(context, "prepare-bloom")
        End If
        If settings.DirectMode AndAlso DepthOfFieldTransaction.Supports(settings.TrackId) Then
            Progress("Applying track graphics settings…")
            Worker.Invoke(context, "prepare-dof", carCode:=settings.CarCode, trackId:=settings.TrackId)
        End If
        ' VR moves the headset eye instead.
        Dim headset = start.Environment.ContainsKey("DIRT2VR_HEADSET") AndAlso start.Environment("DIRT2VR_HEADSET") = "1"
        If Not headset AndAlso DesktopSeatTransaction.Applies(SeatPositions.Load(context, desktop:=True), settings.DesktopCockpitFov) Then
            Progress("Adjusting the cockpit seat…")
            Worker.Invoke(context, "prepare-seat")
        End If
        Progress("Preparing controls and replay settings…")
        PikesPerformance.Configure(context, start, settings)
        NordschleifeProgress.Configure(start, settings)
        PackSounds.Configure(start, settings)
        driving.ConfigureProcess(context, start, start.Environment.ContainsKey("DIRT2VR_HEADSET") AndAlso start.Environment("DIRT2VR_HEADSET") = "1")
        FlashbackLaunch.Configure(start, settings)
        SteeringAnimationLaunch.Configure(start, settings)
        ChaseCameraLaunch.Configure(start, settings)
        BackgroundPlayLaunch.Configure(start, settings)
        ForceFeedbackLaunch.Configure(start, settings)
        RumbleLaunch.Configure(start, settings, rumbleTelemetry)
        AnisotropicFiltering.Configure(start, settings)
        GrassLaunch.Configure(start, settings)
        DesktopShadows.Configure(start, settings)
        DistanceBlur.Configure(start, settings)
        ReplayCameraLaunch.Configure(start, settings)
        Dim headsetLaunch = start.Environment.ContainsKey("DIRT2VR_HEADSET") AndAlso start.Environment("DIRT2VR_HEADSET") = "1"
        Dim photoLaunch = PhotoModeLaunch.Eligible(context, settings, headsetLaunch, replayId IsNot Nothing)
        PhotoModeLaunch.Configure(start, photoLaunch, headsetLaunch AndAlso settings.VrPhotoJpeg, headsetLaunch AndAlso settings.VrPhotoCrossEyed)
        If photoLaunch AndAlso Not headsetLaunch Then PhotoModeLaunch.ConfigureLooks(start, context)
        NeuralRendering.Configure(start, context, settings, photoLaunch, headsetLaunch)
        replayControls.ConfigureZoom(start)
        WorldRecords.ConfigureTarget(context, start, settings, replayId IsNot Nothing)
        Dim borderless = If(desktopBounds.HasValue, New BorderlessWindow(context, desktopBounds.GetValueOrDefault()), Nothing)
        Using recording As New ReplaySession(context, settings, start, If(settings.DirectMode, preparedReplay, Nothing)), returnChannel As New DirectReturnChannel(start, settings.DirectMode), resolution As New ResolutionChannel(context, start, settings),
            eventChannel As New NextEventChannel(context, start, settings, settings.DirectMode AndAlso replayId Is Nothing),
            lap As New BestLapChannel(context, start, If(settings.LaunchMode = "practice" AndAlso replayId Is Nothing, settings.TrackId, ""), settings.CarCode, CarGrades.Effective(settings))
            ' Last preparation step: all asset/profile validation has succeeded.
            ' Recovery owns this executable change just like other session files.
            Dim vr = start.Environment.ContainsKey("DIRT2VR_HEADSET") AndAlso start.Environment("DIRT2VR_HEADSET") = "1"
            If settings.DirectMode AndAlso Nordschleife.RoadSheen.Supports(settings.TrackId) AndAlso Not If(vr, settings.VrRoadSheenDefault, settings.DesktopRoadSheenDefault) Then
                Progress("Adjusting road sheen…")
                Worker.Invoke(context, "prepare-road-sheen", trackId:=settings.TrackId, roadSheen:=If(vr, settings.VrRoadSheen, settings.DesktopRoadSheen))
            End If
            If UsesLargeAddressAware(settings, vr) Then
                Progress("Applying compatibility settings…")
                Worker.Invoke(context, "prepare-laa")
            End If
            If settings.DirectMode AndAlso DepthOfFieldTransaction.Supports(settings.TrackId) Then
                Progress("Applying track graphics settings…")
                Worker.Invoke(context, "prepare-pikes", trackId:=settings.TrackId)
            End If
            Dim focus As New StartupFocus(context, vr)
            If ShaderCache.Oversized(ShaderCache.Folders()).Count > 0 Then
                Progress("Clearing DiRT 2's oversized NVIDIA shader cache…")
                ShaderCache.Clear(ShaderCache.Folders())
            End If
            Progress("Starting the game…")
            Using child = Process.Start(start)
                Progress("Waiting for the game window…", "Running")
                Dim seenGame As Boolean
                Dim gameAlive As Boolean = True
                Dim nextProcessCheck = DateTime.MinValue
                Dim deadline = DateTime.UtcNow.AddSeconds(30)
                Do
                    PumpInput()
                    poll?.Invoke()
                    If DateTime.UtcNow >= nextProcessCheck Then
                        ' Readiness is independent of focus permission and its 30-second expiry.
                        If Not gameWindowReady AndAlso GameWindow.Find(IO.Path.Combine(context.GameRoot, "dirt2_game.exe")) <> IntPtr.Zero Then
                            gameWindowReady = True
                            Progress("Game window opened", "Running")
                        End If
                        recording.Poll()
                        If recording.Warning <> "" AndAlso displayWarning <> recording.Warning Then
                            displayWarning = recording.Warning : Status("Running")
                        End If
                        lap.Poll()
                        resolution.Poll()
                        borderless?.Poll()
                        If borderless IsNot Nothing AndAlso borderless.Warning <> "" AndAlso displayWarning <> borderless.Warning Then
                            displayWarning = borderless.Warning : Status("Running")
                            Console.Error.WriteLine(displayWarning)
                        End If
                        focus.Poll()
                        If focusStatus <> focus.Outcome Then
                            focusStatus = focus.Outcome : Status("Running")
                        End If
                        gameAlive = context.GameRunning()
                        seenGame = seenGame Or gameAlive
                        nextProcessCheck = DateTime.UtcNow.AddMilliseconds(250)
                    End If
                    ' GameRunning includes both the bootstrapper and actual game. Avoid
                    ' querying a protected/obsolete child handle while monitoring them.
                    If Not gameAlive AndAlso (seenGame OrElse DateTime.UtcNow > deadline) Then Exit Do
                    Thread.Sleep(8)
                Loop
                If Not seenGame Then Throw New IOException("The game did not start. Check that your normal DiRT 2 installation works.")
                If Not gameWindowReady Then Throw New IOException("DiRT 2 closed during startup before opening the game window. Check the latest session log for details.")
            End Using
            recording.Complete()
            If recording.Warning <> "" Then displayWarning = recording.Warning
            If returnChannel.ProfileLoadFailed Then Throw New IOException("The career could not be loaded for this direct event, or sign-in was canceled. Use Normal Launch to sign in to your usual GFWL profile and confirm it loads. No replacement career was created.")
            chosenEvent = If(returnChannel.Requested, eventChannel.Choice(), Nothing)
            Return returnChannel.Requested
        End Using
    End Function
    Private Function CreateSessionLog(vr As Boolean) As String
        Dim folder = CreateLogFolder(context, settings.LoggingEnabled OrElse (vr AndAlso Environment.GetCommandLineArgs().Contains("--diagnostic-capture")))
        SessionDiagnostics.Save(context, folder, settings, driving, vr)
        Return folder
    End Function
    Public Shared Function CreateLogFolder(context As InstallContext, enabled As Boolean) As String
        If Not enabled Then Return Nothing
        Dim folder = IO.Path.Combine(context.UserRoot, "logs", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"))
        Directory.CreateDirectory(folder)
        Return folder
    End Function
    Public Shared Sub ConfigureLogging(start As ProcessStartInfo, logFolder As String)
        start.Environment("DIRT2VR_LOGGING") = If(logFolder Is Nothing, "0", "1")
        start.Environment.Remove("DIRT2VR_OUTPUT")
        If logFolder IsNot Nothing Then start.Environment("DIRT2VR_OUTPUT") = logFolder
    End Sub
    Public Shared Sub SavePreflightReport(context As InstallContext, report As String, logFolder As String)
        If logFolder IsNot Nothing Then File.WriteAllText(IO.Path.Combine(logFolder, "preflight.txt"), report)
        Dim match = System.Text.RegularExpressions.Regex.Match(report, "(?m)^display_refresh_hz=([0-9.]+)")
        Dim eye = VrResolution.EyeFromReport(report)
        Files.SaveJson(IO.Path.Combine(context.UserRoot, "headset.json"), New HeadsetStatus With {.RefreshHz = If(match.Success, match.Groups(1).Value, ""), .EyeWidth = eye.Width, .EyeHeight = eye.Height})
    End Sub
    <DllImport("user32.dll")>
    Private Shared Function GetSystemMetrics(index As Integer) As Integer
    End Function

    Private Shared Function ConfirmClassic(request As VrLayerRecoveryRequest) As VrLayerRecoveryChoice
        Return VrLayerRecoveryForm.Confirm(request)
    End Function

    Private Shared Sub PumpInput()
        Dim frame As New System.Windows.Threading.DispatcherFrame()
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, New Action(Sub() frame.Continue = False))
        System.Windows.Threading.Dispatcher.PushFrame(frame)
    End Sub

    Private Function ProbeRuntime(logFolder As String, runtime As VrRuntimeInfo) As Boolean
        Dim executable = VrPreflight.VerifiedProbe(context.GameRoot)
        Dim preflight As New VrPreflight(context, runtime, logFolder)
        preflight.Bypasses.AddRange(vrLayerBypasses)
        Dim confirm As Func(Of VrLayerRecoveryRequest, VrLayerRecoveryChoice) = Nothing
        If Not Environment.GetCommandLineArgs().Contains("--quiet") AndAlso Environment.UserInteractive Then
            confirm = Function(request)
                          Progress("Review the VR compatibility prompt to continue…")
                          If settings.ModernInterface Then Return Wpf.LayerWindow.Confirm(request)
                          Return ConfirmClassic(request)
                      End Function
        End If
        If Not preflight.Check(Function(layers)
                                  Progress("Checking the VR headset…")
                                  Return VrPreflight.RunProbe(executable, runtime, layers)
                              End Function, confirm) Then Return False
        vrLayerBypasses.Clear() : vrLayerBypasses.AddRange(preflight.Bypasses)
        SavePreflightReport(context, preflight.Report, Nothing)
        If preflight.Warning <> "" Then displayWarning = (displayWarning & " " & preflight.Warning).Trim()
        ' VR render scale is relative to this headset's recommended eye size.
        settings.HeadsetEye = VrResolution.EyeFromReport(preflight.Report)
        Dim limit = VrResolution.Limit(settings.HeadsetEye, settings.FieldOfView)
        If settings.VrRenderScale > limit Then displayWarning = (displayWarning & $" VR render scale is limited to {limit}% on this headset ({VrResolution.MaximumWidth} × {VrResolution.MaximumHeight}).").Trim()
        Return True
    End Function
End Class
