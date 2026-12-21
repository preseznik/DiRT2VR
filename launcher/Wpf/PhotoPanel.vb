Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports Bitmap = System.Drawing.Bitmap

Namespace Wpf
    Friend Module PhotoImages
        Friend Function ToSource(bitmap As Bitmap) As Media.Imaging.BitmapSource
            Dim area As New Drawing.Rectangle(0, 0, bitmap.Width, bitmap.Height)
            Dim data = bitmap.LockBits(area, Drawing.Imaging.ImageLockMode.ReadOnly, Drawing.Imaging.PixelFormat.Format32bppArgb)
            Try
                Dim result = Media.Imaging.BitmapSource.Create(bitmap.Width, bitmap.Height, 96, 96, Media.PixelFormats.Bgra32, Nothing,
                                                               data.Scan0, data.Stride * data.Height, data.Stride)
                result.Freeze()
                Return result
            Finally
                bitmap.UnlockBits(data)
            End Try
        End Function
    End Module

    Public Class PhotoPanel
        Inherits StackPanel
        Private ReadOnly grid As New ListBox With {.Name = "SavedPhotos", .Height = 380, .SelectionMode = SelectionMode.Extended}
        Private ReadOnly detail As New Label With {.Name = "PhotoDetails"}
        Private ReadOnly message As New Label With {.Name = "PhotoStatus"}
        Private ReadOnly viewButton As New Button With {.Text = "View", .Name = "ViewPhoto"}
        Private ReadOnly vrButton As New Button With {.Text = "View in VR", .Name = "ViewPhotoInVr"}
        ' Shows photos in the headset (set by the launcher window): the list, the one to start with and
        ' what side-by-side photos show.
        Public ShowInVr As Action(Of List(Of String), Integer, StereoView)
        Private ReadOnly openButton As New Button With {.Text = "Open", .Name = "OpenPhoto"}
        Private ReadOnly showButton As New Button With {.Text = "Show in folder", .Name = "ShowPhoto"}
        Private ReadOnly copyButton As New Button With {.Text = "Copy", .Name = "CopyPhoto"}
        Private ReadOnly deleteButton As New Button With {.Text = "Delete…", .Name = "DeletePhoto"}
        Private loading As Integer

        Public Sub New()
            Name = "PhotoLibrary" : Margin = New Thickness(0)
            Children.Add(New Label With {.Text = "Photos"})
            Children.Add(New Label With {.Text = "Photos you save in Photo Mode (P, or A on a controller) are kept in Pictures\DiRT2VR. Photos taken in VR are saved side by side (SBS, left eye on the left), or for cross-eyed viewing (CROSS, right eye on the left) when Save cross-eyed above is on; the viewer can show either kind side by side, one eye at a time, or cross-eyed, and View in VR shows them in 3D in your headset."})
            grid.ItemsPanel = New ItemsPanelTemplate(New FrameworkElementFactory(GetType(WrapPanel)))
            ScrollViewer.SetHorizontalScrollBarVisibility(grid, ScrollBarVisibility.Disabled)
            Children.Add(grid) : Children.Add(detail)
            Dim actions As New WrapPanel
            Dim refresh As New Button With {.Text = "Refresh", .Name = "RefreshPhotos"}
            Dim folder As New Button With {.Text = "Open folder", .Name = "OpenPhotoFolder"}
            actions.Children.AddRange({viewButton, vrButton, openButton, showButton, copyButton, deleteButton, refresh, folder}) : Children.Add(actions)
            Children.Add(message)
            AddHandler grid.SelectionChanged, Sub() Details()
            AddHandler grid.MouseDoubleClick, Sub() ShowViewer()
            AddHandler grid.KeyDown, Sub(s, e)
                                         If e.Key = Key.Delete Then DeleteSelected() : e.Handled = True
                                     End Sub
            AddHandler viewButton.Click, Sub() ShowViewer()
            AddHandler vrButton.Click, Sub()
                                           Dim all = grid.Items.Cast(Of ListBoxItem)().Select(Function(i) CStr(i.Tag)).ToList()
                                           If Selected.Count > 0 AndAlso ShowInVr IsNot Nothing Then ShowInVr.Invoke(all, all.IndexOf(Selected.First()), StereoView.SideBySide)
                                       End Sub
            AddHandler openButton.Click, Sub() Run(Sub() Process.Start(New ProcessStartInfo(Selected.First()) With {.UseShellExecute = True}))
            AddHandler showButton.Click, Sub() Run(Sub() Process.Start("explorer.exe", "/select,""" & Selected.First() & """"))
            AddHandler copyButton.Click, Sub() Run(Sub()
                                                       Using photo = PhotoLibrary.Load(Selected.First())
                                                           Clipboard.SetImage(ToSource(photo))
                                                       End Using
                                                       message.Text = "Copied to the clipboard."
                                                   End Sub)
            AddHandler deleteButton.Click, Sub() DeleteSelected()
            AddHandler refresh.Click, Async Sub() Await ReloadAsync()
            AddHandler folder.Click, Sub() Run(Sub()
                                                   Directory.CreateDirectory(PhotoLibrary.Folder)
                                                   Process.Start(New ProcessStartInfo(PhotoLibrary.Folder) With {.UseShellExecute = True})
                                               End Sub)
            Details()
        End Sub

        Private ReadOnly Property Selected As List(Of String)
            Get
                Return grid.SelectedItems.Cast(Of ListBoxItem)().Select(Function(i) CStr(i.Tag)).ToList()
            End Get
        End Property

        Private Sub Run(action As Action)
            Try
                action()
            Catch ex As Exception
                message.Text = ex.Message
            End Try
        End Sub

        Public Async Function ReloadAsync() As Task
            Dim generation = Interlocked.Increment(loading)
            Dim keep = Selected
            message.Text = "Loading photos…"
            Dim files As List(Of IO.FileInfo)
            Try
                files = Await Task.Run(Function() PhotoLibrary.Items())
            Catch ex As Exception
                message.Text = ex.Message : Return
            End Try
            If generation <> loading Then Return
            grid.Items.Clear()
            Dim thumbnails As New List(Of Image)
            For Each file In files
                Dim preview As New Image With {.Width = 192, .Height = 108}
                thumbnails.Add(preview)
                Dim label = file.LastWriteTime.ToString("g") & If(PhotoLibrary.IsCrossEyed(file.FullName), "  ·  CROSS", If(PhotoLibrary.IsStereo(file.FullName), "  ·  SBS", ""))
                Dim item As New ListBoxItem With {.Tag = file.FullName, .Content = Stack(preview, New Label With {.Text = label})}
                grid.Items.Add(item)
                If keep.Contains(file.FullName) Then item.IsSelected = True
            Next
            If grid.SelectedItems.Count = 0 AndAlso grid.Items.Count > 0 Then grid.SelectedIndex = 0
            message.Text = If(files.Count = 0, "No photos yet. Pause a race or a replay, choose PHOTO MODE and press P.", $"{files.Count} photo(s).")
            Details()
            ' Thumbnails in the background, newest first.
            For i = 0 To files.Count - 1
                Dim path = files(i).FullName
                Try
                    Dim image = Await Task.Run(Function()
                                                   Using thumb = PhotoLibrary.Thumbnail(path, New Drawing.Size(192, 108))
                                                       Return ToSource(thumb)
                                                   End Using
                                               End Function)
                    If generation <> loading Then Return
                    thumbnails(i).Source = image
                Catch ex As Exception
                    thumbnails(i).ToolTip = ex.Message
                End Try
            Next
        End Function

        Private Sub Details()
            Dim paths = Selected
            Dim one = paths.Count = 1
            viewButton.IsEnabled = paths.Count > 0 : vrButton.IsEnabled = paths.Count > 0 AndAlso ShowInVr IsNot Nothing : openButton.IsEnabled = one : showButton.IsEnabled = one : copyButton.IsEnabled = one
            deleteButton.IsEnabled = paths.Count > 0
            If paths.Count = 0 Then
                detail.Text = "Choose a photo."
            ElseIf Not one Then
                detail.Text = $"{paths.Count} photos selected."
            Else
                Try
                    Dim info As New IO.FileInfo(paths(0))
                    Dim size = ""
                    Using stream = File.OpenRead(paths(0)), image = Drawing.Image.FromStream(stream, False, False)
                        size = $"{image.Width} × {image.Height}"
                    End Using
                    detail.Text = info.Name & vbCrLf & $"{info.LastWriteTime:g}  ·  {size}  ·  {info.Length / 1048576.0:F1} MB" &
                        If(PhotoLibrary.IsCrossEyed(paths(0)), "  ·  VR cross-eyed", If(PhotoLibrary.IsStereo(paths(0)), "  ·  VR side by side", ""))
                Catch ex As Exception
                    detail.Text = IO.Path.GetFileName(paths(0)) & " — " & ex.Message
                End Try
            End If
        End Sub

        Private Sub ShowViewer()
            Dim paths = grid.Items.Cast(Of ListBoxItem)().Select(Function(i) CStr(i.Tag)).ToList()
            If Selected.Count = 0 OrElse paths.Count = 0 Then Return
            Dim viewer As New PhotoWindow(paths, paths.IndexOf(Selected.First())) With {.ShowInVr = ShowInVr}
            viewer.Prompt(Me)
            If viewer.Deleted Then
                Dim reload = ReloadAsync()
            End If
        End Sub

        Private Sub DeleteSelected()
            Dim paths = Selected
            If paths.Count = 0 Then Return
            Dim question = If(paths.Count = 1, "Move “" & IO.Path.GetFileName(paths(0)) & "” to the Recycle Bin?", $"Move {paths.Count} photos to the Recycle Bin?")
            If Confirm(Me, question, "Delete photos", MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then Return
            Try
                For Each path In paths : PhotoLibrary.Recycle(path) : Next
                message.Text = If(paths.Count = 1, "Photo moved to the Recycle Bin.", $"{paths.Count} photos moved to the Recycle Bin.")
            Catch ex As Exception
                message.Text = ex.Message
            End Try
            Dim reload = ReloadAsync()
        End Sub

    End Class

    Public Class PhotoWindow
        Inherits EditorWindow
        Private deletedAny As Boolean
        Public ReadOnly Property Deleted As Boolean
            Get
                Return deletedAny
            End Get
        End Property
        Private ReadOnly paths As List(Of String)
        Private index As Integer
        Private photo As Bitmap
        Public ShowInVr As Action(Of List(Of String), Integer, StereoView)
        Private ReadOnly picture As New Image With {.Stretch = Media.Stretch.Uniform, .Name = "PhotoView"}
        Private ReadOnly stereo As New ComboBox With {.Width = 210, .Name = "StereoView"}
        Private ReadOnly caption As New Label With {.Name = "PhotoCaption"}

        Public Sub New(list As List(Of String), start As Integer)
            paths = list : index = Math.Max(0, start)
            Width = Math.Min(1280, SystemParameters.WorkArea.Width)
            Height = Math.Min(800, SystemParameters.WorkArea.Height)
            Title = "DiRT2VR photos"
            Background = Media.Brushes.Black
            stereo.Items.AddRange({"Side by side", "Left eye", "Right eye", "Cross-eyed (swapped)"}) : stereo.SelectedIndex = 0
            Dim bar As New WrapPanel
            Dim previous As New Button With {.Text = "‹ Previous", .Name = "PreviousPhoto"}
            Dim [next] As New Button With {.Text = "Next ›", .Name = "NextPhoto"}
            Dim full As New Button With {.Text = "Full screen", .Name = "FullScreenPhoto"}
            Dim open As New Button With {.Text = "Open"}
            Dim vr As New Button With {.Text = "View in VR", .Name = "ViewInVr"}
            Dim delete As New Button With {.Text = "Delete…"}
            Dim close As New Button With {.Text = "Close"}
            bar.Children.AddRange({previous, [next], stereo, full, vr, open, delete, close, caption})
            Dim root As New DockPanel()
            DockPanel.SetDock(bar, Dock.Bottom)
            root.Children.AddRange({bar, picture})
            Content = root
            AddHandler Closed, Sub() photo?.Dispose()
            AddHandler previous.Click, Sub() Turn(-1)
            AddHandler [next].Click, Sub() Turn(1)
            AddHandler stereo.SelectionChanged, Sub() ShowCurrent(False)
            AddHandler full.Click, Sub() ToggleFullScreen()
            AddHandler open.Click, Sub() Process.Start(New ProcessStartInfo(paths(index)) With {.UseShellExecute = True})
            AddHandler vr.Click, Sub()
                                     ' In the headset as chosen here: 3D, one eye, or the eyes swapped.
                                     If ShowInVr IsNot Nothing AndAlso paths.Count > 0 Then ShowInVr.Invoke(paths, index, CType(stereo.SelectedIndex, StereoView))
                                 End Sub
            AddHandler delete.Click, Sub() DeleteCurrent()
            AddHandler close.Click, Sub() Me.Close()
            AddHandler picture.MouseLeftButtonDown, Sub(sender, e)
                                                        If e.ClickCount = 2 Then ToggleFullScreen()
                                                    End Sub
            ShowCurrent(True)
        End Sub
        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            Select Case e.Key
                Case Key.Left, Key.PageUp : Turn(-1) : e.Handled = True
                Case Key.Right, Key.PageDown, Key.Space : Turn(1) : e.Handled = True
                Case Key.F11, Key.F : ToggleFullScreen() : e.Handled = True
                Case Key.Delete : DeleteCurrent() : e.Handled = True
                Case Key.Escape
                    If WindowStyle = WindowStyle.None Then ToggleFullScreen() Else Close()
                    e.Handled = True
            End Select
            MyBase.OnKeyDown(e)
        End Sub

        Private Sub Turn(direction As Integer)
            If paths.Count = 0 Then Return
            index = (index + direction + paths.Count) Mod paths.Count
            ShowCurrent(True)
        End Sub

        Private Sub ShowCurrent(load As Boolean)
            If paths.Count = 0 Then Close() : Return
            Try
                If load Then photo?.Dispose() : photo = PhotoLibrary.Load(paths(index))
                Dim isStereo = PhotoLibrary.IsStereo(paths(index))
                SetShown(stereo, isStereo)
                If isStereo Then
                    Using rendered = PhotoLibrary.View(photo, CType(stereo.SelectedIndex, StereoView), PhotoLibrary.IsCrossEyed(paths(index)))
                        picture.Source = ToSource(rendered)
                    End Using
                Else
                    picture.Source = ToSource(photo)
                End If
                caption.Text = $"{index + 1} / {paths.Count}   {IO.Path.GetFileName(paths(index))}"
            Catch ex As Exception
                caption.Text = IO.Path.GetFileName(paths(index)) & " — " & ex.Message
            End Try
        End Sub

        Private Sub ToggleFullScreen()
            If WindowStyle = WindowStyle.None Then
                WindowStyle = WindowStyle.SingleBorderWindow : WindowState = WindowState.Normal
            Else
                WindowStyle = WindowStyle.None : WindowState = WindowState.Maximized
            End If
        End Sub

        Private Sub DeleteCurrent()
            If paths.Count = 0 Then Return
            If Confirm(Me, "Move “" & IO.Path.GetFileName(paths(index)) & "” to the Recycle Bin?", "Delete photo", MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then Return
            Try
                picture.Source = Nothing
                photo?.Dispose() : photo = Nothing
                PhotoLibrary.Recycle(paths(index))
                paths.RemoveAt(index) : deletedAny = True
                If index >= paths.Count Then index = paths.Count - 1
                ShowCurrent(True)
            Catch ex As Exception
                caption.Text = ex.Message
            End Try
        End Sub
    End Class
End Namespace
