Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports System.Text.Json

Namespace Wpf
    Public Class PracticeTimesWindow
        Inherits EditorWindow
        Private ReadOnly context As InstallContext
        Private ReadOnly selectedTrack As String
        Private ReadOnly initialCar As String
        Private ReadOnly trackFilter As New ComboBox With {.Name = "RecordTrackFilter", .Width = 300}
        Private ReadOnly carFilter As New ComboBox With {.Name = "RecordCarFilter", .Width = 320}
        Private ReadOnly rows As New TableList With {.Name = "PracticeTimeRows", .Height = 350}
        Private ReadOnly status As New Label With {.Name = "PracticeTimeStatus"}
        Private ReadOnly account As OnlineTimes
        Private ReadOnly online As New Flag With {.Name = "OnlineLeaderboards", .Text = LeaderboardText.Toggle}
        Private ReadOnly onlineNote As New Label With {.Name = "OnlineNote"}
        Private ReadOnly openOnline As New Button With {.Name = "OpenOnlineBoard", .Text = "Open the online leaderboard"}
        Private records As New List(Of BestLapRecord)
        Private loading As Boolean
        Public ReadOnly Property OnlineCar As String
            Get
                Dim code = If(TryCast(carFilter.SelectedItem, Choice)?.Id, "")
                Return If(CustomCars.ExternalCars.Find(code)?.Id, code)
            End Get
        End Property
        Private Class Choice
            Public ReadOnly Id As String
            Private ReadOnly label As String
            Public Sub New(id As String, label As String)
                Me.Id = id : Me.label = label
            End Sub
            Public Overrides Function ToString() As String
                Return label
            End Function
        End Class
        Public Sub New(context As InstallContext, Optional trackId As String = "", Optional carCode As String = "")
            Me.context = context : selectedTrack = If(trackId, "") : initialCar = If(carCode, "")
            Dim filters As New WrapPanel
            If selectedTrack = "" Then
                filters.Children.Add(New Label With {.Text = "Track"})
            End If
            SetShown(trackFilter, selectedTrack = "") : filters.Children.Add(trackFilter)
            filters.Children.Add(New Label With {.Text = "Car"})
            filters.Children.Add(carFilter)
            Dim refresh As New Button With {.Text = "Refresh", .Name = "RefreshPracticeTimes"}
            Dim headers As New List(Of String) From {"Time", "Car", "Grade"}
            If selectedTrack = "" Then headers.Add("Track")
            headers.AddRange({"Recorded", "Track version", "Car version"})
            account = OnlineTimes.For(context)
            Dim onlineActions As New WrapPanel With {.Margin = New Thickness(0, 8, 0, 0)}
            onlineActions.Children.Add(online) : Mark(onlineActions, online)
            openOnline.Margin = New Thickness(12, 3, 7, 3) : onlineActions.Children.Add(openOnline)
            ShowOnline(Nothing, EventArgs.Empty)
            AddHandler online.Toggled, Sub()
                                           Try
                                               account.SetOnline(online.IsOn)
                                           Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                                               status.Text = "This setting could not be saved. " & ex.Message
                                           End Try
                                       End Sub
            ' The launcher then opens the online board of this track and car.
            AddHandler openOnline.Click, Sub() DialogResult = True
            AddHandler account.Changed, AddressOf ShowOnline
            AddHandler Closed, Sub() RemoveHandler account.Changed, AddressOf ShowOnline
            Layout(If(selectedTrack = "", "Leaderboards", "Best times — " & PracticeTimes.TrackName(selectedTrack)), 1140, 720,
                   Stack(filters, TableList.Cells(headers.ToArray()), rows, status, onlineActions, onlineNote), refresh, New Button With {.Text = "Close", .IsCancel = True})
            AddHandler refresh.Click, Sub() Reload()
            AddHandler trackFilter.SelectionChanged, Sub() RenderRows()
            AddHandler carFilter.SelectionChanged, Sub() RenderRows()
            Reload()
        End Sub
        Private Sub ShowOnline(sender As Object, e As EventArgs)
            online.IsOn = account.Online : openOnline.IsEnabled = account.Online : onlineNote.Text = LeaderboardText.State(account.Online)
        End Sub
        Private Sub Reload()
            Dim track = If(TryCast(trackFilter.SelectedItem, Choice)?.Id, BestLapStore.TimedLayout(selectedTrack))
            Dim car = If(TryCast(carFilter.SelectedItem, Choice)?.Id, initialCar)
            loading = True
            Try
                records = PracticeTimes.AllEntries(context)
                trackFilter.Items.Clear() : trackFilter.Items.Add(New Choice("", "All tracks"))
                For Each id In records.Select(Function(r) BestLapStore.TimedLayout(r.LayoutId)).Concat({BestLapStore.TimedLayout(selectedTrack)}).
                    Where(Function(value) value <> "").Distinct().OrderBy(Function(value) PracticeTimes.TrackName(value))
                    trackFilter.Items.Add(New Choice(id, PracticeTimes.TrackName(id)))
                Next
                carFilter.Items.Clear() : carFilter.Items.Add(New Choice("", "All cars"))
                For Each code In records.Select(Function(r) r.CarCode).Concat({initialCar}).Where(Function(value) value <> "").Distinct().OrderBy(Function(value) PracticeTimes.CarName(value))
                    carFilter.Items.Add(New Choice(code, PracticeTimes.CarName(code)))
                Next
                trackFilter.SelectedItem = trackFilter.Items.Cast(Of Choice)().FirstOrDefault(Function(item) item.Id = track)
                carFilter.SelectedItem = carFilter.Items.Cast(Of Choice)().FirstOrDefault(Function(item) item.Id = car)
                If trackFilter.SelectedIndex < 0 Then trackFilter.SelectedIndex = 0
                If carFilter.SelectedIndex < 0 Then carFilter.SelectedIndex = 0
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
                records.Clear() : rows.Items.Clear() : status.Text = "Times unavailable. " & ex.Message
                Return
            Finally
                loading = False
            End Try
            RenderRows()
        End Sub
        Private Sub RenderRows()
            If loading Then Return
            Dim track = If(selectedTrack <> "", selectedTrack, If(TryCast(trackFilter.SelectedItem, Choice)?.Id, ""))
            Dim car = If(TryCast(carFilter.SelectedItem, Choice)?.Id, "")
            Dim visible = PracticeTimes.Filter(records, track, car, bestOnly:=selectedTrack = "")
            rows.Items.Clear()
            For Each lap As BestLapRecord In visible
                Dim cells As New List(Of String) From {BestLapStore.Time(lap.Milliseconds), PracticeTimes.CarLabel(lap),
                    If(lap.CarGrade = "", "Unspecified", CarGrades.GradeLabel(lap.CarGrade))}
                If selectedTrack = "" Then cells.Add(PracticeTimes.TrackName(lap.LayoutId))
                cells.Add(lap.CompletedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"))
                cells.Add(If(lap.PackVersion = "", "Stock", lap.PackVersion))
                cells.Add(If(lap.ExternalCarVersion, If(lap.CarConversionVersion = "", "Stock", lap.CarConversionVersion)))
                rows.AddRow(lap, cells.ToArray())
            Next
            status.Text = If(visible.Length = 0, "No saved results match these filters. ", visible.Length & " saved result(s). ") &
                If(selectedTrack = "", "Best per car, grade and track version, saved on this PC.", "Personal-best improvement history saved on this PC.")
        End Sub
    End Class
End Namespace
