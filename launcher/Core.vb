Imports System.Security.Cryptography
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports Microsoft.Win32

Public Module Files
    Public ReadOnly JsonOptions As New JsonSerializerOptions With {.WriteIndented = True}
    Public Function Hash(filename As String) As String
        Try
            Using stream = File.OpenRead(filename)
                Return Convert.ToHexString(SHA256.HashData(stream))
            End Using
        Catch ex As Exception
            ex.Data("DiRT2VR.Target") = filename : Throw
        End Try
    End Function
    Public Function ReadBytes(filename As String) As Byte()
        Try
            Return File.ReadAllBytes(filename)
        Catch ex As Exception
            ex.Data("DiRT2VR.Target") = filename : Throw
        End Try
    End Function
    Public Sub AtomicWrite(filename As String, bytes As Byte())
        ' Use the same attribute-preserving replacement as custom tracks and
        ' filters. Administrator privileges do not bypass a read-only target.
        CustomTracks.SafeFiles.Atomic(filename, bytes)
    End Sub
    Public Sub SaveJson(Of T)(filename As String, value As T)
        AtomicWrite(filename, JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions))
    End Sub
    Public Function ReadJson(Of T)(filename As String) As T
        Try
            Return JsonSerializer.Deserialize(Of T)(File.ReadAllText(filename), JsonOptions)
        Catch ex As Exception
            ex.Data("DiRT2VR.Target") = filename : Throw
        End Try
    End Function
    Public Sub NoLinks(filename As String)
        Dim item = IO.Path.GetFullPath(filename)
        While Not String.IsNullOrEmpty(item)
            If (File.Exists(item) OrElse Directory.Exists(item)) AndAlso (File.GetAttributes(item) And FileAttributes.ReparsePoint) <> 0 Then
                Throw New IOException("Linked paths are not supported for game modifications: " & item)
            End If
            item = IO.Path.GetDirectoryName(item)
        End While
    End Sub
End Module

