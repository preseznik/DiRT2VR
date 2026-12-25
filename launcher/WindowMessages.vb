Imports System.Windows.Interop

' Handles the messages waiting for this thread's windows, such as the hidden controller window, and returns.
' It never waits for a message. Dispatcher.PushFrame did: it returns once a queued operation has run, and when
' Windows refuses the timer that should wake it, WPF carries on without one and the call never returns.
Public Module WindowMessages
    Private Const RemoveMessage As UInteger = 1
    Private Const QuitMessage As Integer = &H12
    ' For messages that arrive as fast as they are handled: the rest wait for the next call.
    Private Const LimitMilliseconds As Integer = 50
    <DllImport("user32.dll", EntryPoint:="PeekMessageW")> Private Function PeekMessage(ByRef message As MSG, window As IntPtr, first As UInteger, last As UInteger, remove As UInteger) As <MarshalAs(UnmanagedType.Bool)> Boolean
    End Function
    <DllImport("user32.dll")> Private Function TranslateMessage(ByRef message As MSG) As <MarshalAs(UnmanagedType.Bool)> Boolean
    End Function
    <DllImport("user32.dll", EntryPoint:="DispatchMessageW")> Private Function DispatchMessage(ByRef message As MSG) As IntPtr
    End Function
    Public Sub HandleWaiting()
        Dim started = Environment.TickCount64
        Dim message As New MSG()
        While PeekMessage(message, IntPtr.Zero, 0, 0, RemoveMessage)
            If message.message = QuitMessage Then Return
            ' As WPF's own message loop does, so that its windows keep their keyboard handling.
            If Not ComponentDispatcher.RaiseThreadMessage(message) Then
                TranslateMessage(message)
                DispatchMessage(message)
            End If
            If Environment.TickCount64 - started >= LimitMilliseconds Then Return
        End While
    End Sub
End Module
