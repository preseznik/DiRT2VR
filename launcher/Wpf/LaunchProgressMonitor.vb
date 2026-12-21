Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Threading
Imports DiRT2VR.Modern
Imports Label = DiRT2VR.Modern.Notice
Imports System.Text.Json

Namespace Wpf
    Public Class LaunchProgressMonitor
        Implements IDisposable
        Private ReadOnly context As InstallContext
        Private ReadOnly popup As EditorWindow
        Private ReadOnly message As New Label
        Private ReadOnly timer As New DispatcherTimer With {.Interval = TimeSpan.FromMilliseconds(100)}
        Private ReadOnly elapsed As Stopwatch = Stopwatch.StartNew()
        Private child As Process
        Private disposed As Boolean
        Public ReadOnly Property State As LaunchProgressState
        Public Event Completed()
        Public Sub New(owner As Window, context As InstallContext, vr As Boolean, start As ProcessStartInfo)
            Me.context = context
            popup = New EditorWindow With {.Owner = owner, .Title = If(vr, "Launching VR", "Launching desktop"),
                .Width = 490, .SizeToContent = SizeToContent.Height, .ShowInTaskbar = False}
            popup.Content = Stack(message, New ProgressBar With {.IsIndeterminate = True, .Height = 5})
            Try
                popup.Show()
                Dim requestedUtc = DateTime.UtcNow
                child = Process.Start(start)
                _State = New LaunchProgressState(child.Id, requestedUtc)
                StartupFocus.AllowSetForegroundWindow(CUInt(child.Id))
                AddHandler timer.Tick, AddressOf Poll
                timer.Start()
            Catch
                Dispose() : Throw
            End Try
        End Sub
        Private Sub Poll(sender As Object, e As EventArgs)
            If disposed Then Return
            ' Read the final status after observing exit, not just before it is written.
            Dim exited = child.HasExited
            Dim status As SessionStatus = Nothing
            Try
                Dim path = IO.Path.Combine(context.UserRoot, "session.json")
                status = SessionStatus.Read(path)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
                ' An atomic replacement or damaged old status cannot stop exit monitoring.
            End Try
            State.Observe(status, exited, exited AndAlso child.ExitCode = Program.CancelledLaunchExitCode)
            If State.Finished Then
                Dispose()
                RaiseEvent Completed()
            ElseIf Not popup.IsClosed Then
                message.Text = State.Message & "  (" & CInt(elapsed.Elapsed.TotalSeconds) & " s)"
            End If
        End Sub
        Public Sub Dispose() Implements IDisposable.Dispose
            If disposed Then Return
            disposed = True
            timer.Stop()
            If Not popup.IsClosed Then popup.Close()
            child?.Dispose() ' Release our handle, never stop the session or game.
            elapsed.Stop()
        End Sub
    End Class
End Namespace
