Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Threading
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice

Namespace Wpf
    ' Read-only, nonexclusive input. Stop polling while another input dialog owns capture.
    Public Class DrivingInputMonitor
        Inherits UserControl
        Private ReadOnly context As InstallContext
        Private ReadOnly devices As New ComboBox With {.Name = "LiveInputDevice", .MinWidth = 285, .MaxWidth = 500, .Margin = New Thickness(0, 3, 8, 3)}
        Private ReadOnly refreshButton As New Button With {.Text = "Refresh"}
        Private ReadOnly stateLabel As New Label
        Private ReadOnly meters As InputAxisMeter() = Enumerable.Range(0, 8).Select(Function(i) New InputAxisMeter()).ToArray()
        Private ReadOnly polling As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(50)}
        Private input As DrivingInput
        Private suspended As Boolean
        Private selectedId As String
        ' Each poll's device and sample, so the bindings list can highlight pressed inputs (ProJict b7bcb77b).
        Public Event SampleRead(device As DrivingInput.Device, sample As DrivingInput.Sample)
        Public Sub New(value As InstallContext)
            context = value
            Dim grid As New Primitives.UniformGrid With {.Columns = 2}
            grid.Children.AddRange(meters)
            Content = Stack(New Label With {.Text = "Live device input"}, Row(devices, refreshButton), grid, stateLabel)
            AddHandler Loaded, Sub() ResumeMonitoring()
            AddHandler Unloaded, Sub() SuspendMonitoring()
            AddHandler refreshButton.Click, Sub() RefreshDevices()
            AddHandler devices.SelectionChanged, Sub() Poll()
            AddHandler polling.Tick, Sub() Poll()
        End Sub
        Public Sub SuspendMonitoring()
            suspended = True : polling.Stop()
            selectedId = TryCast(devices.SelectedItem, DrivingInput.Device)?.Id
            input?.Dispose() : input = Nothing
            RaiseEvent SampleRead(Nothing, Nothing)
        End Sub
        Public Sub ResumeMonitoring()
            If Not IsLoaded Then Return
            suspended = False : RefreshDevices()
        End Sub
        Private Sub RefreshDevices()
            If suspended OrElse Not IsLoaded Then Return
            polling.Stop()
            selectedId = If(TryCast(devices.SelectedItem, DrivingInput.Device)?.Id, selectedId)
            input?.Dispose() : input = Nothing
            devices.Items.Clear()
            Try
                input = New DrivingInput(context, New Interop.WindowInteropHelper(OwnerOf(Me)).Handle)
                devices.Items.AddRange(input.Devices.Cast(Of Object).ToArray())
                Dim previous = input.Devices.FirstOrDefault(Function(d) d.Id = selectedId)
                ' Prefer actual connected hardware over an empty Xbox slot on first opening.
                devices.SelectedItem = If(previous, input.Devices.FirstOrDefault(Function(d) input.Read(d).Connected <> 0))
                If devices.SelectedIndex < 0 AndAlso devices.Items.Count > 0 Then devices.SelectedIndex = 0
                Poll() : polling.Start()
            Catch ex As Exception
                input?.Dispose() : input = Nothing
                ShowSample(Nothing, Nothing)
                stateLabel.Text = "Live input unavailable: " & ex.Message
            End Try
        End Sub
        Private Sub Poll()
            If suspended OrElse input Is Nothing OrElse Not IsVisible Then Return
            Dim device = TryCast(devices.SelectedItem, DrivingInput.Device)
            Try
                Dim sample = If(device Is Nothing, Nothing, input.Read(device))
                ShowSample(device, sample)
                RaiseEvent SampleRead(device, sample)
            Catch ex As Exception
                polling.Stop() : input?.Dispose() : input = Nothing
                ShowSample(device, Nothing)
                RaiseEvent SampleRead(Nothing, Nothing)
                stateLabel.Text = "Unable to read device. Reconnect it and choose Refresh."
            End Try
        End Sub
        Friend Sub ShowSample(device As DrivingInput.Device, sample As DrivingInput.Sample)
            Dim connected = device IsNot Nothing AndAlso sample.Connected <> 0
            Dim xbox = device?.Name = "win_xinput"
            Dim names = If(xbox, {"Left stick X", "Left stick Y", "Right stick X", "Right stick Y", "Left trigger", "Right trigger", "—", "—"},
                                {"X", "Y", "Z", "Rotation X", "Rotation Y", "Rotation Z", "Slider 1", "Slider 2"})
            For i = 0 To 7
                Dim available = connected AndAlso (sample.Axes And (1UI << i)) <> 0 AndAlso sample.Values IsNot Nothing AndAlso i < sample.Values.Length
                meters(i).SetReading(names(i), If(available, sample.Values(i), 0), available, xbox AndAlso i >= 4)
            Next
            Dim message = If(device Is Nothing, "Connect a controller, wheel or pedals, then choose Refresh.", "Disconnected — reconnect this device or choose Refresh.")
            If connected Then message = "Connected · Raw input, before calibration · " & PressedInputs(sample, xbox)
            If stateLabel.Text <> message Then stateLabel.Text = message
        End Sub
        Friend Shared Function PressedInputs(sample As DrivingInput.Sample, xbox As Boolean) As String
            Dim pressed As New List(Of String)
            Dim xboxNames = {"D-pad Up", "D-pad Down", "D-pad Left", "D-pad Right", "Start", "Back", "Left stick", "Right stick", "LB", "RB", "", "", "A", "B", "X", "Y"}
            If sample.Buttons IsNot Nothing Then
                For i = 0 To Math.Min(sample.Buttons.Length, 128) - 1
                    If sample.Buttons(i) = 0 Then Continue For
                    Dim name = If(xbox AndAlso i < xboxNames.Length, xboxNames(i), "Button " & (i + 1).ToString())
                    If name <> "" Then pressed.Add(name)
                Next
            End If
            If sample.Pov IsNot Nothing Then
                Dim directions = {"Up", "Up-right", "Right", "Down-right", "Down", "Down-left", "Left", "Up-left"}
                For i = 0 To Math.Min(sample.Pov.Length, 4) - 1
                    If sample.Pov(i) < 36000UI Then pressed.Add("POV " & (i + 1).ToString() & " " & directions(CInt(Math.Floor((sample.Pov(i) + 2250.0) / 4500)) Mod 8))
                Next
            End If
            Return If(pressed.Count = 0, "No buttons pressed", String.Join(" · ", pressed))
        End Function
    End Class

    Public Class InputAxisMeter
        Inherits StackPanel
        Private ReadOnly reading As New Label()
        Private ReadOnly bar As New ProgressBar With {.Height = 6, .Maximum = 100}
        Public Sub New()
            Margin = New Thickness(3)
            bar.SetResourceReference(ProgressBar.ForegroundProperty, "Accent")
            bar.SetResourceReference(ProgressBar.BackgroundProperty, "LineSoft")
            bar.BorderThickness = New Thickness(0)
            Children.AddRange({reading, bar})
        End Sub
        Public Sub SetReading(name As String, value As Single, present As Boolean, unipolar As Boolean)
            present = present AndAlso Single.IsFinite(value)
            Dim nextPercent = If(present, CInt(Math.Round(Math.Clamp(value, If(unipolar, 0.0F, -1.0F), 1.0F) * 100)), 0)
            If Not present Then nextPercent = 0
            bar.Minimum = If(unipolar, 0, -100)
            bar.Value = If(present, nextPercent, bar.Minimum)
            bar.IsEnabled = present
            reading.Text = name & If(present, "   " & nextPercent & "%", "   —")
        End Sub
    End Class
End Namespace
