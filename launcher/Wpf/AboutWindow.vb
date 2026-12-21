Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag
Imports System.Net.Http

Namespace Wpf
    Public Class AboutWindow
        Inherits EditorWindow
        Private ReadOnly context As InstallContext
        Private ReadOnly client As HttpClient
        Private ReadOnly confirmRollback As Func(Of ReleaseUpdate, Boolean)
        Private checkCancellation As CancellationTokenSource
        Private checkGeneration As Integer
        Private installing As Boolean
        Private changingPreference As Boolean
        Public Event UpdatePreferenceChanged()
        Private ReadOnly cancellation As New CancellationTokenSource()
        Private ReadOnly checkButton As New Button With {.Text = "Check for updates", .Name = "CheckUpdates"}
        Private ReadOnly installButton As New Button With {.Text = "Download and install", .IsEnabled = False, .Name = "InstallUpdate"}
        Private ReadOnly preview As New CheckBox With {.Text = "Include experimental releases", .Name = "PreviewUpdates"}
        Private ReadOnly status As New Label With {.Text = "Check GitHub Releases for a newer version. No GitHub account is needed.", .Name = "UpdateStatus"}
        Private ReadOnly progress As New ProgressBar With {.Visibility = Visibility.Collapsed}
        Private ReadOnly rollbackButton As New Button With {.Text = "Return to stable…", .Name = "ReturnToStable"}
        Private ReadOnly notesButton As New Button With {.Text = "Release notes", .Name = "UpdateReleaseNotes", .IsEnabled = False}
        Private availableUpdate As ReleaseUpdate
        Private working As Boolean
        Private ReadOnly topics As New ComboBox With {.Name = "InstructionTopics"}
        Private ReadOnly article As New StackPanel()
        Private ReadOnly about As New StackPanel()
        Private ReadOnly instructions As New StackPanel()

        Public Sub New(value As InstallContext, Optional knownUpdate As ReleaseUpdate = Nothing, Optional updateClient As HttpClient = Nothing, Optional rollbackConfirmation As Func(Of ReleaseUpdate, Boolean) = Nothing)
            context = value
            client = If(updateClient, UpdateService.CreateClient())
            confirmRollback = If(rollbackConfirmation, New Func(Of ReleaseUpdate, Boolean)(Function(target) Confirm(Me, "Installed: " & BuildInfo.Version & " (Experimental)" & Environment.NewLine & "Stable: " & target.Version.Text & Environment.NewLine & Environment.NewLine & "Install this stable version? It may be older. Experimental updates will be turned off. Your settings and bindings will be kept and backed up.", "Return to stable", MessageBoxButton.YesNo, MessageBoxImage.Question) = MessageBoxResult.Yes))
            preview.IsOn = UpdatePreferences.Load(context).IncludeExperimentalReleases
            Dim layout = about
            SetShown(rollbackButton, BuildInfo.Channel = "Experimental")
            progress.Height = 8
            AddParagraph(layout, "DiRT2VR", 20, True)
            Dim revision = BuildInfo.FullVersion.Split("+"c).Skip(1).FirstOrDefault()
            Dim build = AddParagraph(layout, "Version " & BuildInfo.Version & " — " & BuildInfo.Channel & Environment.NewLine & "Build: " & If(revision Is Nothing, "local", revision.Substring(0, Math.Min(12, revision.Length))) & " — " & BuildInfo.BuildDate)
            build.Name = "BuildVersion"
            AddParagraph(layout, "Developed by Bohloney", 11, True)
            AddParagraph(layout, BuildInfo.Description)
            Dim links As New WrapPanel
            Link(links, "Instructions", Sub() ShowInstructions())
            Link(links, "Open README", Sub() OpenReadme())
            Link(links, "GitHub / report an issue", Sub() OpenUrl(UpdateService.Repository & "/issues"))
            Link(links, "Releases", Sub() OpenUrl(UpdateService.Releases))
            layout.Children.Add(links)
            layout.Children.Add(preview)
            Dim actions As New WrapPanel
            actions.Children.AddRange({checkButton, installButton, notesButton, rollbackButton}) : layout.Children.Add(actions)
            layout.Children.Add(status) : layout.Children.Add(progress)
            AddParagraph(layout, "Close the game before updating. Your settings are kept.")
            Dim back As New Button With {.Text = "About"}
            instructions.Children.AddRange({back, topics, article})
            AddHandler back.Click, Sub()
                                       SetShown(instructions, False)
                                       SetShown(about, True)
                                   End Sub
            topics.Items.AddRange(LauncherHelp.Titles)
            AddHandler topics.SelectionChanged, Sub() ShowArticle(topics.SelectedIndex)
            SetShown(instructions, False)
            MyBase.Layout("DiRT2VR — Help / About", 884, 740, Stack(about, instructions),
                          New Button With {.Name = "CloseAbout", .Text = "Close", .IsCancel = True})
            AddHandler checkButton.Click, Async Sub() Await CheckUpdate()
            AddHandler installButton.Click, Async Sub() Await InstallUpdate()
            AddHandler rollbackButton.Click, Async Sub() Await CheckUpdate(True)
            AddHandler notesButton.Click, Sub()
                                              Try
                                                  If availableUpdate IsNot Nothing Then OpenUrl(availableUpdate.Page)
                                              Catch ex As Exception
                                                  Confirm(Me, ex.Message, "DiRT2VR", MessageBoxButton.OK, MessageBoxImage.Error)
                                              End Try
                                          End Sub
            AddHandler preview.Toggled, AddressOf PreferenceChanged
            AddHandler Closing, Sub() cancellation.Cancel()
            AddHandler Closed, Sub() client.Dispose()
            If knownUpdate IsNot Nothing AndAlso (preview.IsOn OrElse Not knownUpdate.IsExperimental) Then
                availableUpdate = knownUpdate : DescribeUpdate() : SetWorking(False)
            End If
        End Sub
        Private Shared Function AddParagraph(layout As StackPanel, text As String, Optional size As Single = 10, Optional bold As Boolean = False) As Label
            Dim label As New Label With {.Text = text, .FontSize = size * 4 / 3, .FontWeight = If(bold, FontWeights.Bold, FontWeights.Normal)}
            layout.Children.Add(label) : Return label
        End Function
        Private Shared Sub Link(panel As WrapPanel, text As String, action As Action)
            Dim button As New Button With {.Text = text}
            AddHandler button.Click, Sub()
                                         Try
                                             action()
                                         Catch ex As Exception
                                             MessageBox.Show(ex.Message, "DiRT2VR", MessageBoxButton.OK, MessageBoxImage.Error)
                                         End Try
                                     End Sub
            panel.Children.Add(button)
        End Sub
        Private Shared Sub OpenUrl(url As String)
            Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
        End Sub
        Public Sub ShowInstructions(Optional topic As String = "Getting started")
            SetShown(about, False)
            SetShown(instructions, True)
            topics.SelectedIndex = Math.Max(0, Array.IndexOf(LauncherHelp.Titles, topic))
        End Sub
        Private Sub ShowArticle(index As Integer)
            If index < 0 Then Return
            article.Children.Clear()
            For Each paragraph In LauncherHelp.Pages(index).Replace(vbCrLf, vbLf).Split({vbLf & vbLf}, StringSplitOptions.RemoveEmptyEntries)
                Dim parts = paragraph.Split({vbLf}, 2, StringSplitOptions.None)
                If parts.Length > 1 Then AddParagraph(article, parts(0), 12, True)
                AddParagraph(article, parts.Last())
            Next
            topics.BringIntoView()
        End Sub
        Private Sub OpenReadme()
            Dim readme = IO.Path.Combine(context.ModRoot, "README.md")
            If File.Exists(readme) Then
                Dim start As New ProcessStartInfo("notepad.exe") With {.UseShellExecute = False}
                start.ArgumentList.Add(readme) : Process.Start(start)
            Else
                OpenUrl(UpdateService.Repository & "#readme")
            End If
        End Sub
        Private Sub SetWorking(value As Boolean, Optional checkOnly As Boolean = False)
            working = value : installing = value AndAlso Not checkOnly
            checkButton.IsEnabled = Not value : preview.IsEnabled = Not installing
            rollbackButton.IsEnabled = Not value
            notesButton.IsEnabled = Not value AndAlso availableUpdate IsNot Nothing
            installButton.IsEnabled = Not value AndAlso availableUpdate?.Download IsNot Nothing
        End Sub
        Private Sub SetPreference(value As Boolean)
            UpdatePreferences.Save(context, value)
            changingPreference = True
            Try
                preview.IsOn = value
            Finally
                changingPreference = False
            End Try
            availableUpdate = Nothing
            RaiseEvent UpdatePreferenceChanged()
        End Sub
        Private Async Sub PreferenceChanged(sender As Object, e As EventArgs)
            If changingPreference Then Return
            Try
                SetPreference(preview.IsOn)
                Await CheckUpdate()
            Catch ex As Exception
                changingPreference = True
                preview.IsOn = UpdatePreferences.Load(context).IncludeExperimentalReleases
                changingPreference = False
                status.Text = "Could not save update preference: " & ex.Message
            End Try
        End Sub
        Private Async Function CheckUpdate(Optional returnToStable As Boolean = False) As Task
            If installing Then Return
            checkCancellation?.Cancel()
            checkGeneration += 1
            Dim generation = checkGeneration
            Using pending = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token)
                checkCancellation = pending
                SetWorking(True, checkOnly:=True) : availableUpdate = Nothing
                status.Text = If(returnToStable, "Finding the latest stable release…", "Checking GitHub Releases…")
                Try
                    Dim service As New UpdateService(client)
                    Dim result = If(returnToStable, Await service.CheckStableAsync(pending.Token), Await service.CheckAsync(BuildInfo.Version, preview.IsOn, pending.Token))
                    If IsClosed OrElse generation <> checkGeneration OrElse pending.IsCancellationRequested Then Return
                    If returnToStable Then
                        If result?.Download Is Nothing Then
                            status.Text = "A verified stable installer is unavailable. Your installation has not changed."
                        ElseIf confirmRollback(result) Then
                            SetPreference(False)
                            SetWorking(False)
                            Await InstallUpdate(result, True)
                        Else
                            status.Text = "Return to stable canceled. Your installation has not changed."
                        End If
                    Else
                        availableUpdate = result : DescribeUpdate()
                    End If
                Catch ex As OperationCanceledException
                    If Not IsClosed AndAlso generation = checkGeneration Then status.Text = "Update check canceled or timed out. Try again when connected."
                Catch ex As Exception
                    If Not IsClosed AndAlso generation = checkGeneration Then status.Text = "Could not check for updates: " & ex.Message
                Finally
                    If ReferenceEquals(checkCancellation, pending) Then checkCancellation = Nothing
                    If Not IsClosed AndAlso generation = checkGeneration Then SetWorking(False)
                End Try
            End Using
        End Function
        Private Sub DescribeUpdate()
            If availableUpdate Is Nothing Then
                status.Text = "No newer published release is available on this channel."
                Return
            End If
            Dim label = If(availableUpdate.IsExperimental, "Experimental", "Stable") & " version " & availableUpdate.Version.Text
            status.Text = If(availableUpdate.Download Is Nothing, label & " is available, but has no verified installer. Open Release notes for details.", label & " is available (" & Math.Ceiling(availableUpdate.Size / 1048576.0).ToString() & " MB).")
        End Sub
        Private Async Function InstallUpdate(Optional target As ReleaseUpdate = Nothing, Optional rollback As Boolean = False) As Task
            target = If(target, availableUpdate)
            If working OrElse target?.Download Is Nothing Then Return
            If Not rollback AndAlso target.Version.CompareTo(ReleaseVersion.Parse(BuildInfo.Version)) <= 0 Then Return
            If target.IsExperimental AndAlso Not UpdatePreferences.Load(context).IncludeExperimentalReleases Then Return
            SetWorking(True) : progress.Value = 0 : SetShown(progress, True)
            Dim downloading = True
            Dim cacheLease As FileStream = Nothing
            Try
                cacheLease = Await CacheCleanup.AcquireUpdateLeaseAsync(context, cancellation.Token)
                context.RequireClosed()
                status.Text = "Downloading update… Close this window to cancel."
                Dim reporter As New Progress(Of Integer)(Sub(value)
                                                             If Not IsClosed AndAlso downloading Then
                                                                 progress.Value = value
                                                                 If value = 100 Then status.Text = "Verifying download… Close this window to cancel."
                                                             End If
                                                         End Sub)
                Dim installer = Await New UpdateService(client).DownloadAsync(target, IO.Path.Combine(context.UserRoot, "updates"), reporter, cancellation.Token)
                downloading = False
                cancellation.Token.ThrowIfCancellationRequested()
                status.Text = "Restoring original files before setup… Close this window to cancel setup."
                ' Restore under the playing user's account before the installer can elevate.
                Await UpdateService.PrepareInstallerAsync(context, Sub() Worker.Invoke(context, "recover", quiet:=True), cancellation.Token,
                    If(rollback, New Action(Sub() UpdatePreferences.PrepareRollback(context, cancellation.Token)), Nothing))
                cancellation.Token.ThrowIfCancellationRequested()
                status.Text = "Opening setup… Windows may request administrator approval."
                Dim launcher = Owner
                Await Task.Run(Sub()
                                   cancellation.Token.ThrowIfCancellationRequested()
                                   Process.Start(InstallerStartInfo(installer, context.GameRoot))
                               End Sub, cancellation.Token)
                If Not IsClosed Then Close()
                launcher?.Close()
            Catch ex As OperationCanceledException
                If Not IsClosed Then status.Text = "Update canceled or timed out. Setup was not started."
            Catch ex As Exception
                If Not IsClosed Then status.Text = "Update could not start: " & ex.Message
            Finally
                cacheLease?.Dispose()
                If Not IsClosed Then
                    SetShown(progress, False) : SetWorking(False)
                End If
            End Try
        End Function
        Public Shared Function InstallerStartInfo(installer As String, game As String) As ProcessStartInfo
            Dim start As New ProcessStartInfo(installer) With {.UseShellExecute = True}
            start.ArgumentList.Add("/DIR=" & game) : start.ArgumentList.Add("/NORESTART")
            Return start
        End Function
    End Class
End Namespace
