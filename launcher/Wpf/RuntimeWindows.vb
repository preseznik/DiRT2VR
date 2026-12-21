Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag

Namespace Wpf
    Friend Class RuntimeWindow
        Inherits EditorWindow
        Private ReadOnly systemRuntime As New RadioButton With {.Name = "ChooseOpenXR", .Content = "OpenXR — system default"}
        Private ReadOnly steamRuntime As New RadioButton With {.Name = "ChooseSteamVR", .Content = "SteamVR", .IsChecked = True}
        Private ReadOnly remember As New CheckBox With {.Name = "RememberRuntime", .Text = "Remember my choice", .IsOn = True}

        Public Sub New()
            Dim launch As New Button With {.Name = "ConfirmRuntime", .Text = "Launch VR", .IsDefault = True}
            Dim cancel As New Button With {.Name = "CancelRuntime", .Text = "Cancel", .IsCancel = True}
            AddHandler launch.Click, Sub() DialogResult = True
            For Each optionButton In {systemRuntime, steamRuntime}
                optionButton.SetResourceReference(StyleProperty, "Segment")
            Next
            Layout("Choose your VR runtime", 552, 360,
                   Stack(New Label With {.Text = "Start your headset software and connect your headset before launching."},
                         Row(systemRuntime, steamRuntime), New Label With {.Text = VrRuntime.SystemDescription(), .Name = "DetectedRuntime"},
                         remember, New Label With {.Text = "Change this later in Settings → VR runtime."}), launch, cancel)
        End Sub

        Public Shared Function Choose(context As InstallContext, settings As VrSettings) As VrRuntimeInfo
            Dim dialog As New RuntimeWindow()
            If Not dialog.Prompt() Then Return Nothing
            Dim mode = If(dialog.systemRuntime.IsChecked.GetValueOrDefault(), "openxr", "steamvr")
            Dim runtime = VrRuntime.Resolve(mode, settings.Runtime)
            If dialog.remember.IsOn Then VrRuntime.Remember(context, mode)
            Return runtime
        End Function
    End Class

    Friend Class LayerWindow
        Inherits EditorWindow
        Private ReadOnly remember As New CheckBox With {.Text = "Remember for this DiRT2VR installation", .Name = "RememberLayerBypass"}
        Public Sub New(request As VrLayerRecoveryRequest)
            Dim description = String.Join(Environment.NewLine & Environment.NewLine, request.Layers.Select(Function(layer) layer.DisplayName & ": " & layer.Consequence))
            Dim details As New TextBox With {.Text = request.Report, .IsReadOnly = True, .Height = 160, .Visibility = Visibility.Collapsed,
                .VerticalScrollBarVisibility = ScrollBarVisibility.Auto, .HorizontalScrollBarVisibility = ScrollBarVisibility.Auto}
            Dim retry As New Button With {.Name = "RetryWithoutLayers", .Text = "Disable and retry"}
            Dim cancel As New Button With {.Name = "CancelLayerRecovery", .Text = "Cancel", .IsCancel = True}
            Dim more As New Button With {.Name = "ShowLayerDetails", .Text = "Show details"}
            AddHandler more.Click, Sub()
                                       SetShown(details, Not details.IsVisible)
                                       more.Text = If(details.IsVisible, "Hide details", "Show details")
                                   End Sub
            AddHandler retry.Click, Sub() DialogResult = True
            Layout("VR compatibility", 700, 530,
                   Stack(New Label With {.Text = "An OpenXR layer is preventing VR from starting", .FontSize = 20},
                         New Label With {.Text = description, .Name = "LayerConsequences"},
                         New Label With {.Text = "Retry with these layers disabled for DiRT2VR? Other applications keep their current settings."},
                         remember, New Label With {.Text = "Remove remembered choices in Settings → VR compatibility."}, details), more, retry, cancel)
        End Sub

        Public Shared Function Confirm(request As VrLayerRecoveryRequest, Optional owner As Window = Nothing) As VrLayerRecoveryChoice
            Dim dialog As New LayerWindow(request)
            Return New VrLayerRecoveryChoice With {.Retry = dialog.Prompt(owner), .Remember = dialog.remember.IsOn}
        End Function
    End Class

    Public Class CompatibilityWindow
        Inherits EditorWindow

        Private ReadOnly context As InstallContext
        Private ReadOnly layers As New ListBox With {.Name = "RememberedLayerBypasses", .Height = 234}
        Private ReadOnly summary As New Label With {.Name = "LayerBypassSummary"}
        Private ReadOnly reenable As New Button With {.Text = "Re-enable selected", .Name = "ReenableLayer"}
        Public Sub New(context As InstallContext)
            Me.context = context
            Dim done As New Button With {.Text = "Close", .IsCancel = True}
            Layout("VR compatibility", 680, 490,
                   Stack(summary, layers, New Label With {.Text = "Changes apply to your next VR launch. Other applications are unaffected."}), reenable, done)
            AddHandler layers.SelectionChanged, Sub() reenable.IsEnabled = layers.SelectedItem IsNot Nothing
            AddHandler reenable.Click, Sub()
                                           Dim selected = TryCast(layers.SelectedItem, VrLayerBypass)
                                           If selected Is Nothing Then Return
                                           Try
                                               CustomTrackService.WithSessionLock(Sub() VrLayerPreferences.Reenable(context, selected.LayerName))
                                               RefreshLayers()
                                           Catch ex As Exception
                                               Confirm(Me, ex.Message, "VR compatibility", MessageBoxButton.OK, MessageBoxImage.Error)
                                           End Try
                                       End Sub
            RefreshLayers()
        End Sub
        Private Sub RefreshLayers()
            layers.Items.Clear()
            layers.Items.AddRange(VrLayerPreferences.Load(context).Bypasses.Cast(Of Object)().ToArray())
            summary.Text = If(layers.Items.Count = 0, "No OpenXR layers are disabled by remembered choices.", "Remembered OpenXR layer bypasses for this installation:")
            reenable.IsEnabled = False
            If layers.Items.Count > 0 Then layers.SelectedIndex = 0
        End Sub
    End Class
End Namespace
