Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Threading
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice

Namespace Wpf
    Public Class DrivingBindingWizard
        Inherits EditorWindow
        Private ReadOnly context As InstallContext
        Private ReadOnly actions As String()
        Private ReadOnly answers As DrivingBinding()
        Private ReadOnly stepLabel As New Label
        Private ReadOnly heading As New Label With {.FontSize = 23, .FontWeight = FontWeights.Bold}
        Private ReadOnly instruction As New Label
        Private ReadOnly status As New Label
        Private ReadOnly source As New ComboBox
        Private ReadOnly devices As New ComboBox
        Private ReadOnly filter As New ComboBox
        Private ReadOnly travel As New ProgressBar With {.Height = 22, .Maximum = 100}
        Private ReadOnly review As New TableList With {.Name = "Review"}
        Private ReadOnly back As New Button With {.Text = "Back"}
        Private ReadOnly skip As New Button With {.Text = "Skip / keep current"}
        Private ReadOnly retry As New Button With {.Text = "Try again"}
        Private ReadOnly apply As New Button With {.Text = "Apply bindings", .Visibility = Visibility.Collapsed}
        Private ReadOnly timer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(40)}
        Private ReadOnly captures As New Dictionary(Of String, DrivingCapture)
        Private input As DrivingInput
        Private active As DrivingCapture
        Private index As Integer
        Private key As Integer = 0
        Private keyReleased As Long = -1
        Private pendingKey As DrivingBinding
        Private updating As Boolean
        <DllImport("user32.dll")> Private Shared Function GetAsyncKeyState(vKey As Integer) As Short
        End Function
        Public ReadOnly Property Bindings As List(Of DrivingBinding)
            Get
                Return answers.Where(Function(b) b IsNot Nothing).ToList()
            End Get
        End Property
        Public Sub New(value As InstallContext, Optional onlyAction As String = Nothing, Optional keyboard As Boolean = False)
            context = value : actions = If(onlyAction Is Nothing, DrivingControls.Actions.ToArray(), {onlyAction})
            answers = New DrivingBinding(actions.Length - 1) {}
            source.Items.AddRange({"Controller / wheel / pedals", "Keyboard"}) : source.SelectedIndex = If(keyboard, 1, 0)
            filter.Items.AddRange({"Automatic input", "Axis only", "Button only"}) : filter.SelectedIndex = 0
            Dim refresh As New Button With {.Text = "Refresh devices"}
            Dim cancel As New Button With {.Text = "Cancel"}
            AddHandler cancel.Click, Sub() Close()
            Dim selection = Row(devices, filter, refresh)
            devices.MinWidth = 210
            devices.MaxWidth = 340
            devices.Margin = New Thickness(0, 3, 8, 3)
            filter.Margin = New Thickness(0, 3, 8, 3)
            travel.SetResourceReference(ProgressBar.ForegroundProperty, "Accent")
            travel.SetResourceReference(ProgressBar.BackgroundProperty, "LineSoft")
            travel.BorderThickness = New Thickness(0)
            Dim body = Stack(stepLabel, heading, source, selection, instruction, status, travel, review)
            Layout(If(onlyAction Is Nothing, "DiRT2VR — Binding wizard", "Bind " & onlyAction), 760, 550, body, back, skip, retry, apply, cancel)
            AddHandler Loaded, Sub() RefreshDevices()
            AddHandler Closed, Sub()
                                   timer.Stop()
                                   input?.Dispose()
                               End Sub
            AddHandler refresh.Click, Sub() RefreshDevices()
            AddHandler source.SelectionChanged, Sub() BeginStep()
            AddHandler devices.SelectionChanged, Sub() If Not updating Then BeginStep()
            AddHandler filter.SelectionChanged, Sub() BeginStep()
            AddHandler retry.Click, Sub() BeginStep()
            AddHandler back.Click, Sub()
                                       If index > 0 Then index -= 1 : BeginStep()
                                   End Sub
            AddHandler skip.Click, Sub() CompleteStep(Nothing)
            AddHandler apply.Click, Sub()
                                        DialogResult = True
                                    End Sub
            AddHandler timer.Tick, AddressOf Poll
            BeginStep()
        End Sub
        Private Sub RefreshDevices()
            timer.Stop() : input?.Dispose() : input = Nothing : updating = True
            Dim selected = TryCast(devices.SelectedItem, DrivingInput.Device)?.Id
            devices.Items.Clear() : devices.Items.Add("All connected devices")
            Try
                input = New DrivingInput(context, New Interop.WindowInteropHelper(Me).Handle)
                For Each device In input.Devices
                    devices.Items.Add(device)
                Next
                devices.SelectedIndex = 0
                For i = 1 To devices.Items.Count - 1
                    If DirectCast(devices.Items(i), DrivingInput.Device).Id = selected Then devices.SelectedIndex = i
                Next
            Catch ex As Exception
                status.Text = ex.Message
            Finally
                updating = False : BeginStep() : timer.Start()
            End Try
        End Sub
        Private Sub BeginStep()
            captures.Clear() : active = Nothing : key = 0 : pendingKey = Nothing : keyReleased = -1 : travel.Value = 0
            Dim finished = index >= actions.Length
            SetShown(review, finished) : SetShown(apply, finished) : SetShown(skip, Not finished) : SetShown(retry, Not finished) : SetShown(travel, Not finished AndAlso source.SelectedIndex = 0)
            source.IsEnabled = Not finished : devices.IsEnabled = Not finished AndAlso source.SelectedIndex = 0 : filter.IsEnabled = devices.IsEnabled
            back.IsEnabled = index > 0
            If finished Then
                stepLabel.Text = "Final step"
                heading.Text = "REVIEW BINDINGS"
                instruction.Text = "Check your assignments."
                review.Items.Clear()
                For i = 0 To actions.Length - 1
                    review.AddRow(actions(i), actions(i), If(answers(i) Is Nothing, "Unchanged (skipped)", DrivingInput.Description(answers(i))))
                Next
                status.Text = "Apply, then Save in the controls editor."
                Return
            End If
            stepLabel.Text = $"Step {index + 1} of {actions.Length}"
            heading.Text = actions(index).ToUpperInvariant()
            instruction.Text = If(source.SelectedIndex = 1, "Press and release a key (including Escape). Use Cancel to leave.", "Center steering. Release pedals and handbrake. Shifter in neutral.")
            status.Text = If(source.SelectedIndex = 1, "Ready", "Keep still for a moment…")
        End Sub
        Private Shared Function Gesture(action As String) As String
            Select Case action
                Case "Steer Left" : Return "turn left and hold briefly"
                Case "Steer Right" : Return "turn right and hold briefly"
                Case "Accelerate" : Return "press the accelerator fully"
                Case "Brake" : Return "press the brake fully"
                Case "Clutch" : Return "press the clutch fully"
                Case "Hand Brake" : Return "pull the handbrake or press its button"
                Case Else : Return "press a button or select the gear"
            End Select
        End Function
        Private Sub CompleteStep(binding As DrivingBinding)
            answers(index) = binding : index += 1 : BeginStep()
        End Sub
        Protected Overrides Sub OnPreviewKeyDown(e As KeyEventArgs)
            If CaptureKey(VirtualKey(e)) Then e.Handled = True Else MyBase.OnPreviewKeyDown(e)
        End Sub
        Friend Function CaptureKey(keyData As Integer) As Boolean
            If index >= actions.Length OrElse source.SelectedIndex <> 1 Then Return False
            Dim pressed = keyData
            If pressed = 9 Then Return False
            If key <> 0 Then Return True
            Dim native = DrivingControls.KeyInput(pressed)
            If native Is Nothing Then status.Text = "Unsupported key. Try another." : Return True
            key = pressed : keyReleased = -1
            pendingKey = New DrivingBinding With {.Action = actions(index), .DeviceId = "Keyboard", .Device = "Keyboard", .Input = native}
            status.Text = DrivingInput.Description(pendingKey) & " — release to continue." : Return True
        End Function
        Private Sub Poll(sender As Object, e As EventArgs)
            If index >= actions.Length OrElse Not IsActive Then Return
            Dim now = Environment.TickCount64
            If source.SelectedIndex = 1 Then
                If key = 0 Then Return
                If GetAsyncKeyState(CInt(key)) < 0 Then keyReleased = -1 : Return
                If keyReleased < 0 Then keyReleased = now
                If now - keyReleased >= 160 Then CompleteStep(pendingKey)
                Return
            End If
            If input Is Nothing OrElse input.Devices.Count = 0 Then
                status.Text = "Connect a controller and Refresh, or choose Keyboard." : Return
            End If
            Dim selected = TryCast(devices.SelectedItem, DrivingInput.Device), ready As Integer, connected As Integer
            For Each device In input.Devices
                If selected IsNot Nothing AndAlso selected.Id <> device.Id Then Continue For
                If Not captures.ContainsKey(device.Id) Then captures(device.Id) = New DrivingCapture(device, actions(index)) With {.AxesOnly = filter.SelectedIndex = 1, .ButtonsOnly = filter.SelectedIndex = 2}
                Dim capture = captures(device.Id), sample = input.Read(device)
                capture.Update(sample, now)
                If sample.Connected <> 0 Then connected += 1
                If active Is capture AndAlso sample.Connected = 0 Then
                    active = Nothing : status.Text = "Disconnected. Reconnect and try again." : Return
                End If
                If capture.Ready Then ready += 1
                If active Is Nothing AndAlso capture.WaitingForRelease Then active = capture
            Next
            If active IsNot Nothing Then
                travel.Value = active.Travel
                instruction.Text = "Release / return to rest to continue."
                status.Text = DrivingInput.Description(active.Detected)
                If active.Completed IsNot Nothing Then CompleteStep(active.Completed)
            Else
                instruction.Text = If(ready > 0, Gesture(actions(index)) & ".", "Center steering. Release pedals and handbrake. Shifter in neutral.")
                status.Text = If(ready > 0, "Ready", If(connected = 0, "Disconnected. Reconnect and Refresh.", "Keep still for a moment…"))
            End If
        End Sub
        Protected Overrides Sub OnDeactivated(e As EventArgs)
            MyBase.OnDeactivated(e)
            If index < actions.Length Then BeginStep()
        End Sub
    End Class
End Namespace
