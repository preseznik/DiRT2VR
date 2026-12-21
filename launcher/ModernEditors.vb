Imports System.Runtime.CompilerServices
Imports System.Windows.Forms
Imports DiRT2VR.Modern

Friend Module ModernEditors
    Friend Function DescribeEditor(control As Control) As EditorPart
        Select Case True
            Case TypeOf control Is ResponsiveColumns : Return EditorPart.Columns
            Case TypeOf control Is SettingRow : Return EditorPart.Field
            Case TypeOf control Is SectionHeader : Return EditorPart.Section
            Case TypeOf control Is BindingRow : Return EditorPart.Binding
            Case TypeOf control Is BindingColumns : Return EditorPart.Headings
            Case TypeOf control Is BindingKeyCell, TypeOf control Is MouseLookPicker : Return EditorPart.Keys
            Case TypeOf control Is ControllerBindingCell : Return EditorPart.Assignments
            Case TypeOf control Is ValueSlider : Return EditorPart.Slider
            Case TypeOf control Is InputAxisMeter : Return EditorPart.Meter
            Case TypeOf control Is DrivingInputMonitor : Return EditorPart.Monitor
            Case TypeOf control Is DrivingActionIcon : Return EditorPart.Gesture
            Case TypeOf control Is NewMark : Return EditorPart.Badge
            Case TypeOf control Is ProfilePanel.DetailRow : Return EditorPart.Detail
            Case Else : Return EditorPart.Default
        End Select
    End Function

    ' Keep the window handle for native input, modal ownership and close events.
    ' Modern replaces the whole client area, including nested editors and footers.
    <Extension>
    Friend Function ShowEditor(dialog As Form, Optional owner As IWin32Window = Nothing) As DialogResult
        If LauncherAppearance.UseWpf Then
            If dialog.AutoSize Then
                dialog.AutoSize = False
                dialog.ClientSize = New Drawing.Size(600, If(TypeOf dialog Is LanLaunchForm, 260, 440))
            End If
            Dim logical = dialog.ClientSize
            AddHandler dialog.Load, Sub()
                Dim work = Screen.FromControl(dialog).WorkingArea
                Dim edge = dialog.Size - dialog.ClientSize
                dialog.MinimumSize = New Drawing.Size(Math.Min(work.Width, dialog.MinimumSize.Width), Math.Min(work.Height, dialog.MinimumSize.Height))
                dialog.ClientSize = New Drawing.Size(Math.Min(Px(dialog, logical.Width), work.Width - edge.Width),
                                                     Math.Min(Px(dialog, Math.Max(150, logical.Height)), work.Height - edge.Height))
            End Sub
            Dim capture As Func(Of Keys, Boolean) = Nothing
            If TypeOf dialog Is PhotoViewer Then capture = AddressOf DirectCast(dialog, PhotoViewer).CaptureKey
            If TypeOf dialog Is DrivingBindingWizard Then capture = AddressOf DirectCast(dialog, DrivingBindingWizard).CaptureKey
            Dim ui As New Modern.Shell(Nothing, AddressOf NewFeatures.IsNew)
            ui.Editor(dialog, "Editor", AddressOf DescribeEditor, Function(c) c.AccessibleDescription, capture)
        End If
        Return dialog.ShowDialog(owner)
    End Function
End Module
