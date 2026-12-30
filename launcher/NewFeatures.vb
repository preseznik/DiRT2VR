Imports System.Drawing
Imports System.Windows.Forms

' Launcher settings show a green "new" beside them when they were added since the most
' recent Stable release before this build (ProJict 74f88c09): a Stable release shows
' everything new since the previous Stable, and each Experimental after it shows what's
' new since that Stable, so a mark stays until the first Experimental after the next
' Stable. Register a new setting with the last published release, and after publishing
' a Stable release set LastStable to it.
Public Module NewFeatures
    ' The most recent published Stable release; tests may set it.
    Public Property LastStable As String = "0.19.0"
    ' Control name -> the published release it was added after.
    Private ReadOnly addedAfter As New Dictionary(Of String, String) From {
        {"VrPhotoJpeg", "0.18.43"}, {"VrPhotoCrossEyed", "0.18.43"}, {"VrReplayTrackside", "0.18.43"},
        {"ControllerRumble", "0.18.40"}, {"RumbleEngine", "0.18.40"}, {"RumbleBraking", "0.18.40"},
        {"VrParticles", "0.18.36"},
        {"DistanceBlur", "0.18.20"}, {"CustomCarSelectionStockLivery", "0.18.20"}, {"CustomCarSelectionTrackLivery", "0.18.20"},
        {"NeuralRuntimeFolder", "0.18.11"}, {"NeuralWhileDriving", "0.18.11"}, {"NeuralStyle", "0.18.11"}, {"NeuralStrength", "0.18.11"},
        {"NeuralTone", "0.18.11"}, {"NeuralDetail", "0.18.11"}, {"NeuralPasses", "0.18.11"}, {"NeuralMix", "0.18.11"},
        {"NeuralResolution", "0.18.11"}, {"NeuralFoveation", "0.18.11"},
        {"BestTimes", "0.18.10"}, {"CustomBestTimes", "0.18.10"}, {"Leaderboards", "0.18.10"},
        {"MultiplayerMode", "0.18.10"}, {"DirectRecordLaps", "0.18.10"}, {"DirectVr", "0.18.10"}, {"DirectLaps", "0.18.10"},
        {"MatchCockpitWheel", "0.19.0"}, {"DirectChatOverlay", "0.19.0"}, {"DirectLiveEntry", "0.19.0"},
        {"ModernInterface", "0.19.4"}, {"DirectInternet", "0.19.4"}, {"DirectJoinCode", "0.19.4"}, {"DirectHostPassword", "0.19.4"},
        {"DirectPlayerCollisions", "0.19.11"}, {"DirectWarmUp", "0.19.17"}, {"InstallPackZip", "0.19.17"},
        {"DirectStationaryDq", "0.19.8"},
        {"OnlineLeaderboards", "0.19.21"}, {"ShareNewTimes", "0.19.21"}, {"ShareExternalTimes", "0.19.21"},
        {"VrHeadSound", "0.19.13"}, {"DesktopResolution", "0.19.13"},
        {"VrRenderScale", "0.18.8"}, {"ForceFeedbackOn", "0.18.6"}, {"SeatMode", "0.18.4"}, {"ExtendedGrass", "0.18.0"}, {"DesktopCockpitFov", "0.18.0"}, {"VrPerformanceDisplay", "0.18.0"}, {"VrPaddockZoom", "0.18.0"}, {"DrivingTransmission", "0.18.0"},
        {"DrivingSavePreset", "0.18.0"}, {"DrivingLoadPreset", "0.18.0"}, {"DrivingWheelRotation", "0.18.0"}}
    ' Added after LastStable or a later release, so first shipped after LastStable.
    Public Function IsNew(name As String) As Boolean
        Dim after As String = Nothing, added As System.Version = Nothing, stable As System.Version = Nothing
        Return name IsNot Nothing AndAlso addedAfter.TryGetValue(name, after) AndAlso System.Version.TryParse(after, added) AndAlso
            System.Version.TryParse(LastStable, stable) AndAlso added >= stable
    End Function
    ' Adds a mark after a control in a flowing row when that control is new.
    Public Sub MarkIfNew(panel As FlowLayoutPanel, control As Control)
        If IsNew(control.Name) Then panel.Controls.Add(New NewMark With {.Margin = New Padding(2, control.Margin.Top + 8, 6, 0)})
    End Sub
End Module

Public Class NewMark
    Inherits Label
    Public Sub New()
        Name = "NewMark" : Text = "new" : AutoSize = True : UseMnemonic = False : Margin = New Padding(0)
        Font = New Font("Segoe UI", 8.25F, FontStyle.Bold)
        AccessibleName = "New since the last Stable release"
    End Sub
    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        ' Theme changes reset ForeColor on every label; always draw in the accent.
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, If(SystemInformation.HighContrast, SystemColors.Highlight, LauncherAppearance.Accent),
                              TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
    End Sub
End Class