Public Class InstallContext
    Public Const SupportedHash As String = "49B1E00EA1D4BD02E633CEED63390B5CAE07601333F673C4EFD8D2F0EB54FE48"
    Public ReadOnly GameRoot As String
    Public ReadOnly ModRoot As String
    Public ReadOnly UserRoot As String
    Public ReadOnly Id As String
    Public ReadOnly GraphicsPath As String
    Public Sub New(root As String, Optional userBase As String = Nothing, Optional graphics As String = Nothing)
        GameRoot = IO.Path.TrimEndingDirectorySeparator(IO.Path.GetFullPath(root))
        ModRoot = IO.Path.Combine(GameRoot, "DiRT2VR")
        Id = Convert.ToHexString(SHA256.HashData(Text.Encoding.UTF8.GetBytes(GameRoot.ToUpperInvariant()))).Substring(0, 24)
        UserRoot = IO.Path.Combine(If(userBase, IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiRT2VR")), Id)
        GraphicsPath = If(graphics, IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games\DiRT2\hardwaresettings\hardware_settings_config.xml"))
    End Sub
    Public Sub ValidateGame()
        Files.NoLinks(GameRoot)
        Dim executable = IO.Path.Combine(GameRoot, "dirt2_game.exe")
        Dim hash = If(File.Exists(executable), Files.Hash(executable), "")
        If Not LargeAddressAware.Supported(hash) AndAlso Not PikesCollisionTransaction.SupportedPending(Me, hash) Then Throw New IOException("Unsupported DiRT 2 executable. Select the supported version 1.1.0.0 game folder.")
        If Not File.Exists(IO.Path.Combine(GameRoot, "dirt2.exe")) Then Throw New IOException("dirt2.exe is missing.")
    End Sub
    Public Function GameRunning() As Boolean
        ' Conservative across installs: Documents graphics settings are shared.
        Dim processes = Process.GetProcessesByName("dirt2").Concat(Process.GetProcessesByName("dirt2_game")).ToArray()
        Dim active = processes.Length > 0
        For Each item In processes
            item.Dispose()
        Next
        Return active
    End Function
    Public Sub RequireClosed()
        If GameRunning() Then Throw New IOException("Close DiRT 2 before setup, recovery or removal.")
    End Sub
    Public ReadOnly Property PreferencesPath As String
        Get
            Return IO.Path.Combine(UserRoot, "settings.json")
        End Get
    End Property
End Class

Public Class ControllerBinding
    Public Property Action As Integer
    Public Property Source As String = "xinput"
    Public Property Device As String = "0"
    Public Property Label As String = ""
    Public Property Buttons As New List(Of Integer)
    Public Overrides Function ToString() As String
        Return SeatActions.Names(Action) & " — " & Label & " — " & String.Join(" + ", Buttons.Select(Function(b) ControllerNames.ButtonName(Source, b)))
    End Function
End Class

Public Class VrSettings
    Public Property Version As Integer = 3
    ' Retire the pre-WPF appearance flag. Old settings use the new default.
    <Serialization.JsonIgnore>
    Public Property ModernInterface As Boolean = True
    Public Property ClassicLauncher As Boolean
        Get
            Return Not ModernInterface
        End Get
        Set(value As Boolean)
            ModernInterface = Not value
        End Set
    End Property
    Public Property LoggingEnabled As Boolean = False
    Public Property ExperimentalFlashback As Boolean = False
    Public Property ExperimentalLaa As Boolean = False
    Public Property KeepRunningUnfocused As Boolean = False
    Public Property SkipIntroduction As Boolean = False
    Public Property SkipStartupMovies As Boolean = False
    Public Property Runtime As String = Discovery.RuntimePath()
    Public Property RuntimeMode As String = "ask"
    Public Property ToggleKey As Integer = 120
    Public Property ToggleModifiers As Integer
    Public Property RecenterKey As Integer = 121
    Public Property RecenterModifiers As Integer
    Public Property SeatKeys As List(Of SeatKey) = SeatActions.DefaultKeys()
    Public Property Bindings As New List(Of ControllerBinding)
    Public Property BorderlessDesktop As Boolean = False
    ' "game", or a size such as "1920x1080" for windowed and exclusive fullscreen play; see DesktopResolutions.
    Public Property DesktopResolution As String = DesktopResolutions.GameSetting
    Public Property DesktopVSync As Boolean = True
    Public Property DesktopBloom As Boolean = True
    Public Property TrackDepthOfField As Boolean = True
    ' Folder with the player's own nvngx_dlssnr.dll for Photo Mode's DLSS 5 Neural Rendering; empty = off.
    Public Property NeuralRuntimeFolder As String = ""
    ' Also process frames while driving (desktop, experimental); the HUD stays unprocessed.
    Public Property NeuralWhileDriving As Boolean = False
    ' DLSS 5 look (also adjustable in the Photo panel for the session): NGX style
    ' 0 Standard / 1 Natural / 2 Cinematic, strength/tone/detail 0-200 %, passes 1-3, mix 0-100 %.
    Public Property NeuralStyle As Integer = 1
    Public Property NeuralStrength As Integer = 100
    Public Property NeuralTone As Integer = 100
    Public Property NeuralDetail As Integer = 100
    Public Property NeuralPasses As Integer = 1
    Public Property NeuralMix As Integer = 100
    Public Property NeuralResolution As Integer = 100
    Public Property NeuralFoveation As Integer = 0
    Public Property VrBloom As Boolean = True
    Public Property DesktopAnisotropy As Integer = 0
    Public Property DesktopShadowDistance As Integer = 0
    Public Property DistanceBlur As Integer = 0
    Public Property DesktopCockpitFov As Integer = DesktopSeatTransaction.GameFov
    Public Property DesktopShadowDistanceInVr As Boolean = False
    Public Property VrAnisotropy As Integer = 0
    Public Property DesktopRoadSheenDefault As Boolean = True
    Public Property VrRoadSheenDefault As Boolean = True
    Public Property DesktopRoadSheen As Integer = 25
    Public Property VrRoadSheen As Integer = 25
    Public Property DesktopFilterId As String = "original"
    Public Property VrFilterId As String = "original"
    ' 100% = the headset's recommended eye pixels; see VrResolution.
    Public Property VrRenderScale As Integer = 100
    ' The connected headset's recommended eye size for this launch, or the last one seen.
    <Serialization.JsonIgnore>
    Public Property HeadsetEye As Drawing.Size
    Public Property VrShadows As Boolean = False
    Public Property VrShadowQuality As Integer = 0
    Public Property VrShadowDetailDistance As Integer = 14
    Public Property VrCrowds As Boolean = False
    ' Dust, kick-up, sparks and the water splash on the windscreen; the game's High particles.
    Public Property VrParticles As Boolean = False
    ' VR Photo Mode saves side-by-side photos as JPEG at 100% quality (PNG when off).
    Public Property VrPhotoJpeg As Boolean = True
    ' VR photos saved cross-eyed: the right eye's picture on the left, named -CROSS instead of -SBS.
    Public Property VrPhotoCrossEyed As Boolean = False
    Public Property VrSteeringAnimation As Boolean = False
    Public Property SteeringObserveOnly As Boolean = False
    Public Property ChaseFreeLook As Boolean = False
    Public Property ChaseKeepAngle As Boolean = False
    Public Property ForceFeedbackOn As Boolean = True
    ' Controller rumble (RumbleLaunch): the game's own rumble strength, 100-400 % in steps of 10, and
    ' engine and braking rumble from motion telemetry, 0-100 % in steps of 5.
    Public Property ControllerRumble As Integer = RumbleLaunch.DefaultStrength
    Public Property RumbleEngine As Integer = RumbleLaunch.DefaultEngine
    Public Property RumbleBraking As Integer = RumbleLaunch.DefaultBraking
    Public Property ChaseMouseSensitivity As Integer = 100
    Public Property ChaseMouseMode As String = "right"
    Public Property ChaseStickSensitivity As Integer = 100
    Public Property ChaseMaxZoomOut As Integer = 180
    Public Property ChaseInvertVertical As Boolean = True
    Public Property VrExtendedViews As Boolean = False
    Public Property VrReplayCameras As Boolean = False
    Public Property VrReplayTrackside As Boolean = False
    Public Property VrTrailerMenus As Boolean = False
    Public Property VrPaddockZoom As Boolean = False
    Public Property ExtendedGrass As Boolean = True
    Public Property VrPerformanceDisplay As Boolean = False
    Public Property VrMsaa As Integer = 2
    <Serialization.JsonIgnore>
    Public ReadOnly Property VrMsaaToken As String
        Get
            Return If(VrMsaa = 0, "off", $"{VrMsaa}xmsaa")
        End Get
    End Property
    Public Property FieldOfView As Integer = 100
    Public Property HudFollowView As Boolean = False
    ' The game's sounds turn against the head, so they stay where they are: right in headphones, wrong on loudspeakers.
    Public Property VrHeadSound As Boolean = True
    Public Property HudDistance As Decimal = 1D
    Public Property HudGauges As Boolean = False
    Public Property HudLapTime As Boolean = True
    Public Property HudPosition As Boolean = True
    Public Property HudMap As Boolean = True
    Public Property HudProgress As Boolean = True
    <Serialization.JsonIgnore>
    Public ReadOnly Property HiddenHudElements As Integer
        Get
            Return If(HudGauges, 0, 1) Or If(HudLapTime, 0, 2) Or If(HudPosition, 0, 4) Or If(HudMap, 0, 8) Or If(HudProgress, 0, 16)
        End Get
    End Property
    Public Property Mirrors As String = "game"
    ' Zero preserves the game's setting; 1..5 match its native quality presets.
    Public Property TreeDetail As Integer = 0
    Public Property ObjectDetail As Integer = 0
    Public Property LaunchMode As String = "menus"
    Public Property TrackId As String = "127"
    Public Property CarCode As String = "sti"
    Public Property CarGrade As String = "rookie"
    ' This launch's livery: the car's saved choice (custom-cars.json) or a saved replay's.
    <Serialization.JsonIgnore>
    Public Property CarLivery As String = ""
    ' This launch's AI livery order (CarLiveries.ConfigureOpponents): new for each live event, a saved replay's own;
    ' 0 keeps the game's livery on every AI car (replays recorded before AI liveries varied).
    <Serialization.JsonIgnore>
    Public Property AiLiverySeed As Integer
    Public Property Opponents As Integer = 7
    Public Property OpponentCars As String = "same"
    Public Property Laps As Integer = 1
    Public Property RaceDifficulty As Integer = -1
    Public Property RaceStart As String = "auto"
    Public Property DirectCarSetup As New CarSetup()
    <Serialization.JsonIgnore>
    Public ReadOnly Property DirectMode As Boolean
        Get
            Return LaunchMode = "practice" OrElse LaunchMode = "race"
        End Get
    End Property
    <Serialization.JsonIgnore>
    Public ReadOnly Property SessionLaps As Integer
        Get
            Return If(DirectMode AndAlso RaceCatalog.Current.Track(TrackId).Circuit, Laps, 1)
        End Get
    End Property
    <Serialization.JsonIgnore>
    Public ReadOnly Property GridOpponents As Integer
        Get
            Return If(LaunchMode = "race", Opponents, 0)
        End Get
    End Property
    <Serialization.JsonIgnore>
    Public ReadOnly Property RenderWidth As Integer
        Get
            Return VrResolution.Scene(HeadsetEye, VrRenderScale, FieldOfView).Width
        End Get
    End Property
    <Serialization.JsonIgnore>
    Public ReadOnly Property RenderHeight As Integer
        Get
            Return VrResolution.Scene(HeadsetEye, VrRenderScale, FieldOfView).Height
        End Get
    End Property
    Public Sub Validate()
        If Not VrRuntime.Modes.Contains(RuntimeMode) Then Throw New IOException("Invalid VR runtime setting. Choose Ask every time, OpenXR or SteamVR.")
        If Not {"left", "right", "always"}.Contains(ChaseMouseMode) Then Throw New IOException("Choose Hold left, Hold right or Always on for chase-camera mouse look.")
        If ChaseMouseSensitivity < 25 OrElse ChaseMouseSensitivity > 300 OrElse ChaseStickSensitivity < 25 OrElse ChaseStickSensitivity > 300 Then Throw New IOException("Choose chase-camera sensitivity between 25% and 300%.")
        If ChaseMaxZoomOut < 180 OrElse ChaseMaxZoomOut > 1000 OrElse ChaseMaxZoomOut Mod 10 <> 0 Then Throw New IOException("Choose maximum chase zoom out between 180% and 1000%, in 10% steps.")
        DesktopResolutions.Parse(DesktopResolution) ' Rejects anything but Game setting or a size.
        If Not {0, 2, 4, 8}.Contains(VrMsaa) Then Throw New IOException("Choose Off, 2×, 4× or 8× VR anti-aliasing.")
        If Not AnisotropicFiltering.Levels.Contains(DesktopAnisotropy) OrElse Not AnisotropicFiltering.Levels.Contains(VrAnisotropy) Then Throw New IOException("Choose Game, Off, 2×, 4×, 8× or 16× anisotropic filtering.")
        If Not DesktopShadows.Distances.Contains(DesktopShadowDistance) Then Throw New IOException("Choose Game or a listed shadow distance up to 640 m.")
        If DistanceBlur < 0 OrElse DistanceBlur > 3 Then Throw New IOException("Choose Off, Slight, Medium or Strong distance blur.")
        If DesktopCockpitFov < DesktopSeatTransaction.MinimumFov OrElse DesktopCockpitFov > DesktopSeatTransaction.MaximumFov Then Throw New IOException("Choose a desktop cockpit field of view between 40° and 90°.")
        If VrShadowDetailDistance < 14 OrElse VrShadowDetailDistance > 60 Then Throw New IOException("Choose a detailed shadow distance between 14 and 60 metres.")
        If DesktopRoadSheen < 0 OrElse DesktopRoadSheen > 100 OrElse VrRoadSheen < 0 OrElse VrRoadSheen > 100 Then Throw New IOException("Choose road sheen between 0 and 100 percent.")
        If VrShadowQuality < 0 OrElse VrShadowQuality > 3 Then Throw New IOException("Choose Game, Low, Medium or High shadow quality.")
        HudDistance = Math.Round(Math.Clamp(HudDistance, 1D, 20D) * 2D, MidpointRounding.AwayFromZero) / 2D
        RumbleLaunch.Normalize(Me)
        If Version <> 3 Then Throw New IOException("Unsupported settings version.")
        If Not {"menus", "practice", "race", "lan"}.Contains(LaunchMode) Then Throw New IOException("Unknown launch mode.")
        If Opponents < 1 OrElse Opponents > 7 Then Throw New IOException("Choose between one and seven race opponents.")
        If Not {"same", "mixed", "class"}.Contains(OpponentCars) Then Throw New IOException("Unknown opponent car selection.")
        CarGrades.Validate(CarGrade)
        DirectRaceDifficulty.Validate(RaceDifficulty)
        DirectRaceStart.Validate(RaceStart)
        If DirectCarSetup Is Nothing Then Throw New IOException("Vehicle setup is missing. Reset it before launching.")
        DirectCarSetup.Validate()
        If Laps < 1 OrElse Laps > 20 Then Throw New IOException("Choose between one and twenty laps.")
        RaceCatalog.Current.Track(TrackId) : RaceCatalog.Current.Car(CarCode)
        If VrRenderScale < VrResolution.MinimumScale OrElse VrRenderScale > VrResolution.MaximumScale OrElse FieldOfView < 70 OrElse FieldOfView > 100 OrElse Not {"game", "on", "off"}.Contains(Mirrors) Then Throw New IOException("Invalid VR graphics settings.")
        If TreeDetail < 0 OrElse TreeDetail > 5 OrElse ObjectDetail < 0 OrElse ObjectDetail > 5 Then Throw New IOException("Invalid scenery detail settings.")
        If Not ValidKey(ToggleKey) OrElse Not ValidKey(RecenterKey) OrElse ToggleModifiers < 0 OrElse ToggleModifiers > 7 OrElse RecenterModifiers < 0 OrElse RecenterModifiers > 7 Then Throw New IOException("Choose valid keyboard shortcuts.")
        If ToggleKey = RecenterKey AndAlso ToggleModifiers = RecenterModifiers Then Throw New IOException("Toggle VR and recenter must have different shortcuts.")
        SeatActions.Validate(Me)
        If Bindings Is Nothing OrElse Bindings.Count > 64 Then Throw New IOException("Invalid controller bindings.")
        For i = 0 To Bindings.Count - 1
            Dim a = Bindings(i)
            If a Is Nothing OrElse a.Action < 0 OrElse a.Action >= SeatActions.Names.Length OrElse Not {"xinput", "hid", "dinput"}.Contains(a.Source) OrElse String.IsNullOrEmpty(a.Device) OrElse a.Buttons Is Nothing OrElse a.Buttons.Count < 1 OrElse a.Buttons.Count > 2 OrElse a.Buttons.Distinct().Count() <> a.Buttons.Count Then Throw New IOException("Invalid controller binding.")
            If a.Source = "xinput" AndAlso (Not {"0", "1", "2", "3"}.Contains(a.Device) OrElse a.Buttons.Any(Function(b) Not ControllerNames.XButtons.Contains(b))) Then Throw New IOException("Invalid Xbox binding.")
            If a.Action >= 2 AndAlso a.Source = "hid" Then Throw New IOException("Seat controls need Xbox or DirectInput wheel input. Wait for the wheel to appear by name, then bind again.")
            If a.Source = "hid" AndAlso a.Buttons.Any(Function(b) b < 1 OrElse b > 65535) Then Throw New IOException("Invalid HID button.")
            Dim deviceGuid As Guid
            If a.Source = "dinput" AndAlso (Not Guid.TryParse(a.Device, deviceGuid) OrElse a.Buttons.Any(Function(b) (b < 1 OrElse b > 128) AndAlso Not {1001, 1002, 1003, 1004}.Contains(b))) Then Throw New IOException("Invalid wheel button binding.")
            For j = 0 To i - 1
                Dim b = Bindings(j)
                If a.Source = b.Source AndAlso a.Device = b.Device AndAlso (a.Buttons.All(Function(k) b.Buttons.Contains(k)) OrElse b.Buttons.All(Function(k) a.Buttons.Contains(k))) Then Throw New IOException("Controller assignments overlap. Choose distinct buttons or pairs.")
            Next
        Next
    End Sub
    Public Shared Function ValidKey(key As Integer) As Boolean
        Return (key >= 48 AndAlso key <= 90) OrElse (key >= 96 AndAlso key <= 135) OrElse {8, 9, 13, 19, 32, 33, 34, 35, 36, 37, 38, 39, 40, 45, 46}.Contains(key)
    End Function
    Public Shared Function Load(context As InstallContext) As VrSettings
        Dim settings = If(File.Exists(context.PreferencesPath), Files.ReadJson(Of VrSettings)(context.PreferencesPath), New VrSettings())
        If settings Is Nothing Then Throw New IOException("Settings are empty.")
        If File.Exists(context.PreferencesPath) Then
            Using old = JsonDocument.Parse(File.ReadAllText(context.PreferencesPath))
                If Not old.RootElement.EnumerateObject().Any(Function(p) p.Name.Equals("SeatKeys", StringComparison.OrdinalIgnoreCase)) AndAlso
                    ((settings.ToggleKey = 9 AndAlso settings.ToggleModifiers = 0) OrElse (settings.RecenterKey = 9 AndAlso settings.RecenterModifiers = 0)) Then settings.SeatKeys(0).Key = 0
            End Using
        End If
        If settings.Version = 1 OrElse settings.Version = 2 Then settings.Version = 3 ' New fields retain defaults; existing controls/graphics are preserved.
        settings.Validate()
        Return settings
    End Function
End Class

Public Module Discovery
    Public Function SteamLibraries() As List(Of String)
        Dim roots As New List(Of String)
        Using key = Registry.CurrentUser.OpenSubKey("Software\Valve\Steam")
            Dim steam = TryCast(key?.GetValue("SteamPath"), String)
            If Not String.IsNullOrEmpty(steam) Then roots.Add(steam.Replace("/", "\"))
        End Using
        roots.Add(IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"))
        For Each root In roots.ToArray()
            Dim vdf = IO.Path.Combine(root, "steamapps\libraryfolders.vdf")
            If File.Exists(vdf) Then
                For Each match As Match In Regex.Matches(File.ReadAllText(vdf), """path""\s+""([^""]+)""")
                    roots.Add(match.Groups(1).Value.Replace("\\", "\"))
                Next
            End If
        Next
        Return roots.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
    End Function
    Public Function RuntimePath() As String
        For Each root In SteamLibraries()
            Dim candidate = IO.Path.Combine(root, "steamapps\common\SteamVR\steamxr_win32.json")
            If File.Exists(candidate) Then Return candidate
        Next
        Return ""
    End Function
    Public Function GamePath() As String
        If File.Exists(IO.Path.Combine(AppContext.BaseDirectory, "dirt2_game.exe")) Then Return AppContext.BaseDirectory
        For Each root In SteamLibraries()
            Dim candidate = IO.Path.Combine(root, "steamapps\common\Dirt 2")
            If File.Exists(IO.Path.Combine(candidate, "dirt2_game.exe")) Then Return candidate
        Next
        Return AppContext.BaseDirectory
    End Function
End Module
