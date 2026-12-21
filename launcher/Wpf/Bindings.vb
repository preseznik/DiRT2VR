Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports Control = System.Windows.FrameworkElement

Namespace Wpf
    Partial Public Class LauncherWindow
        Private Function ControlsPage(title As String) As StackPanel
            Dim body As New StackPanel()
            shell.Add("Controls", title, "Controls" & title, Scroll(body))
            Return body
        End Function

        Private Sub BuildControlsTab()
            Dim general = ControlsPage("General")
            Dim vr = ControlsPage("VR")
            Dim drivingContent = ControlsPage("Driving")
            Dim seat = ControlsPage("Seat")
            Dim replay = ControlsPage("Replay")
            replay.Children.Add(New Label With {.Text = "Replay controls"})
            replay.Children.Add(New Label With {.Text = "Chase-camera zoom: left stick up/down, Page Up/Down, or mouse wheel. Right stick or mouse rotates the camera. Enable Free look under General. Zoom is active only in chase replays, including paused playback."})
            Dim replayBindings As New Button With {.Text = "Configure replay controls…", .Name = "ReplayControls"}
            AddHandler replayBindings.Click, Sub()
                                                 If busy Then Return
                                                 SafeAction(Sub()
                                                                Dim dialog As New DrivingControlsWindow(context, replay:=True)
                                                                dialog.Prompt(Me)
                                                            End Sub)
                                             End Sub
            replay.Children.Add(replayBindings)
            replay.Children.Add(New Label With {.Text = "Bind play/pause, rewind, fast-forward, camera changes, lap jumps, replay exit, flashback resume and custom chase zoom. Unassigned native actions keep the game's controls. Flashback resume applies only where the game allows it. Use Media → Replays for saved recordings."})
            Dim content = vr
            content.Children.Add(inputLabel)
            Dim seatStatus As New Label With {.Text = inputLabel.Text}
            AddHandler inputLabel.TextChanged, Sub() seatStatus.Text = inputLabel.Text
            seat.Children.Add(seatStatus)
            Dim individualSeats As StackPanel = Nothing
            For action = 0 To SeatActions.Names.Length - 1
                content = If(action < 2, vr, seat)
                Dim selectedAction = action

                Dim keyCell As Control
                If action < 9 Then
                    Dim button = ShortcutButton(action)
                    AddHandler button.Click, Sub() BeginKeyCapture(selectedAction)
                    Dim keys = Row(button)
                    If action >= 2 Then
                        Dim clear As New Button With {.Text = "Clear"}
                        AddHandler clear.Click, Sub()
                                                    If busy Then Return
                                                    CancelBindingCapture()
                                                    AssignShortcut(selectedAction, 0, 0) : RefreshBindings()
                                                End Sub
                        keys.Children.Add(clear)
                    End If
                    keyCell = keys
                Else
                    keyCell = New Label With {.Text = {"Shift (hold) · fixed", "Enter · fixed", "Escape · fixed"}(action - 9)}
                End If
                Dim compactCell As New ControllerBindingCell()
                bindingCells(action) = compactCell
                AddHandler compactCell.AddBinding, Sub() BeginControllerCapture(selectedAction)
                AddHandler compactCell.EditBinding, Sub(binding)
                                                        BeginControllerCapture(selectedAction)
                                                        If Not busy Then replacementBinding = binding
                                                    End Sub
                AddHandler compactCell.RemoveBinding, Sub(binding)
                                                          If busy Then Return
                                                          CancelBindingCapture()
                                                          settings.Bindings.Remove(binding) : RefreshBindings()
                                                      End Sub
                If action = 3 Then
                    individualSeats = Section(seat, "Individual seat bindings (optional)")
                    AddHandler individualSeats.IsVisibleChanged, Sub()
                                                                     If Not individualSeats.IsVisible Then CancelBindingCapture()
                                                                 End Sub
                End If
                Dim group = If(action >= 3 AndAlso action <= 11, individualSeats, content)
                Dim pair As New Columns With {.Name = "BindingRow" & action, .WideAt = 620}
                pair.Left.Children.Add(keyCell)
                pair.Right.Children.Add(compactCell)
                Field(group, SeatActions.Names(action), pair)
                If action = 2 Then
                    content.Children.Add(New Label With {.Text = "Use the seat panel with arrows / D-pad. Separate movement bindings are optional.", .Name = "SeatPanelRecommendation"})
                End If
            Next

            content = drivingContent
            content.Children.Add(New Label With {.Text = "Driving controls"})
            Dim driving As New Button With {.Text = "Configure driving controls…", .Name = "DrivingControls"}
            AddHandler driving.Click, Sub()
                                          If busy Then Return
                                          SafeAction(Sub()
                                                         Call (New DrivingControlsWindow(context)).Prompt(Me)
                                                     End Sub)
                                      End Sub
            content.Children.Add(driving)
            content.Children.Add(New Label With {.Text = "Force feedback"})
            forceFeedback.IsOn = settings.ForceFeedbackOn
            Tip(forceFeedback, "For wheels DiRT 2 doesn't recognise, such as the Logitech G920, its force feedback option is off again at every launch, so turning it on in the game's Options doesn't last. Keep on switches it back on at the start of each race in Normal, Direct and LAN sessions. To keep it off, turn this off. Desktop requires DX11. Save and relaunch.")
            Field(content, "Force feedback", forceFeedback)
            content.Children.Add(New Label With {.Text = "Controller rumble"})
            rumbleStrength.Value = settings.ControllerRumble \ 10
            Tip(rumbleStrength, RumbleLaunch.StrengthHelp)
            Field(content, "Strength", rumbleStrength)
            rumbleEngine.Value = settings.RumbleEngine \ 5
            Tip(rumbleEngine, RumbleLaunch.EffectsHelp)
            Field(content, "Engine", rumbleEngine)
            rumbleBraking.Value = settings.RumbleBraking \ 5
            Tip(rumbleBraking, RumbleLaunch.EffectsHelp)
            Field(content, "Braking", rumbleBraking)
            content = general
            content.Children.Add(New Label With {.Text = "Cockpit animation"})
            steeringAnimation.IsOn = settings.VrSteeringAnimation
            Tip(steeringAnimation, "Reduce twitch in the original wheel and hand animation. For full wheel travel, use Configure driving controls → Wheel rotation…. Desktop requires DX11. Save and relaunch.")
            Field(content, "Remove artificial steering corrections", steeringAnimation)
            steeringObserve.IsOn = settings.SteeringObserveOnly
            steeringObserve.IsEnabled = steeringAnimation.IsOn
            AddHandler steeringAnimation.Toggled, Sub() steeringObserve.IsEnabled = steeringAnimation.IsOn
            Tip(steeringObserve, "For testing: run the animation hooks without applying the correction. Enable Settings → diagnostic logging to record a short comparison. Turn the main option off for the unmodified baseline. Save and relaunch between tests.")
            Field(content, "Diagnostic mode", steeringObserve)
            BuildChaseControls(content)
            content.Children.Add(HelpLink(Sub() ShowAbout("Controls")))
        End Sub
        Private Sub BuildChaseControls(content As StackPanel)
            content.Children.Add(New Label With {.Text = "Chase camera"})
            chaseFreeLook.IsOn = settings.ChaseFreeLook
            chaseKeepAngle.IsOn = settings.ChaseKeepAngle
            chaseMouse.Value = settings.ChaseMouseSensitivity : chaseStick.Value = settings.ChaseStickSensitivity
            chaseMaxZoomOut.Value = settings.ChaseMaxZoomOut \ 10
            chaseMouseMode.Items.AddRange({"Hold left mouse button", "Hold right mouse button", "Always on"})
            chaseMouseMode.SelectedIndex = Array.IndexOf({"left", "right", "always"}, settings.ChaseMouseMode)
            chaseInvert.IsOn = settings.ChaseInvertVertical
            Tip(chaseFreeLook, "Use the mouse or right stick to look around your car. Choose a mouse button below, or Always on. Hold the right stick pressed in to look behind; release to return to normal chase view. Holds orbit angles while stopped; returns behind you when driving unless Keep camera angle is enabled. VR driving needs 3D beyond the cockpit; replay 3D has its own switch under Advanced → VR graphics. Also works in paused or playing chase replays. Save and relaunch.")
            Tip(chaseKeepAngle, "Keep your chosen angle relative to the car after you stop moving the mouse or right stick, including while driving and in chase replays. Off by default. Right-stick look back still returns to the normal chase angle when released. Save settings and relaunch to apply.")
            Tip(chaseMouseMode, "Choose which mouse button to hold, or Always on to look around without clicking. Only active in chase view while driving; menus and pause keep normal mouse behavior.")
            Tip(chaseMouse, "How quickly the chase camera moves when you move the mouse.")
            Tip(chaseStick, "How quickly the chase camera moves with the controller's right stick.")
            Tip(chaseMaxZoomOut, "Farthest allowed chase-camera distance, as a percentage of the normal view. 180% keeps the original limit; try 500% or 750% for a wider view, up to 1000%. The mouse wheel and replay zoom stick/keys share this limit. Field of view is unchanged; obstructions can keep the camera closer. Save settings and relaunch to apply.")
            Tip(chaseInvert, "Reverse up and down for both mouse and right-stick camera movement.")
            Dim freeLookOptions As New WrapPanel With {.Name = "ChaseFreeLookOptions"}
            freeLookOptions.Children.AddRange({chaseFreeLook, chaseKeepAngle})
            Field(content, "Free look", freeLookOptions)
            Field(content, "Mouse look", chaseMouseMode)
            content.Children.Add(New Label With {.Text = "Scroll to zoom in / out — no mouse button needed."})
            Field(content, "Maximum zoom out", chaseMaxZoomOut)
            Field(content, "Mouse sensitivity", chaseMouse)
            Field(content, "Right-stick sensitivity", chaseStick)
            Field(content, "Invert vertical", chaseInvert)
            Dim refresh As Action = Sub()
                                        chaseKeepAngle.IsEnabled = chaseFreeLook.IsOn
                                        chaseMouse.IsEnabled = chaseFreeLook.IsOn
                                        chaseMouseMode.IsEnabled = chaseFreeLook.IsOn
                                        chaseStick.IsEnabled = chaseFreeLook.IsOn
                                        chaseMaxZoomOut.IsEnabled = chaseFreeLook.IsOn
                                        chaseInvert.IsEnabled = chaseFreeLook.IsOn
                                    End Sub
            AddHandler chaseFreeLook.Toggled, Sub() refresh()
            refresh()
        End Sub
    End Class

    Friend Class ControllerBindingCell
        Inherits WrapPanel
        Public Event AddBinding()
        Public Event EditBinding(binding As ControllerBinding)
        Public Event RemoveBinding(binding As ControllerBinding)
        Private current As ControllerBinding() = {}
        Private captions As String()
        Public Sub UpdateBindings(bindings As ControllerBinding(), descriptions As String())
            If captions IsNot Nothing AndAlso current.SequenceEqual(bindings) AndAlso captions.SequenceEqual(descriptions) Then Return
            captions = descriptions
            current = bindings
            Children.Clear()
            For i = 0 To bindings.Length - 1
                Dim binding = bindings(i)
                Dim edit As New Button With {.Content = New Label With {.Text = descriptions(i), .MaxWidth = 275}, .ToolTip = descriptions(i)}
                Dim clear As New Button With {.Text = "Remove"}
                AddHandler edit.Click, Sub() RaiseEvent EditBinding(binding)
                AddHandler clear.Click, Sub() RaiseEvent RemoveBinding(binding)
                Children.AddRange({edit, clear})
            Next
            Dim add As New Button With {.Text = "Bind controller…"}
            AddHandler add.Click, Sub() RaiseEvent AddBinding()
            Children.Add(add)
        End Sub
    End Class
End Namespace
