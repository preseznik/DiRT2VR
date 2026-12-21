Imports System.Threading.Tasks
Imports System.Windows.Forms

Friend Module DirectVrLaunch
    Public Async Function ChooseAsync(owner As Form, context As InstallContext, packageRoot As String) As Task(Of Action(Of ProcessStartInfo, String))
        Return Await ChooseAsync(context, packageRoot, False, Function() owner.IsDisposed,
            Function(request)
                If owner.IsDisposed OrElse Not owner.IsHandleCreated Then Return Nothing
                Return DirectCast(owner.Invoke(New Func(Of VrLayerRecoveryChoice)(Function() VrLayerRecoveryForm.Confirm(request))), VrLayerRecoveryChoice)
            End Function)
    End Function
    Public Async Function ChooseAsync(context As InstallContext, packageRoot As String, modern As Boolean, closed As Func(Of Boolean),
                                      review As Func(Of VrLayerRecoveryRequest, VrLayerRecoveryChoice)) As Task(Of Action(Of ProcessStartInfo, String))
        Dim settings = VrSettings.Load(context)
        ' Stay with the active interface even after a user saves a switch for the next launch.
        Dim runtime = VrRuntime.Choose(context, settings, modern)
        If runtime Is Nothing Then Return Nothing
        settings.Runtime = runtime.ManifestPath : settings.RuntimeMode = runtime.Mode
        Dim executable = VrPreflight.VerifiedProbe(packageRoot)
        Dim preflight As New VrPreflight(context, runtime, Nothing)
        Dim passed = Await Task.Run(Function() preflight.Check(Function(layers) VrPreflight.RunProbe(executable, runtime, layers), review))
        If Not passed OrElse closed() Then Return Nothing
        settings.HeadsetEye = VrResolution.EyeFromReport(preflight.Report)
        Return Sub(start, run) ConfigurePrivateGame(start, run, settings, preflight.Bypasses)
    End Function

    Friend Sub ConfigurePrivateGame(start As ProcessStartInfo, run As String, settings As VrSettings, layers As IReadOnlyList(Of VrLayerBypass))
        Dim hardware = IO.Path.Combine(run, "Documents", "My Games", "DiRT2", "hardwaresettings", "hardware_settings_config.xml")
        Dim privateContext As New InstallContext(start.WorkingDirectory, run, hardware)
        Dim graphics As New GraphicsTransaction(privateContext)
        graphics.Prepare(settings, forceDx11:=True, rumble:=True)
        Session.ConfigureVrRenderer(start, settings, Nothing, run, layers)
        RumbleLaunch.Configure(start, settings, graphics.Telemetry)
    End Sub
End Module
