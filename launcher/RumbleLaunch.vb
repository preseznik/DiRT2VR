Imports System.Globalization
Imports System.Xml

' Controller rumble (src/rumble.cpp). DiRT 2's own Xbox controller rumble is weak (its
' forcefeedback/effectsetup.xml scales most effects far down for a controller), and it has none
' for the engine while driving or for braking. The game DLL makes the game's rumble stronger
' (DIRT2VR_RUMBLE) and adds engine and braking rumble from the game's motion telemetry
' (DIRT2VR_RUMBLE_FX). Only a controller the player drives with rumbles at all.
'
' The telemetry comes from <motion> in hardware_settings_config.xml, as the player has it:
' - off, or the game's default ip="dbox" without D-BOX's software on this PC: the session copy
'   sends extradata 3 to this PC's SessionPort, and the game DLL keeps those packets (session);
' - ip="dbox" with D-BOX's software on this PC: left as it is, and no engine or braking rumble.
'   ip="dbox" is not an address: dirt2_game.exe then loads D-BOX's LiveMotion plug-in
'   (Program Files\D-BOX\Gaming\LiveMotion\dbox_grid) and drives a D-BOX motion rig through it,
'   without UDP. Replacing it stopped a player's rig in GRID Autosport VR and DIRT3VR (4 Dec 2026);
' - the player's own telemetry with extradata 3 (SimHub and the like): read and still sent (own);
' - the player's own telemetry with less: no engine or braking rumble, and the session log says why.
' GraphicsTransaction stages and restores the <motion> attributes with the other graphics settings.
Public NotInheritable Class RumbleLaunch
    Public Const DefaultStrength As Integer = 300
    Public Const DefaultEngine As Integer = 40
    Public Const DefaultBraking As Integer = 60
    ' Not 20777, the usual SimHub and D-BOX port.
    Public Const SessionPort As Integer = 20799

    Public Const StrengthHelp As String = "DiRT 2's own controller rumble is weak: it scales most effects far down for an Xbox controller, so you mostly feel hard hits. This makes it stronger. 100% is the game's own; 300% makes weak rumble about three times stronger while hits still stand out. The game's own Vibration setting still applies, and gravel, sand and cobblestones stay without rumble because the game sets them to zero for a controller. Only a controller you drive with rumbles: one you haven't touched for 20 seconds stays quiet, even though the game keeps rumbling it while you drive with a keyboard or wheel. Desktop requires DX11. Save and relaunch."
    Public Const EffectsHelp As String = "Rumble DiRT 2 doesn't have: the engine on the light motor, rising with the revs and pulsing at the limiter, and braking on the heavy motor, pulsing when a wheel locks. Built from the game's motion telemetry, kept on this PC. If you already send telemetry with extradata=""3"" (SimHub and the like), it is read and still sent. Only a controller you drive with gets them, not one lying idle beside a wheel or keyboard. 0% turns each off. Desktop requires DX11. Save and relaunch."

    ' Invalid saved values fall back to the defaults.
    Public Shared Sub Normalize(settings As VrSettings)
        If settings.ControllerRumble < 100 OrElse settings.ControllerRumble > 400 OrElse settings.ControllerRumble Mod 10 <> 0 Then settings.ControllerRumble = DefaultStrength
        If settings.RumbleEngine < 0 OrElse settings.RumbleEngine > 100 OrElse settings.RumbleEngine Mod 5 <> 0 Then settings.RumbleEngine = DefaultEngine
        If settings.RumbleBraking < 0 OrElse settings.RumbleBraking > 100 OrElse settings.RumbleBraking Mod 5 <> 0 Then settings.RumbleBraking = DefaultBraking
    End Sub

    Public Shared Function EffectsOn(settings As VrSettings) As Boolean
        Return settings.RumbleEngine > 0 OrElse settings.RumbleBraking > 0
    End Function

    ' Whether D-BOX's software is on this PC (DboxInstalled); tests replace it.
    Public Shared Property DboxCheck As Func(Of Boolean) = AddressOf DboxInstalled

    ' Where this session's telemetry comes from, decided from the player's own file before it is
    ' changed; Nothing when engine and braking rumble are off.
    Public Shared Function Plan(document As XmlDocument, settings As VrSettings) As RumbleTelemetry
        If Not EffectsOn(settings) Then Return Nothing
        Dim motion = TryCast(document.SelectSingleNode("/hardware_settings_config/motion"), XmlElement)
        If motion Is Nothing Then Return New RumbleTelemetry With {.Note = "motion"}
        Dim ip = motion.GetAttribute("ip").Trim()
        Dim enabled = String.Equals(motion.GetAttribute("enabled"), "true", StringComparison.OrdinalIgnoreCase)
        Dim dbox = String.Equals(ip, "dbox", StringComparison.OrdinalIgnoreCase)
        If enabled AndAlso dbox AndAlso DboxCheck.Invoke() Then Return New RumbleTelemetry With {.Note = "dbox"}
        If Not enabled OrElse ip = "" OrElse dbox Then
            Return New RumbleTelemetry With {.Mode = "session", .Port = SessionPort,
                .Specs = {"motion|enabled|true", "motion|ip|127.0.0.1", $"motion|port|{SessionPort}", "motion|delay|1", "motion|extradata|3"}}
        End If
        If motion.GetAttribute("extradata").Trim() <> "3" Then Return New RumbleTelemetry With {.Note = "extradata"}
        Dim port As Integer
        If Not Integer.TryParse(motion.GetAttribute("port").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, port) OrElse port < 1 OrElse port > 65535 Then Return New RumbleTelemetry With {.Note = "port"}
        Return New RumbleTelemetry With {.Mode = "own", .Port = port}
    End Function

    ' D-BOX's software on this PC: its folder under either Program Files (the game looks for
    ' D-BOX\Gaming\LiveMotion there) or its registry key in either registry view.
    Public Shared Function DboxInstalled() As Boolean
        For Each folder In {Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles}
            Dim root = Environment.GetFolderPath(folder)
            If root <> "" AndAlso IO.Directory.Exists(IO.Path.Combine(root, "D-BOX")) Then Return True
        Next
        Try
            For Each view In {Microsoft.Win32.RegistryView.Registry32, Microsoft.Win32.RegistryView.Registry64}
                Using machine = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, view)
                    Using key = machine.OpenSubKey("SOFTWARE\D-BOX")
                        If key IsNot Nothing Then Return True
                    End Using
                End Using
            Next
        Catch ex As Exception When TypeOf ex Is Security.SecurityException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is IO.IOException
        End Try
        Return False
    End Function

    ' telemetry: GraphicsTransaction.Telemetry for this session; Nothing without a graphics file.
    Public Shared Sub Configure(start As ProcessStartInfo, settings As VrSettings, telemetry As RumbleTelemetry)
        For Each name In {"DIRT2VR_RUMBLE", "DIRT2VR_RUMBLE_FX", "DIRT2VR_RUMBLE_NOTE"}
            start.Environment.Remove(name)
        Next
        Dim strength = settings.ControllerRumble <> 100
        If Not strength AndAlso Not EffectsOn(settings) Then Return
        Dim invariant = CultureInfo.InvariantCulture
        If strength Then start.Environment("DIRT2VR_RUMBLE") = settings.ControllerRumble.ToString(invariant)
        If EffectsOn(settings) Then
            If telemetry IsNot Nothing AndAlso telemetry.Mode <> "" Then
                start.Environment("DIRT2VR_RUMBLE_FX") = String.Join(",", settings.RumbleEngine.ToString(invariant), settings.RumbleBraking.ToString(invariant), telemetry.Port.ToString(invariant), telemetry.Mode)
            Else
                start.Environment("DIRT2VR_RUMBLE_NOTE") = If(telemetry?.Note, "file")
            End If
        End If
        start.Environment("DIRT2VR_ACTIVE") = "1"
        If Not start.Environment.ContainsKey("DIRT2VR_HEADSET") OrElse start.Environment("DIRT2VR_HEADSET") <> "1" Then
            start.Environment("DIRT2VR_DESKTOP_CONTROLS") = "1"
        End If
    End Sub
End Class

Public Class RumbleTelemetry
    ' "session", "own", or empty when there is no telemetry for this session.
    Public Property Mode As String = ""
    Public Property Port As Integer
    ' Why there is none: "motion" (no <motion> element), "extradata" or "port" (the player's own),
    ' "dbox" (the game's output goes to D-BOX's software on this PC).
    Public Property Note As String = ""
    ' GraphicsTransaction element|attribute|value changes for the session.
    Public Property Specs As String() = Array.Empty(Of String)()
End Class
