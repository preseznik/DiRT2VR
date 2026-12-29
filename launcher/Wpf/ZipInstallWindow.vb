Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.CustomCars
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports Microsoft.Win32

Namespace Wpf
    ' Install ZIP: what is in the chosen or dropped files, the question, the progress and the result, in one window.
    Public Class ZipInstallWindow
        Inherits EditorWindow
        Private ReadOnly flow As ZipInstall
        Private ReadOnly heading As New Label With {.Name = "ZipInstallHeading"}
        Private ReadOnly packs As New StackPanel With {.Name = "ZipInstallPacks"}
        Private ReadOnly bar As New ProgressBar With {.Name = "ZipInstallProgress", .Maximum = 100, .Height = 8, .Margin = New Thickness(0, 10, 0, 6)}
        Private ReadOnly message As New Label With {.Name = "ZipInstallMessage", .TextWrapping = TextWrapping.NoWrap, .TextTrimming = TextTrimming.CharacterEllipsis}
        Private ReadOnly notice As New Label With {.Name = "ZipInstallNotice"}
        Private ReadOnly install As New Button With {.Name = "ZipInstallStart", .IsDefault = True}
        Private ReadOnly choose As New Button With {.Name = "ZipInstallChoose"}
        Private ReadOnly dismiss As New Button With {.Name = "ZipInstallClose", .IsCancel = True}

        Public ReadOnly Property Installed As IReadOnlyList(Of PackOffer)
            Get
                Return flow.Installed
            End Get
        End Property
        ' The installed pack that the player wants to drive now.
        Public Property Chosen As PackOffer

        Public Shared Function Pick(owner As DependencyObject) As String()
            Dim picker As New OpenFileDialog With {.Title = "Choose tracks or cars to install", .Filter = "ZIP files (*.zip)|*.zip", .Multiselect = True}
            Return If(picker.ShowDialog(OwnerOf(owner)) = True, picker.FileNames, Array.Empty(Of String)())
        End Function

        Public Sub New(context As InstallContext, archives As IEnumerable(Of String))
            flow = New ZipInstall(context, archives)
            heading.SetResourceReference(StyleProperty, "CardTitle")
            install.SetResourceReference(StyleProperty, "Primary") : choose.SetResourceReference(StyleProperty, "Primary")
            notice.SetResourceReference(TextBlock.ForegroundProperty, "Bad")
            Layout("Install ZIP", 640, 440, Stack(heading, notice, packs, bar, message), choose, install, dismiss)
            AddHandler flow.Changed, Sub() Render()
            AddHandler flow.Progressed, Sub() RenderProgress()
            AddHandler install.Click, Async Sub() Await flow.InstallAsync()
            AddHandler choose.Click, Sub()
                                         Chosen = flow.Installed(0) : Close()
                                     End Sub
            AddHandler dismiss.Click, Sub() Close()
            AddHandler Closing, Sub(sender, e)
                                    ' Files on their way into the game folder arrive whole or not at all.
                                    e.Cancel = flow.Step = ZipInstallStep.Installing
                                    flow.Stop()
                                End Sub
            AddHandler Loaded, Async Sub() Await flow.CheckAsync()
        End Sub

        Private Sub Render()
            If IsClosed Then Return
            Dim working = flow.Step = ZipInstallStep.Checking OrElse flow.Step = ZipInstallStep.Installing
            heading.Text = flow.Heading
            notice.Text = flow.Notice : SetShown(notice, flow.Notice <> "")
            packs.Children.Clear()
            For Each offer In flow.Offers
                packs.Children.Add(Card(offer))
            Next
            SetShown(bar, working) : SetShown(message, working)
            Dim one = flow.Installed.Count = 1 AndAlso flow.Step = ZipInstallStep.Finished
            SetShown(choose, one)
            If one Then choose.Text = "Select this " & flow.Installed(0).Kind
            SetShown(install, flow.Step = ZipInstallStep.Installing OrElse flow.Step = ZipInstallStep.Review AndAlso flow.Remaining.Length > 0)
            install.IsEnabled = Not working
            If flow.Remaining.Length > 0 Then install.Text = flow.InstallLabel
            dismiss.Text = If(flow.Step = ZipInstallStep.Installing, "Stop", If(working OrElse flow.Remaining.Length > 0, "Cancel", "Close"))
            RenderProgress()
        End Sub
        Private Sub RenderProgress()
            If IsClosed Then Return
            bar.IsIndeterminate = flow.Step = ZipInstallStep.Checking OrElse Not flow.CanStop
            bar.Value = flow.Percent : message.Text = flow.Message
            dismiss.IsEnabled = flow.Step <> ZipInstallStep.Installing OrElse flow.CanStop
        End Sub
        Private Function Card(offer As PackOffer) As Border
            Dim name As New Label With {.Text = offer.Name, .FontWeight = FontWeights.SemiBold, .FontSize = 16, .Margin = New Thickness(0)}
            Dim lines As New StackPanel()
            lines.Children.Add(name)
            For Each detail In {(Text:=ZipInstall.Facts(offer), Color:="Muted"), (Text:=offer.Description, Color:="Ink"), (Text:=flow.Effect(offer), Color:=If(flow.Installed.Contains(offer), "Good", "Ink")),
                              (Text:=offer.Warning, Color:="Warn"), (Text:=offer.Problem, Color:="Bad")}
                If detail.Text = "" Then Continue For
                Dim label As New Label With {.Text = detail.Text, .Margin = New Thickness(0, 4, 0, 0)}
                label.SetResourceReference(TextBlock.ForegroundProperty, detail.Color)
                lines.Children.Add(label)
            Next
            Dim result As New Border With {.Child = lines, .Padding = New Thickness(14, 10, 14, 12), .Margin = New Thickness(0, 10, 0, 0), .CornerRadius = New CornerRadius(6)}
            result.SetResourceReference(Border.BackgroundProperty, "Panel")
            Return result
        End Function
    End Class
End Namespace
