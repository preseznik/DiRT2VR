Imports DiRT2VR.CustomTracks

Public NotInheritable Class PackSounds
    ' A drop-in track pack's own sounds: the DLL plays them through the game's audio engine (src/pack_sounds.cpp).
    ' Without the variable it leaves the game's audio alone.
    Public Shared Sub Configure(start As ProcessStartInfo, settings As VrSettings)
        start.Environment.Remove("DIRT2VR_PACK_SOUNDS")
        If Not settings.DirectMode OrElse Not TrackPacks.IsLayout(settings.TrackId) Then Return
        Dim pack = TrackPacks.ForLayout(settings.TrackId).External
        Dim sounds = pack?.Layout(settings.TrackId).Sounds
        If sounds IsNot Nothing Then start.Environment("DIRT2VR_PACK_SOUNDS") = ExternalSounds.List(pack.Root, sounds)
    End Sub
End Class
