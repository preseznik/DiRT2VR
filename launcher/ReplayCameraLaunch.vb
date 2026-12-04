Public NotInheritable Class ReplayCameraLaunch
    ' The cinematic angles as places to stand: only with 3D chase replays in the headset, outside LAN.
    Public Shared Function Trackside(settings As VrSettings, headset As Boolean) As Boolean
        Return headset AndAlso settings.LaunchMode <> "lan" AndAlso settings.VrReplayCameras AndAlso settings.VrReplayTrackside
    End Function
    Public Shared Sub Configure(start As ProcessStartInfo, settings As VrSettings)
        start.Environment.Remove("DIRT2VR_REPLAY_CAMERAS")
        start.Environment.Remove("DIRT2VR_REPLAY_STEREO")
        start.Environment.Remove("DIRT2VR_REPLAY_TRACKSIDE")
        If settings.LaunchMode = "lan" Then Return
        Dim headset = start.Environment.ContainsKey("DIRT2VR_HEADSET") AndAlso start.Environment("DIRT2VR_HEADSET") = "1"
        Dim stereo = headset AndAlso settings.VrReplayCameras
        Dim orbit = settings.ChaseFreeLook AndAlso (Not headset OrElse settings.VrExtendedViews OrElse stereo)
        If Not stereo AndAlso Not orbit Then Return
        start.Environment("DIRT2VR_REPLAY_CAMERAS") = "1"
        If stereo Then start.Environment("DIRT2VR_REPLAY_STEREO") = "1"
        If Trackside(settings, headset) Then start.Environment("DIRT2VR_REPLAY_TRACKSIDE") = "1"
        start.Environment("DIRT2VR_ACTIVE") = "1"
        If Not headset Then start.Environment("DIRT2VR_DESKTOP_CONTROLS") = "1"
    End Sub
End Class
