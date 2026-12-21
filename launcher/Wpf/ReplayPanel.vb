Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag

Namespace Wpf
    Public Class ReplayPanel
        Inherits StackPanel
        Public Event PlaybackRequested(id As String, vr As Boolean)
        Public Event SelectionChanged As EventHandler
        Public ReadOnly Property SelectedTrackId As String
            Get
                Return TryCast(entries.SelectedItem, Entry)?.Item.Manifest?.Content?.TrackId
            End Get
        End Property
        Private ReadOnly context As InstallContext
        Private ReadOnly library As ReplayLibrary
        Private ReadOnly entries As New ListBox With {.Name = "SavedReplays", .Height = 220}
        Private ReadOnly detail As New Label With {.Name = "ReplayDetails"}
        Private ReadOnly message As New Label With {.Name = "ReplayStatus"}
        Private ReadOnly autoSave As New CheckBox With {.Text = "Auto-save completed runs", .Name = "ReplayAutoSave"}
        Private ReadOnly recording As New CheckBox With {.Text = "On", .Name = "ReplayRecording"}
        Private ReadOnly preferences As ReplayPreferences
        Private ReadOnly desktop As New Button With {.Text = "Play", .Name = "PlayReplay"}
        Private ReadOnly headset As New Button With {.Text = "Play in VR", .Name = "PlayReplayVR"}
        Private ReadOnly keep As New Button With {.Text = "Save last replay", .Name = "SaveLastReplay"}
        Private ReadOnly remove As New Button With {.Text = "Delete…", .Name = "DeleteReplay"}
        Private working As Boolean
        Private savingPreferences As Boolean
        Private Class Entry
            Public Item As ReplayLibraryItem
            Public Overrides Function ToString() As String
                If Item.Manifest Is Nothing Then Return IO.Path.GetFileName(Item.Path) & " — Unavailable"
                Return Item.Manifest.RecordedUtc.LocalDateTime.ToString("g") & "  ·  " & Item.Manifest.Name
            End Function
        End Class
        Public Sub New(value As InstallContext)
            context = value : library = New ReplayLibrary(context)
            Name = "ReplayLibrary" : Margin = New Thickness(0)
            Children.Add(New Label With {.Text = "Saved replays (Experimental)"})
            Children.Add(New Label With {.Text = "Record full replays"})
            preferences = ReplayPreferences.Load(context)
            recording.IsOn = preferences.RecordFullReplay
            Children.Add(recording)
            Children.Add(New Label With {.Text = "Off by default. Enable before launching Direct practice or Race to watch and save the complete run. Applies on the next launch. Instant replay and rewind are unchanged."})
            autoSave.IsOn = preferences.AutoSave
            Children.Add(autoSave) : Children.Add(entries) : Children.Add(detail)
            Dim actions As New WrapPanel
            Dim refresh As New Button With {.Text = "Refresh", .Name = "RefreshReplays"}
            Dim folder As New Button With {.Text = "Open folder"}
            actions.Children.AddRange({desktop, headset, keep, refresh, remove, folder}) : Children.Add(actions)
            Children.Add(New Label With {.Text = "While recording is on, only the latest completed run is kept unless you save it or enable Auto-save. Saved files are compressed. Existing saved replays can be played with recording off. Replay sharing is not supported yet."})
            Children.Add(message)
            AddHandler entries.SelectionChanged, Sub() Details()
            AddHandler refresh.Click, Async Sub() Await ReloadAsync()
            AddHandler autoSave.Toggled, Sub() SavePreferences()
            AddHandler recording.Toggled, Sub() SavePreferences()
            AddHandler keep.Click, Async Sub() Await ChangeAsync(Sub() library.KeepLatest(), "Replay saved.")
            AddHandler remove.Click, Async Sub()
                                         Dim item = TryCast(entries.SelectedItem, Entry)?.Item
                                         If item?.Manifest Is Nothing Then Return
                                         If Confirm(Me, "Delete “" & item.Manifest.Name & "”?", "Delete replay", MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then Return
                                         Await ChangeAsync(Sub() library.Delete(item.Manifest.Id), "Replay deleted.")
                                     End Sub
            AddHandler desktop.Click, Async Sub() Await PlayAsync(False)
            AddHandler headset.Click, Async Sub() Await PlayAsync(True)
            AddHandler folder.Click, Sub()
                                         Try
                                             Files.NoLinks(library.Root) : Directory.CreateDirectory(library.Root)
                                             Process.Start(New ProcessStartInfo(library.Root) With {.UseShellExecute = True})
                                         Catch ex As Exception
                                             message.Text = ex.Message
                                         End Try
                                     End Sub
            Details()
        End Sub
        Private Sub SavePreferences()
            If savingPreferences Then Return
            savingPreferences = True
            Dim oldRecording = preferences.RecordFullReplay, oldAutoSave = preferences.AutoSave
            preferences.RecordFullReplay = recording.IsOn : preferences.AutoSave = autoSave.IsOn
            Try
                preferences.Save(context)
                message.Text = "Replay settings saved. Applies on the next launch."
            Catch ex As Exception
                preferences.RecordFullReplay = oldRecording : preferences.AutoSave = oldAutoSave
                recording.IsOn = oldRecording : autoSave.IsOn = oldAutoSave
                message.Text = ex.Message
            Finally
                savingPreferences = False
            End Try
            Details()
        End Sub
        Public Async Function ReloadAsync() As Task
            If working Then Return
            working = True : Details()
            Try
                Dim selected = TryCast(entries.SelectedItem, Entry)?.Item.Path
                Dim items = Await Task.Run(Function() library.Items())
                entries.Items.Clear()
                For Each item In items : entries.Items.Add(New Entry With {.Item = item}) : Next
                entries.SelectedItem = entries.Items.Cast(Of Entry)().FirstOrDefault(Function(i) i.Item.Path = selected)
                If entries.SelectedIndex < 0 AndAlso entries.Items.Count > 0 Then entries.SelectedIndex = 0
                message.Text = If(items.Count = 0, "No saved replays yet.", $"{items.Count} saved replay(s). Cars and track are checked before playback.")
            Catch ex As Exception
                message.Text = ex.Message
            Finally
                working = False : Details()
            End Try
        End Function
        Private Shared Sub WithSessionLock(action As Action)
            Using guard As New Mutex(False, "Global\DiRT2VR.Session")
                Dim held As Boolean
                Try : held = guard.WaitOne(0)
                Catch ex As AbandonedMutexException : held = True
                End Try
                If Not held Then Throw New IOException("Finish the current game session before changing or playing saved replays.")
                Try : action()
                Finally : guard.ReleaseMutex()
                End Try
            End Using
        End Sub
        Private Async Function ChangeAsync(action As Action, success As String) As Task
            If working Then Return
            working = True : Details() : message.Text = "Working…"
            Try
                Await Task.Run(Sub() WithSessionLock(Sub()
                                                         context.RequireClosed() : action()
                                                     End Sub))
                working = False : Await ReloadAsync() : message.Text = success
            Catch ex As Exception
                message.Text = ex.Message
            Finally
                working = False : Details()
            End Try
        End Function
        Private Async Function PlayAsync(vr As Boolean) As Task
            Dim item = TryCast(entries.SelectedItem, Entry)?.Item
            If working OrElse item?.Manifest Is Nothing Then Return
            working = True : Details() : message.Text = "Checking replay, cars and track…"
            Try
                Await Task.Run(Sub() WithSessionLock(Sub()
                                                         context.RequireClosed()
                                                         library.RequireOwned(item.Path)
                                                         ReplayContent.RequireAvailable(context, item.Manifest.Content)
                                                     End Sub))
                RaiseEvent PlaybackRequested(item.Manifest.Id, vr)
                message.Text = "Starting replay…"
            Catch ex As Exception
                message.Text = ex.Message
            Finally
                working = False : Details()
            End Try
        End Function
        Private Sub Details()
            RaiseEvent SelectionChanged(Me, EventArgs.Empty)
            Dim item = TryCast(entries.SelectedItem, Entry)?.Item
            desktop.IsEnabled = Not working AndAlso item?.Manifest IsNot Nothing
            headset.IsEnabled = desktop.IsEnabled : remove.IsEnabled = desktop.IsEnabled : keep.IsEnabled = Not working
            recording.IsEnabled = Not working
            autoSave.IsEnabled = Not working AndAlso recording.IsOn
            If item Is Nothing Then
                detail.Text = "Choose a replay to view its details."
            ElseIf item.Problem <> "" Then
                detail.Text = item.Problem
            Else
                Dim length = TimeSpan.FromSeconds(item.Manifest.DurationSeconds)
                detail.Text = item.Manifest.Name & vbCrLf &
                    $"{length:hh\:mm\:ss}  ·  {item.StoredBytes / 1048576.0:F1} MB  ·  {item.Manifest.Laps} lap(s)"
                If item.Manifest.Content.Cars.Count > 1 Then detail.Text &= vbCrLf &
                    String.Join(", ", item.Manifest.Content.Cars.Select(Function(c) RaceCatalog.Current.Car(c).Label))
            End If
        End Sub
    End Class
End Namespace
