Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Threading
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag
Imports Control = System.Windows.FrameworkElement
Imports Microsoft.Win32

Namespace Wpf
    Public Partial Class LauncherWindow
        Inherits EditorWindow
        Private ReadOnly cacheTimer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(3600000)}
        Private ReadOnly context As InstallContext
        Private settings As VrSettings
        Private replayLibrarySelected As Boolean
        Private replays As ReplayPanel
        Private shell As Modern.Shell
        Private ReadOnly bindingCells(SeatActions.Names.Length - 1) As ControllerBindingCell
        Private replacementBinding As ControllerBinding
        Private ReadOnly runtimeBox As New TextBox
        Private ReadOnly runtimeChoice As New ComboBox With {.Name = "VrRuntimeMode"}
        Private ReadOnly flashback As New CheckBox With {.Text = "On (Experimental)", .Name = "ExperimentalFlashback"}
        Private ReadOnly laa As New CheckBox With {.Text = "On (Experimental)", .Name = "ExperimentalLaa"}
        Private ReadOnly backgroundPlay As New CheckBox With {.Text = "On (Experimental)", .Name = "KeepRunningUnfocused"}
        Private ReadOnly logging As New CheckBox With {.Text = "Enable diagnostic logging", .Name = "LoggingEnabled"}
        Private ReadOnly chaseFreeLook As New CheckBox With {.Text = "On (Experimental)", .Name = "ChaseFreeLook"}
        Private ReadOnly forceFeedback As New CheckBox With {.Text = "Keep on", .Name = "ForceFeedbackOn"}
        Private ReadOnly rumbleStrength As New Modern.ValueSlider("ControllerRumble", 10, 40, 30, valueLabels:=Enumerable.Range(10, 31).Select(Function(value) (value * 10).ToString() & "%").ToArray())
        Private ReadOnly rumbleEngine As New Modern.ValueSlider("RumbleEngine", 0, 20, 8, valueLabels:=Enumerable.Range(0, 21).Select(Function(value) If(value = 0, "Off", (value * 5).ToString() & "%")).ToArray())
        Private ReadOnly rumbleBraking As New Modern.ValueSlider("RumbleBraking", 0, 20, 12, valueLabels:=Enumerable.Range(0, 21).Select(Function(value) If(value = 0, "Off", (value * 5).ToString() & "%")).ToArray())
        Private ReadOnly chaseKeepAngle As New CheckBox With {.Text = "Keep camera angle", .Name = "ChaseKeepAngle"}
        Private ReadOnly chaseInvert As New CheckBox With {.Text = "On", .Name = "ChaseInvertVertical"}
        Private ReadOnly chaseMouse As New Modern.ValueSlider("ChaseMouseSensitivity", 25, 300, 100, "%")
        Private ReadOnly chaseMouseMode As ComboBox = Choice("ChaseMouseMode")
        Private ReadOnly chaseStick As New Modern.ValueSlider("ChaseStickSensitivity", 25, 300, 100, "%")
        Private ReadOnly chaseMaxZoomOut As New Modern.ValueSlider("ChaseMaxZoomOut", 18, 100, 18, valueLabels:=Enumerable.Range(18, 83).Select(Function(value) (value * 10).ToString() & "%").ToArray())
        Private ReadOnly skipIntroduction As New CheckBox With {.Text = "Skip introduction for LAN multiplayer", .Name = "SkipIntroduction"}
        Private ReadOnly skipStartupMovies As New CheckBox With {.Text = "Skip startup logo movies (single-player launches)", .Name = "SkipStartupMovies"}
        Private ReadOnly appearance As ComboBox = Choice("Interface")
        Private ReadOnly serverList As New TableList With {.Name = "LanServers"}
        Private ReadOnly photos As New PhotoPanel()
        Private ReadOnly profiles As ProfilePanel
        Private ReadOnly hostButton As New Button With {.Name = "HostLAN", .Text = "HOST"}
        Private ReadOnly joinButton As New Button With {.Name = "JoinLAN", .Text = "JOIN", .IsEnabled = False}
        Private ReadOnly refreshServers As New Button With {.Name = "RefreshLAN", .Text = "Refresh"}
        Private ReadOnly multiplayerMode As ComboBox = Choice("MultiplayerMode")
        Private directLobby As DirectLobby
        Private ReadOnly browserStatus As New Label With {.Text = "Open Multiplayer to find LAN hosts."}
        Private scanning As Boolean
        Private nextScan As DateTime
        Private ReadOnly stateLabel As New Label
        Private ReadOnly inputLabel As New Label With {.Name = "InputStatus"}
        Private ReadOnly launchMode As ComboBox = Choice("LaunchMode")
        Private ReadOnly raceStart As ComboBox = Choice("RaceStart")
        Private ReadOnly eventChoice As ComboBox = Choice("PracticeEvent")
        Private ReadOnly trackChoice As ComboBox = Choice("PracticeTrack")
        Private ReadOnly carChoice As ComboBox = Choice("PracticeCar")
        Private ReadOnly opponents As New Modern.ValueSlider("Opponents", 1, 7, 7)
        Private ReadOnly laps As New Modern.ValueSlider("Laps", 1, 20, 1)
        Private ReadOnly borderless As New CheckBox With {.Text = "Borderless fullscreen (desktop only)", .Name = "BorderlessDesktop"}
        Private ReadOnly desktopResolution As ComboBox = Choice("DesktopResolution")
        Private resolutionChoices As List(Of String)
        Private ReadOnly desktopVSync As New CheckBox With {.Text = "On", .Name = "DesktopVSync"}
        Private ReadOnly desktopBloom As New CheckBox With {.Text = "On", .Name = "DesktopBloom"}
        Private ReadOnly trackDepthOfField As New CheckBox With {.Text = "On", .Name = "TrackDepthOfField"}
        Private ReadOnly neuralRuntime As New TextBox With {.Name = "NeuralRuntimeFolder", .Width = 320}
        Private ReadOnly neuralStyle As New Modern.ValueSlider("NeuralStyle", 0, 2, 1, valueLabels:={"Standard", "Natural", "Cinematic"})
        Private ReadOnly neuralStrength As New Modern.ValueSlider("NeuralStrength", 0, 200, 100, "%", recommendedValue:=100)
        Private ReadOnly neuralTone As New Modern.ValueSlider("NeuralTone", 0, 200, 100, "%", recommendedValue:=100)
        Private ReadOnly neuralDetail As New Modern.ValueSlider("NeuralDetail", 0, 200, 100, "%", recommendedValue:=100)
        Private ReadOnly neuralPasses As New Modern.ValueSlider("NeuralPasses", 1, 3, 1)
        Private ReadOnly neuralMix As New Modern.ValueSlider("NeuralMix", 0, 100, 100, "%")
        Private ReadOnly neuralResolution As New Modern.ValueSlider("NeuralResolution", 5, 10, 10, valueLabels:={"50%", "60%", "70%", "80%", "90%", "100%"})
        Private ReadOnly neuralFoveation As New Modern.ValueSlider("NeuralFoveation", 0, 6, 0, valueLabels:={"Off", "30%", "40%", "50%", "60%", "70%", "80%"})
        Private ReadOnly neuralWhileDriving As New CheckBox With {.Text = "On", .Name = "NeuralWhileDriving"}
        Private ReadOnly vrBloom As New CheckBox With {.Text = "On", .Name = "VrBloom"}
        Private ReadOnly desktopAnisotropy As New Modern.ValueSlider("DesktopAnisotropy", 0, 5, 0, valueLabels:={"Game", "Off", "2×", "4×", "8×", "16×"})
        Private ReadOnly distanceBlurSlider As New Modern.ValueSlider("DistanceBlur", 0, 3, 0, valueLabels:=DistanceBlur.Labels)
        Private ReadOnly desktopShadowDistance As New Modern.ValueSlider("DesktopShadowDistance", 0, 7, 0, valueLabels:={"Game", "160 m", "240 m", "320 m", "400 m", "480 m", "560 m", "640 m"})
        Private ReadOnly desktopShadowDistanceInVr As New CheckBox With {.Name = "DesktopShadowDistanceInVr", .Text = "Also apply in VR"}
        Private ReadOnly vrAnisotropy As New Modern.ValueSlider("VrAnisotropy", 0, 5, 0, valueLabels:={"Game", "Off", "2×", "4×", "8×", "16×"})
        Private ReadOnly desktopRoadSheen As New RoadSheenControl("Desktop")
        Private ReadOnly vrRoadSheen As New RoadSheenControl("Vr")
        Private ReadOnly renderScale As New Modern.ValueSlider("VrRenderScale", VrResolution.MinimumScale, VrResolution.MaximumScale, 100, "%", recommendedValue:=100)
        Private ReadOnly msaa As New Modern.ValueSlider("VrMsaa", 0, 3, 1, valueLabels:={"Off", "2×", "4×", "8×"})
        Private ReadOnly extendedViews As New CheckBox With {.Text = "On (Experimental)", .Name = "VrExtendedViews"}
        Private ReadOnly replayCameras As New CheckBox With {.Text = "On (Experimental)", .Name = "VrReplayCameras"}
        Private ReadOnly replayTrackside As New CheckBox With {.Text = "On (Experimental)", .Name = "VrReplayTrackside"}
        Private ReadOnly trailerMenus As New CheckBox With {.Text = "On (Experimental)", .Name = "VrTrailerMenus"}
        Private ReadOnly paddockZoom As New CheckBox With {.Text = "On (Experimental)", .Name = "VrPaddockZoom"}
        Private ReadOnly extendedGrass As New CheckBox With {.Text = "On", .Name = "ExtendedGrass"}
        Private ReadOnly performanceDisplay As New CheckBox With {.Text = "On (Experimental)", .Name = "VrPerformanceDisplay"}
        Private ReadOnly vrShadows As New CheckBox With {.Text = "On", .Name = "VrShadows"}
        Private ReadOnly vrShadowQuality As ComboBox = Choice("VrShadowQuality")
        Private ReadOnly vrShadowDetailDistance As New Modern.ValueSlider("VrShadowDetailDistance", 14, 60, 14, " m")
        Private ReadOnly vrShadowWarning As New Label With {.Name = "VrShadowWarning", .Text = "Longer distances may cause flickering on walls and scenery."}
        Private ReadOnly vrCrowds As New CheckBox With {.Text = "On", .Name = "VrCrowds"}
        Private ReadOnly vrParticles As New CheckBox With {.Text = "On", .Name = "VrParticles"}
        Private ReadOnly vrPhotoJpeg As New CheckBox With {.Text = "On", .Name = "VrPhotoJpeg"}
        Private ReadOnly vrPhotoCrossEyed As New CheckBox With {.Text = "On", .Name = "VrPhotoCrossEyed"}
        Private ReadOnly steeringObserve As New CheckBox With {.Text = "Observe only — no correction", .Name = "SteeringObserveOnly"}
        Private ReadOnly steeringAnimation As New CheckBox With {.Text = "On (Experimental)", .Name = "VrSteeringAnimation"}
        Private ReadOnly msaaWarning As New Label With {.Name = "MsaaWarning"}
        Private ReadOnly fieldOfView As New Modern.ValueSlider("FieldOfView", 70, 100, 100, "%")
        Private ReadOnly opponentCars As ComboBox = Choice("OpponentCars")
        Private ReadOnly raceDifficulty As ComboBox = Choice("RaceDifficulty")
        Private ReadOnly opponentHint As New Label
        Private ReadOnly bestTime As New Label With {.Name = "StockBestTime"}
        Private ReadOnly bestTimes As New Button With {.Text = "Best times…", .Name = "BestTimes"}
        Private ReadOnly mirrors As New ComboBox With {.Name = "Mirrors"}
        Private ReadOnly hudFollow As New CheckBox With {.Text = "HUD follows view", .Name = "HudFollowView"}
        Private ReadOnly headSound As New CheckBox With {.Text = "On", .Name = "VrHeadSound"}
        Private ReadOnly headSoundHint As New Label With {.Name = "VrHeadSoundHint", .Text = "For headphones and the headset's own earphones. Turn it off if you listen through loudspeakers."}
        Private ReadOnly hudDistance As New Modern.ValueSlider("HudDistance", 2, 40, 2, " m", 2D)
        Private ReadOnly treeDetail As New Modern.ValueSlider("TreeDetail", 0, 5, 0, valueLabels:={"Game", "Ultra low", "Low", "Medium", "High", "Ultra"})
        Private ReadOnly objectDetail As New Modern.ValueSlider("ObjectDetail", 0, 5, 0, valueLabels:={"Game", "Ultra low", "Low", "Medium", "High", "Ultra"})
        Private ReadOnly hudGauges As New CheckBox With {.Text = "Speedometer / gear / revs", .Name = "HudGauges"}
        Private ReadOnly hudLapTime As New CheckBox With {.Text = "Lap / time", .Name = "HudLapTime"}
        Private ReadOnly hudPosition As New CheckBox With {.Text = "Race position", .Name = "HudPosition"}
        Private ReadOnly hudMap As New CheckBox With {.Text = "Route map", .Name = "HudMap"}
        Private ReadOnly hudProgress As New CheckBox With {.Text = "Stage progress bar", .Name = "HudProgress"}
        Private ReadOnly refreshLabel As New Label
        Private ReadOnly requestedResolution As New Label With {.Name = "RequestedResolution"}
        Private ReadOnly actualResolution As New Label With {.Name = "ActualResolution"}
        Private nextResolutionRefresh As DateTime
        Private lastStatus As String = ""
        Private launchProgress As LaunchProgressMonitor
        Private launchEndedMessage As String = ""
        Private ReadOnly toggleButton As New Button
        Private ReadOnly recenterButton As New Button
        Private ReadOnly desktopButton As New Button With {.Text = "Launch", .Name = "LaunchDesktop"}
        Private ReadOnly launchButton As New Button With {.Text = "Launch VR", .Name = "LaunchVR"}
        Private ReadOnly saveButton As New Button With {.Text = "Save settings", .Name = "SaveSettings"}
        Private ReadOnly recoverButton As New Button With {.Text = "Restore original files"}
        Private ReadOnly input As ControllerInput
        Private ReadOnly timer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(100)}
        Private ReadOnly inputTimer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(20)}
        Private keyboardCapture As Integer = -1
        Private controllerCapture As Integer = -1
        Private capturedDevice As ControllerSample
        Private buttonCapture As ControllerCapture
        Private busy As Boolean
        Private customTracks As CustomTrackPanel
        Private customCars As CustomCarSelection
        Private filters As FilterPanel
        Private updateText As String = ""
        Private ReadOnly updateCancellation As New CancellationTokenSource()
        Private ReadOnly checkForUpdate As Func(Of CancellationToken, Task(Of ReleaseUpdate))
        Private availableUpdate As ReleaseUpdate
        Private updateGeneration As Integer
        Public Sub New(value As InstallContext, Optional releaseCheck As Func(Of CancellationToken, Task(Of ReleaseUpdate)) = Nothing)
            context = value
            SectionMemory.Load(context)
            input = New ControllerInput(context)
            checkForUpdate = If(releaseCheck, AddressOf CheckReleaseAsync)
            settings = VrSettings.Load(context)

            shell = New Modern.Shell(Resources, AddressOf NewFeatures.IsNew)
            Title = "DiRT2VR" & If(BuildInfo.Channel = "Experimental", " — Experimental", "")
            Using stream = GetType(LauncherWindow).Assembly.GetManifestResourceStream("DiRT2VR.ico")
                Dim icons As New Media.Imaging.IconBitmapDecoder(stream, Media.Imaging.BitmapCreateOptions.None, Media.Imaging.BitmapCacheOption.OnLoad)
                Icon = icons.Frames.OrderByDescending(Function(frame) frame.PixelWidth).First()
            End Using
            WindowStartupLocation = WindowStartupLocation.CenterScreen
            Dim saved = WindowPreferences.Load(context)
            Dim work = SystemParameters.WorkArea
            MinWidth = Math.Min(900, work.Width)
            MinHeight = Math.Min(540, work.Height)
            Width = Math.Min(work.Width, If(saved.Width > 0, saved.Width, 1180))
            Height = Math.Min(work.Height, If(saved.Height > 0, saved.Height, 780))
            If saved.Maximized Then WindowState = WindowState.Maximized
            BuildLaunchTab()
            Dim choices = {launchMode, eventChoice, trackChoice, customCars.ClassFilter, carChoice, customCars.LiveryChoice, raceStart, raceDifficulty, opponentCars}
            shell.Add("Drive", "Quick drive", "Quick", shell.Drive(choices, opponents.SliderControl,
                laps.SliderControl, opponentHint, Function() customTracks.CustomEnabled,
                Sub() SafeAction(Sub() EditCarSetup()), Sub() SafeAction(Sub() ShowPracticeTimes())))
            shell.Add("Drive", "Race setup", "Setup", Scroll(setupPage))
            BuildMultiplayerTab()
            profiles = New ProfilePanel(context)
            shell.Add("Drive", "Profile", "Profile", Scroll(profiles))
            leaderboards = New LeaderboardPanel(context)
            shell.Add("Drive", "Leaderboards", "Leaderboards", Scroll(leaderboards))
            shell.Add("Media", "Replays", "Replays", Scroll(replays))
            shell.Add("Media", "Photos", "Photos", Scroll(photoContent))
            BuildGraphicsTab()
            BuildControlsTab()
            BuildSettingsTab()
            BuildAdvancedTab()
            AddHandler shell.Navigated, AddressOf Navigate
            Dim logs As New Button With {.Text = "Open logs", .Name = "OpenLogs"}
            AddHandler desktopButton.Click, Sub() SafeAction(Sub()
                                                                 SaveSettings()
                                                                 Spawn("--launch", "--desktop", "--no-ui")
                                                             End Sub)
            AddHandler saveButton.Click, Sub() SafeAction(Sub() SaveSettings())
            AddHandler launchButton.Click, Sub() SafeAction(Sub()
                                                                SaveSettings()
                                                                Spawn("--launch", "--no-ui")
                                                            End Sub)
            AddHandler recoverButton.Click, Sub() SafeAction(Sub() Spawn("--recover"))
            AddHandler logs.Click, Sub() SafeAction(Sub()
                                                        Dim folder = IO.Path.Combine(context.UserRoot, "logs")
                                                        Directory.CreateDirectory(folder)
                                                        Process.Start(New ProcessStartInfo(folder) With {.UseShellExecute = True})
                                                    End Sub)
            ConfigureTooltips()
            Dim layout As New DockPanel()
            Dim top = shell.Header(Icon, BuildInfo.Channel & " " & BuildInfo.Version, Sub() ShowAbout())
            desktopButton.Text = "Launch desktop"
            Dim bottom = shell.Footer({saveButton, recoverButton, logs}, desktopButton, launchButton)
            DockPanel.SetDock(top, Dock.Top)
            DockPanel.SetDock(bottom, Dock.Bottom)
            layout.Children.AddRange({top, bottom, shell.Page})
            Content = AcceptZips(layout)
            shell.Select(If(customTracks.CustomEnabled, "Setup", "Quick"))
            RefreshBindings() : RefreshDisplayRate()
            AddHandler input.StateChanged, AddressOf OnController
            AddHandler inputTimer.Tick, Sub() input.Poll()
            AddHandler timer.Tick, Sub()
                                       RefreshStatus()
                                       RefreshNavigation()
                                       If shell.Current = "Multiplayer" AndAlso Not busy AndAlso Not scanning AndAlso DateTime.UtcNow >= nextScan Then RefreshServerList()
                                   End Sub
            AddHandler Closed, Sub()
                                   leaderboards.Model.Close()
                                   launchProgress?.Dispose() : launchProgress = Nothing
                                   updateCancellation.Cancel() : updateCancellation.Dispose()
                                   timer.Stop()
                                   inputTimer.Stop()
                                   cacheTimer.Stop()
                                   directLobby?.Shutdown()
                                   customCars.Shutdown()
                                   customTracks.Shutdown()
                                   input.Dispose()
                               End Sub
            AddHandler Closing, Sub(sender, e)
                                    If Not e.Cancel Then directLobby?.RequestClose(e)
                                    If customTracks.IsWorking Then
                                        customTracks.CancelOperation()
                                        e.Cancel = True
                                    End If
                                    If Not e.Cancel AndAlso IsLoaded Then
                                        Dim normal = If(WindowState = WindowState.Normal, New System.Windows.Size(ActualWidth, ActualHeight), RestoreBounds.Size)
                                        WindowPreferences.Capture(New Drawing.Size(CInt(normal.Width), CInt(normal.Height)), 96,
                                                                  WindowState = WindowState.Maximized).Save(context)
                                    End If
                                End Sub
            AddHandler Loaded, Async Sub()
                                   inputTimer.Start()
                                   timer.Start()
                                   cacheTimer.Start()
                                   leaderboards.Model.Account.Start(updateCancellation.Token)
                                   RefreshStatus()
                                   Await Task.WhenAll(CheckStartupUpdate(), RunCacheCleanup())
                               End Sub
            AddHandler cacheTimer.Tick, Async Sub() Await RunCacheCleanup()
        End Sub

        <DllImport("user32.dll")>
        Private Shared Function IsWindowEnabled(window As IntPtr) As Boolean
        End Function
        ' Takes files dropped anywhere on the window. The Preview events come before those of the text boxes, which would
        ' refuse them. Another window that waits for an answer comes first.
        Private Function AcceptZips(content As UIElement) As Grid
            Dim hint As New Border With {.IsHitTestVisible = False, .Visibility = Visibility.Collapsed, .BorderThickness = New Thickness(3),
                .Child = New Label With {.Text = "Drop to install this track or car", .FontSize = 24, .FontWeight = FontWeights.SemiBold, .HorizontalAlignment = HorizontalAlignment.Center}}
            hint.SetResourceReference(Border.BackgroundProperty, "PictureShade") : hint.SetResourceReference(Border.BorderBrushProperty, "Accent")
            Dim files = Function(e As DragEventArgs) If(IsWindowEnabled(New Interop.WindowInteropHelper(Me).Handle), TryCast(e.Data.GetData(DataFormats.FileDrop), String()), Nothing)
            Dim over As DragEventHandler = Sub(sender, e)
                                               If Not e.Data.GetDataPresent(DataFormats.FileDrop) Then Return
                                               Dim dropped = files(e) IsNot Nothing
                                               e.Effects = If(dropped, DragDropEffects.Copy, DragDropEffects.None) : e.Handled = True
                                               SetShown(hint, dropped)
                                           End Sub
            AddHandler PreviewDragEnter, over : AddHandler PreviewDragOver, over
            AddHandler PreviewDragLeave, Sub() SetShown(hint, False)
            AddHandler PreviewDrop, Sub(sender, e)
                                        SetShown(hint, False)
                                        Dim archives = files(e)
                                        If archives Is Nothing Then Return
                                        e.Handled = True
                                        ' File Explorer waits until the drop returns.
                                        Dispatcher.BeginInvoke(New Action(Async Sub()
                                                                              Activate()
                                                                              Await customTracks.InstallZips(archives)
                                                                          End Sub))
                                    End Sub
            AllowDrop = True
            Dim result As New Grid()
            result.Children.AddRange({content, hint})
            Return result
        End Function

        Private Async Sub Navigate(page As String)
            CancelBindingCapture()
            inputLabel.Text = "Select a binding to change it."
            RefreshBindings()
            replayLibrarySelected = page = "Replays"
            RefreshRoadSheenSupport()
            Select Case page
                Case "Profile"
                    profiles.Reload()
                Case "Leaderboards"
                    If Not openingBoard Then Await leaderboards.Model.EnterAsync()
                Case "Replays"
                    Await replays.ReloadAsync()
                Case "Photos"
                    Await photos.ReloadAsync()
                Case "Multiplayer"
                    If BuildInfo.Channel = "Experimental" AndAlso directLobby Is Nothing Then multiplayerMode.SelectedIndex = 1
                    RefreshServerList()
            End Select
        End Sub

        Private Sub ConfigureTooltips()
            Tip(flashback, "Keeps more rewind history when playing at high FPS, without slowing the game." & vbCrLf & "Single-player desktop and VR only. Experimental; off by default.")
            Tip(backgroundPlay, "Keeps races and replays running when you switch to another app. You can still pause manually. Use windowed or borderless mode for background playback. Save and relaunch.")
            Tip(renderScale, "How much detail the game draws for each eye. 100% (the green notch) matches your headset's" & vbCrLf &
                "recommended resolution, read at each VR launch. Higher can be sharper but needs more GPU power" & vbCrLf & "and memory; lower is faster but softer. The picture sent to the headset always uses its recommended size.")
            Tip(msaa, "Smooths jagged edges in VR. Higher settings use more memory" & vbCrLf & "and GPU power; 4× and 8× can cause crashes. 2× is the default.")
            For Each filtering In {desktopAnisotropy, vrAnisotropy}
                Tip(filtering, "Keeps repeating surface textures clearer at shallow angles. Game preserves native filtering;" & vbCrLf & "Off disables anisotropy on those textures. Higher levels may use more GPU time." & vbCrLf & "Applies next launch; overrides require DX11. Point, shadow-comparison and clamped samplers stay unchanged.")
            Next
            Tip(desktopBloom, "Soft glow around bright areas. On keeps the game's effects;" & vbCrLf & "Off removes the glow. Save and relaunch desktop play to apply.")
            Tip(vrBloom, "Soft glow around bright areas. On keeps the game's effects;" & vbCrLf & "Off removes the glow in VR, including its virtual screen." & vbCrLf & "Save and relaunch VR to apply. This is separate from shadows.")
            Tip(fieldOfView, "Lower values trim the edges of your VR view to reduce rendering" & vbCrLf & "work. 100% keeps the full view; objects keep their normal scale.")
            Tip(mirrors, "Turn the car's rear-view mirrors on or off in VR." & vbCrLf & "Off can improve performance. Game setting keeps your usual choice.")
            Tip(extendedViews, "Use headset 3D and head tracking in bonnet, bumper and chase views while driving. Replay 3D and trailer-menu 3D have separate switches below. Save and relaunch VR to apply.")
            Tip(replayCameras, "Watch chase, driver, hood and bumper views in 3D with head tracking. Switch views with F8/F7 or Xbox RB/LB. Replays start in near chase unless 3D cinematic replays is on. For chase orbit and zoom, enable Controls → General → Chase camera → Free look. Save and relaunch VR to apply.")
            Tip(replayTrackside, "Shows the replay's cinematic angles in 3D too. Trackside cameras become places to stand beside the track: you see from where each camera stands, level and at normal size, and turn your head to watch the cars go by; their zoom and turning are left out, and each new shot moves you to the next place. Cameras on the car, such as the in-car view, ride along with the car like the cockpit view when driving. Replays then start on the cinematic angles. Needs 3D chase replays; save and relaunch VR.")
            Tip(paddockZoom, "In the paddock outside the RV, scroll the mouse wheel forward or push the Xbox right stick up to move your view closer to the car (up to 3 m); scroll back or pull down to return. Resets when the game changes shot. Needs 3D menus; save and relaunch VR.")
            Tip(performanceDisplay, "Shows a small FPS and GPU usage panel below your view in the headset. FPS counts frames the game submits, not headset refresh or reprojection. GPU usage is the busiest engine on the game's graphics card, including other apps; N/A means Windows could not provide a reading. Off by default; save and relaunch VR. Desktop play ignores it.")
            Tip(trailerMenus, "Use 3D and head tracking in trailer menus. If the title screen blurs after Press Start, use Toggle VR (F9 by default) to read the Autosaving prompt. Confirm it, then toggle back. Off by default. Save and relaunch VR to apply.")
            Tip(extendedGrass, "Draws grass out to its normal distance on tracks with dense grass, instead of cutting it off near the camera. Applies to desktop and VR and uses some extra memory. On by default; turn it off to use DiRT 2's original grass budget if you notice stuttering or crashes. Save and relaunch to apply.")
            Tip(vrShadows, "Enable experimental shadows in VR. Off removes shadows, like the game's Ultra low option." & vbCrLf & "Applies on next VR launch; desktop play is unchanged.")
            Tip(vrShadowQuality, "Choose the game's Low, Medium or High shadow detail. High looks sharper but costs more performance." & vbCrLf & "Game keeps your saved game quality. Original settings return after play.")
            Tip(vrShadowDetailDistance, "14 m is the recommended, tested range." & vbCrLf & "Longer ranges keep road shadows detailed farther away, but can cause fast flickering on walls and scenery." & vbCrLf & "Save and relaunch VR to apply.")
            Tip(vrCrowds, "Show spectators in VR using the game's saved crowd quality." & vbCrLf & "Experimental: crowds add rendering work and may have visual issues." & vbCrLf & "Save and relaunch VR to apply. Desktop play is unchanged.")
            Tip(vrParticles, "Show dust, kick-up, sparks and the water splashing on the windscreen in VR, at the game's High particle quality." & vbCrLf & "Particles need more memory than DiRT 2 normally has, so VR sessions with particles also apply Large Address Aware (Advanced → Memory)." & vbCrLf & "Experimental. Off removes particles in VR, as before. Save and relaunch VR to apply. Desktop play is unchanged.")
            For Each editor In {desktopRoadSheen, vrRoadSheen}
                For Each child As Control In editor.Children
                    Tip(child, "Road sheen (Experimental): 0% is matte; 100% uses full-strength road reflections." & vbCrLf & "Use track default preserves the installed track's look. Supports Nordschleife and Misty Loch; cars and other surfaces are unchanged." & vbCrLf & "Save settings and relaunch. Older Misty Loch builds need a one-time rebuild.")
                Next
            Next
            Tip(treeDetail, "Higher keeps detailed vegetation visible farther away, but" & vbCrLf & "costs performance. Game keeps your usual setting.")
            Tip(objectDetail, "Higher keeps detailed buildings and trackside objects farther" & vbCrLf & "away, but costs performance. Game keeps your usual setting.")
            Tip(borderless, "Fill the main monitor without window borders during desktop" & vbCrLf & "play. Alt+Tab still works. This does not affect VR or its mirror.")
            Tip(desktopVSync, "Stops horizontal tearing by matching desktop frames to your" & vbCrLf & "monitor. Off allows uncapped FPS. This does not affect VR timing.")
            Tip(hudFollow, "On: the HUD follows where you look. Off: it stays in front" & vbCrLf & "of the car while you turn your head.")
            Tip(hudDistance, "How far away the floating HUD appears in VR." & vbCrLf & "The text stays the same apparent size so it remains readable.")
            Tip(hudGauges, "Show speed, gear and revs on the floating VR HUD.")
            Tip(hudLapTime, "Show lap and timing information on the VR HUD.")
            Tip(hudPosition, "Show your race position on the VR HUD.")
            Tip(hudMap, "Show the route map on the VR HUD.")
            Tip(hudProgress, "Show how far through the stage you are on the VR HUD.")
            Tip(headSound, "Sounds keep coming from where they are when you turn your head: a car on your left is heard ahead once you look at it." & vbCrLf & "Right for headphones and the headset's own earphones. If you listen through loudspeakers in the room, turn it off: they stand still by themselves." & vbCrLf & "Save and relaunch VR to apply. Desktop play is unchanged.")
            Tip(requestedResolution, "The scene size your current settings will request next launch." & vbCrLf & "The last-launch report shows what was actually used.")
            Tip(actualResolution, "Measured sizes from your last VR launch, not a live preview" & vbCrLf & "of unsaved changes. Game is the scene; headset is the sent image.")
            Tip(refreshLabel, "How often the headset updates its picture. Change this in" & vbCrLf & "your headset software. This is the last reported rate.")
            Tip(launchMode, "Normal Launch opens the game menus. Direct practice starts" & vbCrLf & "a solo event. Race adds computer-controlled opponents.")
            Tip(eventChoice, "Choose a driving discipline to filter the track list." & vbCrLf & "Direct launches do not start a career event.")
            Tip(trackChoice, "The course used by Direct practice or Race.")
            Tip(carChoice, "Your car for Direct practice or Race.")
            Tip(opponentCars, "Same as driver: matching cars. Mixed: any installed class." & vbCrLf & "Same class: cars from your chosen car's class. Race mode only.")
            Tip(opponents, "How many computer-controlled cars race against you." & vbCrLf & "Used in Race mode; Direct practice is solo.")
            Tip(laps, "Number of laps for circuit tracks in Direct practice or Race." & vbCrLf & "Point-to-point stages always run once.")
            Tip(runtimeBox, "SteamVR's connection to the headset. Normally detected for you;" & vbCrLf & "browse only if your SteamVR installation is elsewhere.")
            Tip(skipStartupMovies, "Skip startup logos in single-player launches." & vbCrLf & "LAN keeps them to avoid multiplayer disconnects.")
            Tip(skipIntroduction, "Skip the opening movie and forced first race when launching" & vbCrLf & "LAN. Profile creation still works; normal play is unchanged.")
            Tip(logging, "Save diagnostic files to help troubleshoot a problem." & vbCrLf & "Leave off for normal play to avoid extra disk usage.")
            Tip(toggleButton, "Choose a keyboard shortcut to switch between cockpit VR" & vbCrLf & "and the flat virtual screen.")
            Tip(recenterButton, "Choose a keyboard shortcut to reset your seated VR position." & vbCrLf & "Sit comfortably and face forward before using it in the game.")
            Tip(saveButton, "Keep these choices for your next launch, including quick launch." & vbCrLf & "This does not change a race that is already running.")
            Tip(recoverButton, "Restore original game files after an interrupted session." & vbCrLf & "Close DiRT 2 first. Your career is not reset.")
            Tip(hostButton, "Start LAN play, then create a lobby in the game's LAN menu." & vbCrLf & "You can choose desktop or VR before launching.")
            Tip(joinButton, "Start LAN play aimed at the selected host, then join through" & vbCrLf & "the game's LAN menu. You can choose desktop or VR.")
            Tip(refreshServers, "Look again for hosts on your local network.")
        End Sub
        Private Async Function CheckReleaseAsync(token As CancellationToken) As Task(Of ReleaseUpdate)
            Using client = UpdateService.CreateClient()
                Return Await New UpdateService(client).CheckAsync(BuildInfo.Version, UpdatePreferences.Load(context).IncludeExperimentalReleases, token)
            End Using
        End Function
        Private Async Function CheckStartupUpdate() As Task
            Dim token = updateCancellation.Token
            updateGeneration += 1
            Dim generation = updateGeneration
            Try
                Dim result = Await checkForUpdate(token)
                If IsClosed OrElse token.IsCancellationRequested OrElse generation <> updateGeneration Then Return
                If result IsNot Nothing AndAlso result.IsExperimental AndAlso Not UpdatePreferences.Load(context).IncludeExperimentalReleases Then Return
                availableUpdate = result
                updateText = If(result Is Nothing, "", If(result.IsExperimental, "Experimental update available", "New version available"))
            Catch ex As Exception
                ' Offline/rate-limited startup checks are quiet; About offers a manual retry.
            End Try
        End Function
        Private Sub RefreshNavigation()
            shell?.Status(stateLabel.Text, updateText, shell.Page.IsEnabled AndAlso Not If(directLobby?.ActiveRoom, False))
        End Sub

        Private ReadOnly setupPage As New StackPanel()
        Private ReadOnly photoContent As New StackPanel()
        Private Sub BuildLaunchTab()
            Dim content = setupPage
            replays = New ReplayPanel(context)
            AddHandler replays.SelectionChanged, Sub() RefreshRoadSheenSupport()
            ' How VR photos are saved, beside the photos themselves.
            Dim saving = Section(photoContent, "Saving VR photos")
            vrPhotoJpeg.IsOn = settings.VrPhotoJpeg : Field(saving, "Save as JPEG (100% quality)", vrPhotoJpeg)
            vrPhotoCrossEyed.IsOn = settings.VrPhotoCrossEyed : Field(saving, "Save cross-eyed", vrPhotoCrossEyed)
            Tip(vrPhotoJpeg, "Saves Photo Mode's side-by-side VR photos as JPEG at 100% quality:" & vbCrLf & "about half the size of PNG. Off saves them as PNG (lossless, larger). Desktop photos stay PNG.")
            Tip(vrPhotoCrossEyed, "Saves VR photos for cross-eyed viewing: the right eye's picture on the left, named -CROSS instead of -SBS." & vbCrLf & "Off saves them for parallel viewing (left eye on the left). The photo list and View in VR show both kinds correctly.")
            photos.ShowInVr = Sub(list, index, view)
                                  Try
                                      SaveSettings()
                                      PhotoVrViewer.Show(context, settings, list, index, view)
                                  Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is System.ComponentModel.Win32Exception
                                      Confirm(Me, ex.Message, "View in VR", MessageBoxButton.OK, MessageBoxImage.Warning)
                                  End Try
                              End Sub
            photoContent.Children.Add(photos)
            AddHandler replays.PlaybackRequested, Sub(id, vr)
                                                      SaveSettings()
                                                      If vr Then
                                                          Spawn("--launch", "--replay", id)
                                                      Else
                                                          Spawn("--launch", "--desktop", "--replay", id)
                                                      End If
                                                  End Sub
            customTracks = New CustomTrackPanel(context)
            AddHandler customTracks.BoardRequested, AddressOf OpenBoard
            AddHandler customTracks.VehicleSetupRequested, Sub() EditCarSetup()
            AddHandler customTracks.PackChosen, Sub(sender, pack)
                                                    ' Normal Launch can't use a CUSTOM car.
                                                    If pack.Kind = "car" AndAlso Not customTracks.CustomEnabled AndAlso launchMode.SelectedIndex = 0 Then launchMode.SelectedIndex = 1
                                                    shell.Select("Setup")
                                                End Sub
            content.Children.Add(customTracks)
            Dim columns As New Columns()
            content.Children.Add(columns)
            AddHandler customTracks.AvailabilityChanged, Sub()
                                                             SetShown(columns, Not customTracks.CustomEnabled)
                                                             ApplyLaunchModeToCars()
                                                             RefreshOpponentHint()
                                                         End Sub
            SetShown(columns, Not customTracks.CustomEnabled)
            Dim selection = Section(columns.Left, "Event selection")
            Dim race = Section(columns.Right, "Race options")
            customCars = New CustomCarSelection(context, carChoice, "stock", settings.CarCode)
            customCars.Grades.Value = settings.CarGrade
            AddHandler customCars.Changed, Sub() RefreshOpponentHint()
            Dim labels = {"Launch mode", "Event", "Track", "Car", "Opponent cars"}
            Dim choices = {launchMode, eventChoice, trackChoice, carChoice, opponentCars}
            For i = 0 To choices.Length - 1
                If i = 3 Then Field(selection, "Class", customCars.ClassFilter)
                Field(If(i = 4, race, selection), labels(i), If(i = 3, CType(customCars, Control), choices(i)))
                If i = 3 Then Field(selection, "Livery", customCars.LiveryChoice) : Field(selection, "", customCars.Options)
            Next
            Tip(customCars.LiveryChoice, "Your car's livery in Direct practice and Race. In a race, AI cars wear other liveries of their own models, chosen at random." & vbCrLf & "Saved replays keep the liveries they were recorded with. External car packs can bring several liveries.")
            Dim setupButton As New Button With {.Text = "Vehicle setup…", .Name = "VehicleSetup"}
            selection.Children.Add(setupButton)
            selection.Children.Add(bestTime)
            Dim bestTimeActions As New WrapPanel
            bestTimeActions.Children.Add(bestTimes) : Mark(bestTimeActions, bestTimes)
            selection.Children.Add(bestTimeActions)
            AddHandler bestTimes.Click, Sub() SafeAction(Sub()
                                                             Dim carCode = If(customCars.CustomEnabled, CustomCarService.SelectedCode(context), TryCast(carChoice.SelectedItem, PracticeCar)?.Code)
                                                             ShowPracticeTimes(TryCast(trackChoice.SelectedItem, PracticeTrack)?.Id, carCode)
                                                         End Sub)
            AddHandler setupButton.Click, Sub() EditCarSetup()
            raceStart.Items.AddRange(DirectRaceStart.Labels)
            raceStart.SelectedIndex = Array.IndexOf(DirectRaceStart.Values, settings.RaceStart)
            Field(race, "Race start", raceStart)
            Tip(raceStart, "Automatic uses staggered starts on stock Rally and Trailblazer stages, and Grid race elsewhere." & vbCrLf & "Staggered races compare elapsed times. Grid races start all cars together. CUSTOM tracks currently use Grid race.")
            AddHandler raceStart.SelectionChanged, Sub() RefreshOpponentHint()
            raceDifficulty.Items.AddRange(DirectRaceDifficulty.Labels)
            raceDifficulty.SelectedIndex = settings.RaceDifficulty + 1
            Field(race, "Race difficulty", raceDifficulty)
            Tip(raceDifficulty, "How hard the computer drivers race. Uses DiRT 2's difficulty levels." & vbCrLf & "Use game setting keeps your saved choice. Race mode only.")
            opponents.Value = settings.Opponents : Field(race, "AI opponents", opponents)
            laps.Value = settings.Laps : Field(race, "Laps (circuits)", laps)
            AddHandler trackChoice.SelectionChanged, Sub() RefreshLaps()
            launchMode.Items.AddRange({"Normal Launch", "Direct practice (experimental)", "Race (experimental)"})
            opponentCars.Items.AddRange({"Same as driver", "Mixed", "Same class"})
            opponentCars.SelectedIndex = Array.IndexOf({"same", "mixed", "class"}, settings.OpponentCars)
            AddHandler opponentCars.SelectionChanged, Sub() RefreshOpponentHint()
            AddHandler carChoice.SelectionChanged, Sub() RefreshOpponentHint()
            eventChoice.Items.AddRange(RaceCatalog.Current.Tracks.Where(Function(t) PrototypeTrack.Installed(t, context)).Select(Function(t) t.Event).Distinct().Order().Cast(Of Object).ToArray())

            AddHandler eventChoice.SelectionChanged, Sub()
                                                         Dim previous = TryCast(trackChoice.SelectedItem, PracticeTrack)?.Id
                                                         trackChoice.Items.Clear()
                                                         trackChoice.Items.AddRange(RaceCatalog.Current.Tracks.Where(Function(t) t.Event = CStr(eventChoice.SelectedItem) AndAlso PrototypeTrack.Installed(t, context)).OrderBy(Function(t) t.Label).Cast(Of Object).ToArray())
                                                         trackChoice.SelectedItem = trackChoice.Items.Cast(Of PracticeTrack).FirstOrDefault(Function(t) t.Id = previous)
                                                         If trackChoice.SelectedIndex < 0 AndAlso trackChoice.Items.Count > 0 Then trackChoice.SelectedIndex = 0
                                                     End Sub
            eventChoice.SelectedItem = RaceCatalog.Current.Track(settings.TrackId).Event
            If eventChoice.SelectedIndex < 0 AndAlso eventChoice.Items.Count > 0 Then eventChoice.SelectedIndex = 0
            trackChoice.SelectedItem = trackChoice.Items.Cast(Of PracticeTrack).FirstOrDefault(Function(t) t.Id = settings.TrackId)
            If trackChoice.SelectedIndex < 0 AndAlso trackChoice.Items.Count > 0 Then trackChoice.SelectedIndex = 0
            ' The saved stock car applies only to the stock list. With CUSTOM cars on, the picker has already restored the
            ' player's CUSTOM car; selecting here would pick its first entry, the Ferrari F2004, and save it over that choice.
            If Not customCars.CustomEnabled Then
                carChoice.SelectedItem = carChoice.Items.Cast(Of PracticeCar).FirstOrDefault(Function(c) c.Code = settings.CarCode)
                If carChoice.SelectedIndex < 0 AndAlso carChoice.Items.Count > 0 Then carChoice.SelectedIndex = 0
            End If
            AddHandler launchMode.SelectionChanged, Sub()
                                                        ApplyLaunchModeToCars()
                                                        For Each control As Control In {eventChoice, trackChoice, carChoice}
                                                            control.IsEnabled = launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2
                                                        Next
                                                        setupButton.IsEnabled = launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2
                                                        raceDifficulty.IsEnabled = launchMode.SelectedIndex = 2
                                                        raceStart.IsEnabled = launchMode.SelectedIndex = 2
                                                        opponents.IsEnabled = launchMode.SelectedIndex = 2
                                                        opponentCars.IsEnabled = launchMode.SelectedIndex = 2
                                                        RefreshOpponentHint()
                                                        RefreshLaps()
                                                    End Sub
            launchMode.SelectedIndex = Math.Max(0, Array.IndexOf({"menus", "practice", "race"}, settings.LaunchMode))
            content.Children.Add(opponentHint)
            Dim recordActions As New WrapPanel
            Dim records As New Button With {.Text = "Leaderboards…", .Name = "Leaderboards"}
            recordActions.Children.Add(records) : Mark(recordActions, records)
            AddHandler records.Click, Sub() SafeAction(Sub() ShowPracticeTimes())
            content.Children.Add(recordActions)
            content.Children.Add(HelpLink(Sub() ShowAbout(If(customTracks.CustomEnabled, "Custom tracks", "Getting started"))))
        End Sub
        ' Normal Launch uses the game's own car choice, so it hides the class, car, livery and CUSTOM cars rows, and
        ' Best times for the selected track and car. CUSTOM cars can't launch the game's menus, so while this panel is
        ' shown Normal Launch also switches them off (ProJict e3699964). The CUSTOM tracks panel keeps its own launch
        ' mode and car choice. Leaderboards stays: it isn't tied to the selection.
        Private Sub ApplyLaunchModeToCars()
            If customCars Is Nothing Then Return
            Dim direct = launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2
            For Each row As DependencyObject In {customCars.ClassFilter.Parent, customCars.Parent, customCars.LiveryChoice.Parent, customCars.Options.Parent, bestTimes.Parent}
                If row IsNot Nothing Then SetShown(row, direct)
            Next
            If Not direct AndAlso (customTracks Is Nothing OrElse Not customTracks.CustomEnabled) Then customCars.TurnOffCustom()
        End Sub
        Private leaderboards As LeaderboardPanel
        Private openingBoard As Boolean
        Private Sub ShowPracticeTimes(Optional trackId As String = "", Optional carCode As String = "")
            If trackId = "" Then
                shell.Select("Leaderboards")
                Return
            End If
            Dim times As New PracticeTimesWindow(context, trackId, carCode)
            If times.Prompt(Me) Then OpenBoard(trackId, times.OnlineCar)
        End Sub
        Private Async Sub OpenBoard(trackId As String, carId As String)
            openingBoard = True
            shell.Select("Leaderboards")
            openingBoard = False
            Await leaderboards.OpenAsync(trackId, carId)
        End Sub
        Private Sub EditCarSetup()
            Dim draft = If(settings.DirectCarSetup, New CarSetup()).Copy()
            Dim enabled = shell.Vehicle(Me, draft.Enabled, draft.Steps, CarSetup.Names, CarSetup.Low, CarSetup.High)
            If enabled.HasValue Then
                draft.Enabled = enabled.Value
                settings.DirectCarSetup = draft
            End If
        End Sub
        Private Sub RefreshBestTime()
            Dim track = TryCast(trackChoice.SelectedItem, PracticeTrack)
            Dim carCode = TryCast(carChoice.SelectedItem, PracticeCar)?.Code
            Try
                If customCars IsNot Nothing AndAlso customCars.CustomEnabled Then carCode = CustomCarService.SelectedCode(context)
            Catch ex As IOException
                carCode = Nothing
            End Try
            Dim text = If((launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2) AndAlso track IsNot Nothing AndAlso carCode IsNot Nothing, BestLapStore.Summary(context, track.Id, carCode), "")
            If bestTime.Text <> text Then bestTime.Text = text
            SetShown(bestTime, text <> "")
            bestTimes.IsEnabled = track IsNot Nothing
        End Sub
        Private Sub RefreshOpponentHint()
            RefreshLaunchAvailability()
            RefreshBestTime()
            If customTracks IsNot Nothing AndAlso customTracks.CustomEnabled Then
                opponentHint.Text = ""
                Return
            End If
            Dim vehicle = TryCast(carChoice.SelectedItem, PracticeCar)
            opponentHint.Text = If(launchMode.SelectedIndex <> 2, "", If(opponentCars.SelectedIndex = 2, "Opponent class: " & If(vehicle?.ClassName, "Select a car"), If(opponentCars.SelectedIndex = 1, "Mixed: all installed classes.", "All opponents use the same car as the driver.")))
            If launchMode.SelectedIndex = 2 AndAlso raceStart.SelectedIndex = 1 AndAlso Not DirectRaceStart.SupportsStaggered(TryCast(trackChoice.SelectedItem, PracticeTrack)?.Id) Then
                opponentHint.Text = "Staggered starts need a stock Rally or Trailblazer stage. Choose Automatic or Grid race for this track."
            End If
        End Sub
        Private Sub RefreshLaunchAvailability()
            RefreshRoadSheenSupport()
            Dim working = busy OrElse CustomCarService.Building OrElse (customTracks IsNot Nothing AndAlso customTracks.IsWorking)
            Dim desktopReason = LaunchBlockReason(False), vrReason = LaunchBlockReason(True)
            desktopButton.IsEnabled = desktopReason = "" : launchButton.IsEnabled = vrReason = ""
            shell?.Hint(desktopButton, desktopReason) : shell?.Hint(launchButton, vrReason)
            saveButton.IsEnabled = Not working : recoverButton.IsEnabled = Not working
            hostButton.IsEnabled = Not working AndAlso (customCars Is Nothing OrElse Not customCars.CustomEnabled) AndAlso (customTracks Is Nothing OrElse Not customTracks.CustomEnabled)
            If directLobby IsNot Nothing Then
                ' Direct uses the lobby's grid in a private game copy. Only XLLN needs a stock Race setup.
                directLobby.IsEnabled = directLobby.ActiveRoom OrElse Not working
                If directLobby.ActiveRoom Then recoverButton.IsEnabled = False
            End If
            joinButton.IsEnabled = hostButton.IsEnabled AndAlso If(SelectedHost()?.Joinable, False)
            Dim lanReason = If(working, "Finish the current session or build before starting LAN multiplayer.", If(Not hostButton.IsEnabled, "Turn off CUSTOM cars and CUSTOM tracks in Race setup for in-game LAN.", ""))
            shell.Hint(hostButton, lanReason)
            shell.Hint(joinButton, If(lanReason <> "", lanReason, If(Not joinButton.IsEnabled, "Select a joinable LAN host. Refresh the server list if necessary.", "")))
        End Sub
        Private Function LaunchBlockReason(vr As Boolean) As String
            If busy Then Return "A game session or recovery is already running. Wait for it to finish."
            If CustomCarService.Building Then Return "Wait for the custom car build to finish, or cancel it."
            If customTracks IsNot Nothing AndAlso customTracks.IsWorking Then Return "Wait for the custom track build to finish, or cancel it."
            If customTracks IsNot Nothing AndAlso customTracks.CustomEnabled Then Return customTracks.LaunchBlockReason(vr)
            Dim track = TryCast(trackChoice.SelectedItem, PracticeTrack)
            Dim mode = If(launchMode.SelectedIndex = 1, "practice", If(launchMode.SelectedIndex = 2, "race", "menus"))
            If customCars IsNot Nothing Then
                Dim reason = customCars.LaunchBlockReason(track?.Id, mode, vr, If(mode = "race", opponents.Value, 0))
                If reason <> "" Then Return reason
            End If
            If mode <> "menus" AndAlso (track Is Nothing OrElse carChoice.SelectedItem Is Nothing) Then Return "Choose an installed track and car."
            If mode = "race" AndAlso raceStart.SelectedIndex = 1 AndAlso Not DirectRaceStart.SupportsStaggered(track?.Id) Then
                Return "Staggered starts need a stock Rally or Trailblazer stage. Choose Automatic or Grid race for this track."
            End If
            Return ""
        End Function
        Private Async Sub ShowAbout(Optional topic As String = Nothing)
            Dim changed As Boolean
            Dim dialog As New AboutWindow(context, availableUpdate)
            AddHandler dialog.UpdatePreferenceChanged, Sub()
                                                           changed = True
                                                           InvalidateUpdateOffer()
                                                       End Sub
            If topic IsNot Nothing Then dialog.ShowInstructions(topic)
            dialog.Prompt(Me)
            If changed AndAlso Not IsClosed Then Await CheckStartupUpdate()
        End Sub
        Private Sub InvalidateUpdateOffer()
            updateGeneration += 1
            availableUpdate = Nothing
            updateText = ""
        End Sub
        Private Sub RefreshLaps()
            Dim track = TryCast(trackChoice.SelectedItem, PracticeTrack)
            laps.IsEnabled = (launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2) AndAlso track IsNot Nothing AndAlso track.Circuit
            If raceStart.Items.Count > 0 Then
                Dim label = "Automatic — " & If(DirectRaceStart.SupportsStaggered(track?.Id), "Rally (staggered)", "Grid race")
                Relabel(raceStart, 0, label)
            End If
            RefreshOpponentHint()
        End Sub
        Private Sub BuildSettingsTab()
            appearance.Items.AddRange({"Modern", "Classic"})
            appearance.SelectedIndex = If(settings.ModernInterface, 0, 1)
            runtimeChoice.Items.AddRange(VrRuntime.Labels)
            runtimeChoice.SelectedIndex = Array.IndexOf(VrRuntime.Modes, settings.RuntimeMode)
            runtimeBox.Text = settings.Runtime : runtimeBox.Name = "RuntimePath"
            Dim browse As New Button With {.Text = "Browse…"}
            AddHandler browse.Click, Sub()
                                         Dim dialog As New OpenFileDialog With {.Filter = "SteamVR x86 runtime|steamxr_win32.json", .FileName = "steamxr_win32.json"}
                                         If dialog.ShowDialog(OwnerOf(Me)) = True Then runtimeBox.Text = dialog.FileName
                                     End Sub
            Dim layerSummary As New Label With {.Name = "VrCompatibilitySummary"}
            Dim refreshLayers As Action = Sub()
                                              Dim count = VrLayerPreferences.Load(context).Bypasses.Count
                                              layerSummary.Text = If(count = 0, "No remembered OpenXR layer bypasses.", count & If(count = 1, " remembered OpenXR layer bypass.", " remembered OpenXR layer bypasses."))
                                          End Sub
            refreshLayers()
            AddHandler Me.Activated, Sub() refreshLayers()
            Dim manageLayers As New Button With {.Text = "Manage layer bypasses…", .Name = "ManageVrCompatibility"}
            AddHandler manageLayers.Click, Sub()
                                               Call (New CompatibilityWindow(context)).Prompt(Me)
                                               refreshLayers()
                                           End Sub
            skipStartupMovies.Text = "On" : skipStartupMovies.IsOn = settings.SkipStartupMovies
            skipIntroduction.Text = "On" : skipIntroduction.IsOn = settings.SkipIntroduction
            logging.Text = "On" : logging.IsOn = settings.LoggingEnabled
            shell.Add("Settings", "General", "Settings", shell.Settings(appearance, context.GameRoot, runtimeChoice, runtimeBox,
                AddressOf VrRuntime.SystemDescription, browse, layerSummary, manageLayers,
                {skipStartupMovies, skipIntroduction, logging}, Sub() ShowAbout("Getting started")))
        End Sub
        Private Sub BuildAdvancedTab()
            Dim content As New StackPanel()
            shell.Add("Settings", "Advanced", "Advanced", Scroll(content))
            Dim memory = Section(content, "Memory")
            laa.IsOn = settings.ExperimentalLaa
            Field(memory, "Large Address Aware (LAA)", laa)
            Tip(laa, "Lets DiRT 2 use up to 4 GB of address space on 64-bit Windows. May help crashes when loading another race; it is not a fix for every crash. Applies to desktop and VR on the next launch. The original executable is restored after play. Experimental and off by default.")
            Dim gameplay = Section(content, "Gameplay")
            flashback.IsOn = settings.ExperimentalFlashback
            Field(gameplay, "Frame-rate-independent rewind", flashback)
            backgroundPlay.IsOn = settings.KeepRunningUnfocused
            Field(gameplay, "Keep running when unfocused", backgroundPlay)
            Dim graphics = Section(content, "Graphics")
            extendedGrass.IsOn = settings.ExtendedGrass
            Field(graphics, "Extended grass distance", extendedGrass)
            Dim vrGraphics = Section(content, "VR graphics")
            extendedViews.IsOn = settings.VrExtendedViews
            Field(vrGraphics, "3D beyond the cockpit", extendedViews)
            replayCameras.IsOn = settings.VrReplayCameras
            Field(vrGraphics, "3D chase replays", replayCameras)
            replayTrackside.IsOn = settings.VrReplayTrackside
            Field(vrGraphics, "3D cinematic replays", replayTrackside)
            replayTrackside.IsEnabled = replayCameras.IsOn
            AddHandler replayCameras.Toggled, Sub() replayTrackside.IsEnabled = replayCameras.IsOn
            trailerMenus.IsOn = settings.VrTrailerMenus
            Field(vrGraphics, "3D menus", trailerMenus)
            paddockZoom.IsOn = settings.VrPaddockZoom
            Field(vrGraphics, "Paddock zoom (wheel or stick)", paddockZoom)
            paddockZoom.IsEnabled = trailerMenus.IsOn
            AddHandler trailerMenus.Toggled, Sub() paddockZoom.IsEnabled = trailerMenus.IsOn
            performanceDisplay.IsOn = settings.VrPerformanceDisplay
            Field(vrGraphics, "FPS + GPU usage (VR)", performanceDisplay)
            content.Children.Add(HelpLink(Sub() ShowAbout("Advanced")))
        End Sub
        Private Sub BuildGraphicsTab()
            Dim content As New StackPanel()
            filters = New FilterPanel(context, settings)
            shell.Add("Graphics", "Display & VR", "Graphics", Scroll(content))
            shell.Add("Graphics", "Filters", "Filters", Scroll(filters))
            Dim columns As New Columns() : content.Children.Add(columns)
            Dim desktop = Section(columns.Left, "Desktop")
            borderless.Text = "On" : borderless.IsOn = settings.BorderlessDesktop : Field(desktop, "Borderless fullscreen", borderless)
            Dim offered = DesktopResolutions.Offered(DesktopResolutions.Modes(), DesktopResolutions.Desktop())
            resolutionChoices = DesktopResolutions.Choices(settings.DesktopResolution, offered)
            For Each value In resolutionChoices
                desktopResolution.Items.Add(DesktopResolutions.Label(value, offered))
            Next
            desktopResolution.SelectedIndex = resolutionChoices.IndexOf(settings.DesktopResolution)
            desktopResolution.IsEnabled = Not borderless.IsOn
            AddHandler borderless.Toggled, Sub() desktopResolution.IsEnabled = Not borderless.IsOn
            Field(desktop, "Resolution", desktopResolution)
            Tip(desktopResolution, "The size of the game's picture on your monitor: the window's size when windowed, or the fullscreen mode." & vbCrLf & "Game setting keeps the one chosen in DiRT 2. Borderless fullscreen always uses the desktop resolution. Save and relaunch to apply.")
            desktopVSync.IsOn = settings.DesktopVSync : Field(desktop, "VSync", desktopVSync)
            desktopBloom.IsOn = settings.DesktopBloom : Field(desktop, "Bloom", desktopBloom)
            desktopAnisotropy.Value = Array.IndexOf(AnisotropicFiltering.Levels, settings.DesktopAnisotropy)
            Field(desktop, "Anisotropic filtering", desktopAnisotropy)
            desktopShadowDistance.Value = Array.IndexOf(DesktopShadows.Distances, settings.DesktopShadowDistance)
            desktopShadowDistanceInVr.IsOn = settings.DesktopShadowDistanceInVr
            Dim shadowDistance As New StackPanel With {.Name = "DesktopShadowDistanceOptions"}
            shadowDistance.Children.AddRange({desktopShadowDistance, desktopShadowDistanceInVr})
            Field(desktop, "Shadow distance", shadowDistance)
            Tip(shadowDistance, "Draws shadows farther ahead. Higher values may reduce performance and sharpness." & vbCrLf & "Requires DX11 and enabled shadows. Save and relaunch to apply.")
            Tip(desktopShadowDistanceInVr, "Use this shadow distance in VR too. Requires VR Shadows to be on. Detailed distance stays separate. Save and relaunch to apply.")
            desktopRoadSheen.UseTrackDefault = settings.DesktopRoadSheenDefault : desktopRoadSheen.Percent = settings.DesktopRoadSheen
            Field(desktop, "Road sheen (Experimental)", desktopRoadSheen)
            distanceBlurSlider.Value = Math.Clamp(settings.DistanceBlur, 0, 3)
            Field(desktop, "Distance blur (Experimental)", distanceBlurSlider)
            Tip(distanceBlurSlider, "Softens far scenery and the sky while you drive, like a camera focused on the road. The road, cars and HUD stay sharp." & vbCrLf & "Desktop only; needs DX11 and shadows on. Save and relaunch to apply.")
            Dim trackEffects = Section(columns.Left, "Supported track effects")
            trackDepthOfField.IsOn = settings.TrackDepthOfField
            Field(trackEffects, "Depth of field", trackDepthOfField)
            Tip(trackDepthOfField, "Enable distance blur on supported tracks (currently Pikes Peak)." & vbCrLf & "Applies to every car. Other tracks keep their original effects. Save and relaunch to apply.")
            Dim photo = Section(columns.Left, "DLSS 5 neural rendering (desktop)")
            Dim neuralRow As New DockPanel()
            neuralRuntime.Text = settings.NeuralRuntimeFolder : neuralRow.Children.Add(neuralRuntime)
            Dim neuralBrowse As New Button With {.Text = "Browse…", .Name = "NeuralRuntimeBrowse"}
            Dim neuralStatus As New Label With {.Name = "NeuralRuntimeStatus"}
            Dim refreshNeural As Action = Sub() neuralStatus.Text = NeuralRendering.Describe(neuralRuntime.Text)
            AddHandler neuralBrowse.Click, Sub()
                                               Dim picker As New OpenFolderDialog With {.Title = "Choose the folder that contains nvngx_dlssnr.dll.", .InitialDirectory = neuralRuntime.Text}
                                               If picker.ShowDialog(Me) = True Then neuralRuntime.Text = picker.FolderName
                                           End Sub
            AddHandler neuralRuntime.TextChanged, Sub() refreshNeural()
            DockPanel.SetDock(neuralBrowse, Dock.Right)
            neuralRow.Children.Insert(0, neuralBrowse)
            Field(photo, "DLSS 5 runtime folder (Experimental)", neuralRow)
            photo.Children.Add(neuralStatus)
            neuralWhileDriving.IsOn = settings.NeuralWhileDriving
            Field(photo, "Also while driving (Experimental)", neuralWhileDriving)
            Tip(neuralWhileDriving, "Also applies DLSS 5 Neural Rendering while you drive, on desktop. The HUD is drawn on top unprocessed, so it stays sharp. Press F8 while driving to change the settings in-game." & vbCrLf & "Heavy on the GPU and adds one frame of delay. Needs the runtime folder above. Save and relaunch to apply.")
            neuralStyle.Value = Math.Clamp(settings.NeuralStyle, 0, 2) : Field(photo, "Style", neuralStyle)
            neuralStrength.Value = Math.Clamp(settings.NeuralStrength, 0, 200) : Field(photo, "Strength", neuralStrength)
            neuralTone.Value = Math.Clamp(settings.NeuralTone, 0, 200) : Field(photo, "Local tone", neuralTone)
            neuralDetail.Value = Math.Clamp(settings.NeuralDetail, 0, 200) : Field(photo, "Local detail", neuralDetail)
            neuralPasses.Value = Math.Clamp(settings.NeuralPasses, 1, 3) : Field(photo, "Passes", neuralPasses)
            neuralMix.Value = Math.Clamp(settings.NeuralMix, 0, 100) : Field(photo, "Mix with original", neuralMix)
            neuralResolution.Value = Math.Clamp((settings.NeuralResolution + 5) \ 10, 5, 10) : Field(photo, "Resolution", neuralResolution)
            neuralFoveation.Value = If(settings.NeuralFoveation <= 0, 0, Math.Clamp((settings.NeuralFoveation - 15) \ 10, 1, 6)) : Field(photo, "Foveated centre", neuralFoveation)
            Tip(neuralStyle, "The overall look. Natural keeps the game's colours closest; Cinematic is muted and filmic. You can also change this in the Photo panel.")
            Tip(neuralStrength, "How strongly the effect is applied (100% is the runtime's default).")
            Tip(neuralTone, "Local contrast in shadows and highlights.")
            Tip(neuralDetail, "Fine detail on surfaces such as gravel, grass and fabric.")
            Tip(neuralPasses, "Runs the effect again on its own result for a stronger, more refined look. Each extra pass costs about as much as the first.")
            Tip(neuralMix, "Blends the result with the original picture; 100% shows only the neural rendering.")
            Tip(neuralResolution, "Runs the effect on a smaller picture and adds its changes to the full-resolution frame, so the picture stays sharp." & vbCrLf & "Lower is faster but the neural look is softer. With a foveated centre, this is the resolution of the edges.")
            Tip(neuralFoveation, "Keeps the centre of the picture at full resolution and lowers the edges, like CSP's foveated option." & vbCrLf & "Only works with Resolution below 100%. It adds a second, smaller pass, so it helps most at high resolutions.")
            Dim neuralOptions As Control() = {neuralStyle, neuralStrength, neuralTone, neuralDetail, neuralPasses, neuralMix, neuralResolution, neuralFoveation}
            refreshNeural = Sub()
                                neuralStatus.Text = NeuralRendering.Describe(neuralRuntime.Text)
                                Dim valid = NeuralRendering.Valid(neuralRuntime.Text)
                                neuralWhileDriving.IsEnabled = valid
                                For Each control As Control In neuralOptions : control.IsEnabled = valid : Next
                            End Sub
            refreshNeural()
            Tip(neuralRow, "Optional. A folder containing your own copy of NVIDIA's DLSS 5 Neural Rendering runtime (nvngx_dlssnr.dll). DiRT2VR does not include or download it." & vbCrLf & "Then press N in Photo Mode for a neural-rendered look. Needs an NVIDIA RTX GPU and DX11. Leave empty to turn it off. Save and relaunch to apply.")
            Dim render = Section(columns.Left, "VR rendering")
            renderScale.Value = settings.VrRenderScale : fieldOfView.Value = settings.FieldOfView
            mirrors.Items.AddRange({"Game setting", "On", "Off"})
            mirrors.SelectedIndex = Array.IndexOf({"game", "on", "off"}, settings.Mirrors)
            Field(render, "VR render scale", renderScale)
            msaa.Value = Array.IndexOf({0, 2, 4, 8}, settings.VrMsaa)
            Field(render, "Anti-aliasing (MSAA)", msaa)
            vrAnisotropy.Value = Array.IndexOf(AnisotropicFiltering.Levels, settings.VrAnisotropy)
            Field(render, "Anisotropic filtering", vrAnisotropy)
            AddHandler msaa.ValueChanged, Sub() RefreshMsaaWarning()
            RefreshMsaaWarning()
            Field(render, "Field of view", fieldOfView) : Field(render, "Car mirrors", mirrors)
            vrShadows.IsOn = settings.VrShadows : Field(render, "Shadows (experimental)", vrShadows)
            vrShadowQuality.Items.AddRange({"Game", "Low", "Medium", "High"})
            vrShadowQuality.SelectedIndex = settings.VrShadowQuality
            vrShadowQuality.IsEnabled = vrShadows.IsOn
            Field(render, "Shadow quality", vrShadowQuality)
            vrShadowDetailDistance.Value = settings.VrShadowDetailDistance
            vrShadowDetailDistance.IsEnabled = vrShadows.IsOn
            Field(render, "Detailed distance (experimental)", vrShadowDetailDistance)
            render.Children.Add(vrShadowWarning)
            Dim updateShadowControls As Action = Sub()
                                                     vrShadowQuality.IsEnabled = vrShadows.IsOn
                                                     vrShadowDetailDistance.IsEnabled = vrShadows.IsOn
                                                     SetShown(vrShadowWarning, vrShadows.IsOn AndAlso vrShadowDetailDistance.Value > 14)
                                                 End Sub
            AddHandler vrShadows.Toggled, Sub() updateShadowControls()
            AddHandler vrShadowDetailDistance.ValueChanged, Sub() updateShadowControls()
            updateShadowControls()
            vrCrowds.IsOn = settings.VrCrowds : Field(render, "Crowds (experimental)", vrCrowds)
            vrParticles.IsOn = settings.VrParticles : Field(render, "Particles (experimental)", vrParticles)
            vrBloom.IsOn = settings.VrBloom : Field(render, "Bloom", vrBloom)
            vrRoadSheen.UseTrackDefault = settings.VrRoadSheenDefault : vrRoadSheen.Percent = settings.VrRoadSheen
            Field(render, "Road sheen (Experimental)", vrRoadSheen)
            treeDetail.Value = settings.TreeDetail : objectDetail.Value = settings.ObjectDetail
            Field(render, "Tree detail", treeDetail) : Field(render, "Object detail", objectDetail)
            Field(render, "Headset refresh rate", refreshLabel)
            Field(render, "Requested scene", requestedResolution)
            ' Keep the warning outside the adjustable rows so changing MSAA does not
            ' shift neighbouring sliders. No empty warning row between settings.
            render.Children.Add(msaaWarning)
            Dim hud = Section(columns.Right, "VR HUD")
            hudDistance.Value = CInt(settings.HudDistance * 2D) : Field(hud, "Distance", hudDistance)
            hudFollow.Text = "On" : hudFollow.IsOn = settings.HudFollowView : Field(hud, "Follow view", hudFollow)
            hudGauges.Text = "Gauges" : hudPosition.Text = "Position" : hudProgress.Text = "Progress"
            hudGauges.IsOn = settings.HudGauges : hudLapTime.IsOn = settings.HudLapTime : hudPosition.IsOn = settings.HudPosition
            hudMap.IsOn = settings.HudMap : hudProgress.IsOn = settings.HudProgress
            Dim hudElements As New WrapPanel
            For Each element In {hudGauges, hudLapTime, hudPosition, hudMap, hudProgress}
                hudElements.Children.Add(element)
            Next
            Field(hud, "Show", hudElements)
            Dim sound = Section(columns.Right, "VR sound")
            headSound.IsOn = settings.VrHeadSound : Field(sound, "Sounds stay in place", headSound)
            sound.Children.Add(headSoundHint)
            Dim defaults As New Button With {.Text = "Restore defaults", .Name = "GraphicsDefaults"}
            AddHandler defaults.Click, Sub()
                                           borderless.IsOn = False : desktopResolution.SelectedIndex = 0 : desktopVSync.IsOn = True
                                           desktopBloom.IsOn = True : vrBloom.IsOn = True
                                           trackDepthOfField.IsOn = True
                                           desktopAnisotropy.Value = 0 : vrAnisotropy.Value = 0
                                           desktopShadowDistance.Value = 0
                                           desktopShadowDistanceInVr.IsOn = False
                                           distanceBlurSlider.Value = 0
                                           desktopRoadSheen.UseTrackDefault = True : vrRoadSheen.UseTrackDefault = True
                                           desktopRoadSheen.Percent = 25 : vrRoadSheen.Percent = 25
                                           filters.ResetSelections()
                                           msaa.Value = 1 : vrShadows.IsOn = False : vrShadowQuality.SelectedIndex = 0 : vrShadowDetailDistance.Value = 14 : vrCrowds.IsOn = False : vrParticles.IsOn = False
                                           renderScale.Value = 100 : fieldOfView.Value = 100 : mirrors.SelectedIndex = 0
                                           desktopCockpitFov.Value = DesktopSeatTransaction.GameFov
                                           hudFollow.IsOn = False : hudDistance.Value = 2
                                           headSound.IsOn = True
                                           treeDetail.Value = 0 : objectDetail.Value = 0 : hudGauges.IsOn = False
                                           For Each element In {hudLapTime, hudPosition, hudMap, hudProgress}
                                               element.IsOn = True
                                           Next
                                       End Sub
            BuildSeatSettings(columns.Right)
            columns.Right.Children.Add(defaults)
            columns.Right.Children.Add(HelpLink(Sub() ShowAbout("VR rendering")))
            columns.Right.Children.Add(actualResolution)
            AddHandler renderScale.ValueChanged, Sub() RefreshGraphicsSummary()
            AddHandler fieldOfView.ValueChanged, Sub() RefreshGraphicsSummary()
            RefreshGraphicsSummary()
            RefreshResolutionReport()
            RefreshRoadSheenSupport()
        End Sub
        Private Sub RefreshRoadSheenSupport()
            Dim layout As String = Nothing
            If replayLibrarySelected Then
                layout = replays?.SelectedTrackId
            ElseIf customTracks IsNot Nothing AndAlso customTracks.CustomEnabled Then
                layout = customTracks.SelectedLayoutId
            ElseIf launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2 Then
                layout = TryCast(trackChoice.SelectedItem, PracticeTrack)?.Id
            End If
            desktopRoadSheen.SetTrack(layout) : vrRoadSheen.SetTrack(layout)
        End Sub
        Private Sub RefreshGraphicsSummary()
            Dim eye = HeadsetStatus.LastEye(context)
            Dim preview As New VrSettings With {.VrRenderScale = CInt(renderScale.Value), .FieldOfView = CInt(fieldOfView.Value), .HeadsetEye = eye}
            Dim limit = VrResolution.Limit(eye, preview.FieldOfView)
            requestedResolution.Text = $"{preview.RenderWidth} × {preview.RenderHeight} per eye" &
                If(eye.IsEmpty, " (your headset's size is read at the next VR launch)", $" (headset {eye.Width} × {eye.Height})") &
                If(preview.VrRenderScale > limit, $"; limited to {limit}% here", "")
            renderScale.ToolTip = "Requested scene: " & requestedResolution.Text
        End Sub
        Private Sub RefreshResolutionReport()
            Dim description = "Actual resolution: not reported yet. Start a VR session to measure it."
            Try
                Dim path = IO.Path.Combine(context.UserRoot, "resolution.json")
                If File.Exists(path) Then description = If(Files.ReadJson(Of ResolutionStatus)(path)?.Description(), "Resolution report unavailable.")
            Catch ex As IOException
                description = "Resolution report unavailable."
            Catch ex As UnauthorizedAccessException
                description = "Resolution report unavailable."
            Catch ex As System.Text.Json.JsonException
                description = "Resolution report unavailable."
            End Try
            ' Avoid laying out both the placeholder and the report on every timer tick.
            If actualResolution.Text <> description Then actualResolution.Text = description
        End Sub
        Private Sub RefreshMsaaWarning()
            msaaWarning.Text = If(msaa.Value >= 2, If(msaa.Value = 3, "8×: very high memory cost; may cause VR crashes.", "4×: higher memory cost; reduce if VR is unstable."), "")
        End Sub
        Private Sub RefreshDisplayRate()
            refreshLabel.Text = "Headset software controlled"
            Try
                Dim summaryPath = IO.Path.Combine(context.UserRoot, "headset.json")
                If File.Exists(summaryPath) Then
                    Dim summary = Files.ReadJson(Of HeadsetStatus)(summaryPath)
                    refreshLabel.Text = If(summary.RefreshHz <> "", $"{summary.RefreshHz} Hz (last launch)", "Headset software controlled")
                    Return
                End If
                Dim logs = IO.Path.Combine(context.UserRoot, "logs")
                If Not Directory.Exists(logs) Then Return
                Dim latest = Directory.GetDirectories(logs).OrderByDescending(Function(path) IO.Path.GetFileName(path)).FirstOrDefault()
                If latest Is Nothing Then Return
                Dim report = IO.Path.Combine(latest, "preflight.txt")
                If Not File.Exists(report) Then Return
                Dim match = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(report), "(?m)^display_refresh_hz=([0-9.]+)")
                refreshLabel.Text = If(match.Success, $"{match.Groups(1).Value} Hz (last launch)", "Headset software controlled")
            Catch ex As IOException
                refreshLabel.Text = "Headset refresh report is unavailable. Check your headset software."
            Catch ex As UnauthorizedAccessException
                refreshLabel.Text = "Cannot read the previous headset report."
            End Try
        End Sub
        Private Sub SafeAction(action As Action)
            Try
                action()
            Catch ex As Exception
                Confirm(Me, ex.Message, "DiRT2VR", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub
        Private Sub SaveSettings()
            RefreshRuntimePreference()
            settings.RuntimeMode = VrRuntime.Modes(runtimeChoice.SelectedIndex)
            settings.ModernInterface = appearance.SelectedIndex = 0
            settings.Runtime = runtimeBox.Text.Trim()
            settings.LoggingEnabled = logging.IsOn
            settings.ExperimentalFlashback = flashback.IsOn
            settings.ExperimentalLaa = laa.IsOn
            settings.KeepRunningUnfocused = backgroundPlay.IsOn
            settings.VrExtendedViews = extendedViews.IsOn
            settings.VrReplayCameras = replayCameras.IsOn
            settings.VrReplayTrackside = replayTrackside.IsOn
            settings.VrTrailerMenus = trailerMenus.IsOn
            settings.VrPaddockZoom = paddockZoom.IsOn
            settings.ExtendedGrass = extendedGrass.IsOn
            settings.NeuralRuntimeFolder = neuralRuntime.Text.Trim()
            settings.NeuralWhileDriving = neuralWhileDriving.IsOn
            settings.NeuralStyle = CInt(neuralStyle.Value) : settings.NeuralStrength = CInt(neuralStrength.Value)
            settings.NeuralTone = CInt(neuralTone.Value) : settings.NeuralDetail = CInt(neuralDetail.Value)
            settings.NeuralPasses = CInt(neuralPasses.Value) : settings.NeuralMix = CInt(neuralMix.Value)
            settings.NeuralResolution = CInt(neuralResolution.Value) * 10 : settings.NeuralFoveation = If(CInt(neuralFoveation.Value) = 0, 0, 20 + CInt(neuralFoveation.Value) * 10)
            settings.VrPerformanceDisplay = performanceDisplay.IsOn
            settings.VrSteeringAnimation = steeringAnimation.IsOn
            settings.SteeringObserveOnly = steeringObserve.IsOn
            settings.ChaseFreeLook = chaseFreeLook.IsOn
            settings.ChaseKeepAngle = chaseKeepAngle.IsOn
            settings.ForceFeedbackOn = forceFeedback.IsOn
            settings.ControllerRumble = rumbleStrength.Value * 10
            settings.RumbleEngine = rumbleEngine.Value * 5 : settings.RumbleBraking = rumbleBraking.Value * 5
            settings.ChaseMouseSensitivity = chaseMouse.Value : settings.ChaseStickSensitivity = chaseStick.Value
            settings.ChaseMaxZoomOut = chaseMaxZoomOut.Value * 10
            settings.ChaseMouseMode = {"left", "right", "always"}(chaseMouseMode.SelectedIndex)
            settings.ChaseInvertVertical = chaseInvert.IsOn
            settings.SkipIntroduction = skipIntroduction.IsOn
            settings.SkipStartupMovies = skipStartupMovies.IsOn
            settings.BorderlessDesktop = borderless.IsOn
            settings.DesktopResolution = resolutionChoices(desktopResolution.SelectedIndex)
            settings.DesktopVSync = desktopVSync.IsOn
            settings.DesktopBloom = desktopBloom.IsOn : settings.VrBloom = vrBloom.IsOn
            settings.TrackDepthOfField = trackDepthOfField.IsOn
            settings.DesktopAnisotropy = AnisotropicFiltering.Levels(desktopAnisotropy.Value)
            settings.DesktopShadowDistance = DesktopShadows.Distances(desktopShadowDistance.Value)
            settings.DistanceBlur = CInt(distanceBlurSlider.Value)
            settings.DesktopShadowDistanceInVr = desktopShadowDistanceInVr.IsOn
            settings.DesktopCockpitFov = desktopCockpitFov.Value
            settings.VrAnisotropy = AnisotropicFiltering.Levels(vrAnisotropy.Value)
            settings.DesktopRoadSheenDefault = desktopRoadSheen.UseTrackDefault : settings.DesktopRoadSheen = desktopRoadSheen.Percent
            settings.VrRoadSheenDefault = vrRoadSheen.UseTrackDefault : settings.VrRoadSheen = vrRoadSheen.Percent
            settings.VrRenderScale = CInt(renderScale.Value)
            settings.VrMsaa = {0, 2, 4, 8}(msaa.Value) : settings.VrShadows = vrShadows.IsOn
            settings.VrShadowDetailDistance = vrShadowDetailDistance.Value
            settings.VrShadowQuality = vrShadowQuality.SelectedIndex
            settings.VrCrowds = vrCrowds.IsOn
            settings.VrParticles = vrParticles.IsOn
            settings.VrPhotoJpeg = vrPhotoJpeg.IsOn
            settings.VrPhotoCrossEyed = vrPhotoCrossEyed.IsOn
            settings.FieldOfView = CInt(fieldOfView.Value) : settings.Mirrors = {"game", "on", "off"}(mirrors.SelectedIndex)
            settings.HudFollowView = hudFollow.IsOn
            settings.VrHeadSound = headSound.IsOn
            settings.HudDistance = hudDistance.Value / 2D
            settings.TreeDetail = treeDetail.Value : settings.ObjectDetail = objectDetail.Value
            settings.HudGauges = hudGauges.IsOn : settings.HudLapTime = hudLapTime.IsOn : settings.HudPosition = hudPosition.IsOn
            settings.HudMap = hudMap.IsOn : settings.HudProgress = hudProgress.IsOn
            settings.LaunchMode = {"menus", "practice", "race"}(launchMode.SelectedIndex)
            settings.Opponents = CInt(opponents.Value)
            settings.OpponentCars = {"same", "mixed", "class"}(opponentCars.SelectedIndex)
            settings.Laps = CInt(laps.Value)
            settings.RaceDifficulty = raceDifficulty.SelectedIndex - 1
            settings.RaceStart = DirectRaceStart.Values(raceStart.SelectedIndex)
            settings.CarGrade = customCars.Grades.Value
            If settings.DirectMode AndAlso Not customTracks.CustomEnabled Then
                Dim track = TryCast(trackChoice.SelectedItem, PracticeTrack)
                Dim car = TryCast(carChoice.SelectedItem, PracticeCar)
                If track Is Nothing OrElse car Is Nothing Then Throw New IOException("Select an installed track and car, or use Normal Launch.")
                RaceCatalog.Current.ValidateInstalled(context, track.Id, car.Code)
                settings.TrackId = track.Id : settings.CarCode = If(customCars.CustomEnabled, customCars.StockSelection, car.Code)
            End If
            settings.Validate()
            filters.Save(settings)
            SaveSeats()
            Files.SaveJson(context.PreferencesPath, settings)
            customTracks.Save()
            stateLabel.Text = "Settings saved. Changes apply to the next session."
        End Sub
        Private Sub RefreshRuntimePreference()
            ' A quick-launch child can remember a choice while this window stays open.
            ' Preserve deliberate unsaved UI changes; otherwise adopt that saved choice.
            If runtimeChoice.SelectedIndex < 0 OrElse VrRuntime.Modes(runtimeChoice.SelectedIndex) <> settings.RuntimeMode Then Return
            Dim saved = VrSettings.Load(context)
            settings.RuntimeMode = saved.RuntimeMode
            runtimeChoice.SelectedIndex = Array.IndexOf(VrRuntime.Modes, saved.RuntimeMode)
        End Sub
        Private Async Function RunCacheCleanup() As Task
            Dim receipt = Await CacheCleanup.RunAsync(context)
            ' A large backlog is removed a few seconds at a time: come back in a minute until done.
            If Not IsClosed Then cacheTimer.Interval = TimeSpan.FromMilliseconds(If(receipt.Incomplete, 60000, 3600000))
        End Function
        Private Sub Spawn(ParamArray arguments As String())
            Dim launching = arguments.Contains("--launch")
            If launching AndAlso (busy OrElse launchProgress IsNot Nothing) Then Return
            If launching Then CacheCleanup.PauseForLaunch()
            Dim start As New ProcessStartInfo(Environment.ProcessPath) With {.UseShellExecute = False, .CreateNoWindow = True}
            For Each arg In arguments.Concat({"--game", context.GameRoot})
                start.ArgumentList.Add(arg)
            Next
            If arguments.Contains("--launch") AndAlso Not arguments.Contains("--desktop") AndAlso Environment.GetCommandLineArgs().Contains("--diagnostic-capture") Then start.ArgumentList.Add("--diagnostic-capture")
            If Not launching Then
                Using child = Process.Start(start)
                End Using
                Return
            End If
            ' Hold the busy state before the child has written its first session.json.
            busy = True : launchEndedMessage = ""
            RefreshLaunchAvailability() : shell.Page.IsEnabled = False
            Dim desktop = arguments.Contains("--desktop") OrElse (arguments.Contains("--lan-host") OrElse arguments.Contains("--lan-join")) AndAlso Not arguments.Contains("--vr")
            Try
                Dim monitor = New LaunchProgressMonitor(Me, context, Not desktop, start)
                launchProgress = monitor
                AddHandler monitor.Completed, Sub()
                                                  If launchProgress IsNot monitor OrElse IsClosed Then Return
                                                  launchProgress = Nothing
                                                  If monitor.State.EndedWithoutStatus Then launchEndedMessage = "Launch ended before the game window appeared"
                                                  ' Keep foreground permission available until the renderer exists.
                                                  If desktop AndAlso monitor.State.WindowReady Then WindowState = WindowState.Minimized
                                                  RefreshStatus()
                                              End Sub
            Catch
                launchProgress?.Dispose() : launchProgress = Nothing
                RefreshStatus() : Throw
            End Try
        End Sub
        Private Sub RefreshBindings()
            For action = 0 To 8
                Dim key = Shortcut(action)
                ShortcutButton(action).Text = If(keyboardCapture = action, "Press a key…", If(key.Key = 0, "Unassigned", KeyLabel(key.Key, key.Modifiers)))
            Next
            Dim devices = input.Snapshot()
            For action = 0 To SeatActions.Names.Length - 1
                Dim selectedAction = action
                Dim assignments = settings.Bindings.Where(Function(b) b.Action = selectedAction).ToArray()
                Dim rows = assignments.Select(Function(binding)
                                                  Dim connected = devices.Any(Function(s) s.Source = binding.Source AndAlso s.Device = binding.Device AndAlso s.Connected)
                                                  Return binding.Label & " — " & String.Join(" + ", binding.Buttons.Select(Function(b) ControllerNames.ButtonName(binding.Source, b))) & If(connected, "", " [disconnected / not detected]")
                                              End Function).ToArray()
                bindingCells(action)?.UpdateBindings(assignments, rows)
            Next
        End Sub
        Private Shared Function KeyLabel(key As Integer, modifiers As Integer) As String
            Return If((modifiers And 1) <> 0, "Ctrl+", "") & If((modifiers And 2) <> 0, "Alt+", "") & If((modifiers And 4) <> 0, "Shift+", "") & KeyInterop.KeyFromVirtualKey(key).ToString()
        End Function
        Private Sub CancelBindingCapture()
            keyboardCapture = -1 : controllerCapture = -1 : capturedDevice = Nothing
            buttonCapture = Nothing : replacementBinding = Nothing
            inputLabel.Text = "Click a binding to change it."
        End Sub
        Private Sub BeginKeyCapture(action As Integer)
            If busy Then Return
            CancelBindingCapture()
            keyboardCapture = action : controllerCapture = -1
            inputLabel.Text = "Press a key with optional Ctrl/Alt/Shift. Escape cancels."
            RefreshBindings()
        End Sub
        Protected Overrides Sub OnPreviewKeyDown(e As KeyEventArgs)
            Dim code = VirtualKey(e)
            If code = 112 AndAlso keyboardCapture < 0 Then
                ShowAbout()
                e.Handled = True
                Return
            End If
            If code = 27 AndAlso (keyboardCapture >= 0 OrElse controllerCapture >= 0) Then
                CancelBindingCapture()
                inputLabel.Text = "Binding cancelled." : RefreshBindings() : e.Handled = True : Return
            End If
            If keyboardCapture >= 0 Then
                e.Handled = True
                If Not VrSettings.ValidKey(code) Then Return
                Dim modifiers = If(Keyboard.Modifiers.HasFlag(ModifierKeys.Control), 1, 0) Or If(Keyboard.Modifiers.HasFlag(ModifierKeys.Alt), 2, 0) Or If(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift), 4, 0)
                If Keyboard.Modifiers.HasFlag(ModifierKeys.Alt) AndAlso (code = 115 OrElse code = 9) Then Return
                Dim previous = Shortcut(keyboardCapture)
                AssignShortcut(keyboardCapture, code, modifiers)
                Try
                    SeatActions.Validate(settings)
                Catch ex As IOException
                    AssignShortcut(keyboardCapture, previous.Key, previous.Modifiers)
                    inputLabel.Text = ex.Message : Return
                End Try
                keyboardCapture = -1 : inputLabel.Text = "Keyboard binding captured. Save settings to keep it."
                RefreshBindings() : Return
            End If
            MyBase.OnPreviewKeyDown(e)
        End Sub
        Private Sub BeginControllerCapture(action As Integer)
            If busy Then Return
            input.Poll()
            CancelBindingCapture()
            keyboardCapture = -1 : controllerCapture = action : capturedDevice = Nothing
            buttonCapture = New ControllerCapture(input.Snapshot())
            inputLabel.Text = "Press one or two buttons together, then release them. Escape cancels."
            RefreshBindings()
        End Sub
        Private Sub OnController(sample As ControllerSample)
            RefreshBindings()
            If controllerCapture < 0 Then
                Dim available = input.Snapshot().Where(Function(s) s.Connected).Select(Function(s) s.Label & If(s.Buttons.Count > 0, ": " & String.Join(" + ", s.Buttons.Select(Function(b) ControllerNames.ButtonName(s.Source, b))), ": connected")).ToArray()
                If keyboardCapture < 0 Then inputLabel.Text = If(available.Length = 0, "No controller detected. Connect a device; press and release a wheel button to detect it.", String.Join("; ", available))
                Return
            End If
            Dim binding = buttonCapture.Update(sample, controllerCapture)
            If binding Is Nothing Then Return
            controllerCapture = -1 : capturedDevice = Nothing
            Dim previous = replacementBinding
            replacementBinding = Nothing
            If previous IsNot Nothing Then settings.Bindings.Remove(previous)
            settings.Bindings.Add(binding)
            Try
                settings.Validate()
                inputLabel.Text = "Controller binding captured. Save settings to keep it."
            Catch ex As Exception
                settings.Bindings.Remove(binding)
                If previous IsNot Nothing Then settings.Bindings.Add(previous)
                inputLabel.Text = ex.Message
            End Try
            RefreshBindings()
        End Sub
        Private Sub RefreshStatus()
            Try
                If DateTime.UtcNow >= nextResolutionRefresh Then
                    RefreshResolutionReport() : nextResolutionRefresh = DateTime.UtcNow.AddSeconds(1)
                    customTracks?.RefreshBestTime() : RefreshBestTime()
                End If
                Dim statusPath = IO.Path.Combine(context.UserRoot, "session.json")
                Dim status As SessionStatus = Nothing, statusError As String = ""
                Try
                    status = SessionStatus.Read(statusPath)
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is System.Text.Json.JsonException
                    statusError = ex.Message
                End Try
                busy = launchProgress IsNot Nothing OrElse (status Is Nothing AndAlso context.GameRunning())
                If status IsNot Nothing AndAlso status.State <> "Ready" AndAlso status.State <> "Failed" Then
                    Try
                        Using owner = Process.GetProcessById(status.ProcessId)
                            busy = busy OrElse (Not owner.HasExited AndAlso owner.ProcessName = Process.GetCurrentProcess().ProcessName)
                        End Using
                    Catch
                    End Try
                End If
                RefreshSeatAvailability()
                RefreshLaunchAvailability()
                refreshServers.IsEnabled = Not busy AndAlso Not scanning
                shell.Page.IsEnabled = Not busy OrElse If(directLobby?.ActiveRoom, False)
                Dim currentStatus = If(status Is Nothing, "", status.State & status.UpdatedUtc.ToString("O"))
                If currentStatus <> lastStatus Then
                    lastStatus = currentStatus : RefreshDisplayRate()
                    RefreshRuntimePreference()
                End If
                If launchProgress IsNot Nothing Then
                    stateLabel.Text = launchProgress.State.Message
                ElseIf launchEndedMessage <> "" Then
                    stateLabel.Text = launchEndedMessage
                ElseIf busy Then
                    stateLabel.Text = If(status Is Nothing, "Game is running; session status is unavailable.", status.State & If(status.Message <> "", ": " & status.Message, ""))
                ElseIf New AssetTransaction(context).Pending OrElse New GraphicsTransaction(context).Pending OrElse New LanTransaction(context).Pending OrElse New StartupMovies(context).Pending OrElse New DirectMenus(context).Pending OrElse CustomTrackService.RecoveryPending(context) Then
                    stateLabel.Text = "Recovery pending. Close the game and choose Restore original files."
                ElseIf status IsNot Nothing AndAlso status.State = "Failed" Then
                    stateLabel.Text = status.FailureDescription(context.GameRunning())
                ElseIf status IsNot Nothing AndAlso status.DisplayWarning <> "" Then
                    stateLabel.Text = "Ready — " & status.DisplayWarning
                ElseIf statusError <> "" Then
                    stateLabel.Text = statusError
                ElseIf Not File.Exists(IO.Path.Combine(context.GameRoot, "dirt2_game.exe")) Then
                    stateLabel.Text = "Extract the complete package into your DiRT 2 game folder."
                Else
                    stateLabel.Text = "Ready — the game build and files will be checked before launching."
                End If
            Catch ex As Exception
                stateLabel.Text = If(launchProgress IsNot Nothing, launchProgress.State.Message, If(launchEndedMessage <> "", launchEndedMessage, ex.Message))
            End Try
        End Sub
    End Class
End Namespace
