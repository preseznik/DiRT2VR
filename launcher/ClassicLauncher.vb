Imports System.Windows.Forms

Friend Module ClassicLauncher
    Private wheelGuard As SettingsWheelGuard
    Public Sub Run(context As InstallContext)
        ' Theme initialization can create a hidden HWND; set text rendering first.
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)
        Application.SetColorMode(SystemColorMode.System)
        Application.EnableVisualStyles()
        ' The mouse wheel scrolls settings pages instead of changing sliders and lists under the pointer.
        wheelGuard = New SettingsWheelGuard()
        Application.Run(New MainForm(context))
    End Sub
End Module
