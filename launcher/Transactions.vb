Imports System.Xml
Imports EgoEngineLibrary.Xml

Public Module XmlPatches
    Public Function Read(bytes As Byte()) As XmlDocument
        Dim document As New XmlDocument With {.PreserveWhitespace = True, .XmlResolver = Nothing}
        Using input As New MemoryStream(bytes), reader = XmlReader.Create(input, New XmlReaderSettings With {.DtdProcessing = DtdProcessing.Prohibit, .XmlResolver = Nothing})
            document.Load(reader)
        End Using
        Return document
    End Function
    Public Function Bytes(document As XmlDocument) As Byte()
        Using output As New MemoryStream()
            document.Save(output)
            Return output.ToArray()
        End Using
    End Function
    Public Function Asset(original As Byte(), camera As Boolean, Optional preserveChase As Boolean = False) As Byte()
        Using input As New MemoryStream(original)
            Dim binary As New XmlFile(input)
            Dim document = binary.Document
            If camera Then
                Dim head = document.SelectSingleNode("//View[@ident='head-cam']")
                Dim chase = document.SelectSingleNode("//View[@ident='chase_close']")
                If head Is Nothing OrElse chase Is Nothing Then Throw New IOException("This car has unsupported cockpit camera definitions.")
                Dim replacement = DirectCast(head.CloneNode(True), XmlElement)
                ' Retain the native FOV for exposure metering. The render hook
                ' supplies each headset eye's FOV and expands scenery visibility.
                For Each item As XmlElement In replacement.SelectNodes("AccelerationBasedShake/Parameter[@type='scalar']")
                    item.SetAttribute("value", "0.0")
                Next
                For Each name In {"maxBodyOffset", "maxHeadOffset", "maxHeadLook"}
                    Parameter(replacement, name, "0.0")
                Next
                Parameter(replacement, "headBuffeting", "false")
                head.ParentNode.ReplaceChild(replacement, head)
                If Not preserveChase Then
                    Dim chaseCopy = DirectCast(replacement.CloneNode(True), XmlElement)
                    chaseCopy.SetAttribute("ident", "chase_close")
                    chase.ParentNode.ReplaceChild(chaseCopy, chase)
                End If
            Else
                Dim parameters = document.SelectNodes("//ParameterGroup[@name='MotionBlur']/Param[@name='blurLength']")
                If parameters.Count = 0 Then Throw New IOException("Unsupported motion-blur definitions.")
                For Each item As XmlNode In parameters
                    item.InnerText = "0.0"
                Next
            End If
            Using output As New MemoryStream()
                binary.Write(output, XmlType.BinXml)
                Return output.ToArray()
            End Using
        End Using
    End Function
    Private Sub Parameter(element As XmlElement, name As String, value As String)
        Dim node = TryCast(element.SelectSingleNode("Parameter[@name='" & name & "']"), XmlElement)
        If node Is Nothing Then Throw New IOException("Missing camera parameter: " & name)
        node.SetAttribute("value", value)
    End Sub
End Module

Public Class AssetEntry
    Public Property Index As Integer
    Public Property OriginalHash As String = ""
    Public Property AppliedHash As String = ""
    Public Property Restored As Boolean
    Public Property ReadOnlyFile As Boolean?
End Class
Public Class AssetJournal
    Public Property Version As Integer = 1
    Public Property Id As String = Guid.NewGuid().ToString("N")
    Public Property SettingsJournal As String = ""
    Public Property Entries As New List(Of AssetEntry)
    Public Property CarCode As String = "sti"
    Public Property PracticeConfigHash As String = ""
    Public Property RecordingContent As ReplayContentRequirement
