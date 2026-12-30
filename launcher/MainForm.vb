Imports System.Windows.Forms
Imports System.Drawing
Imports System.Threading.Tasks

Public Partial Class MainForm
    Inherits LauncherForm
    Private ReadOnly cacheTimer As New System.Windows.Forms.Timer With {.Interval = 3600000}
    Private ReadOnly settingsTips As New ToolTip With {.InitialDelay = 450, .ReshowDelay = 150, .AutoPopDelay = 15000, .ShowAlways = True}
    Private launchTips As LaunchButtonTips
    Private ReadOnly context As InstallContext
    Private settings As VrSettings
    Private replayLibrarySelected As Boolean
    Private replays As ReplayPanel
    Private windowReady As Boolean
    Private lastWindowState As FormWindowState = FormWindowState.Normal
    Private ReadOnly modernInterface As New AppearanceSwitch("Modern  ·  WPF", "Classic  ·  Windows Forms")
    Private ReadOnly bindingCells(SeatActions.Names.Length - 1) As ControllerBindingCell
    Private replacementBinding As ControllerBinding
    Private ReadOnly runtimeBox As New TextBox With {.Dock = DockStyle.Fill}
    Private ReadOnly runtimeChoice As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Fill, .Name = "VrRuntimeMode"}
    Private ReadOnly flashback As New CheckBox With {.Text = "On (Experimental)", .Name = "ExperimentalFlashback", .AccessibleName = "Frame-rate-independent rewind (Experimental)", .AutoSize = True}
    Private ReadOnly laa As New CheckBox With {.Text = "On (Experimental)", .Name = "ExperimentalLaa", .AccessibleName = "Large Address Aware (Experimental)", .AutoSize = True}
    Private ReadOnly backgroundPlay As New CheckBox With {.Text = "On (Experimental)", .Name = "KeepRunningUnfocused", .AccessibleName = "Keep running when unfocused (Experimental)", .AutoSize = True}
    Private ReadOnly logging As New CheckBox With {.Text = "Enable diagnostic logging", .Name = "LoggingEnabled", .AutoSize = True}
    Private ReadOnly chaseFreeLook As New CheckBox With {.Text = "On (Experimental)", .Name = "ChaseFreeLook", .AccessibleName = "Free look", .AutoSize = True}
    Private ReadOnly forceFeedback As New CheckBox With {.Text = "Keep on", .Name = "ForceFeedbackOn", .AccessibleName = "Keep force feedback on", .AutoSize = True}
    Private ReadOnly rumbleStrength As New ValueSlider("ControllerRumble", 10, 40, 30, valueLabels:=Enumerable.Range(10, 31).Select(Function(value) (value * 10).ToString() & "%").ToArray()) With {.AccessibleName = "Controller rumble strength"}
    Private ReadOnly rumbleEngine As New ValueSlider("RumbleEngine", 0, 20, 8, valueLabels:=Enumerable.Range(0, 21).Select(Function(value) If(value = 0, "Off", (value * 5).ToString() & "%")).ToArray()) With {.AccessibleName = "Engine rumble"}
    Private ReadOnly rumbleBraking As New ValueSlider("RumbleBraking", 0, 20, 12, valueLabels:=Enumerable.Range(0, 21).Select(Function(value) If(value = 0, "Off", (value * 5).ToString() & "%")).ToArray()) With {.AccessibleName = "Braking rumble"}
    Private ReadOnly chaseKeepAngle As New CheckBox With {.Text = "Keep camera angle", .Name = "ChaseKeepAngle", .AutoSize = True}
    Private ReadOnly chaseInvert As New CheckBox With {.Text = "On", .Name = "ChaseInvertVertical", .AutoSize = True}
    Private ReadOnly chaseMouse As New ValueSlider("ChaseMouseSensitivity", 25, 300, 100, "%")
    Private ReadOnly chaseMouseMode As New MouseLookPicker()
    Private ReadOnly chaseStick As New ValueSlider("ChaseStickSensitivity", 25, 300, 100, "%")
    Private ReadOnly chaseMaxZoomOut As New ValueSlider("ChaseMaxZoomOut", 18, 100, 18, valueLabels:=Enumerable.Range(18, 83).Select(Function(value) (value * 10).ToString() & "%").ToArray())
    Private ReadOnly skipIntroduction As New CheckBox With {.Text = "Skip introduction for LAN multiplayer", .Name = "SkipIntroduction", .AutoSize = True}
    Private ReadOnly skipStartupMovies As New CheckBox With {.Text = "Skip startup logo movies (single-player launches)", .Name = "SkipStartupMovies", .AutoSize = True}
    Private ReadOnly serverList As New LanServerList With {.Name = "LanServers", .View = View.Details, .FullRowSelect = True, .MultiSelect = False, .HideSelection = False, .Dock = DockStyle.Top, .Height = 300, .ShowItemToolTips = True}
    Private ReadOnly hostButton As New Button With {.Name = "HostLAN", .Text = "HOST", .AutoSize = True}
    Private ReadOnly joinButton As New Button With {.Name = "JoinLAN", .Text = "JOIN", .AutoSize = True, .Enabled = False}
    Private ReadOnly refreshServers As New Button With {.Name = "RefreshLAN", .Text = "Refresh", .AutoSize = True}
    Private ReadOnly multiplayerMode As ComboBox = Choice("MultiplayerMode")
    Private directLobby As DirectLobbyForm
    Private ReadOnly browserStatus As New Label With {.AutoSize = True, .MaximumSize = New Size(710, 0), .Text = "Open Multiplayer to find LAN hosts."}
    Private scanning As Boolean
    Private nextScan As DateTime
    Private ReadOnly stateLabel As New Label With {.AutoSize = True, .MaximumSize = New Size(740, 0)}
    Private ReadOnly inputLabel As New Label With {.AutoSize = False, .AutoEllipsis = True, .Name = "InputStatus"}
    Private ReadOnly bindingLists As ListBox() = Enumerable.Range(0, SeatActions.Names.Length).Select(Function(i) New ListBox()).ToArray()
    Private ReadOnly tabs As New ModernTabs With {.Dock = DockStyle.Fill, .Name = "LauncherTabs"}
    Private ReadOnly launchMode As ComboBox = Choice("LaunchMode")
    Private ReadOnly raceStart As ComboBox = Choice("RaceStart")
    Private ReadOnly eventChoice As ComboBox = Choice("PracticeEvent")
    Private ReadOnly trackChoice As ComboBox = Choice("PracticeTrack")
    Private ReadOnly carChoice As ComboBox = Choice("PracticeCar")
    Private ReadOnly opponents As New ValueSlider("Opponents", 1, 7, 7) With {.AccessibleName = "AI opponents"}
    Private ReadOnly laps As New ValueSlider("Laps", 1, 20, 1) With {.AccessibleName = "Laps"}
    Private ReadOnly borderless As New CheckBox With {.Text = "Borderless fullscreen (desktop only)", .Name = "BorderlessDesktop", .AutoSize = True}
    Private ReadOnly desktopResolution As ComboBox = Choice("DesktopResolution")
    Private resolutionChoices As List(Of String)
    Private ReadOnly desktopVSync As New CheckBox With {.Text = "On", .Name = "DesktopVSync", .AutoSize = True}
    Private ReadOnly desktopBloom As New CheckBox With {.Text = "On", .Name = "DesktopBloom", .AutoSize = True}
    Private ReadOnly trackDepthOfField As New CheckBox With {.Text = "On", .Name = "TrackDepthOfField", .AutoSize = True}
    Private ReadOnly neuralRuntime As New TextBox With {.Name = "NeuralRuntimeFolder", .AccessibleName = "DLSS 5 runtime folder", .Width = 320}
    Private ReadOnly neuralStyle As New ValueSlider("NeuralStyle", 0, 2, 1, valueLabels:={"Standard", "Natural", "Cinematic"})
    Private ReadOnly neuralStrength As New ValueSlider("NeuralStrength", 0, 200, 100, "%", recommendedValue:=100)
    Private ReadOnly neuralTone As New ValueSlider("NeuralTone", 0, 200, 100, "%", recommendedValue:=100)
    Private ReadOnly neuralDetail As New ValueSlider("NeuralDetail", 0, 200, 100, "%", recommendedValue:=100)
    Private ReadOnly neuralPasses As New ValueSlider("NeuralPasses", 1, 3, 1)
    Private ReadOnly neuralMix As New ValueSlider("NeuralMix", 0, 100, 100, "%")
    Private ReadOnly neuralResolution As New ValueSlider("NeuralResolution", 5, 10, 10, valueLabels:={"50%", "60%", "70%", "80%", "90%", "100%"})
    Private ReadOnly neuralFoveation As New ValueSlider("NeuralFoveation", 0, 6, 0, valueLabels:={"Off", "30%", "40%", "50%", "60%", "70%", "80%"})
    Private ReadOnly neuralWhileDriving As New CheckBox With {.Text = "On", .Name = "NeuralWhileDriving", .AccessibleName = "DLSS 5 while driving", .AutoSize = True}
    Private ReadOnly vrBloom As New CheckBox With {.Text = "On", .Name = "VrBloom", .AutoSize = True}
    Private ReadOnly desktopAnisotropy As New ValueSlider("DesktopAnisotropy", 0, 5, 0, valueLabels:={"Game", "Off", "2×", "4×", "8×", "16×"})
    Private ReadOnly distanceBlurSlider As New ValueSlider("DistanceBlur", 0, 3, 0, valueLabels:=DistanceBlur.Labels)
    Private ReadOnly desktopShadowDistance As New ValueSlider("DesktopShadowDistance", 0, 7, 0, valueLabels:={"Game", "160 m", "240 m", "320 m", "400 m", "480 m", "560 m", "640 m"})
    Private ReadOnly desktopShadowDistanceInVr As New CheckBox With {.Name = "DesktopShadowDistanceInVr", .Text = "Also apply in VR", .AutoSize = True}
    Private ReadOnly vrAnisotropy As New ValueSlider("VrAnisotropy", 0, 5, 0, valueLabels:={"Game", "Off", "2×", "4×", "8×", "16×"})
    Private ReadOnly desktopRoadSheen As New RoadSheenControl("Desktop")
    Private ReadOnly vrRoadSheen As New RoadSheenControl("Vr")
    Private ReadOnly renderScale As New ValueSlider("VrRenderScale", VrResolution.MinimumScale, VrResolution.MaximumScale, 100, "%", recommendedValue:=100)
    Private ReadOnly msaa As New ValueSlider("VrMsaa", 0, 3, 1, valueLabels:={"Off", "2×", "4×", "8×"})
    Private ReadOnly extendedViews As New CheckBox With {.Text = "On (Experimental)", .Name = "VrExtendedViews", .AccessibleName = "3D beyond the cockpit (Experimental)", .AutoSize = True}
    Private ReadOnly replayCameras As New CheckBox With {.Text = "On (Experimental)", .Name = "VrReplayCameras", .AccessibleName = "3D chase replays (Experimental)", .AutoSize = True}
    Private ReadOnly replayTrackside As New CheckBox With {.Text = "On (Experimental)", .Name = "VrReplayTrackside", .AccessibleName = "3D cinematic replays (Experimental)", .AutoSize = True}
    Private ReadOnly trailerMenus As New CheckBox With {.Text = "On (Experimental)", .Name = "VrTrailerMenus", .AccessibleName = "3D menus (Experimental)", .AutoSize = True}
    Private ReadOnly paddockZoom As New CheckBox With {.Text = "On (Experimental)", .Name = "VrPaddockZoom", .AccessibleName = "Paddock zoom with the mouse wheel or right stick (Experimental)", .AutoSize = True}
    Private ReadOnly extendedGrass As New CheckBox With {.Text = "On", .Name = "ExtendedGrass", .AccessibleName = "Extended grass distance", .AutoSize = True}
    Private ReadOnly performanceDisplay As New CheckBox With {.Text = "On (Experimental)", .Name = "VrPerformanceDisplay", .AccessibleName = "FPS and GPU usage in VR (Experimental)", .AutoSize = True}
    Private ReadOnly vrShadows As New CheckBox With {.Text = "On", .Name = "VrShadows", .AutoSize = True}
    Private ReadOnly vrShadowQuality As ComboBox = Choice("VrShadowQuality")
    Private ReadOnly vrShadowDetailDistance As New ValueSlider("VrShadowDetailDistance", 14, 60, 14, " m")
    Private ReadOnly vrShadowWarning As New Label With {.Name = "VrShadowWarning", .AutoSize = True, .Text = "Longer distances may cause flickering on walls and scenery.", .MaximumSize = New Size(710, 0)}
    Private ReadOnly vrCrowds As New CheckBox With {.Text = "On", .Name = "VrCrowds", .AutoSize = True}
    Private ReadOnly vrParticles As New CheckBox With {.Text = "On", .Name = "VrParticles", .AccessibleName = "Particles in VR (experimental)", .AutoSize = True}
    Private ReadOnly vrPhotoJpeg As New CheckBox With {.Text = "On", .Name = "VrPhotoJpeg", .AccessibleName = "Save VR photos as JPEG (100% quality)", .AutoSize = True}
    Private ReadOnly vrPhotoCrossEyed As New CheckBox With {.Text = "On", .Name = "VrPhotoCrossEyed", .AccessibleName = "Save VR photos cross-eyed", .AutoSize = True}
    Private ReadOnly steeringObserve As New CheckBox With {.Text = "Observe only — no correction", .Name = "SteeringObserveOnly", .AutoSize = True}
    Private ReadOnly steeringAnimation As New CheckBox With {.Text = "On (Experimental)", .Name = "VrSteeringAnimation", .AccessibleName = "Remove artificial steering corrections (Experimental)", .AutoSize = True}
    Private ReadOnly msaaWarning As New Label With {.Name = "MsaaWarning", .AutoSize = False}
    Private ReadOnly fieldOfView As New ValueSlider("FieldOfView", 70, 100, 100, "%")
    Private ReadOnly opponentCars As ComboBox = Choice("OpponentCars")
    Private ReadOnly raceDifficulty As ComboBox = Choice("RaceDifficulty")
    Private ReadOnly opponentHint As New Label With {.AutoSize = False, .MinimumSize = New Size(0, 44), .MaximumSize = New Size(710, 0)}
    Private ReadOnly bestTime As New Label With {.Name = "StockBestTime", .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(0, 10, 0, 0)}
    Private ReadOnly bestTimes As New Button With {.Text = "Best times…", .Name = "BestTimes", .AutoSize = True}
    Private ReadOnly mirrors As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Top, .DropDownWidth = 230, .Name = "Mirrors"}
    Private ReadOnly hudFollow As New CheckBox With {.Text = "HUD follows view", .Name = "HudFollowView", .AutoSize = True}
    Private ReadOnly headSound As New CheckBox With {.Text = "On", .Name = "VrHeadSound", .AccessibleName = "Sounds stay in place when you turn your head", .AutoSize = True}
    Private ReadOnly headSoundHint As New Label With {.Name = "VrHeadSoundHint", .AutoSize = True, .Text = "For headphones and the headset's own earphones. Turn it off if you listen through loudspeakers.", .MaximumSize = New Size(710, 0)}
    Private ReadOnly hudDistance As New ValueSlider("HudDistance", 2, 40, 2, " m", 2D)
    Private ReadOnly treeDetail As New ValueSlider("TreeDetail", 0, 5, 0, valueLabels:={"Game", "Ultra low", "Low", "Medium", "High", "Ultra"})
    Private ReadOnly objectDetail As New ValueSlider("ObjectDetail", 0, 5, 0, valueLabels:={"Game", "Ultra low", "Low", "Medium", "High", "Ultra"})
    Private ReadOnly hudGauges As New CheckBox With {.Text = "Speedometer / gear / revs", .Name = "HudGauges", .AutoSize = True}
    Private ReadOnly hudLapTime As New CheckBox With {.Text = "Lap / time", .Name = "HudLapTime", .AutoSize = True}
    Private ReadOnly hudPosition As New CheckBox With {.Text = "Race position", .Name = "HudPosition", .AutoSize = True}
    Private ReadOnly hudMap As New CheckBox With {.Text = "Route map", .Name = "HudMap", .AutoSize = True}
    Private ReadOnly hudProgress As New CheckBox With {.Text = "Stage progress bar", .Name = "HudProgress", .AutoSize = True}
    Private ReadOnly refreshLabel As New Label With {.AutoSize = True, .MaximumSize = New Size(710, 0)}
    ' SettingRow owns these readout bounds; AutoSize would reflow every sibling on text changes.
    Private ReadOnly requestedResolution As New Label With {.Name = "RequestedResolution", .AutoSize = False}
    Private ReadOnly actualResolution As New Label With {.Name = "ActualResolution", .AutoSize = True}
    Private nextResolutionRefresh As DateTime
    Private lastStatus As String = ""
    Private launchProgress As LaunchProgressMonitor
    Private launchEndedMessage As String = ""
    Private ReadOnly toggleButton As New Button With {.AutoSize = True}
    Private ReadOnly recenterButton As New Button With {.AutoSize = True}
    Private ReadOnly desktopButton As New Button With {.Text = "Launch", .AutoSize = True, .Name = "LaunchDesktop"}
    Private ReadOnly launchButton As New Button With {.Text = "Launch VR", .AutoSize = True, .Name = "LaunchVR"}
    Private ReadOnly saveButton As New Button With {.Text = "Save settings", .AutoSize = True, .Name = "SaveSettings"}
    Private ReadOnly recoverButton As New Button With {.Text = "Restore original files", .AutoSize = True}
    Private ReadOnly input As ControllerInput
    Private ReadOnly timer As New System.Windows.Forms.Timer With {.Interval = 100}
    Private ReadOnly inputTimer As New System.Windows.Forms.Timer With {.Interval = 20}
    Private keyboardCapture As Integer = -1
    Private controllerCapture As Integer = -1
    Private capturedDevice As ControllerSample
    Private buttonCapture As ControllerCapture
    Private busy As Boolean
    Private customTracks As CustomTrackPanel
    Private customCars As CustomCarSelection
    Private filters As FilterPanel
    Private ReadOnly updateNotice As New Button With {.Text = "New version available", .Name = "UpdateAvailable", .AutoSize = True, .Visible = False, .Anchor = AnchorStyles.Right}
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
        Text = "DiRT2VR" & If(BuildInfo.Channel = "Experimental", " — Experimental", "")
        Using stream = GetType(MainForm).Assembly.GetManifestResourceStream("DiRT2VR.ico"), appIcon As New Icon(stream)
            Icon = DirectCast(appIcon.Clone(), Icon)
        End Using
        Font = New Font("Segoe UI", 10)
        AutoScaleMode = AutoScaleMode.Dpi
        MinimumSize = New Size(560, 540)
        ClientSize = New Size(900, 960)
        StartPosition = FormStartPosition.CenterScreen
        KeyPreview = True
        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(20), .ColumnCount = 1, .RowCount = 4}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Dim header As New TableLayoutPanel With {.ColumnCount = 3, .Dock = DockStyle.Fill, .AutoSize = True}
        header.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100)) : header.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize)) : header.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        header.Controls.Add(New Label With {.Text = "DiRT 2 VR", .Font = New Font(Font.FontFamily, 20, FontStyle.Bold), .AutoSize = True}, 0, 0)
        Dim help As New Button With {.Text = "?", .Name = "HelpAbout", .AccessibleName = "Help / About", .Size = New Size(36, 36), .Anchor = AnchorStyles.Right}
        AddHandler help.Click, Sub() ShowAbout()
        AddHandler updateNotice.Click, Sub() ShowAbout()
        header.Controls.Add(updateNotice, 1, 0) : header.Controls.Add(help, 2, 0) : layout.Controls.Add(header)
        AddHandler HelpRequested, Sub(sender, e)
                                     e.Handled = True : ShowAbout()
                                 End Sub
        stateLabel.Margin = New Padding(0, 8, 0, 16)
        layout.Controls.Add(stateLabel)
        layout.Controls.Add(tabs)
        BuildLaunchTab()
        BuildMultiplayerTab()
        Dim profiles As New ProfilePanel(context)
        Dim profileContent = TabLayout("Profile")
        profileContent.Controls.Add(profiles)
        AddHandler profileContent.Parent.Enter, Sub() profiles.Reload()
        leaderboards = New LeaderboardPanel(context)
        Dim boardContent = TabLayout("Leaderboards")
        boardContent.Controls.Add(leaderboards) : boardPage = DirectCast(boardContent.Parent, TabPage)
        AddHandler tabs.SelectedIndexChanged, Async Sub()
                                                  If tabs.SelectedTab Is boardPage AndAlso Not openingBoard Then Await leaderboards.Model.EnterAsync()
                                              End Sub
        BuildGraphicsTab()
        BuildControlsTab()
        BuildSettingsTab()
        BuildAdvancedTab()
        AddHandler tabs.SelectedIndexChanged, Sub()
                                                  keyboardCapture = -1 : controllerCapture = -1 : capturedDevice = Nothing
                                                  inputLabel.Text = "Select a binding to change it."
                                                  RefreshBindings()
                                                  RefreshLaunchButtons()
                                              End Sub
        Dim logs As New Button With {.Text = "Open logs", .AutoSize = True, .Name = "OpenLogs"}
        Dim commands As New LauncherFooter(desktopButton, launchButton, saveButton, recoverButton, logs)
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
        layout.Controls.Add(commands)
        Controls.Add(layout)
        AcceptZips()
        ConfigureTooltips()
        launchTips = New LaunchButtonTips(Me, settingsTips)
        AddHandler Disposed, Sub() settingsTips.Dispose()
        AddHandler SizeChanged, Sub() stateLabel.MaximumSize = New Size(Math.Max(1, ClientSize.Width - layout.Padding.Horizontal), 0)
        AddHandler Resize, Sub()
                               If windowReady AndAlso WindowState <> FormWindowState.Minimized Then lastWindowState = WindowState
                           End Sub
        RefreshBindings() : RefreshDisplayRate()
        AddHandler input.StateChanged, AddressOf OnController
        AddHandler inputTimer.Tick, Sub() input.Poll()
        AddHandler timer.Tick, Sub()
                                  RefreshStatus()
                                  launchTips.Poll()
                                  If tabs.SelectedIndex = 1 AndAlso Not busy AndAlso Not scanning AndAlso DateTime.UtcNow >= nextScan Then RefreshServerList()
                              End Sub
        AddHandler FormClosed, Sub()
                                  leaderboards.Model.Close()
                                  launchProgress?.Dispose() : launchProgress = Nothing
                                  updateCancellation.Cancel() : updateCancellation.Dispose()
                                  timer.Stop() : timer.Dispose() : inputTimer.Stop() : inputTimer.Dispose() : input.Dispose()
                                  Icon.Dispose()
                              End Sub
        AddHandler FormClosing, Sub(sender, e)
                                    If Not e.Cancel Then directLobby?.RequestClose(e)
                                    If customTracks.IsWorking Then
                                        customTracks.CancelOperation()
                                        e.Cancel = True
                                    End If
                                    If Not e.Cancel AndAlso windowReady Then
                                        Dim normal = If(WindowState = FormWindowState.Normal, Size, RestoreBounds.Size)
                                        WindowPreferences.Capture(normal, DeviceDpi, lastWindowState = FormWindowState.Maximized).Save(context)
                                    End If
                                End Sub
        inputTimer.Start() : timer.Start() : RefreshStatus()
        AddHandler Shown, Sub() FitInitialWindow()
        AddHandler Shown, Async Sub() Await CheckStartupUpdate()
        AddHandler Shown, Sub() leaderboards.Model.Account.Start(updateCancellation.Token)
        AddHandler Shown, Async Sub()
                              cacheTimer.Start()
                              Await RunCacheCleanup()
                          End Sub
        AddHandler cacheTimer.Tick, Async Sub() Await RunCacheCleanup()
        AddHandler FormClosed, Sub() cacheTimer.Dispose()
    End Sub
    <DllImport("user32.dll")>
    Private Shared Function IsWindowEnabled(window As IntPtr) As Boolean
    End Function
    ' Takes files dropped anywhere on the window. Another window that waits for an answer comes first.
    Private Sub AcceptZips()
        Dim files = Function(e As DragEventArgs) If(IsWindowEnabled(Handle), TryCast(e.Data.GetData(DataFormats.FileDrop), String()), Nothing)
        AddHandler DragEnter, Sub(sender, e)
                                  If files(e) Is Nothing Then Return
                                  e.Effect = DragDropEffects.Copy
                                  e.DropImageType = DropImageType.Copy : e.Message = "Install this track or car"
                              End Sub
        AddHandler DragDrop, Sub(sender, e)
                                 Dim archives = files(e)
                                 If archives Is Nothing Then Return
                                 ' File Explorer waits until the drop returns.
                                 BeginInvoke(Async Sub()
                                                 Activate()
                                                 Await customTracks.InstallZips(archives)
                                             End Sub)
                             End Sub
        AllowDrop = True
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
            For Each child As Control In editor.Controls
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
        Tip(runtimeBox.Parent, "SteamVR's connection to the headset. Normally detected for you;" & vbCrLf & "browse only if your SteamVR installation is elsewhere.")
        Tip(skipStartupMovies, "Skip startup logos in single-player launches." & vbCrLf & "LAN keeps them to avoid multiplayer disconnects.")
        Tip(skipIntroduction, "Skip the opening movie and forced first race when launching" & vbCrLf & "LAN. Profile creation still works; normal play is unchanged.")
        Tip(logging, "Save diagnostic files to help troubleshoot a problem." & vbCrLf & "Leave off for normal play to avoid extra disk usage.")
        Tip(toggleButton, "Choose a keyboard shortcut to switch between cockpit VR" & vbCrLf & "and the flat virtual screen.")
        Tip(recenterButton, "Choose a keyboard shortcut to reset your seated VR position." & vbCrLf & "Sit comfortably and face forward before using it in the game.")
        Tip(saveButton, "Keep these choices for your next launch, including quick launch." & vbCrLf & "This does not change a race that is already running.")
        Tip(recoverButton, "Restore original game files after an interrupted session." & vbCrLf & "Close DiRT 2 first. Your career is not reset.")
        Tip(Controls.Find("GraphicsDefaults", True).Single(), "Reset the Graphics tab to its defaults, then save." & vbCrLf & "Your driving bindings and career are unchanged.")
        Tip(Controls.Find("DrivingControls", True).Single(), "Set steering, pedals, gears and other driving controls," & vbCrLf & "or use the guided binding wizard.")
        Tip(hostButton, "Start LAN play, then create a lobby in the game's LAN menu." & vbCrLf & "You can choose desktop or VR before launching.")
        Tip(joinButton, "Start LAN play aimed at the selected host, then join through" & vbCrLf & "the game's LAN menu. You can choose desktop or VR.")
        Tip(refreshServers, "Look again for hosts on your local network.")
    End Sub
    Private Sub Tip(control As Control, description As String)
        ' Native sliders are child controls. Cover the caption, track and value,
        ' so users do not have to hunt for a small hover target.
        Dim target = If(TypeOf control.Parent Is SettingRow, control.Parent, control)
        AttachTip(target, description)
    End Sub
    Private Sub AttachTip(control As Control, description As String)
        settingsTips.SetToolTip(control, description)
        For Each child As Control In control.Controls
            AttachTip(child, description)
        Next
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
            If IsDisposed OrElse token.IsCancellationRequested OrElse generation <> updateGeneration Then Return
            If result IsNot Nothing AndAlso result.IsExperimental AndAlso Not UpdatePreferences.Load(context).IncludeExperimentalReleases Then Return
            availableUpdate = result
            updateNotice.Text = If(result?.IsExperimental, "Experimental update available", "New version available")
            updateNotice.Visible = result IsNot Nothing
            If result IsNot Nothing Then updateNotice.AccessibleDescription = "Version " & result.Version.Text & " is available. Open Help / About to review and install."
        Catch ex As Exception
            ' Offline/rate-limited startup checks are quiet; About offers a manual retry.
        End Try
    End Function
    Private Shared Function Choice(name As String) As ComboBox
        Return New ComboBox With {.Name = name, .AccessibleName = name, .DropDownStyle = ComboBoxStyle.DropDownList, .Dock = DockStyle.Fill, .DropDownWidth = 600}
    End Function
    Private Function TabLayout(title As String) As VerticalStack
        Dim page As New TabPage(title) With {.Padding = New Padding(16), .UseVisualStyleBackColor = False, .BackColor = BackColor, .AutoScroll = True}
        Dim content = Stack()
        page.Controls.Add(content) : tabs.TabPages.Add(page)
        AddHandler page.SizeChanged, Sub()
                                         Dim inset = Math.Max(Px(Me, 16), (page.ClientSize.Width - Px(Me, 1360)) \ 2)
                                         page.Padding = New Padding(inset, Px(Me, 12), inset, Px(Me, 12))
                                     End Sub
        AddHandler content.SizeChanged, Sub() FitLabels(content)
        Return content
    End Function
    Private Shared Sub FitLabels(parent As Control)
        For Each child As Control In parent.Controls
            If TypeOf child Is Label AndAlso child.AutoSize Then child.MaximumSize = New Size(Math.Max(1, parent.ClientSize.Width - child.Margin.Horizontal), 0)
            If Not TypeOf child Is SettingRow Then FitLabels(child)
        Next
    End Sub
    Private Sub FitInitialWindow()
        Dim work = Screen.FromControl(Me).WorkingArea
        Dim saved = WindowPreferences.Load(context)
        MinimumSize = New Size(Math.Min(Px(Me, 560), work.Width), Math.Min(Px(Me, 540), work.Height))
        Size = saved.Fit(work.Size, DeviceDpi, Size)
        Location = New Point(work.Left + (work.Width - Width) \ 2, work.Top + (work.Height - Height) \ 2)
        windowReady = True
        If saved.Maximized Then WindowState = FormWindowState.Maximized
    End Sub
    Private Sub BuildMultiplayerTab()
        Dim content = TabLayout("Multiplayer")
        Dim page = DirectCast(content.Parent, TabPage)
        Dim heading As New Label With {.Text = "LAN servers", .AutoSize = True, .Font = New Font(Font, FontStyle.Bold)}
        Dim experimental = BuildInfo.Channel = "Experimental"
        If experimental Then
            multiplayerMode.Dock = DockStyle.None
            multiplayerMode.Items.AddRange({"XLLN (In-game LAN)", "Direct (Super Experimental)"})
            FitChoiceToItems(multiplayerMode)
            multiplayerMode.SelectedIndex = 0
            Dim modes As New FlowLayoutPanel With {.AutoSize = True}
            modes.Controls.Add(multiplayerMode)
            NewFeatures.MarkIfNew(modes, multiplayerMode)
            content.Controls.Add(modes)
        End If
        content.Controls.Add(heading)
        serverList.Columns.Add("Host", 240) : serverList.Columns.Add("Address", 170)
        serverList.Columns.Add("Players", 85) : serverList.Columns.Add("Status", 180)
        serverList.BackColor = BackColor : serverList.ForeColor = ForeColor
        content.Controls.Add(serverList)
        Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True}
        buttons.Controls.AddRange({hostButton, joinButton, refreshServers}) : content.Controls.Add(buttons)
        content.Controls.Add(browserStatus)
        Dim lanRows As Control() = {heading, serverList, buttons, browserStatus}
        If experimental Then
            AddHandler multiplayerMode.SelectedIndexChanged, Sub()
                Dim direct = multiplayerMode.SelectedIndex = 1
                If direct AndAlso directLobby Is Nothing Then
                    directLobby = New DirectLobbyForm(context) With {
                        .TopLevel = False, .FormBorderStyle = FormBorderStyle.None, .MinimumSize = Size.Empty}
                    AddHandler directLobby.BeforeConnect, AddressOf SaveSettings
                    content.Controls.Add(directLobby)
                    Dim resizeLobby As Action = Sub() directLobby.Height = Math.Max(Px(Me, 420), page.ClientSize.Height - Px(Me, 120))
                    AddHandler page.SizeChanged, Sub() resizeLobby()
                    resizeLobby()
                    AddHandler directLobby.ActivityChanged, Sub()
                        multiplayerMode.Enabled = Not directLobby.ActiveRoom
                        RefreshLaunchAvailability()
                    End Sub
                    AddHandler tabs.Selecting, Sub(sender, args)
                        If directLobby.ActiveRoom AndAlso args.TabPage IsNot page Then args.Cancel = True
                    End Sub
                    directLobby.Show()
                    RefreshLaunchAvailability()
                End If
                For Each control As Control In lanRows
                    content.Exclude(control, direct)
                Next
                If directLobby IsNot Nothing Then content.Exclude(directLobby, Not direct)
            End Sub
        End If
            content.Controls.Add(HelpLink(Sub() ShowAbout("Multiplayer")))
        AddHandler page.SizeChanged, Sub() serverList.Height = Math.Max(Px(Me, 160), page.ClientSize.Height - Px(Me, 180))
        AddHandler refreshServers.Click, Sub() RefreshServerList()
        AddHandler serverList.SelectedIndexChanged, Sub() joinButton.Enabled = hostButton.Enabled AndAlso If(SelectedHost()?.Joinable, False)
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
        Using choice As New LanLaunchForm(joinTarget IsNot Nothing)
            Dim result = choice.ShowDialog(Me)
            If result <> DialogResult.Yes AndAlso result <> DialogResult.No Then Return
            SaveSettings()
            Spawn(LanSession.LaunchArguments(result = DialogResult.Yes, joinTarget))
        End Using
    End Sub
    Private Function SelectedHost() As LanHost
        Return If(serverList.SelectedItems.Count = 1, TryCast(serverList.SelectedItems(0).Tag, LanHost), Nothing)
    End Function
    Private Async Sub RefreshServerList()
        If scanning OrElse busy OrElse IsDisposed OrElse multiplayerMode.SelectedIndex = 1 Then Return
        scanning = True : refreshServers.Enabled = False : browserStatus.Text = "Searching LAN…"
        Try
            Dim hosts = Await LanBrowser.ScanAsync(updateCancellation.Token)
            If IsDisposed Then Return
            ' Read the selection after the search: a host picked while it ran must stay selected.
            Dim previous = SelectedHost()?.Endpoint.ToString()
            serverList.BeginUpdate() : serverList.Items.Clear()
            For Each host In hosts
                Dim players = If(host.HostGame, "—", host.Players & "/" & host.Capacity)
                Dim status = If(host.HostGame, "HOST game running", If(host.Racing, "Racing", If(Not host.Joinable, "Full", If(host.Advertised, "Hosting", "Lobby"))))
                Dim row As New ListViewItem({host.Name, host.Endpoint.ToString(), players, status}) With {.Tag = host}
                row.ToolTipText = host.Name & Environment.NewLine & host.Endpoint.ToString() & Environment.NewLine & players & " players — " & status
                serverList.Items.Add(row)
                If host.Endpoint.ToString() = previous Then row.Selected = True
            Next
            serverList.EndUpdate()
            browserStatus.Text = If(hosts.Count = 0, "No LAN hosts found. Launch with HOST on the other PC, then refresh.", hosts.Count & " LAN host(s). Refreshes automatically while this tab is open.")
        Catch ex As OperationCanceledException
        Catch ex As Exception
            If Not IsDisposed Then
                serverList.Items.Clear() : browserStatus.Text = "Discovery failed: " & ex.Message
            End If
        Finally
            scanning = False : nextScan = DateTime.UtcNow.AddSeconds(4)
            If Not IsDisposed Then refreshServers.Enabled = Not busy
        End Try
    End Sub
    Private Sub RefreshLaunchButtons()
        Dim show = tabs.SelectedIndex <> 1 AndAlso Not (tabs.SelectedIndex = 0 AndAlso replayLibrarySelected)
        desktopButton.Visible = show : launchButton.Visible = show
    End Sub
    Private Sub BuildLaunchTab()
        Dim content = TabLayout("Launcher")
        Dim page = DirectCast(content.Parent, TabPage)
        page.Controls.Remove(content) : page.AutoScroll = False
        Dim launchTabs As New ModernTabs With {.Name = "LaunchTabs", .Dock = DockStyle.Fill}
        Dim mainPage As New TabPage("Main") With {.AutoScroll = True, .UseVisualStyleBackColor = False}
        Dim replayPage As New TabPage("Replays") With {.AutoScroll = True, .UseVisualStyleBackColor = False}
        Dim replayContent As New VerticalStack With {.Dock = DockStyle.Top, .Padding = content.Padding}
        replays = New ReplayPanel(context)
        AddHandler replays.SelectionChanged, Sub() RefreshRoadSheenSupport()
        replayContent.Controls.Add(replays) : replayPage.Controls.Add(replayContent)
        Dim photoPage As New TabPage("Photos") With {.AutoScroll = True, .UseVisualStyleBackColor = False}
        Dim photoContent As New VerticalStack With {.Dock = DockStyle.Top, .Padding = content.Padding}
        ' How VR photos are saved, beside the photos themselves.
        Dim saving = Section(photoContent, "Saving VR photos")
        vrPhotoJpeg.Checked = settings.VrPhotoJpeg : Field(saving, "Save as JPEG (100% quality)", vrPhotoJpeg)
        vrPhotoCrossEyed.Checked = settings.VrPhotoCrossEyed : Field(saving, "Save cross-eyed", vrPhotoCrossEyed)
        Tip(vrPhotoJpeg, "Saves Photo Mode's side-by-side VR photos as JPEG at 100% quality:" & vbCrLf & "about half the size of PNG. Off saves them as PNG (lossless, larger). Desktop photos stay PNG.")
        Tip(vrPhotoCrossEyed, "Saves VR photos for cross-eyed viewing: the right eye's picture on the left, named -CROSS instead of -SBS." & vbCrLf & "Off saves them for parallel viewing (left eye on the left). The photo list and View in VR show both kinds correctly.")
        Dim photos As New PhotoPanel()
        photos.ShowInVr = Sub(list, index, view)
                              Try
                                  SaveSettings()
                                  PhotoVrViewer.Show(context, settings, list, index, view)
                              Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is System.ComponentModel.Win32Exception
                                  MessageBox.Show(Me, ex.Message, "View in VR", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                              End Try
                          End Sub
        photoContent.Controls.Add(photos) : photoPage.Controls.Add(photoContent)
        AddHandler photoPage.Enter, Async Sub() Await photos.ReloadAsync()
        mainPage.Controls.Add(content) : launchTabs.TabPages.AddRange({mainPage, replayPage, photoPage}) : page.Controls.Add(launchTabs)
        AddHandler launchTabs.SelectedIndexChanged, Sub()
                                                       replayLibrarySelected = launchTabs.SelectedIndex = 1
                                                       RefreshRoadSheenSupport()
                                                       RefreshLaunchButtons()
                                                   End Sub
        AddHandler replayPage.Enter, Async Sub() Await replays.ReloadAsync()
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
                                                tabs.SelectedIndex = 0
                                            End Sub
        content.Controls.Add(customTracks)
        Dim columns As New ResponsiveColumns()
        content.Controls.Add(columns)
        AddHandler customTracks.AvailabilityChanged, Sub()
                                                          If customTracks.CustomEnabled Then
                                                              content.Controls.Remove(columns)
                                                          ElseIf Not content.Controls.Contains(columns) Then
                                                              content.Controls.Add(columns) : content.Controls.SetChildIndex(columns, 1)
                                                              ApplyLaunchModeToCars()
                                                          End If
                                                          RefreshOpponentHint()
                                                      End Sub
        If customTracks.CustomEnabled Then content.Controls.Remove(columns)
        Dim selection = Section(columns.First, "Event selection")
        Dim race = Section(columns.Second, "Race options")
        customCars = New CustomCarSelection(context, carChoice, "stock", settings.CarCode)
        customCars.Grades.Value = settings.CarGrade
        AddHandler customCars.Changed, Sub() RefreshOpponentHint()
        Dim labels = {"Launch mode", "Event", "Track", "Car", "Opponent cars"}
        Dim choices = {launchMode, eventChoice, trackChoice, carChoice, opponentCars}
        For i = 0 To choices.Length - 1
            StyleChoice(choices(i), Me)
            If i = 3 Then Field(selection, "Class", customCars.ClassFilter)
            Field(If(i = 4, race, selection), labels(i), If(i = 3, CType(customCars, Control), choices(i)))
            If i = 3 Then Field(selection, "Livery", customCars.LiveryChoice) : Field(selection, "", customCars.Options)
        Next
        Tip(customCars.LiveryChoice, "Your car's livery in Direct practice and Race. In a race, AI cars wear other liveries of their own models, chosen at random." & vbCrLf & "Saved replays keep the liveries they were recorded with. External car packs can bring several liveries.")
        Dim setupButton As New Button With {.Text = "Vehicle setup…", .Name = "VehicleSetup", .AutoSize = True}
        selection.Controls.Add(setupButton)
        selection.Controls.Add(bestTime)
        Dim bestTimeActions As New FlowLayoutPanel With {.AutoSize = True}
        bestTimeActions.Controls.Add(bestTimes) : NewFeatures.MarkIfNew(bestTimeActions, bestTimes)
        selection.Controls.Add(bestTimeActions)
        AddHandler bestTimes.Click, Sub() SafeAction(Sub()
                                                       Dim carCode = If(customCars.CustomEnabled, CustomCarService.SelectedCode(context), TryCast(carChoice.SelectedItem, PracticeCar)?.Code)
                                                       ShowPracticeTimes(TryCast(trackChoice.SelectedItem, PracticeTrack)?.Id, carCode)
                                                   End Sub)
        AddHandler setupButton.Click, Sub() EditCarSetup()
        StyleChoice(raceDifficulty, Me)
        StyleChoice(raceStart, Me)
        raceStart.Items.AddRange(DirectRaceStart.Labels)
        raceStart.SelectedIndex = Array.IndexOf(DirectRaceStart.Values, settings.RaceStart)
        Field(race, "Race start", raceStart)
        Tip(raceStart, "Automatic uses staggered starts on stock Rally and Trailblazer stages, and Grid race elsewhere." & vbCrLf & "Staggered races compare elapsed times. Grid races start all cars together. CUSTOM tracks currently use Grid race.")
        AddHandler raceStart.SelectedIndexChanged, Sub() RefreshOpponentHint()
        raceDifficulty.Items.AddRange(DirectRaceDifficulty.Labels)
        raceDifficulty.SelectedIndex = settings.RaceDifficulty + 1
        Field(race, "Race difficulty", raceDifficulty)
        Tip(raceDifficulty, "How hard the computer drivers race. Uses DiRT 2's difficulty levels." & vbCrLf & "Use game setting keeps your saved choice. Race mode only.")
        opponents.Value = settings.Opponents : Field(race, "AI opponents", opponents)
        laps.Value = settings.Laps : Field(race, "Laps (circuits)", laps)
        AddHandler trackChoice.SelectedIndexChanged, Sub() RefreshLaps()
        launchMode.Items.AddRange({"Normal Launch", "Direct practice (experimental)", "Race (experimental)"})
        opponentCars.Items.AddRange({"Same as driver", "Mixed", "Same class"})
        opponentCars.SelectedIndex = Array.IndexOf({"same", "mixed", "class"}, settings.OpponentCars)
        AddHandler opponentCars.SelectedIndexChanged, Sub() RefreshOpponentHint()
        AddHandler carChoice.SelectedIndexChanged, Sub() RefreshOpponentHint()
        eventChoice.Items.AddRange(RaceCatalog.Current.Tracks.Where(Function(t) PrototypeTrack.Installed(t, context)).Select(Function(t) t.Event).Distinct().Order().Cast(Of Object).ToArray())

        AddHandler eventChoice.SelectedIndexChanged, Sub()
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
        AddHandler launchMode.SelectedIndexChanged, Sub()
                                                        ApplyLaunchModeToCars()
                                                        For Each control In {eventChoice, trackChoice, carChoice}
                                                            control.Enabled = launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2
                                                        Next
                                                        setupButton.Enabled = launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2
                                                        raceDifficulty.Enabled = launchMode.SelectedIndex = 2
                                                        raceStart.Enabled = launchMode.SelectedIndex = 2
                                                        opponents.Enabled = launchMode.SelectedIndex = 2
                                                        opponentCars.Enabled = launchMode.SelectedIndex = 2
                                                        RefreshOpponentHint()
                                                        RefreshLaps()
                                                    End Sub
        launchMode.SelectedIndex = Math.Max(0, Array.IndexOf({"menus", "practice", "race"}, settings.LaunchMode))
        content.Controls.Add(opponentHint)
        Dim recordActions As New FlowLayoutPanel With {.AutoSize = True}
        Dim records As New Button With {.Text = "Leaderboards…", .Name = "Leaderboards", .AutoSize = True}
        recordActions.Controls.Add(records) : NewFeatures.MarkIfNew(recordActions, records)
        AddHandler records.Click, Sub() SafeAction(Sub() ShowPracticeTimes())
        content.Controls.Add(recordActions)
        content.Controls.Add(HelpLink(Sub() ShowAbout(If(customTracks.CustomEnabled, "Custom tracks", "Getting started"))))
    End Sub
    ' Normal Launch uses the game's own car choice, so it hides the class, car, livery and CUSTOM cars rows, and
    ' Best times for the selected track and car. CUSTOM cars can't launch the game's menus, so while this panel is
    ' shown Normal Launch also switches them off (ProJict e3699964). The CUSTOM tracks panel keeps its own launch
    ' mode and car choice. Leaderboards stays: it isn't tied to the selection.
    Private Sub ApplyLaunchModeToCars()
        If customCars Is Nothing Then Return
        Dim direct = launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2
        For Each row In {customCars.ClassFilter.Parent, customCars.Parent, customCars.LiveryChoice.Parent, customCars.Options.Parent, bestTimes.Parent}
            If row IsNot Nothing Then row.Visible = direct
        Next
        If Not direct AndAlso (customTracks Is Nothing OrElse Not customTracks.CustomEnabled) Then customCars.TurnOffCustom()
    End Sub
    Private leaderboards As LeaderboardPanel
    Private boardPage As TabPage
    Private openingBoard As Boolean
    Private Sub ShowPracticeTimes(Optional trackId As String = "", Optional carCode As String = "")
        If trackId = "" Then
            tabs.SelectedTab = boardPage
            Return
        End If
        Using dialog As New PracticeTimesForm(context, trackId, carCode)
            If dialog.ShowDialog(Me) = DialogResult.OK Then OpenBoard(trackId, dialog.OnlineCar)
        End Using
    End Sub
    Private Async Sub OpenBoard(trackId As String, carId As String)
        openingBoard = True
        tabs.SelectedTab = boardPage
        openingBoard = False
        Await leaderboards.OpenAsync(trackId, carId)
    End Sub
    Private Sub EditCarSetup()
        Using dialog As New CarSetupForm(settings.DirectCarSetup)
            If dialog.ShowDialog(Me) = DialogResult.OK Then settings.DirectCarSetup = dialog.Result
        End Using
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
        bestTime.Visible = text <> ""
        bestTimes.Enabled = track IsNot Nothing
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
        desktopButton.Enabled = desktopReason = "" : launchButton.Enabled = vrReason = ""
        launchTips?.SetReason(desktopButton, desktopReason) : launchTips?.SetReason(launchButton, vrReason)
        saveButton.Enabled = Not working : recoverButton.Enabled = Not working
        hostButton.Enabled = Not working AndAlso (customCars Is Nothing OrElse Not customCars.CustomEnabled) AndAlso (customTracks Is Nothing OrElse Not customTracks.CustomEnabled)
        If directLobby IsNot Nothing Then
            ' Direct uses the lobby's grid in a private game copy. Only XLLN needs a stock Race setup.
            directLobby.Enabled = directLobby.ActiveRoom OrElse Not working
            If directLobby.ActiveRoom Then recoverButton.Enabled = False
        End If
        joinButton.Enabled = hostButton.Enabled AndAlso If(SelectedHost()?.Joinable, False)
        Dim lanReason = If(working, "Finish the current session or build before starting LAN multiplayer.", If(Not hostButton.Enabled, "Turn off CUSTOM cars and CUSTOM tracks in Launcher → Main for in-game LAN.", ""))
        launchTips?.SetReason(hostButton, lanReason)
        launchTips?.SetReason(joinButton, If(lanReason <> "", lanReason, If(Not joinButton.Enabled, "Select a joinable LAN host. Refresh the server list if necessary.", "")))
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
        Using dialog As New AboutForm(context, availableUpdate)
            AddHandler dialog.UpdatePreferenceChanged, Sub()
                                                          changed = True
                                                          InvalidateUpdateOffer()
                                                      End Sub
            If topic IsNot Nothing Then dialog.ShowInstructions(topic)
            dialog.ShowDialog(Me)
        End Using
        If changed AndAlso Not IsDisposed Then Await CheckStartupUpdate()
    End Sub
    Private Sub InvalidateUpdateOffer()
        updateGeneration += 1
        availableUpdate = Nothing
        updateNotice.Visible = False
    End Sub
    Private Sub RefreshLaps()
        Dim track = TryCast(trackChoice.SelectedItem, PracticeTrack)
        laps.Enabled = (launchMode.SelectedIndex = 1 OrElse launchMode.SelectedIndex = 2) AndAlso track IsNot Nothing AndAlso track.Circuit
        If raceStart.Items.Count > 0 Then
            Dim label = "Automatic — " & If(DirectRaceStart.SupportsStaggered(track?.Id), "Rally (staggered)", "Grid race")
            If CStr(raceStart.Items(0)) <> label Then raceStart.Items(0) = label
        End If
        RefreshOpponentHint()
    End Sub
    Private Sub BuildSettingsTab()
        Dim content = TabLayout("Settings")
        Dim columns As New ResponsiveColumns() : content.Controls.Add(columns)
        Dim appearance = Section(columns.First, "Appearance")
        modernInterface.Checked = settings.ModernInterface
        AddHandler modernInterface.CheckedChanged, Sub() CancelBindingCapture()
        Field(appearance, "Launcher interface", modernInterface)
        appearance.Controls.Add(New Label With {.AutoSize = True, .Text = "Save settings and reopen the launcher to switch interfaces."})
        Tip(modernInterface, "Modern uses WPF. Classic keeps the previous Modern layout. Save settings and restart to apply.")
        Dim paths = Section(columns.First, "Locations")
        Field(paths, "Game folder", New TextBox With {.Text = context.GameRoot, .ReadOnly = True, .Name = "GameFolder"})
        Dim runtimes = Section(columns.First, "VR runtime")
        runtimeChoice.Items.AddRange(VrRuntime.Labels)
        runtimeChoice.SelectedIndex = Array.IndexOf(VrRuntime.Modes, settings.RuntimeMode)
        Field(runtimes, "Launch with", runtimeChoice)
        Dim detected As New Label With {.Text = VrRuntime.SystemDescription(), .AutoSize = True, .MaximumSize = New Size(460, 0), .Name = "SystemVrRuntime"}
        runtimes.Controls.Add(detected)
        AddHandler runtimeChoice.DropDown, Sub() detected.Text = VrRuntime.SystemDescription()
        Tip(runtimeChoice, "Ask on each VR launch, use the system's 32-bit OpenXR runtime (including VDXR), or always use SteamVR. Changes apply to the next session.")
        Dim runtimeRow As New TableLayoutPanel With {.ColumnCount = 2, .AutoSize = True}
        runtimeRow.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100)) : runtimeRow.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        runtimeBox.Text = settings.Runtime : runtimeBox.Name = "RuntimePath"
        runtimeRow.Controls.Add(runtimeBox)
        Dim browse As New Button With {.Text = "Browse…", .AutoSize = True}
        AddHandler browse.Click, Sub()
                                     Using dialog As New OpenFileDialog With {.Filter = "SteamVR x86 runtime|steamxr_win32.json", .FileName = "steamxr_win32.json"}
                                         If dialog.ShowDialog(Me) = DialogResult.OK Then runtimeBox.Text = dialog.FileName
                                     End Using
                                 End Sub
        runtimeRow.Controls.Add(browse) : Field(runtimes, "SteamVR runtime", runtimeRow)
        runtimeRow.Enabled = settings.RuntimeMode <> "openxr"
        AddHandler runtimeChoice.SelectedIndexChanged, Sub() runtimeRow.Enabled = runtimeChoice.SelectedIndex <> 1
        Dim compatibility = Section(columns.First, "VR compatibility")
        Dim layerSummary As New Label With {.Name = "VrCompatibilitySummary", .AutoSize = True, .MaximumSize = New Size(460, 0)}
        Dim refreshLayers As Action = Sub()
                                          Dim count = VrLayerPreferences.Load(context).Bypasses.Count
                                          layerSummary.Text = If(count = 0, "No remembered OpenXR layer bypasses.", count & If(count = 1, " remembered OpenXR layer bypass.", " remembered OpenXR layer bypasses."))
                                      End Sub
        refreshLayers()
        AddHandler Me.Activated, Sub() refreshLayers()
        compatibility.Controls.Add(layerSummary)
        Dim manageLayers As New Button With {.Text = "Manage layer bypasses…", .Name = "ManageVrCompatibility", .AutoSize = True}
        AddHandler manageLayers.Click, Sub()
                                           Using dialog As New VrCompatibilityForm(context)
                                               dialog.ShowDialog(Me)
                                           End Using
                                           refreshLayers()
                                       End Sub
        compatibility.Controls.Add(manageLayers)
        Dim options = Section(columns.Second, "Startup & diagnostics")
        skipStartupMovies.Text = "On" : skipStartupMovies.Checked = settings.SkipStartupMovies : Field(options, "Skip logos (single player)", skipStartupMovies)
        skipIntroduction.Text = "On" : skipIntroduction.Checked = settings.SkipIntroduction : Field(options, "Skip introduction (LAN)", skipIntroduction)
        logging.Text = "On" : logging.Checked = settings.LoggingEnabled : Field(options, "Diagnostic logging", logging)
        content.Controls.Add(HelpLink(Sub() ShowAbout("Getting started")))
    End Sub
    Private Sub BuildAdvancedTab()
        Dim content = TabLayout("Advanced")
        Dim memory = Section(content, "Memory")
        laa.Checked = settings.ExperimentalLaa
        Field(memory, "Large Address Aware (LAA)", laa)
        Tip(laa, "Lets DiRT 2 use up to 4 GB of address space on 64-bit Windows. May help crashes when loading another race; it is not a fix for every crash. Applies to desktop and VR on the next launch. The original executable is restored after play. Experimental and off by default.")
        Dim gameplay = Section(content, "Gameplay")
        flashback.Checked = settings.ExperimentalFlashback
        Field(gameplay, "Frame-rate-independent rewind", flashback)
        backgroundPlay.Checked = settings.KeepRunningUnfocused
        Field(gameplay, "Keep running when unfocused", backgroundPlay)
        Dim graphics = Section(content, "Graphics")
        extendedGrass.Checked = settings.ExtendedGrass
        Field(graphics, "Extended grass distance", extendedGrass)
        Dim vrGraphics = Section(content, "VR graphics")
        extendedViews.Checked = settings.VrExtendedViews
        Field(vrGraphics, "3D beyond the cockpit", extendedViews)
        replayCameras.Checked = settings.VrReplayCameras
        Field(vrGraphics, "3D chase replays", replayCameras)
        replayTrackside.Checked = settings.VrReplayTrackside
        Field(vrGraphics, "3D cinematic replays", replayTrackside)
        replayTrackside.Enabled = replayCameras.Checked
        AddHandler replayCameras.CheckedChanged, Sub() replayTrackside.Enabled = replayCameras.Checked
        trailerMenus.Checked = settings.VrTrailerMenus
        Field(vrGraphics, "3D menus", trailerMenus)
        paddockZoom.Checked = settings.VrPaddockZoom
        Field(vrGraphics, "Paddock zoom (wheel or stick)", paddockZoom)
        paddockZoom.Enabled = trailerMenus.Checked
        AddHandler trailerMenus.CheckedChanged, Sub() paddockZoom.Enabled = trailerMenus.Checked
        performanceDisplay.Checked = settings.VrPerformanceDisplay
        Field(vrGraphics, "FPS + GPU usage (VR)", performanceDisplay)
        content.Controls.Add(HelpLink(Sub() ShowAbout("Advanced")))
    End Sub
    Private Sub BuildGraphicsTab()
        Dim content = TabLayout("Graphics")
        Dim page = DirectCast(content.Parent, TabPage)
        page.Controls.Remove(content) : page.AutoScroll = False
        Dim graphicsTabs As New ModernTabs With {.Name = "GraphicsTabs", .Dock = DockStyle.Fill}
        Dim mainPage As New TabPage("Main") With {.AutoScroll = True, .UseVisualStyleBackColor = False}
        Dim filtersPage As New TabPage("Filters") With {.UseVisualStyleBackColor = False}
        mainPage.Controls.Add(content)
        filters = New FilterPanel(context, settings) : filtersPage.Controls.Add(filters)
        graphicsTabs.TabPages.AddRange({mainPage, filtersPage}) : page.Controls.Add(graphicsTabs)
        Dim columns As New ResponsiveColumns() : content.Controls.Add(columns)
        Dim desktop = Section(columns.First, "Desktop")
        borderless.Text = "On" : borderless.Checked = settings.BorderlessDesktop : Field(desktop, "Borderless fullscreen", borderless)
        Dim offered = DesktopResolutions.Offered(DesktopResolutions.Modes(), DesktopResolutions.Desktop())
        resolutionChoices = DesktopResolutions.Choices(settings.DesktopResolution, offered)
        For Each value In resolutionChoices
            desktopResolution.Items.Add(DesktopResolutions.Label(value, offered))
        Next
        desktopResolution.SelectedIndex = resolutionChoices.IndexOf(settings.DesktopResolution)
        desktopResolution.Enabled = Not borderless.Checked
        AddHandler borderless.CheckedChanged, Sub() desktopResolution.Enabled = Not borderless.Checked
        Field(desktop, "Resolution", desktopResolution)
        Tip(desktopResolution, "The size of the game's picture on your monitor: the window's size when windowed, or the fullscreen mode." & vbCrLf & "Game setting keeps the one chosen in DiRT 2. Borderless fullscreen always uses the desktop resolution. Save and relaunch to apply.")
        desktopVSync.Checked = settings.DesktopVSync : Field(desktop, "VSync", desktopVSync)
        desktopBloom.Checked = settings.DesktopBloom : Field(desktop, "Bloom", desktopBloom)
        desktopAnisotropy.Value = Array.IndexOf(AnisotropicFiltering.Levels, settings.DesktopAnisotropy)
        Field(desktop, "Anisotropic filtering", desktopAnisotropy)
        desktopShadowDistance.Value = Array.IndexOf(DesktopShadows.Distances, settings.DesktopShadowDistance)
        desktopShadowDistanceInVr.Checked = settings.DesktopShadowDistanceInVr
        Dim shadowDistance As New VerticalStack With {.Name = "DesktopShadowDistanceOptions", .Margin = New Padding(0)}
        shadowDistance.Controls.AddRange({desktopShadowDistance, desktopShadowDistanceInVr})
        Field(desktop, "Shadow distance", shadowDistance)
        Tip(shadowDistance, "Draws shadows farther ahead. Higher values may reduce performance and sharpness." & vbCrLf & "Requires DX11 and enabled shadows. Save and relaunch to apply.")
        Tip(desktopShadowDistanceInVr, "Use this shadow distance in VR too. Requires VR Shadows to be on. Detailed distance stays separate. Save and relaunch to apply.")
        desktopRoadSheen.UseTrackDefault = settings.DesktopRoadSheenDefault : desktopRoadSheen.Percent = settings.DesktopRoadSheen
        Field(desktop, "Road sheen (Experimental)", desktopRoadSheen)
        distanceBlurSlider.Value = Math.Clamp(settings.DistanceBlur, 0, 3)
        Field(desktop, "Distance blur (Experimental)", distanceBlurSlider)
        Tip(distanceBlurSlider, "Softens far scenery and the sky while you drive, like a camera focused on the road. The road, cars and HUD stay sharp." & vbCrLf & "Desktop only; needs DX11 and shadows on. Save and relaunch to apply.")
        Dim trackEffects = Section(columns.First, "Supported track effects")
        trackDepthOfField.Checked = settings.TrackDepthOfField
        Field(trackEffects, "Depth of field", trackDepthOfField)
        Tip(trackDepthOfField, "Enable distance blur on supported tracks (currently Pikes Peak)." & vbCrLf & "Applies to every car. Other tracks keep their original effects. Save and relaunch to apply.")
        Dim photo = Section(columns.First, "DLSS 5 neural rendering (desktop)")
        Dim neuralRow As New TableLayoutPanel With {.ColumnCount = 2, .AutoSize = True}
        neuralRow.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100)) : neuralRow.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        neuralRuntime.Text = settings.NeuralRuntimeFolder : neuralRow.Controls.Add(neuralRuntime)
        Dim neuralBrowse As New Button With {.Text = "Browse…", .AutoSize = True, .Name = "NeuralRuntimeBrowse"}
        Dim neuralStatus As New Label With {.AutoSize = True, .MaximumSize = New Size(460, 0), .Name = "NeuralRuntimeStatus"}
        Dim refreshNeural As Action = Sub() neuralStatus.Text = NeuralRendering.Describe(neuralRuntime.Text)
        AddHandler neuralBrowse.Click, Sub()
                                           Using picker As New FolderBrowserDialog With {.Description = "Choose the folder that contains nvngx_dlssnr.dll.", .UseDescriptionForTitle = True, .SelectedPath = neuralRuntime.Text}
                                               If picker.ShowDialog(Me) = DialogResult.OK Then neuralRuntime.Text = picker.SelectedPath
                                           End Using
                                       End Sub
        AddHandler neuralRuntime.TextChanged, Sub() refreshNeural()
        neuralRow.Controls.Add(neuralBrowse)
        Field(photo, "DLSS 5 runtime folder (Experimental)", neuralRow)
        photo.Controls.Add(neuralStatus)
        neuralWhileDriving.Checked = settings.NeuralWhileDriving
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
                            neuralWhileDriving.Enabled = valid
                            For Each control In neuralOptions : control.Enabled = valid : Next
                        End Sub
        refreshNeural()
        Tip(neuralRow, "Optional. A folder containing your own copy of NVIDIA's DLSS 5 Neural Rendering runtime (nvngx_dlssnr.dll). DiRT2VR does not include or download it." & vbCrLf & "Then press N in Photo Mode for a neural-rendered look. Needs an NVIDIA RTX GPU and DX11. Leave empty to turn it off. Save and relaunch to apply.")
        Dim render = Section(columns.First, "VR rendering")
        renderScale.Value = settings.VrRenderScale : fieldOfView.Value = settings.FieldOfView
        mirrors.Items.AddRange({"Game setting", "On", "Off"})
        mirrors.SelectedIndex = Array.IndexOf({"game", "on", "off"}, settings.Mirrors)
        StyleChoice(mirrors, Me)
        Field(render, "VR render scale", renderScale)
        msaa.Value = Array.IndexOf({0, 2, 4, 8}, settings.VrMsaa)
        Field(render, "Anti-aliasing (MSAA)", msaa)
        vrAnisotropy.Value = Array.IndexOf(AnisotropicFiltering.Levels, settings.VrAnisotropy)
        Field(render, "Anisotropic filtering", vrAnisotropy)
        AddHandler msaa.ValueChanged, Sub() RefreshMsaaWarning()
        RefreshMsaaWarning()
        Field(render, "Field of view", fieldOfView) : Field(render, "Car mirrors", mirrors)
        vrShadows.Checked = settings.VrShadows : Field(render, "Shadows (experimental)", vrShadows)
        vrShadowQuality.Items.AddRange({"Game", "Low", "Medium", "High"})
        vrShadowQuality.SelectedIndex = settings.VrShadowQuality
        vrShadowQuality.Enabled = vrShadows.Checked
        Field(render, "Shadow quality", vrShadowQuality)
        vrShadowDetailDistance.Value = settings.VrShadowDetailDistance
        vrShadowDetailDistance.Enabled = vrShadows.Checked
        Field(render, "Detailed distance (experimental)", vrShadowDetailDistance)
        render.Controls.Add(vrShadowWarning)
        Dim updateShadowControls As Action = Sub()
                                                 vrShadowQuality.Enabled = vrShadows.Checked
                                                 vrShadowDetailDistance.Enabled = vrShadows.Checked
                                                 vrShadowWarning.Visible = vrShadows.Checked AndAlso vrShadowDetailDistance.Value > 14
                                             End Sub
        AddHandler vrShadows.CheckedChanged, Sub() updateShadowControls()
        AddHandler vrShadowDetailDistance.ValueChanged, Sub() updateShadowControls()
        updateShadowControls()
        vrCrowds.Checked = settings.VrCrowds : Field(render, "Crowds (experimental)", vrCrowds)
        vrParticles.Checked = settings.VrParticles : Field(render, "Particles (experimental)", vrParticles)
        vrBloom.Checked = settings.VrBloom : Field(render, "Bloom", vrBloom)
        vrRoadSheen.UseTrackDefault = settings.VrRoadSheenDefault : vrRoadSheen.Percent = settings.VrRoadSheen
        Field(render, "Road sheen (Experimental)", vrRoadSheen)
        treeDetail.Value = settings.TreeDetail : objectDetail.Value = settings.ObjectDetail
        Field(render, "Tree detail", treeDetail) : Field(render, "Object detail", objectDetail)
        Field(render, "Headset refresh rate", refreshLabel)
        Field(render, "Requested scene", requestedResolution)
        ' Keep the warning outside the adjustable rows so changing MSAA does not
        ' shift neighbouring sliders. No empty warning row between settings.
        msaaWarning.Height = Px(Me, 32) : msaaWarning.Margin = New Padding(0)
        render.Controls.Add(msaaWarning)
        Dim hud = Section(columns.Second, "VR HUD")
        hudDistance.Value = CInt(settings.HudDistance * 2D) : Field(hud, "Distance", hudDistance)
        hudFollow.Text = "On" : hudFollow.Checked = settings.HudFollowView : Field(hud, "Follow view", hudFollow)
        hudGauges.Text = "Gauges" : hudPosition.Text = "Position" : hudProgress.Text = "Progress"
        hudGauges.Checked = settings.HudGauges : hudLapTime.Checked = settings.HudLapTime : hudPosition.Checked = settings.HudPosition
        hudMap.Checked = settings.HudMap : hudProgress.Checked = settings.HudProgress
        Dim hudElements As New FlowLayoutPanel With {.AutoSize = True, .WrapContents = True}
        For Each element In {hudGauges, hudLapTime, hudPosition, hudMap, hudProgress}
            element.Margin = New Padding(0, 4, 16, 4) : hudElements.Controls.Add(element)
        Next
        Field(hud, "Show", hudElements)
        Dim sound = Section(columns.Second, "VR sound")
        headSound.Checked = settings.VrHeadSound : Field(sound, "Sounds stay in place", headSound)
        sound.Controls.Add(headSoundHint)
        Dim defaults As New Button With {.Text = "Restore defaults", .Name = "GraphicsDefaults", .AutoSize = True}
        AddHandler defaults.Click, Sub()
                                       borderless.Checked = False : desktopResolution.SelectedIndex = 0 : desktopVSync.Checked = True
                                       desktopBloom.Checked = True : vrBloom.Checked = True
                                       trackDepthOfField.Checked = True
                                       desktopAnisotropy.Value = 0 : vrAnisotropy.Value = 0
                                       desktopShadowDistance.Value = 0
                                       desktopShadowDistanceInVr.Checked = False
                                       distanceBlurSlider.Value = 0
                                       desktopRoadSheen.UseTrackDefault = True : vrRoadSheen.UseTrackDefault = True
                                       desktopRoadSheen.Percent = 25 : vrRoadSheen.Percent = 25
                                       filters.ResetSelections()
                                       msaa.Value = 1 : vrShadows.Checked = False : vrShadowQuality.SelectedIndex = 0 : vrShadowDetailDistance.Value = 14 : vrCrowds.Checked = False : vrParticles.Checked = False
                                       renderScale.Value = 100 : fieldOfView.Value = 100 : mirrors.SelectedIndex = 0
                                       desktopCockpitFov.Value = DesktopSeatTransaction.GameFov
                                       hudFollow.Checked = False : hudDistance.Value = 2
                                       headSound.Checked = True
                                       treeDetail.Value = 0 : objectDetail.Value = 0 : hudGauges.Checked = False
                                       For Each element In {hudLapTime, hudPosition, hudMap, hudProgress}
                                           element.Checked = True
                                       Next
                                   End Sub
        BuildSeatSettings(columns.Second)
        columns.Second.Controls.Add(defaults)
        columns.Second.Controls.Add(HelpLink(Sub() ShowAbout("VR rendering")))
        columns.Second.Controls.Add(actualResolution)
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
        renderScale.AccessibleDescription = "Requested scene: " & requestedResolution.Text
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
    Private Sub BuildControlsTab()
        Dim content = TabLayout("Controls")
        Dim page = DirectCast(content.Parent, TabPage)
        page.Controls.Remove(content) : content.Dispose() : page.AutoScroll = False
        Dim controlTabs As New ModernTabs With {.Name = "ControlsTabs", .Dock = DockStyle.Fill}
        page.Controls.Add(controlTabs)
        Dim general = ControlsPage(controlTabs, "General")
        Dim vr = ControlsPage(controlTabs, "VR")
        Dim drivingContent = ControlsPage(controlTabs, "Driving")
        Dim seat = ControlsPage(controlTabs, "Seat")
        Dim replay = ControlsPage(controlTabs, "Replay")
        replay.Controls.Add(New Label With {.Text = "Replay controls", .AutoSize = True, .Font = New Font(Font, FontStyle.Bold)})
        replay.Controls.Add(New Label With {.Text = "Chase-camera zoom: left stick up/down, Page Up/Down, or mouse wheel. Right stick or mouse rotates the camera. Enable Free look under General. Zoom is active only in chase replays, including paused playback.", .AutoSize = True, .Margin = New Padding(0, 8, 0, 12)})
        Dim replayBindings As New Button With {.Text = "Configure replay controls…", .AutoSize = True, .Name = "ReplayControls"}
        AddHandler replayBindings.Click, Sub()
                                            If busy Then Return
                                            SafeAction(Sub()
                                                           Using dialog As New DrivingControlsForm(context, replay:=True)
                                                               dialog.ShowDialog(Me)
                                                           End Using
                                                       End Sub)
                                        End Sub
        replay.Controls.Add(replayBindings)
        replay.Controls.Add(New Label With {.Text = "Bind play/pause, rewind, fast-forward, camera changes, lap jumps, replay exit, flashback resume and custom chase zoom. Unassigned native actions keep the game's controls. Flashback resume applies only where the game allows it. Native Save Replay is not supported; use Launcher → Replays for saved recordings.", .AutoSize = True, .Margin = New Padding(0, 12, 0, 8)})
        AddHandler controlTabs.SelectedIndexChanged, Sub()
                                                        CancelBindingCapture()
                                                        inputLabel.Text = "Select a binding to change it."
                                                        RefreshBindings()
                                                    End Sub
        content = vr
        inputLabel.Height = Px(Me, 36)
        inputLabel.Margin = New Padding(0, 0, 0, 6)
        content.Controls.Add(New Label With {.Text = "VR shortcuts", .Font = New Font(Font, FontStyle.Bold), .AutoSize = True})
        content.Controls.Add(inputLabel)
        content.Controls.Add(New BindingColumns())
        Dim seatStatus As New Label With {.Text = inputLabel.Text, .AutoSize = True}
        AddHandler inputLabel.TextChanged, Sub() seatStatus.Text = inputLabel.Text
        seat.Controls.Add(seatStatus)
        seat.Controls.Add(New BindingColumns())

        Dim individualSeats As New CollapsibleSection("Individual seat bindings (optional)") With {.Name = "IndividualSeatBindings"}
        AddHandler individualSeats.Collapsed, Sub()
                                                 If keyboardCapture >= 3 OrElse controllerCapture >= 3 Then CancelBindingCapture()
                                                 If controllerCapture >= 3 AndAlso controllerCapture <= 11 Then
                                                     controllerCapture = -1 : capturedDevice = Nothing
                                                 End If
                                                 inputLabel.Text = "Select a binding to change it."
                                                 RefreshBindings()
                                             End Sub
        For action = 0 To SeatActions.Names.Length - 1
            content = If(action < 2, vr, seat)
            Dim selectedAction = action

            Dim keyCell As Control
            If action < 9 Then
                Dim button = ShortcutButton(action)
                button.AccessibleName = SeatActions.Names(action) & " keyboard binding"
                AddHandler button.Click, Sub() BeginKeyCapture(selectedAction)
                Dim keys As New BindingKeyCell()
                keys.Controls.Add(button)
                If action >= 2 Then
                    Dim clear As New Button With {.Text = "×", .AutoSize = True, .AccessibleName = "Clear " & SeatActions.Names(action) & " keyboard binding"}
                    AddHandler clear.Click, Sub()
                                                If busy Then Return
                                                CancelBindingCapture()
                                                AssignShortcut(selectedAction, 0, 0) : RefreshBindings()
                                            End Sub
                    keys.Controls.Add(clear)
                End If
                keyCell = keys
            Else
                keyCell = New Label With {.Text = {"Shift (hold) · fixed", "Enter · fixed", "Escape · fixed"}(action - 9), .AccessibleName = SeatActions.Names(action) & " fixed keyboard shortcut; read only", .AutoSize = True}
            End If

            Dim cell As New TableLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .ColumnCount = 1, .Margin = New Padding(3, 3, 0, 14)}
            Dim list = bindingLists(action)
            list.Dock = DockStyle.Fill : list.Height = Px(Me, If(action < 2, 78, 32)) : list.IntegralHeight = False : list.HorizontalScrollbar = True
            list.AccessibleName = SeatActions.Names(action) & " controller bindings"
            cell.Controls.Add(list)
            Dim buttons As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Top}
            Dim bind As New Button With {.Text = "Bind…", .AutoSize = True}
            Dim remove As New Button With {.Text = "Remove selected", .AutoSize = True}
            Tip(bind, If(action < 2, "Bind a button or pair. These buttons still reach the game too.", "Bind a button, pair or wheel POV direction. Seat shortcuts are reserved in cockpit VR; panel navigation buttons are reserved while open."))
            Tip(remove, "Remove the selected VR shortcut. Driving controls are unchanged.")
            AddHandler bind.Click, Sub() BeginControllerCapture(selectedAction)
            AddHandler remove.Click, Sub()
                                         If busy OrElse list.SelectedIndex < 0 Then Return
                                         Dim assignments = settings.Bindings.Where(Function(b) b.Action = selectedAction).ToArray()
                                         CancelBindingCapture()
                                         settings.Bindings.Remove(assignments(list.SelectedIndex)) : RefreshBindings()
                                     End Sub
            buttons.Controls.AddRange({bind, remove}) : cell.Controls.Add(buttons)
            Dim compactCell As New ControllerBindingCell(SeatActions.Names(action), cell)
            bindingCells(action) = compactCell
            AddHandler compactCell.AddBinding, Sub() BeginControllerCapture(selectedAction)
            AddHandler compactCell.EditBinding, Sub(binding)
                                                    BeginControllerCapture(selectedAction)
                                                    If Not busy Then replacementBinding = binding
                                                End Sub
            AddHandler compactCell.RemoveBinding, Sub(binding)
                                                      If busy Then Return
                                                      CancelBindingCapture()
                                                      settings.Bindings.Remove(binding) : RefreshBindings()
                                                  End Sub
            Dim row As New BindingRow(SeatActions.Names(action), keyCell, compactCell, action = 2) With {.Name = "BindingRow" & action}
            If action >= 3 AndAlso action <= 11 Then
                If action = 3 Then content.Controls.Add(individualSeats)
                individualSeats.Content.Controls.Add(row)
            Else
                content.Controls.Add(row)
            End If
            If action = 2 Then
                content.Controls.Add(New Label With {.Text = "Use the seat panel with arrows / D-pad. Separate movement bindings are optional.", .AutoSize = True, .Margin = New Padding(0, 0, 0, 12), .Name = "SeatPanelRecommendation"})
            End If
        Next

        content = drivingContent
        content.Controls.Add(New Label With {.Text = "Driving controls", .AutoSize = True, .Font = New Font(Font, FontStyle.Bold), .Margin = New Padding(0, 0, 0, 8)})
        Dim driving As New Button With {.Text = "Configure driving controls…", .AutoSize = True, .Name = "DrivingControls"}
        AddHandler driving.Click, Sub()
                                     If busy Then Return
                                     SafeAction(Sub()
                                                    Using dialog As New DrivingControlsForm(context)
                                                        dialog.ShowDialog(Me)
                                                    End Using
                                                End Sub)
                                 End Sub
        content.Controls.Add(driving)
        content.Controls.Add(New Label With {.Text = "Force feedback", .AutoSize = True, .Font = New Font(Font, FontStyle.Bold), .Margin = New Padding(0, 20, 0, 8)})
        forceFeedback.Checked = settings.ForceFeedbackOn
        Tip(forceFeedback, "For wheels DiRT 2 doesn't recognise, such as the Logitech G920, its force feedback option is off again at every launch, so turning it on in the game's Options doesn't last. Keep on switches it back on at the start of each race in Normal, Direct and LAN sessions. To keep it off, turn this off. Desktop requires DX11. Save and relaunch.")
        Field(content, "Force feedback", forceFeedback)
        content.Controls.Add(New Label With {.Text = "Controller rumble", .AutoSize = True, .Font = New Font(Font, FontStyle.Bold), .Margin = New Padding(0, 20, 0, 8)})
        rumbleStrength.Value = settings.ControllerRumble \ 10
        Tip(rumbleStrength, RumbleLaunch.StrengthHelp)
        Field(content, "Strength", rumbleStrength)
        rumbleEngine.Value = settings.RumbleEngine \ 5
        Tip(rumbleEngine, RumbleLaunch.EffectsHelp)
        Field(content, "Engine", rumbleEngine)
        rumbleBraking.Value = settings.RumbleBraking \ 5
        Tip(rumbleBraking, RumbleLaunch.EffectsHelp)
        Field(content, "Braking", rumbleBraking)
        content = general
        content.Controls.Add(New Label With {.Text = "Cockpit animation", .AutoSize = True, .Font = New Font(Font, FontStyle.Bold), .Margin = New Padding(0, 20, 0, 8)})
        steeringAnimation.Checked = settings.VrSteeringAnimation
        Tip(steeringAnimation, "Reduce twitch in the original wheel and hand animation. For full wheel travel, use Configure driving controls → Wheel rotation…. Desktop requires DX11. Save and relaunch.")
        Field(content, "Remove artificial steering corrections", steeringAnimation)
        steeringObserve.Checked = settings.SteeringObserveOnly
        steeringObserve.Enabled = steeringAnimation.Checked
        AddHandler steeringAnimation.CheckedChanged, Sub() steeringObserve.Enabled = steeringAnimation.Checked
        Tip(steeringObserve, "For testing: run the animation hooks without applying the correction. Enable Settings → diagnostic logging to record a short comparison. Turn the main option off for the unmodified baseline. Save and relaunch between tests.")
        Field(content, "Diagnostic mode", steeringObserve)
        BuildChaseControls(content)
        content.Controls.Add(HelpLink(Sub() ShowAbout("Controls")))
    End Sub
    Private Function ControlsPage(owner As ModernTabs, title As String) As VerticalStack
        Dim page As New TabPage(title) With {.Name = "Controls" & title, .AutoScroll = True, .UseVisualStyleBackColor = False, .Padding = New Padding(8)}
        Dim content = Stack()
        page.Controls.Add(content) : owner.TabPages.Add(page)
        AddHandler content.SizeChanged, Sub() FitLabels(content)
        Return content
    End Function
    Private Sub BuildChaseControls(content As VerticalStack)
        content.Controls.Add(New Label With {.Text = "Chase camera", .AutoSize = True, .Font = New Font(Font, FontStyle.Bold), .Margin = New Padding(0, 20, 0, 8)})
        chaseFreeLook.Checked = settings.ChaseFreeLook
        chaseKeepAngle.Checked = settings.ChaseKeepAngle
        chaseMouse.Value = settings.ChaseMouseSensitivity : chaseStick.Value = settings.ChaseStickSensitivity
        chaseMaxZoomOut.Value = settings.ChaseMaxZoomOut \ 10
        chaseMouseMode.SelectedMode = settings.ChaseMouseMode
        chaseInvert.Checked = settings.ChaseInvertVertical
        Tip(chaseFreeLook, "Use the mouse or right stick to look around your car. Choose a mouse button below, or Always on. Hold the right stick pressed in to look behind; release to return to normal chase view. Holds orbit angles while stopped; returns behind you when driving unless Keep camera angle is enabled. VR driving needs 3D beyond the cockpit; replay 3D has its own switch under Advanced → VR graphics. Also works in paused or playing chase replays. Save and relaunch.")
        Tip(chaseKeepAngle, "Keep your chosen angle relative to the car after you stop moving the mouse or right stick, including while driving and in chase replays. Off by default. Right-stick look back still returns to the normal chase angle when released. Save settings and relaunch to apply.")
        Tip(chaseMouseMode, "Choose which mouse button to hold, or Always on to look around without clicking. Only active in chase view while driving; menus and pause keep normal mouse behavior.")
        For Each choice As RadioButton In chaseMouseMode.Controls
            Tip(choice, choice.AccessibleDescription & " Applies to chase-camera Free look. Save settings and relaunch.")
        Next
        Tip(chaseMouse, "How quickly the chase camera moves when you move the mouse.")
        Tip(chaseStick, "How quickly the chase camera moves with the controller's right stick.")
        Tip(chaseMaxZoomOut, "Farthest allowed chase-camera distance, as a percentage of the normal view. 180% keeps the original limit; try 500% or 750% for a wider view, up to 1000%. The mouse wheel and replay zoom stick/keys share this limit. Field of view is unchanged; obstructions can keep the camera closer. Save settings and relaunch to apply.")
        Tip(chaseInvert, "Reverse up and down for both mouse and right-stick camera movement.")
        Dim freeLookOptions As New FlowLayoutPanel With {.Name = "ChaseFreeLookOptions", .WrapContents = True}
        freeLookOptions.Controls.AddRange({chaseFreeLook, chaseKeepAngle})
        Field(content, "Free look", freeLookOptions)
        Field(content, "Mouse look", chaseMouseMode)
        content.Controls.Add(New Label With {.Text = "Scroll to zoom in / out — no mouse button needed.", .AutoSize = True, .Margin = New Padding(0, 0, 0, 8)})
        Field(content, "Maximum zoom out", chaseMaxZoomOut)
        Field(content, "Mouse sensitivity", chaseMouse)
        Field(content, "Right-stick sensitivity", chaseStick)
        Field(content, "Invert vertical", chaseInvert)
        Dim refresh As Action = Sub()
                                    chaseKeepAngle.Enabled = chaseFreeLook.Checked
                                    chaseMouse.Enabled = chaseFreeLook.Checked
                                    chaseMouseMode.Enabled = chaseFreeLook.Checked
                                    chaseStick.Enabled = chaseFreeLook.Checked
                                    chaseMaxZoomOut.Enabled = chaseFreeLook.Checked
                                    chaseInvert.Enabled = chaseFreeLook.Checked
                                End Sub
        AddHandler chaseFreeLook.CheckedChanged, Sub() refresh()
        refresh()
    End Sub
    Private Sub SafeAction(action As Action)
        Try
            action()
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message, "DiRT2VR", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
    Private Sub SaveSettings()
        RefreshRuntimePreference()
        settings.RuntimeMode = VrRuntime.Modes(runtimeChoice.SelectedIndex)
        settings.ModernInterface = modernInterface.Checked
        settings.Runtime = runtimeBox.Text.Trim()
        settings.LoggingEnabled = logging.Checked
        settings.ExperimentalFlashback = flashback.Checked
        settings.ExperimentalLaa = laa.Checked
        settings.KeepRunningUnfocused = backgroundPlay.Checked
        settings.VrExtendedViews = extendedViews.Checked
        settings.VrReplayCameras = replayCameras.Checked
        settings.VrReplayTrackside = replayTrackside.Checked
        settings.VrTrailerMenus = trailerMenus.Checked
        settings.VrPaddockZoom = paddockZoom.Checked
        settings.ExtendedGrass = extendedGrass.Checked
        settings.NeuralRuntimeFolder = neuralRuntime.Text.Trim()
        settings.NeuralWhileDriving = neuralWhileDriving.Checked
        settings.NeuralStyle = CInt(neuralStyle.Value) : settings.NeuralStrength = CInt(neuralStrength.Value)
        settings.NeuralTone = CInt(neuralTone.Value) : settings.NeuralDetail = CInt(neuralDetail.Value)
        settings.NeuralPasses = CInt(neuralPasses.Value) : settings.NeuralMix = CInt(neuralMix.Value)
        settings.NeuralResolution = CInt(neuralResolution.Value) * 10 : settings.NeuralFoveation = If(CInt(neuralFoveation.Value) = 0, 0, 20 + CInt(neuralFoveation.Value) * 10)
        settings.VrPerformanceDisplay = performanceDisplay.Checked
        settings.VrSteeringAnimation = steeringAnimation.Checked
        settings.SteeringObserveOnly = steeringObserve.Checked
        settings.ChaseFreeLook = chaseFreeLook.Checked
        settings.ChaseKeepAngle = chaseKeepAngle.Checked
        settings.ForceFeedbackOn = forceFeedback.Checked
        settings.ControllerRumble = rumbleStrength.Value * 10
        settings.RumbleEngine = rumbleEngine.Value * 5 : settings.RumbleBraking = rumbleBraking.Value * 5
        settings.ChaseMouseSensitivity = chaseMouse.Value : settings.ChaseStickSensitivity = chaseStick.Value
        settings.ChaseMaxZoomOut = chaseMaxZoomOut.Value * 10
        settings.ChaseMouseMode = chaseMouseMode.SelectedMode
        settings.ChaseInvertVertical = chaseInvert.Checked
        settings.SkipIntroduction = skipIntroduction.Checked
        settings.SkipStartupMovies = skipStartupMovies.Checked
        settings.BorderlessDesktop = borderless.Checked
        settings.DesktopResolution = resolutionChoices(desktopResolution.SelectedIndex)
        settings.DesktopVSync = desktopVSync.Checked
        settings.DesktopBloom = desktopBloom.Checked : settings.VrBloom = vrBloom.Checked
        settings.TrackDepthOfField = trackDepthOfField.Checked
        settings.DesktopAnisotropy = AnisotropicFiltering.Levels(desktopAnisotropy.Value)
        settings.DesktopShadowDistance = DesktopShadows.Distances(desktopShadowDistance.Value)
        settings.DistanceBlur = CInt(distanceBlurSlider.Value)
        settings.DesktopShadowDistanceInVr = desktopShadowDistanceInVr.Checked
        settings.DesktopCockpitFov = desktopCockpitFov.Value
        settings.VrAnisotropy = AnisotropicFiltering.Levels(vrAnisotropy.Value)
        settings.DesktopRoadSheenDefault = desktopRoadSheen.UseTrackDefault : settings.DesktopRoadSheen = desktopRoadSheen.Percent
        settings.VrRoadSheenDefault = vrRoadSheen.UseTrackDefault : settings.VrRoadSheen = vrRoadSheen.Percent
        settings.VrRenderScale = CInt(renderScale.Value)
        settings.VrMsaa = {0, 2, 4, 8}(msaa.Value) : settings.VrShadows = vrShadows.Checked
        settings.VrShadowDetailDistance = vrShadowDetailDistance.Value
        settings.VrShadowQuality = vrShadowQuality.SelectedIndex
        settings.VrCrowds = vrCrowds.Checked
        settings.VrParticles = vrParticles.Checked
        settings.VrPhotoJpeg = vrPhotoJpeg.Checked
        settings.VrPhotoCrossEyed = vrPhotoCrossEyed.Checked
        settings.FieldOfView = CInt(fieldOfView.Value) : settings.Mirrors = {"game", "on", "off"}(mirrors.SelectedIndex)
        settings.HudFollowView = hudFollow.Checked
        settings.VrHeadSound = headSound.Checked
        settings.HudDistance = hudDistance.Value / 2D
        settings.TreeDetail = treeDetail.Value : settings.ObjectDetail = objectDetail.Value
        settings.HudGauges = hudGauges.Checked : settings.HudLapTime = hudLapTime.Checked : settings.HudPosition = hudPosition.Checked
        settings.HudMap = hudMap.Checked : settings.HudProgress = hudProgress.Checked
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
        ' A quick-launch child can remember a choice while this form stays open.
        ' Preserve deliberate unsaved UI changes; otherwise adopt that saved choice.
        If runtimeChoice.SelectedIndex < 0 OrElse VrRuntime.Modes(runtimeChoice.SelectedIndex) <> settings.RuntimeMode Then Return
        Dim saved = VrSettings.Load(context)
        settings.RuntimeMode = saved.RuntimeMode
        runtimeChoice.SelectedIndex = Array.IndexOf(VrRuntime.Modes, saved.RuntimeMode)
    End Sub
    Private Async Function RunCacheCleanup() As Task
        Dim receipt = Await CacheCleanup.RunAsync(context)
        ' A large backlog is removed a few seconds at a time: come back in a minute until done.
        If Not IsDisposed Then cacheTimer.Interval = If(receipt.Incomplete, 60000, 3600000)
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
        RefreshLaunchAvailability() : tabs.Enabled = False
        Dim desktop = arguments.Contains("--desktop") OrElse (arguments.Contains("--lan-host") OrElse arguments.Contains("--lan-join")) AndAlso Not arguments.Contains("--vr")
        Try
            Dim monitor = New LaunchProgressMonitor(Me, context, Not desktop, start)
            launchProgress = monitor
            AddHandler monitor.Completed, Sub()
                                              If launchProgress IsNot monitor OrElse IsDisposed Then Return
                                              launchProgress = Nothing
                                              If monitor.State.EndedWithoutStatus Then launchEndedMessage = "Launch ended before the game window appeared"
                                              ' Keep foreground permission available until the renderer exists.
                                              If desktop AndAlso monitor.State.WindowReady Then WindowState = FormWindowState.Minimized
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
            Dim list = bindingLists(action)
            Dim assignments = settings.Bindings.Where(Function(b) b.Action = selectedAction).ToArray()
            Dim rows = assignments.Select(Function(binding)
                Dim connected = devices.Any(Function(s) s.Source = binding.Source AndAlso s.Device = binding.Device AndAlso s.Connected)
                Return binding.Label & " — " & String.Join(" + ", binding.Buttons.Select(Function(b) ControllerNames.ButtonName(binding.Source, b))) & If(connected, "", " [disconnected / not detected]")
            End Function).ToArray()
            bindingCells(action)?.UpdateBindings(assignments, rows)
            If list.Items.Cast(Of String)().SequenceEqual(rows) Then Continue For
            Dim selected = list.SelectedIndex
            list.BeginUpdate() : list.Items.Clear() : list.Items.AddRange(rows) : list.EndUpdate()
            If selected >= 0 AndAlso selected < list.Items.Count Then list.SelectedIndex = selected
        Next
    End Sub
    Private Shared Function KeyLabel(key As Integer, modifiers As Integer) As String
        Return If((modifiers And 1) <> 0, "Ctrl+", "") & If((modifiers And 2) <> 0, "Alt+", "") & If((modifiers And 4) <> 0, "Shift+", "") & CType(key, Keys).ToString()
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
    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        If e.KeyCode = Keys.Escape Then
            CancelBindingCapture()
            inputLabel.Text = "Binding cancelled." : RefreshBindings() : e.SuppressKeyPress = True : Return
        End If
        If keyboardCapture >= 0 Then
            e.SuppressKeyPress = True
            If Not VrSettings.ValidKey(CInt(e.KeyCode)) Then Return
            Dim modifiers = If(e.Control, 1, 0) Or If(e.Alt, 2, 0) Or If(e.Shift, 4, 0)
            If e.Alt AndAlso (e.KeyCode = Keys.F4 OrElse e.KeyCode = Keys.Tab) Then Return
            Dim previous = Shortcut(keyboardCapture)
            AssignShortcut(keyboardCapture, CInt(e.KeyCode), modifiers)
            Try
                SeatActions.Validate(settings)
            Catch ex As IOException
                AssignShortcut(keyboardCapture, previous.Key, previous.Modifiers)
                inputLabel.Text = ex.Message : Return
            End Try
            keyboardCapture = -1 : inputLabel.Text = "Keyboard binding captured. Save settings to keep it."
            RefreshBindings() : Return
        End If
        MyBase.OnKeyDown(e)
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
            refreshServers.Enabled = Not busy AndAlso Not scanning
            tabs.Enabled = Not busy OrElse If(directLobby?.ActiveRoom, False)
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
