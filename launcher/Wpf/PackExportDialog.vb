Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports DiRT2VR.CustomCars
Imports DiRT2VR.CustomTracks
Imports Microsoft.Win32

Namespace Wpf
    Public Class PackExportDialog
        Inherits EditorWindow

        Public Shared Sub Export(owner As FrameworkElement, context As InstallContext, kind As String, id As String, packName As String)
            Dim picker As New SaveFileDialog With {.Title = "Export " & packName & " pack", .Filter = "ZIP archive (*.zip)|*.zip", .DefaultExt = "zip", .AddExtension = True, .OverwritePrompt = True,
                .FileName = "DiRT2VR-" & id.Replace("/", "-") & ".zip"}
            If picker.ShowDialog(OwnerOf(owner)) <> True Then Return
            Dim dialog As New PackExportDialog(context, kind, id, packName, picker.FileName)
            dialog.Prompt(owner)
        End Sub

        Public Sub New(context As InstallContext, kind As String, id As String, packName As String, destination As String)
            Dim status As New Label With {.Text = "Checking installed pack…"}
            Dim bar As New ProgressBar With {.Maximum = 100}
            Dim stopButton As New Button With {.Text = "Cancel"}
            bar.Height = 8
            Layout("Export pack — " & packName, 590, 322, Stack(status, bar), stopButton)
            Dim cancellation As New CancellationTokenSource(), running = True
            Dim stopExport As Action = Sub()
                                           cancellation.Cancel() : stopButton.IsEnabled = False : status.Text = "Cancelling export…"
                                       End Sub
            AddHandler stopButton.Click, Sub() stopExport()
            AddHandler Closing, Sub(sender, e)
                                    If running Then
                                        e.Cancel = True : stopExport()
                                    End If
                                End Sub
            AddHandler Loaded, Async Sub()
                                   Dim result As String, icon As MessageBoxImage
                                   Try
                                       Dim progress As New Progress(Of TrackProgress)(Sub(p)
                                                                                          If Not IsClosed AndAlso Not cancellation.IsCancellationRequested Then
                                                                                              status.Text = p.Message : bar.Value = p.Percent
                                                                                          End If
                                                                                      End Sub)
                                       Await Task.Run(Sub() CustomTrackService.WithSessionLock(Sub()
                                                                                                   context.RequireClosed()
                                                                                                   If CustomTrackService.RecoveryPending(context) OrElse New AssetTransaction(context).Pending OrElse New GraphicsTransaction(context).Pending Then Throw New IOException("Choose Restore original files before exporting a pack.")
                                                                                                   PackExport.Write(context.GameRoot, kind, id, destination, BuildInfo.Version,
                                                                                                                    Sub(p) DirectCast(progress, IProgress(Of TrackProgress)).Report(p), cancellation.Token)
                                                                                               End Sub))
                                       result = "Pack saved:" & vbCrLf & destination & vbCrLf & vbCrLf &
                                           "On the other PC, close DiRT 2 and its launcher. Extract the ZIP into the DiRT 2 game folder containing dirt2.exe, then open an up-to-date DiRT2VR launcher and choose Refresh. " &
                                           If(kind = "track", "All installed layouts of this pack are included. ", "") & "No source-game rebuild is needed. Existing compatibility checks and play-mode limits still apply."
                                       icon = MessageBoxImage.Information
                                   Catch ex As OperationCanceledException
                                       result = "Export cancelled. Existing archives and installed content were kept." : icon = MessageBoxImage.Information
                                   Catch ex As Exception
                                       result = ex.Message : icon = MessageBoxImage.Error
                                   Finally
                                       running = False
                                   End Try
                                   Confirm(Me, result, "Export pack", MessageBoxButton.OK, icon)
                                   Close()
                               End Sub
            AddHandler Closed, Sub() cancellation.Dispose()
        End Sub
    End Class
End Namespace