End Class
Public Class AssetTransaction
    Public Shared ReadOnly Names As String() = {"cars\sti\cameras.xml", "postprocess\effects.xml"}
    Private ReadOnly context As InstallContext
    Private ReadOnly folder As String
    Private ReadOnly journalPath As String
    Public Sub New(value As InstallContext)
        context = value
        folder = IO.Path.Combine(context.ModRoot, "backups")
        journalPath = IO.Path.Combine(folder, "pending.json")
    End Sub
    Public ReadOnly Property Pending As Boolean
        Get
            Return File.Exists(journalPath)
        End Get
    End Property
    Public Sub Prepare(Optional afterWrite As Action(Of Integer) = Nothing, Optional carCode As String = "sti", Optional trackId As String = Nothing, Optional configOnly As Boolean = False, Optional opponents As Integer = 0, Optional opponentCars As String = "same", Optional preserveChase As Boolean = False, Optional replay As ReplayManifest = Nothing, Optional captureReplay As Boolean = False, Optional recordReplay As Boolean = True, Optional carGrade As String = "rookie", Optional preparedConfig As Byte() = Nothing, Optional raceStart As String = "auto", Optional prepareContent As Action = Nothing)
        context.RequireClosed()
        If opponents < 0 OrElse opponents > 7 OrElse (opponents > 0 AndAlso trackId Is Nothing) Then Throw New IOException("Invalid race grid selection.")
        If Pending Then Throw New IOException("Asset recovery is pending.")
        Files.NoLinks(folder)
        RaceCatalog.Current.Car(carCode)
        If configOnly AndAlso trackId Is Nothing Then Throw New IOException("Desktop practice requires a track selection.")
        If trackId = PrototypeTrack.Id AndAlso Not configOnly Then Throw New IOException("The prototype track supports desktop preparation only.")
        If trackId IsNot Nothing Then RaceCatalog.Current.ValidateInstalled(context, trackId, carCode)
        CarGrades.Validate(carGrade)
        Dim configBytes = If(trackId Is Nothing OrElse replay IsNot Nothing, Nothing, If(preparedConfig, RaceCatalog.Current.Config(trackId, carCode, opponents, opponentCars, context, carGrade, raceStart)))
        If configBytes IsNot Nothing AndAlso replay Is Nothing AndAlso Not recordReplay Then
            Dim config = System.Xml.Linq.XDocument.Parse(Text.Encoding.UTF8.GetString(configBytes))
            config.Root.SetAttributeValue("skipreplays", "true")
            configBytes = Text.Encoding.UTF8.GetBytes(config.ToString())
        End If
        If replay IsNot Nothing Then
            replay.Validate() : ReplayContent.RequireAvailable(context, replay.Content)
            If replay.Content.TrackId <> trackId OrElse replay.Content.Cars(0) <> carCode Then Throw New IOException("Replay preparation does not match the recorded event.")
            CarGrades.ValidateGrid(context, replay.EventConfig(), carCode, replay.CarGrade)
            configBytes = Text.Encoding.UTF8.GetBytes(replay.EventConfig().ToString())
        End If
        ' Version 4 journals own only a desktop practice config, with no asset entries.
        ' Version 6 owns VR changes layered over a managed custom-content session.
        Dim journal As New AssetJournal With {.Version = If(configOnly, 4, If(prepareContent Is Nothing, 5, 6)), .CarCode = carCode, .SettingsJournal = If(configOnly, "", IO.Path.Combine(context.UserRoot, "graphics-pending.json"))}
        If captureReplay AndAlso recordReplay AndAlso trackId IsNot Nothing AndAlso replay Is Nothing Then
            ' Verify installed content before VR, custom-session, filter and Bloom
            ' layers deliberately change files. Keep the actual selected AI roster.
            journal.RecordingContent = ReplayContent.Capture(context, trackId, System.Xml.Linq.XDocument.Parse(Text.Encoding.UTF8.GetString(configBytes)))
        End If
        ' Content and replay validation above must see the untouched installation.
        ' Back up the track's effects below, then apply VR changes on top of them.
        prepareContent?.Invoke()
        Dim targets = AssetNames(journal)
        Dim replacements As New List(Of Byte())
        For i = 0 To If(configOnly, 0, Names.Length) - 1
            Dim target = IO.Path.Combine(context.GameRoot, targets(i))
            Files.NoLinks(target)
            Dim original = Files.ReadBytes(target)
            Dim replacement As Byte()
            Try
                replacement = XmlPatches.Asset(original, i = 0, preserveChase)
            Catch ex As Exception
                ex.Data("DiRT2VR.Target") = target : Throw
            End Try
            replacements.Add(replacement)
            Dim backup = BackupPath(journal, i)
            If File.Exists(backup) Then Throw New IOException("Backup already exists.")
            Files.AtomicWrite(backup, original)
            journal.Entries.Add(New AssetEntry With {.Index = i, .OriginalHash = Files.Hash(backup), .AppliedHash = Convert.ToHexString(Security.Cryptography.SHA256.HashData(replacement)), .ReadOnlyFile = (File.GetAttributes(target) And FileAttributes.ReadOnly) <> 0})
        Next
        If trackId IsNot Nothing Then
            Dim config = IO.Path.Combine(context.GameRoot, ConfigRelative(journal))
            Files.NoLinks(config)
            If File.Exists(config) Then Throw New IOException("Practice configuration already exists.")
            Dim bytes = configBytes
            journal.PracticeConfigHash = Convert.ToHexString(Security.Cryptography.SHA256.HashData(bytes))
            ' Record ownership before creating the disposable config or modifying any game asset.
            Files.SaveJson(journalPath, journal)
            Files.AtomicWrite(config, bytes)
        Else
            Files.SaveJson(journalPath, journal)
        End If
        For Each entry In journal.Entries
            Dim target = IO.Path.Combine(context.GameRoot, targets(entry.Index))
            If Files.Hash(target) <> entry.OriginalHash Then Throw New IOException("Game asset changed during preparation.")
            Files.AtomicWrite(target, replacements(entry.Index))
            afterWrite?.Invoke(entry.Index)
        Next
    End Sub
    Public Sub RecoverBeforeCustomContent()
        Files.NoLinks(folder)
        If Not Pending Then Return
        Dim journal = Files.ReadJson(Of AssetJournal)(journalPath)
        If journal Is Nothing Then Throw New IOException("Invalid asset recovery journal. Backups were preserved.")
        If journal.Version = 6 Then Recover()
    End Sub
    Public Sub Recover()
        context.RequireClosed()
        Files.NoLinks(folder)
        If Not Pending Then Return
        Dim journal = Files.ReadJson(Of AssetJournal)(journalPath)
        Dim parsed As Guid
        If journal Is Nothing OrElse Not {1, 2, 3, 4, 5, 6}.Contains(journal.Version) OrElse Not Guid.TryParseExact(journal.Id, "N", parsed) OrElse journal.Entries Is Nothing OrElse journal.Entries.Any(Function(e) e Is Nothing OrElse (journal.Version >= 5 AndAlso Not e.ReadOnlyFile.HasValue)) Then Throw New IOException("Invalid asset recovery journal. Backups were preserved.")
        Dim expectedEntries = If(journal.Version = 4, 0, Names.Length)
        If journal.Entries.Count <> expectedEntries OrElse journal.Entries.Select(Function(e) e.Index).Distinct().Count() <> expectedEntries OrElse (journal.Version = 4 AndAlso String.IsNullOrEmpty(journal.PracticeConfigHash)) Then Throw New IOException("Invalid asset recovery journal. Backups were preserved.")
        Dim targets = AssetNames(journal)
        If Not String.IsNullOrEmpty(journal.SettingsJournal) AndAlso File.Exists(journal.SettingsJournal) Then Throw New IOException("Graphics recovery must finish under the Windows account that started VR before restoring assets or uninstalling. Open DiRT2VR under that account and choose Restore original files.")
        For Each entry In journal.Entries
            If entry.Index < 0 OrElse entry.Index >= Names.Length Then Throw New IOException("Invalid asset index.")
            Dim target = IO.Path.Combine(context.GameRoot, targets(entry.Index))
            Dim backup = BackupPath(journal, entry.Index)
            Files.NoLinks(target) : Files.NoLinks(backup)
            If Not File.Exists(backup) OrElse Files.Hash(backup) <> entry.OriginalHash Then Throw New IOException("Original backup is missing or changed: " & backup)
            Dim current = If(File.Exists(target), Files.Hash(target), "")
            If current = entry.OriginalHash Then
                entry.Restored = True
            ElseIf current = entry.AppliedHash Then
                Files.AtomicWrite(target, Files.ReadBytes(backup))
                entry.Restored = True
            Else
                Throw New IOException("Recovery conflict: " & target & Environment.NewLine & "Its contents changed outside DiRT2VR. The current file and original backup were preserved.")
            End If
            If journal.Version >= 5 Then CustomTracks.SafeFiles.SetReadOnly(target, entry.ReadOnlyFile.Value)
            Files.SaveJson(journalPath, journal)
        Next
        If journal.Version >= 2 AndAlso journal.PracticeConfigHash <> "" Then
            Dim config = IO.Path.Combine(context.GameRoot, ConfigRelative(journal))
            Files.NoLinks(config)
            If File.Exists(config) Then
                If Files.Hash(config) <> journal.PracticeConfigHash Then Throw New IOException("Practice configuration changed outside DiRT2VR. It and the recovery journal were preserved.")
                CustomTracks.SafeFiles.DeleteOwned(config)
            End If
        End If
        File.Move(journalPath, IO.Path.Combine(folder, journal.Id & "-restored.json"))
    End Sub
    Private Shared Function AssetNames(journal As AssetJournal) As String()
        ' Legacy journals always refer to STI, regardless of current preferences.
        Dim code = If(journal.Version = 1, "sti", journal.CarCode)
        ' Recovery cannot depend on a portable pack still being installed.
        If Not CustomTracks.ExternalPacks.AvailableCarCode(code) Then RaceCatalog.Current.Car(code)
        Return {"cars\" & code & "\cameras.xml", Names(1)}
    End Function
    Private Shared Function ConfigRelative(journal As AssetJournal) As String
        Dim id As Guid
        If Not Guid.TryParseExact(journal.Id, "N", id) Then Throw New IOException("Invalid practice journal ID.")
        ' The installed game wrapper truncates the longer journal-derived argument.
        ' One session owns this fixed short path; preparation refuses any existing file.
        ' Preserve the old location solely for recovery of version 2 journals.
        Return If(journal.Version >= 3, "DiRT2VR/p.xml", "DiRT2VR/backups/" & journal.Id & ".xml")
    End Function
    Public Function PracticeConfig() As String
        Dim journal = Files.ReadJson(Of AssetJournal)(journalPath)
        If Not {2, 3, 4, 5, 6}.Contains(journal.Version) OrElse String.IsNullOrEmpty(journal.PracticeConfigHash) Then Throw New IOException("Practice preparation is incomplete.")
        Dim relative = ConfigRelative(journal)
        Dim filename = IO.Path.Combine(context.GameRoot, relative)
        Files.NoLinks(filename)
        If Files.Hash(filename) <> journal.PracticeConfigHash Then Throw New IOException("Practice configuration is damaged.")
        Return relative
    End Function
    Public Function RecordingContent() As ReplayContentRequirement
        PracticeConfig() ' Includes the prepared configuration's ownership/hash check.
        Dim journal = Files.ReadJson(Of AssetJournal)(journalPath)
        If journal.RecordingContent Is Nothing Then Throw New IOException("Replay recording details are missing. Restore original files, then launch again.")
        Return journal.RecordingContent
    End Function
    Private Function BackupPath(journal As AssetJournal, index As Integer) As String
        Return IO.Path.Combine(folder, journal.Id & "-" & index.ToString() & ".bin")
    End Function
End Class

Public Class GraphicsChange
    Public Property Element As String = ""
    Public Property Attribute As String = ""
    Public Property Original As String
    Public Property Applied As String = ""
End Class
Public Class GraphicsJournal
    Public Property Version As Integer = 1
    Public Property ReadOnlyFile As Boolean?
    Public Property OriginalHash As String = ""
    Public Property AppliedHash As String = ""
    Public Property Changes As New List(Of GraphicsChange)
End Class
Public Class GraphicsTransaction
    Private ReadOnly context As InstallContext
    Private ReadOnly journalPath As String
    Private ReadOnly backup As String
    Public Sub New(value As InstallContext)
        context = value
        journalPath = IO.Path.Combine(context.UserRoot, "graphics-pending.json")
        backup = IO.Path.Combine(context.UserRoot, "graphics-original.bin")
    End Sub
    Public ReadOnly Property Pending As Boolean
        Get
            Return File.Exists(journalPath)
        End Get
    End Property
    ' This session's controller rumble telemetry (RumbleLaunch.Plan), from the last Prepare given
    ' rumble settings; its <motion> changes are staged and restored with the others.
    Public ReadOnly Property Telemetry As RumbleTelemetry
    Public Sub Prepare(Optional settings As VrSettings = Nothing, Optional forceDx11 As Boolean = False, Optional rumble As Boolean = False)
        settings = If(settings, New VrSettings())
        settings.Validate()
        Dim specs As New List(Of String) From {$"crowd|enabled|{If(settings.VrCrowds, "true", "false")}", $"particles|enabled|{If(settings.VrParticles, "true", "false")}", $"shadows|enabled|{If(settings.VrShadows, "true", "false")}", "postprocess|quality|0", "cpu/threadStrategy|parallelUpdateRender|false", "dynamic_ambient_occ|enabled|false", $"graphics_card/resolution|width|{settings.RenderWidth}", $"graphics_card/resolution|height|{settings.RenderHeight}", "graphics_card/resolution|fullscreen|false", "graphics_card/resolution|vsync|0"}
        specs.Add("graphics_card/resolution|multisampling|" & settings.VrMsaaToken)
        If forceDx11 Then specs.Add("graphics_card/directx|forcedx9|false")
        If settings.VrShadows AndAlso settings.VrShadowQuality > 0 Then
            ' Native Low / Medium / High presets. Off already supplies Ultra low's disabled shadows.
            specs.Add("shadows|size|" & {"768", "1024", "2048"}(settings.VrShadowQuality - 1))
            specs.Add("shadows|maskQuality|1")
        End If
        ' The game's High particles draw at full resolution in the scene; Low's reduced-resolution
        ' particle pass (dynamicRes) is not used in VR.
        If settings.VrParticles Then specs.Add("particles|dynamicRes|false")
        If settings.Mirrors <> "game" Then specs.Add("mirrors|enabled|" & If(settings.Mirrors = "on", "true", "false"))
        ' Values from the supported game's hardware_settings_options.xml.
        For Each detail In {("trees", settings.TreeDetail), ("objects", settings.ObjectDetail)}
            If detail.Item2 = 0 Then Continue For
            specs.Add(detail.Item1 & "|lod|" & {"0.5", "0.75", "1.0", "1.25", "1.5"}(detail.Item2 - 1))
            specs.Add(detail.Item1 & "|maxlod|" & If(detail.Item2 <= 2, "1", "0"))
        Next
        PrepareChanges(specs, If(rumble, settings, Nothing))
    End Sub
    ' A size without display modes is borderless: the game runs windowed. With them, the player's own
    ' windowed or fullscreen choice stays, and fullscreen gets a refresh rate the size supports.
    Public Sub PrepareDesktop(Optional width As Integer = 0, Optional height As Integer = 0, Optional vsync As Boolean = True, Optional rumble As VrSettings = Nothing, Optional modes As IReadOnlyList(Of DisplayMode) = Nothing)
        If width < 0 OrElse height < 0 OrElse (width = 0) <> (height = 0) Then Throw New IOException("The primary display has no usable resolution.")
        Dim changes As New List(Of String) From {"graphics_card/resolution|vsync|" & If(vsync, "1", "0")}
        If width > 0 Then changes.AddRange({$"graphics_card/resolution|width|{width}", $"graphics_card/resolution|height|{height}"})
        If width > 0 AndAlso modes Is Nothing Then changes.Add("graphics_card/resolution|fullscreen|false")
        If width > 0 AndAlso modes IsNot Nothing AndAlso File.Exists(context.GraphicsPath) Then
            Dim resolution = XmlPatches.Read(File.ReadAllBytes(context.GraphicsPath)).SelectSingleNode("/hardware_settings_config/graphics_card/resolution")
            Dim saved As Integer
            If resolution?.SelectSingleNode("@fullscreen")?.Value = "true" AndAlso Integer.TryParse(resolution.SelectSingleNode("refreshRate/@rate")?.Value, saved) Then
                Dim rate = DesktopResolutions.RefreshRate(modes, New Drawing.Size(width, height), saved)
                If rate > 0 AndAlso rate <> saved Then changes.Add("graphics_card/resolution/refreshRate|rate|" & rate.ToString(Globalization.CultureInfo.InvariantCulture))
            End If
        End If
        PrepareChanges(changes, rumble)
    End Sub
    Private Sub PrepareChanges(specs As IEnumerable(Of String), rumble As VrSettings)
        _Telemetry = Nothing
        context.RequireClosed()
        If Pending Then Throw New IOException("Graphics settings recovery is pending.")
        If Not File.Exists(context.GraphicsPath) Then Throw New IOException("Run DiRT 2 normally once to create graphics settings.")
        Dim original = File.ReadAllBytes(context.GraphicsPath)
        Dim document = XmlPatches.Read(original)
        Dim journal As New GraphicsJournal With {.Version = 2, .ReadOnlyFile = (File.GetAttributes(context.GraphicsPath) And FileAttributes.ReadOnly) <> 0}
        ' Decided from the player's own <motion> before any change.
        Dim telemetry = If(rumble Is Nothing, Nothing, RumbleLaunch.Plan(document, rumble))
        If telemetry IsNot Nothing Then specs = specs.Concat(telemetry.Specs).ToList()
        For Each spec In specs
            Dim parts = spec.Split("|"c)
            Dim node = TryCast(document.SelectSingleNode("/hardware_settings_config/" & parts(0)), XmlElement)
            If node Is Nothing Then Throw New IOException("Run DiRT 2 normally once to create compatible graphics settings. Missing: " & parts(0))
            journal.Changes.Add(New GraphicsChange With {.Element = parts(0), .Attribute = parts(1), .Original = If(node.HasAttribute(parts(1)), node.GetAttribute(parts(1)), Nothing), .Applied = parts(2)})
            node.SetAttribute(parts(1), parts(2))
        Next
        Dim modified = XmlPatches.Bytes(document)
        journal.OriginalHash = Convert.ToHexString(Security.Cryptography.SHA256.HashData(original))
        journal.AppliedHash = Convert.ToHexString(Security.Cryptography.SHA256.HashData(modified))
        Files.AtomicWrite(backup, original)
        Files.SaveJson(journalPath, journal)
        If Files.Hash(context.GraphicsPath) <> journal.OriginalHash Then Throw New IOException("Graphics settings changed during preparation.")
        Files.AtomicWrite(context.GraphicsPath, modified)
        _Telemetry = telemetry
    End Sub
    Public Sub Recover()
        context.RequireClosed()
        If Not Pending Then Return
        Dim journal = Files.ReadJson(Of GraphicsJournal)(journalPath)
        If journal Is Nothing OrElse Not {1, 2}.Contains(journal.Version) OrElse (journal.Version = 2 AndAlso Not journal.ReadOnlyFile.HasValue) OrElse Not File.Exists(backup) OrElse Files.Hash(backup) <> journal.OriginalHash Then Throw New IOException("Graphics recovery backup is missing or changed.")
        Dim current = Files.Hash(context.GraphicsPath)
        If current = journal.AppliedHash Then
            Files.AtomicWrite(context.GraphicsPath, File.ReadAllBytes(backup))
        ElseIf current <> journal.OriginalHash Then
            Dim document = XmlPatches.Read(File.ReadAllBytes(context.GraphicsPath))
            For Each change In journal.Changes
                Dim node = TryCast(document.SelectSingleNode("/hardware_settings_config/" & change.Element), XmlElement)
                If node IsNot Nothing AndAlso node.HasAttribute(change.Attribute) AndAlso node.GetAttribute(change.Attribute) = change.Applied Then
                    If change.Original Is Nothing Then node.RemoveAttribute(change.Attribute) Else node.SetAttribute(change.Attribute, change.Original)
                End If
            Next
            Files.AtomicWrite(context.GraphicsPath, XmlPatches.Bytes(document))
        End If
        If journal.Version = 2 Then CustomTracks.SafeFiles.SetReadOnly(context.GraphicsPath, journal.ReadOnlyFile.Value)
        CustomTracks.SafeFiles.DeleteOwned(journalPath)
    End Sub
End Class
