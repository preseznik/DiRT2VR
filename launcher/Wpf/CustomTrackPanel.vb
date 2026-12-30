Imports System.ComponentModel
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Data
Imports System.Windows.Input
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag
Imports Control = System.Windows.FrameworkElement
Imports DiRT2VR.CustomTracks

Namespace Wpf
    Public Class CustomTrackPanel
        Inherits StackPanel
        Public Event VehicleSetupRequested As EventHandler
        ' The player chose a track or car that was just installed.
        Public Event PackChosen As EventHandler(Of CustomCars.PackOffer)
        Private ReadOnly context As InstallContext
        Private ReadOnly verification As CustomTrackVerificationCache
        Private ReadOnly preferences As CustomTrackPreferences
        Private ReadOnly toggle As New CheckBox With {.Text = "CUSTOM tracks (Experimental)", .Name = "CustomTracks"}
        Private ReadOnly browser As New CustomTrackBrowser
        Private ReadOnly detail As StackPanel
        Private ReadOnly title As New Label
        Private ReadOnly description As New Label
        Private ReadOnly status As New Label With {.Name = "CustomTrackStatus"}
        Private ReadOnly workActions As New WrapPanel
        Private ReadOnly setup As New StackPanel With {.Name = "CustomTrackSetup"}
        Private ReadOnly body As New StackPanel
        Private ReadOnly installCard As New StackPanel
        Private ReadOnly installHint As New Label
        Private ReadOnly bestTime As New Label With {.Name = "CustomBestTime"}
        Private ReadOnly bestTimes As New Button With {.Name = "CustomBestTimes", .Text = "Best times…"}
        Private ReadOnly unavailable As New Label With {.Name = "CustomPackUnavailable"}
        Private ReadOnly layouts As New ComboBox With {.Name = "CustomTrackLayout"}
        Private ReadOnly condition As New Label With {.Name = "CustomTrackCondition"}
        Private ReadOnly launchMode As New ComboBox With {.Name = "CustomLaunchMode"}
        Private customCars As CustomCarSelection
        Private ReadOnly cars As New ComboBox With {.Name = "CustomCar"}
        Private ReadOnly opponentCars As New ComboBox With {.Name = "CustomOpponentCars"}
        Private ReadOnly raceDifficulty As New ComboBox With {.Name = "CustomRaceDifficulty"}
        Private ReadOnly opponents As New Modern.ValueSlider("CustomOpponents", 1, 7, 3)
        Private ReadOnly laps As New Modern.ValueSlider("CustomLaps", 1, 20, 1)
        Private ReadOnly lightingTest As New ComboBox With {.Name = "ButtermilkLightingTest"}
        Private ReadOnly lightingTestBox As New StackPanel
        Private ReadOnly modeHint As New Label With {.Name = "CustomModeHint"}
        Private ReadOnly opponentHint As New Label
        Private ReadOnly rebuildNotice As New Label With {.Name = "CustomTrackRebuildRequired"}
        Private ReadOnly rebuildCard As New StackPanel
        Private ReadOnly installButton As New Button With {.Text = "Build and install…", .Name = "BuildCustomTrack"}
        Private ReadOnly manage As New Button With {.Text = "Manage…", .Name = "ManageCustomTrack"}
        Private ReadOnly cancelButton As New Button With {.Text = "Stop build", .Name = "CancelCustomTrack"}
        Private ReadOnly errorDetails As New Button With {.Text = "Details…", .Name = "CustomTrackErrorDetails"}
        Private ReadOnly progressBar As New ProgressBar With {.Name = "CustomTrackProgress", .Minimum = 0, .Maximum = 100, .Height = 18, .Width = 220}
        Private ReadOnly actions As New WrapPanel
        Private ReadOnly menu As New ContextMenu
        Private ReadOnly packStatuses As New Dictionary(Of String, String)
        Private ReadOnly catalogue As New List(Of CustomTrackPack)(CustomTrackCatalog.Packs)
        Private ReadOnly catalogueInstalled As New Dictionary(Of String, HashSet(Of String))(StringComparer.Ordinal)
        Private currentPack As CustomTrackPack
        Private cancellation As CancellationTokenSource
        Private installationValid As Boolean
        Private installedLayouts As New HashSet(Of String)(StringComparer.Ordinal)
        Private hasReceipt As Boolean
        Private installedReceipt As PackReceipt
        Private fullGridOpponents As Integer = 3
        Private circuitRaceLaps As Integer = 1
        Private raceReady As Boolean
        Private working As Boolean
        Private loading As Boolean
        Private readyForChanges As Boolean
        Private errorText As String = ""
        Public Event AvailabilityChanged As EventHandler
        ' Best times asks for the online board of the selected layout.
        Public Event BoardRequested(trackId As String, carId As String)
        Private Class LayoutItem
            Public ReadOnly Value As Layout
            Public Property AssetQuality As String = ""
            Private ReadOnly conditionName As Boolean, withCondition As Boolean
            Public Sub New(value As Layout, Optional showCondition As Boolean = False, Optional nameAndCondition As Boolean = False)
                Me.Value = value : conditionName = showCondition : withCondition = nameAndCondition
            End Sub
            Public Overrides Function ToString() As String
                Return If(conditionName, Value.Condition, If(withCondition, Value.Name & " · " & Value.Condition, Value.Name)) & AssetQuality
            End Function
        End Class
        ' An external pack listing one layout under several conditions names both (e.g. "Katarina Climb · Evening").
        Private ReadOnly Property ExternalConditions As Boolean
            Get
                Return currentPack?.External IsNot Nothing AndAlso currentPack.Layouts.GroupBy(Function(l) l.Name).Any(Function(g) g.Count() > 1)
            End Get
        End Property
        Public ReadOnly Property CustomEnabled As Boolean
            Get
                Return toggle.IsOn
            End Get
        End Property
        Public ReadOnly Property IsWorking As Boolean
            Get
                Return working
            End Get
        End Property
        Public ReadOnly Property SelectedLayoutId As String
            Get
                Return TryCast(layouts.SelectedItem, LayoutItem)?.Value.Id
            End Get
        End Property
        Public ReadOnly Property CanLaunch As Boolean
            Get
                Return LaunchBlockReason() = ""
            End Get
        End Property
        Public ReadOnly Property CanLaunchVr As Boolean
            Get
                Return LaunchBlockReason(True) = ""
            End Get
        End Property
        Public Function LaunchBlockReason(Optional vr As Boolean = False) As String
            If Not browser.SelectionVisible Then Return "Choose a visible custom track, or change the track filters."
            If currentPack Is Nothing Then Return "Choose a custom track."
            If Not currentPack.Available Then Return If(currentPack.External IsNot Nothing, currentPack.External.Problem, "This custom track is unavailable in this launcher.")
            If working Then Return "Wait for the custom track build to finish, or cancel it."
            If Not installationValid Then Return "Build/install or repair the selected custom track before launching."
            Dim layout = TryCast(layouts.SelectedItem, LayoutItem)?.Value
            If layout Is Nothing Then Return "Choose an installed track layout."
            If Not installedLayouts.Contains(layout.Id) Then Return "This layout is not installed. Choose Manage → Rebuild from source."
            If launchMode.SelectedIndex < 0 Then Return "Choose an available launch mode for this track."
            If cars.SelectedItem Is Nothing Then Return "Choose an installed car."
            If opponentCars.SelectedIndex < 0 Then Return "Choose which cars the opponents should use."
            Dim race = launchMode.SelectedIndex > 0, mode = If(race, "race", "practice"), count = If(race, opponents.Value, 0)
            If race AndAlso Not raceReady Then Return "This layout needs updated AI driving paths. Choose Manage → Rebuild from source before racing."
            If customCars IsNot Nothing Then
                Dim reason = customCars.LaunchBlockReason(layout.Id, mode, vr, count)
                If reason <> "" Then Return reason
            End If
            Try
                TrackPacks.Get(currentPack.Id).RequireMode(layout.Id, vr, mode, DirectCast(cars.SelectedItem, PracticeCar).Code, count, laps.Value, SelectedRaceStart)
                ReplayContent.RequireTrackSupport(context, layout.Id)
                Return ""
            Catch ex As IOException
                Return ex.Message
            End Try
        End Function
        Public Sub New(value As InstallContext)
            context = value : preferences = CustomTrackPreferences.Load(context)
            TrackPacks.DiscoverExternal(context.GameRoot, BuildInfo.Version)
            catalogue.Clear() : catalogue.AddRange(CustomTrackCatalog.Packs)
            verification = New CustomTrackVerificationCache(context.GameRoot)
            Name = "CustomTrackPanel" : detail = browser.Detail
            rebuildCard.Children.Add(rebuildNotice)
            Children.Add(toggle)
            Dim folders As New ContextMenu
            AddHandler MenuOption(folders, "Open external tracks folder").Click, Sub() OpenExternalFolder("track")
            AddHandler MenuOption(folders, "Open external cars folder").Click, Sub() OpenExternalFolder("car")
            AddHandler browser.Filters.Folders.Click, Sub() OpenMenu(browser.Filters.Folders, folders)
            AddHandler browser.Filters.RefreshList.Click, Async Sub()
                                                              If Not working Then Await Reload()
                                                          End Sub
            AddHandler browser.Filters.InstallZip.Click, Async Sub() Await InstallZips(ZipInstallWindow.Pick(Me))
            detail.Children.Add(title) : detail.Children.Add(description) : detail.Children.Add(bestTime)
            Dim bestTimeActions As New WrapPanel
            bestTimeActions.Children.Add(bestTimes) : Mark(bestTimeActions, bestTimes)
            detail.Children.Add(bestTimeActions) : detail.Children.Add(status)
            AddHandler bestTimes.Click, Sub()
                                            Try
                                                Dim carCode = If(customCars IsNot Nothing AndAlso customCars.CustomEnabled, Global.DiRT2VR.CustomCarService.SelectedCode(context), TryCast(cars.SelectedItem, PracticeCar)?.Code)
                                                Dim dialog As New PracticeTimesWindow(context, SelectedLayoutId, carCode)
                                                If dialog.Prompt(Me) Then RaiseEvent BoardRequested(SelectedLayoutId, dialog.OnlineCar)
                                            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                                                Confirm(Me, ex.Message, "Best times", MessageBoxButton.OK, MessageBoxImage.Warning)
                                            End Try
                                        End Sub
            detail.Children.Add(workActions) : detail.Children.Add(body)
            Dim layoutColumns As New Columns With {.WideAt = 560}
            layoutCaption = Field(layoutColumns.Left, "Layout", layouts)
            conditionCaption = Field(layoutColumns.Right, "Conditions", condition)
            setup.Children.Add(layoutColumns)
            Dim columns As New Columns With {.WideAt = 560}
            setup.Children.Add(columns)
            launchMode.Items.AddRange({"Direct practice", "Race"})
            customCars = New CustomCarSelection(context, cars, "custom/" & preferences.SelectedPackId, preferences.ForPack(preferences.SelectedPackId).CarCode)
            AddHandler customCars.Changed, Sub()
                                               If Not loading Then
                                                   RefreshRaceOptions() : RefreshBestTime()
                                               End If
                                               RaiseEvent AvailabilityChanged(Me, EventArgs.Empty)
                                           End Sub
            opponentCars.Items.AddRange({"Same as driver", "Mixed", "Same class"})
            raceDifficulty.Items.AddRange(DirectRaceDifficulty.Labels)
            Field(columns.Left, "Launch mode", launchMode) : Field(columns.Left, "Class", customCars.ClassFilter) : Field(columns.Left, "Car", customCars)
            Field(columns.Left, "Livery", customCars.LiveryChoice) : Field(columns.Left, "", customCars.Options)
            Dim vehicleSetup As New Button With {.Text = "Vehicle setup…", .Name = "CustomVehicleSetup"}
            columns.Left.Children.Add(vehicleSetup)
            AddHandler vehicleSetup.Click, Sub() RaiseEvent VehicleSetupRequested(Me, EventArgs.Empty)
            Field(columns.Right, "Race difficulty", raceDifficulty)
            Field(columns.Right, "AI opponents", opponents) : Field(columns.Right, "Opponent cars", opponentCars)
            Field(setup, "Laps", laps) : setup.Children.Add(opponentHint)
            setup.Children.Add(modeHint)
            lightingTest.Items.AddRange({"Original exposure (reference)", "Bloom off (diagnostic)", "Lower exposure (default)"})
            lightingTest.SelectedIndex = 2
            Field(lightingTestBox, "Snow lighting", lightingTest)
            lightingTestBox.Children.Add(New Label With {.Name = "ButtermilkLightingHint", .Text = "Lower exposure preserves snow detail; the abrupt brightness border remains. No track rebuild needed. Original effects return after exit. Comparison choices reset to lower exposure when changing layout or reopening the launcher."})
            installCard.Children.Add(installHint)
            installCard.Children.Add(installButton)
            detail.Children.Add(actions)
            detail.Children.Add(New Label With {.Text = "Turn CUSTOM tracks off to restore your original track, car and race selections."})
            browser.PackList.Describe = Function(pack) pack.Name & "   ·   " & packStatuses.GetValueOrDefault(pack.Id, "") & vbLf & PackDescription(pack)
            For Each pack In catalogue
                packStatuses(pack.Id) = If(pack.External IsNot Nothing, If(pack.Available, "External · Not verified", "Needs attention"), If(pack.Available, If(File.Exists(SafeFiles.Inside(context.GameRoot, TrackPacks.Get(pack.Id).Receipt)), "Installed", "Not installed"), "In development"))
            Next
            currentPack = catalogue.FirstOrDefault(Function(p) p.Id = preferences.SelectedPackId)
            If currentPack Is Nothing Then
                currentPack = New CustomTrackPack(preferences.SelectedPackId, "Unavailable pack", "Your saved pack is not supported by this launcher.", False, Array.Empty(Of Layout)())
                catalogue.Add(currentPack)
                packStatuses(currentPack.Id) = "Unavailable"
            End If
            AddHandler browser.PackList.SelectionChanged, Async Sub() Await SelectPack(TryCast(browser.PackList.SelectedItem, CustomTrackPack))
            For Each choice As ComboBox In {launchMode, cars, opponentCars, raceDifficulty}
                AddHandler choice.SelectionChanged, Sub() RefreshRaceOptions()
            Next
            AddHandler laps.ValueChanged, Sub()
                                              If Not loading AndAlso OneLapPractice AndAlso launchMode.SelectedIndex = 1 Then circuitRaceLaps = laps.Value
                                          End Sub
            AddHandler layouts.SelectionChanged, Sub()
                                                     lightingTest.SelectedIndex = 2
                                                     Dim chosen = TryCast(layouts.SelectedItem, LayoutItem)?.Value
                                                     condition.Text = If(chosen Is Nothing, "Choose a layout", chosen.Discipline & " · " & chosen.Condition)
                                                     If currentPack?.Id = "nordschleife" Then condition.Text = "Standard circuit"
                                                     If currentPack?.Id = "misty-loch" Then condition.Text = "Full circuit · 6.45 km"
                                                     If currentPack?.Id = "spa-francorchamps" Then condition.Text = "Circuit · Daylight"
                                                     RefreshBestTime()
                                                     If Not loading Then LoadLayoutSession()
                                                     RefreshRaceOptions()
                                                     RaiseEvent AvailabilityChanged(Me, EventArgs.Empty)
                                                 End Sub
            AddHandler toggle.Toggled, Async Sub()
                                           SetShown(browser, toggle.IsOn)
                                           preferences.Enabled = toggle.IsOn
                                           RaiseEvent AvailabilityChanged(Me, EventArgs.Empty)
                                           If readyForChanges AndAlso toggle.IsOn Then Await RefreshInstallation()
                                       End Sub
            AddHandler installButton.Click, Async Sub() Await InstallPack()
            AddHandler cancelButton.Click, Sub() CancelOperation()
            AddHandler manage.Click, Sub() OpenMenu(manage, menu)
            AddHandler MenuOption(menu, "Verify installed files").Click, Async Sub() Await RefreshInstallation(True)
            Dim rebuild = MenuOption(menu, "Rebuild from source…")
            AddHandler rebuild.Click, Async Sub() Await InstallPack()
            Dim uninstall = MenuOption(menu, "Uninstall pack…")
            AddHandler uninstall.Click, Async Sub()
                                            If Not currentPack.Available OrElse working OrElse currentPack.External IsNot Nothing Then Return
                                            If Confirm(Me, "Remove " & currentPack.Name & " and its " & currentPack.Layouts.Length & " layouts? Original tracks, saves and other packs will be kept.", "Uninstall " & currentPack.Name, MessageBoxButton.OKCancel, MessageBoxImage.Question) <> MessageBoxResult.OK Then Return
                                            Await Operation(Async Function(token, progress)
                                                                verification.Invalidate(currentPack.Id)
                                                                progress.Report(New TrackProgress(0, "Removing installed pack — please wait for safe completion.", False))
                                                                Await CustomTrackService.UninstallAsync(context, currentPack.Id)
                                                                installationValid = False : hasReceipt = False
                                                                SetStatus("Not installed", currentPack.Name & " removed. Your original tracks are available with CUSTOM tracks off.")
                                                            End Function)
                                        End Sub
            Dim export = MenuOption(menu, "Export pack ZIP…")
            export.Name = "ExportCustomTrack"
            AddHandler export.Click, Sub() PackExportDialog.Export(Me, context, "track", currentPack.Id, currentPack.Name)
            AddHandler menu.Opened, Sub()
                                        SetShown(rebuild, currentPack.External Is Nothing)
                                        SetShown(uninstall, currentPack.External Is Nothing)
                                        export.IsEnabled = Not working AndAlso currentPack.Available AndAlso hasReceipt
                                    End Sub
            AddHandler errorDetails.Click, Sub() Confirm(Me, errorText, currentPack.Name & " — details", MessageBoxButton.OK, MessageBoxImage.Information)
            Children.Add(browser)
            SetShown(browser, False)
            LoadSelection()
            browser.Filters.Restore(preferences.FilterSourceGames, preferences.InstalledTracksOnly)
            RefreshFilterInventory()
            AddHandler browser.Filters.Changed, Sub()
                                                    CaptureSelection()
                                                    preferences.FilterSourceGames = browser.Filters.SourceIds
                                                    preferences.InstalledTracksOnly = browser.Filters.InstalledOnly.IsOn
                                                    ApplyFilters()
                                                End Sub
            toggle.IsOn = preferences.Enabled
            readyForChanges = True
            Dispatcher.BeginInvoke(New Action(Async Sub()
                                                  If Not isClosed AndAlso CustomEnabled Then Await RefreshInstallation()
                                              End Sub))
        End Sub
        Private ReadOnly layoutCaption As Label
        Private ReadOnly conditionCaption As Label
        Private isClosed As Boolean
        Friend Sub Shutdown()
            isClosed = True
            customCars.Shutdown()
            cancellation?.Cancel()
            verification.Dispose()
        End Sub
        Private Sub OpenExternalFolder(kind As String)
            Dim path = SafeFiles.Inside(context.GameRoot, ExternalPacks.RelativeFolder(kind))
            Directory.CreateDirectory(path)
            Process.Start(New ProcessStartInfo(path) With {.UseShellExecute = True})
        End Sub
        ' Installs tracks and cars from chosen or dropped files, then lists them.
        Public Async Function InstallZips(archives As String()) As Task
            If archives.Length = 0 Then Return
            Dim dialog As New ZipInstallWindow(context, archives)
            dialog.Prompt(OwnerOf(Me)) ' Without one, while another page is open, it belongs to the launcher.
            If dialog.Installed.Count > 0 Then Await Reload(dialog.Chosen)
        End Function
        Private Async Function Reload(Optional chosen As CustomCars.PackOffer = Nothing) As Task
            ' The selected track may still be verified.
            While working AndAlso Not isClosed
                Await Task.Delay(100)
            End While
            If isClosed Then Return
            Try
                CaptureSelection()
                If chosen?.Kind = "track" Then preferences.SelectedPackId = chosen.Id
                TrackPacks.DiscoverExternal(context.GameRoot, BuildInfo.Version)
                For Each pack In catalogue : verification.Invalidate(pack.Id) : Next
                catalogue.Clear() : catalogue.AddRange(CustomTrackCatalog.Packs)
                currentPack = catalogue.FirstOrDefault(Function(p) p.Id = preferences.SelectedPackId)
                If currentPack Is Nothing Then
                    currentPack = New CustomTrackPack(preferences.SelectedPackId, "Unavailable pack", "Your saved pack was removed. Choose another pack or restore its folder.", False, Array.Empty(Of Layout)())
                    catalogue.Add(currentPack)
                End If
                For Each pack In catalogue : packStatuses(pack.Id) = If(pack.External IsNot Nothing, If(pack.Available, "External · Not verified", "Needs attention"), "Not verified") : Next
                LoadSelection() : RefreshFilterInventory()
                CustomCarService.Notify(context)
                If chosen IsNot Nothing Then
                    RaiseEvent PackChosen(Me, chosen)
                    If chosen.Kind = "car" Then CustomCarService.SelectCar(context, chosen.Id)
                End If
                If chosen?.Kind = "track" Then
                    If Not browser.SelectionVisible Then browser.Filters.ShowAll()
                    Dim scrolling = Dispatcher.BeginInvoke(Threading.DispatcherPriority.ContextIdle, Sub() browser.PackList.ScrollIntoView(currentPack))
                    If Not CustomEnabled Then
                        toggle.IsOn = True ' Also verifies it.
                        Return
                    End If
                End If
                If CustomEnabled AndAlso currentPack.Available Then Await RefreshInstallation(True)
            Catch ex As Exception
                Confirm(Me, ex.Message, "Refresh custom tracks", MessageBoxButton.OK, MessageBoxImage.Warning)
            End Try
        End Function
        Private Async Function SelectPack(pack As CustomTrackPack) As Task
            If loading OrElse working OrElse pack Is Nothing OrElse pack Is currentPack Then Return
            CaptureSelection() : currentPack = pack : preferences.SelectedPackId = pack.Id
            LoadSelection()
            ApplyFilters()
            If readyForChanges AndAlso CustomEnabled Then Await RefreshInstallation()
        End Function
        Private Sub LoadSelection()
            loading = True
            Try
                browser.PackList.SelectedItem = currentPack
                title.Text = currentPack.Name : description.Text = currentPack.Description
                Dim conditions = currentPack.Id = "nordschleife" OrElse currentPack.Id = "misty-loch"
                layoutCaption.Text = If(conditions, "Conditions", "Layout")
                conditionCaption.Text = If(conditions, "Layout", "Conditions")
                installHint.Text = If(currentPack.Available, "Build this pack from your own " & TrackPacks.Get(currentPack.Id).SourceName & " files. Select a detected installation or browse to its folder. Installed tracks work offline.", "This saved pack is unavailable.")
                installationValid = False : raceReady = False : installedReceipt = Nothing : hasReceipt = False : errorText = "" : installedLayouts.Clear()
                Dim selected = preferences.ForPack(currentPack.Id)
                circuitRaceLaps = Math.Clamp(selected.Laps, 1, 20)
                layouts.Items.Clear()
                For Each trackLayout In currentPack.Layouts
                    layouts.Items.Add(New LayoutItem(trackLayout, conditions, ExternalConditions))
                Next
                layouts.SelectedItem = layouts.Items.Cast(Of LayoutItem).FirstOrDefault(Function(item) item.Value.Id = selected.LayoutId)
                launchMode.Items.Clear()
                launchMode.Items.Add("Direct practice")
                If currentPack.Available AndAlso TrackPacks.Get(currentPack.Id).Modes.Contains("desktop-race") Then launchMode.Items.Add("Grid race")
                Dim dualStart = currentPack.Available AndAlso layouts.SelectedItem IsNot Nothing AndAlso
                    TrackPacks.Get(currentPack.Id).SupportsStaggered(selected.LayoutId) AndAlso TrackPacks.Get(currentPack.Id).SupportsGridRace(selected.LayoutId)
                If dualStart Then launchMode.Items.Add("Grid race")
                launchMode.SelectedIndex = If(selected.LaunchMode = "race", If(launchMode.Items.Count = 1, -1, If(dualStart AndAlso selected.RaceStart = "grid", 2, 1)), 0)
                customCars.SetStockSelection("custom/" & currentPack.Id, selected.CarCode)
                customCars.Grades.Value = selected.CarGrade
                raceDifficulty.SelectedIndex = Math.Clamp(selected.RaceDifficulty, -1, 5) + 1
                opponentCars.SelectedIndex = Array.IndexOf({"same", "mixed", "class"}, selected.OpponentCars)
                opponents.Maximum = 7 : fullGridOpponents = Math.Clamp(selected.Opponents, 1, 7)
                opponents.Value = fullGridOpponents : laps.Value = If(OneLapPractice AndAlso launchMode.SelectedIndex <> 1, 1, circuitRaceLaps)
                status.Text = If(currentPack.Available, "Choose Build and install to prepare this pack.", If(currentPack.Id = "smelter", "In development · Gameplay validation pending", "Unavailable in this launcher"))
                unavailable.Text = If(currentPack.External IsNot Nothing, currentPack.External.Problem, If(currentPack.Id = "smelter", "Smelter is unavailable in this launcher.", "Choose an available pack from the list. Your saved selection has been kept."))
            Finally
                loading = False
            End Try
            LoadLayoutSession() : RefreshRaceOptions() : RefreshBestTime() : RenderState()
        End Sub
        Private Sub LoadLayoutSession()
            If currentPack Is Nothing OrElse Not currentPack.Available OrElse layouts.SelectedItem Is Nothing Then Return
            Dim pack = TrackPacks.Get(currentPack.Id), id = DirectCast(layouts.SelectedItem, LayoutItem).Value.Id
            If opponents.Maximum > 1 Then fullGridOpponents = opponents.Value
            opponents.Maximum = Math.Max(1, pack.MaximumOpponents(id, SelectedRaceStart))
            opponents.Value = Math.Min(fullGridOpponents, opponents.Maximum)
        End Sub
        Private Sub CaptureSelection()
            If currentPack Is Nothing OrElse Not currentPack.Available Then Return
            Dim selected = preferences.ForPack(currentPack.Id)
            If layouts.SelectedItem IsNot Nothing Then selected.LayoutId = DirectCast(layouts.SelectedItem, LayoutItem).Value.Id
            If launchMode.SelectedIndex >= 0 Then selected.LaunchMode = If(launchMode.SelectedIndex = 0, "practice", "race")
            If launchMode.SelectedIndex > 0 Then selected.RaceStart = SelectedRaceStart
            If cars.SelectedItem IsNot Nothing Then selected.CarCode = If(customCars.CustomEnabled, customCars.StockSelection, DirectCast(cars.SelectedItem, PracticeCar).Code)
            selected.CarGrade = customCars.Grades.Value
            If opponentCars.SelectedIndex >= 0 Then selected.OpponentCars = {"same", "mixed", "class"}(opponentCars.SelectedIndex)
            selected.RaceDifficulty = raceDifficulty.SelectedIndex - 1
            selected.Opponents = If(opponents.Maximum = 1, fullGridOpponents, opponents.Value) : selected.Laps = If(OneLapPractice, circuitRaceLaps, laps.Value)
            selected.PostProcessTest = If(ButtermilkPostProcess.Supports(selected.LayoutId), {"normal", "bloom-off", "lower-exposure"}(Math.Max(0, lightingTest.SelectedIndex)), "normal")
        End Sub
        Public Sub Save()
            CaptureSelection() : preferences.Save(context)
        End Sub
        Private Sub RefreshFilterInventory()
            catalogueInstalled.Clear()
            For Each pack In catalogue.Where(Function(p) p.External IsNot Nothing AndAlso Not p.Available)
                catalogueInstalled(pack.Id) = Nothing
            Next
            For Each pack In catalogue.Where(Function(p) p.Available)
                Dim definition = TrackPacks.Get(pack.Id)
                If Not File.Exists(SafeFiles.Inside(context.GameRoot, definition.Receipt)) Then Continue For
                Try
                    ' Read the receipt only. Filtering must not rehash gigabytes of track files.
                    catalogueInstalled(pack.Id) = definition.Read(context.GameRoot, False).Sessions.Select(Function(s) s.LayoutId).ToHashSet(StringComparer.Ordinal)
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is System.Text.Json.JsonException
                    ' A damaged receipt is still an installation that the user can repair.
                    catalogueInstalled(pack.Id) = Nothing
                    packStatuses(pack.Id) = "Needs attention"
                End Try
            Next
            browser.Filters.SetInstalledSources(catalogue.Where(Function(p) catalogueInstalled.ContainsKey(p.Id)).Select(Function(p) p.SourceGame))
            ApplyFilters()
        End Sub
        Private Sub ApplyFilters()
            Dim visible = catalogue.Where(Function(p) browser.Filters.Includes(p, catalogueInstalled.ContainsKey(p.Id))).ToArray()
            Dim selectedLayout = If(TryCast(layouts.SelectedItem, LayoutItem)?.Value.Id, preferences.ForPack(currentPack.Id).LayoutId)
            loading = True
            Try
                If Not browser.PackList.Items.Cast(Of CustomTrackPack).SequenceEqual(visible) Then browser.PackList.SetTracks(visible)
                browser.PackList.SelectedItem = currentPack
                browser.SelectionVisible = visible.Contains(currentPack)
                browser.PackList.Groups.Choose(If(browser.SelectionVisible, currentPack, Nothing))
                browser.EmptyMessage.Text = If(visible.Length = 0, "No tracks match these filters.", "Your selected track is hidden. Choose a track or show all tracks.")
                Dim installed As HashSet(Of String) = Nothing
                catalogueInstalled.TryGetValue(currentPack.Id, installed)
                Dim visibleLayouts = currentPack.Layouts.Where(Function(l) Not browser.Filters.InstalledOnly.IsOn OrElse installed Is Nothing OrElse installed.Contains(l.Id)).ToArray()
                If Not layouts.Items.Cast(Of LayoutItem).Select(Function(item) item.Value).SequenceEqual(visibleLayouts) Then
                    Dim lighting = lightingTest.SelectedIndex
                    layouts.Items.Clear()
                    For Each trackLayout In visibleLayouts
                        layouts.Items.Add(New LayoutItem(trackLayout, currentPack.Id = "nordschleife" OrElse currentPack.Id = "misty-loch", ExternalConditions))
                    Next
                    layouts.SelectedItem = layouts.Items.Cast(Of LayoutItem).FirstOrDefault(Function(item) item.Value.Id = selectedLayout)
                    lightingTest.SelectedIndex = lighting
                End If
                For i = 0 To layouts.Items.Count - 1
                    Dim item = DirectCast(layouts.Items(i), LayoutItem)
                    Dim session = installedReceipt?.Sessions.FirstOrDefault(Function(s) s.LayoutId = item.Value.Id)
                    Dim quality = If(currentPack.Id = "pikes-peak" AndAlso session IsNot Nothing, " · " & If(session?.PerformanceAssets, "Performance", "Standard"), "")
                    If item.AssetQuality <> quality Then
                        item.AssetQuality = quality
                        layouts.Items.Refresh()
                    End If
                Next
            Finally
                loading = False
            End Try
            RefreshRaceOptions() : RenderState()
        End Sub
        Public Sub RefreshBestTime()
            Dim layoutId = TryCast(layouts.SelectedItem, LayoutItem)?.Value.Id, carCode = TryCast(cars.SelectedItem, PracticeCar)?.Code
            bestTimes.IsEnabled = layoutId IsNot Nothing
            Dim text = ""
            If CustomEnabled AndAlso currentPack IsNot Nothing AndAlso currentPack.Available AndAlso layoutId IsNot Nothing Then
                Try
                    If customCars IsNot Nothing AndAlso customCars.CustomEnabled Then carCode = Global.DiRT2VR.CustomCarService.SelectedCode(context)
                    If carCode IsNot Nothing Then text = BestLapStore.Summary(context, layoutId, carCode, installedReceipt)
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                    text = ""
                End Try
            End If
            If bestTime.Text <> text Then bestTime.Text = text
            SetShown(bestTime, text <> "")
        End Sub
        Private ReadOnly Property OneLapPractice As Boolean
            Get
                Return currentPack?.Id = "nordschleife" OrElse currentPack?.Id = "misty-loch"
            End Get
        End Property
        Private ReadOnly Property SelectedRaceStart As String
            Get
                If launchMode.SelectedIndex = 2 Then Return "grid"
                Dim chosen = TryCast(layouts.SelectedItem, LayoutItem)?.Value
                If chosen IsNot Nothing AndAlso currentPack IsNot Nothing AndAlso currentPack.Available AndAlso TrackPacks.Get(currentPack.Id).SupportsStaggered(chosen.Id) Then Return "staggered"
                Return "grid"
            End Get
        End Property
        Private Sub RefreshRaceOptions()
            If loading Then Return
            Dim chosen = TryCast(layouts.SelectedItem, LayoutItem)?.Value
            Dim staggered = chosen IsNot Nothing AndAlso currentPack IsNot Nothing AndAlso currentPack.Available AndAlso TrackPacks.Get(currentPack.Id).SupportsStaggered(chosen.Id)
            Dim dualStart = staggered AndAlso TrackPacks.Get(currentPack.Id).SupportsGridRace(chosen.Id)
            loading = True
            Try
                If dualStart AndAlso launchMode.Items.Count = 2 Then launchMode.Items.Add("Grid race")
                If Not dualStart AndAlso launchMode.Items.Count = 3 Then
                    If launchMode.SelectedIndex = 2 Then launchMode.SelectedIndex = 1
                    launchMode.Items.RemoveAt(2)
                End If
            Finally
                loading = False
            End Try
            If launchMode.Items.Count > 1 Then
                Dim label = If(staggered, "Rally (staggered)", "Grid race")
                Relabel(launchMode, 1, label)
            End If
            raceReady = installedReceipt IsNot Nothing AndAlso currentPack IsNot Nothing AndAlso TrackPacks.Get(currentPack.Id).SupportsRace(installedReceipt, chosen?.Id)
            If ButtermilkPostProcess.Supports(chosen?.Id) Then
                If Not setup.Children.Contains(lightingTestBox) Then
                    setup.Children.Insert(1, lightingTestBox)
                End If
            Else
                setup.Children.Remove(lightingTestBox)
            End If
            Dim soloOnly = currentPack IsNot Nothing AndAlso currentPack.Available AndAlso Not TrackPacks.Get(currentPack.Id).Modes.Contains("desktop-race")
            If soloOnly AndAlso launchMode.SelectedIndex <> 0 Then launchMode.SelectedIndex = 0
            launchMode.IsEnabled = Not soloOnly
            LoadLayoutSession()
            Dim race = launchMode.SelectedIndex > 0
            Dim pointToPoint = chosen IsNot Nothing AndAlso Not chosen.Circuit
            laps.IsEnabled = Not pointToPoint AndAlso (Not OneLapPractice OrElse race)
            If pointToPoint Then laps.Value = 1
            If OneLapPractice AndAlso Not loading Then laps.Value = If(race, circuitRaceLaps, 1)
            modeHint.Text = If(OneLapPractice, "Desktop and VR · " & If(race, "1–20 laps", "One lap") & " · VR and AI races are experimental", "Desktop and VR · AI races are experimental · LAN unavailable")
            If pointToPoint Then modeHint.Text = "One complete run · AI races and VR depend on the selected pack · LAN unavailable"
            If currentPack.External IsNot Nothing AndAlso currentPack.Available Then modeHint.Text = "External · " & String.Join(", ", TrackPacks.Get(currentPack.Id).Modes.Select(Function(mode) mode.Replace("desktop-", "Desktop ").Replace("vr-", "VR ").Replace("solo", "Practice").Replace("race", "Race"))) & If(currentPack.External.Manifest.Replay, " · Full Replay supported by author", " · Turn full-race recording off")
            If race AndAlso SelectedRaceStart = "staggered" Then modeHint.Text &= " · Staggered starts with individual stage times"
            If race AndAlso SelectedRaceStart = "grid" Then modeHint.Text &= " · Simultaneous grid start"
            If race Then modeHint.Text &= " · Best times are saved in Direct practice"
            If chosen?.Discipline = "Head-to-head" Then modeHint.Text = "Two-car grid: one AI opponent. Race timing on these separate-lane courses needs testing; knockout Head-to-head rules are unavailable."
            If customCars IsNot Nothing AndAlso customCars.CustomEnabled AndAlso CustomCarPreferences.Load(context).SelectedId = Global.DiRT2VR.CustomCars.CarPack.Code Then modeHint.Text = "Ferrari F2004: Direct practice and Race on compatible tracks · Desktop and VR · AI handling is experimental."
            If currentPack?.Id = "spa-francorchamps" Then modeHint.Text = "Desktop and VR · 1–20 laps · VR and AI races are experimental"
            raceDifficulty.IsEnabled = race
            opponents.IsEnabled = race AndAlso opponents.Maximum > 1 : opponentCars.IsEnabled = race
            Dim vehicle = TryCast(cars.SelectedItem, PracticeCar)
            opponentHint.Text = If(Not race, "Solo practice. Your race settings are kept for later.", If(opponentCars.SelectedIndex = 2,
                "Opponent class: " & If(vehicle?.ClassName, "Select a car"), If(opponentCars.SelectedIndex = 1, "Mixed: all installed classes.", "All opponents use the same car as the driver.")))
            RefreshRebuildNotice()
            If Not loading Then RaiseEvent AvailabilityChanged(Me, EventArgs.Empty)
        End Sub
        Private Sub RefreshRebuildNotice()
            Dim chosen = TryCast(layouts.SelectedItem, LayoutItem)?.Value
            Dim missingLayout = chosen IsNot Nothing AndAlso Not installedLayouts.Contains(chosen.Id)
            Dim required = installationValid AndAlso Not working AndAlso chosen IsNot Nothing AndAlso
                (missingLayout OrElse (launchMode.SelectedIndex > 0 AndAlso Not raceReady))
            rebuildNotice.SetResourceReference(TextBlock.ForegroundProperty, If(required, "Warn", "Ink"))
            If required Then
                rebuildNotice.Text = "Rebuild required — " & If(missingLayout, "layout not installed", "race unavailable") & vbCrLf &
                    "Choose Manage → Rebuild from source" & If(missingLayout, " to install this layout.", " to update AI driving paths.")
                If Not detail.Children.Contains(rebuildCard) Then
                    detail.Children.Insert(detail.Children.IndexOf(body), rebuildCard)
                End If
            Else
                detail.Children.Remove(rebuildCard)
            End If
        End Sub
        Private Sub RenderState()
            RefreshRebuildNotice()
            Dim content As Control = If(Not currentPack.Available, CType(unavailable, Control), If(installationValid, CType(setup, Control), installCard))
            If Not body.Children.Contains(content) Then
                body.Children.Clear() : body.Children.Add(content)
            End If
            actions.Children.Clear()
            If hasReceipt Then actions.Children.Add(manage)
            If working AndAlso Not workActions.Children.Contains(cancelButton) Then workActions.Children.Add(cancelButton)
            If Not working Then workActions.Children.Remove(cancelButton)
            If errorText <> "" Then actions.Children.Add(errorDetails)
            If working AndAlso Not workActions.Children.Contains(progressBar) Then workActions.Children.Add(progressBar)
            If Not working Then workActions.Children.Remove(progressBar)
            toggle.IsEnabled = Not working : browser.PackList.IsEnabled = Not working
            browser.Filters.IsEnabled = Not working
            setup.IsEnabled = Not working : installButton.IsEnabled = Not working : manage.IsEnabled = Not working
            SetShown(installButton, currentPack.External Is Nothing)
            RaiseEvent AvailabilityChanged(Me, EventArgs.Empty)
        End Sub
        Private Sub SetStatus(packStatus As String, message As String)
            packStatuses(currentPack.Id) = packStatus
            status.Text = message
            browser.PackList.Items.Refresh()
        End Sub
        Public Sub CancelOperation()
            If Not working OrElse Not cancelButton.IsEnabled Then Return
            cancelButton.IsEnabled = False : cancellation?.Cancel()
            status.Text = "Stopping safely… Your installed tracks will be kept."
        End Sub
        Private Async Function RefreshInstallation(Optional force As Boolean = False) As Task
            If working OrElse Not currentPack.Available Then Return
            If force OrElse CustomTrackService.RecoveryPending(context) Then verification.Invalidate(currentPack.Id)
            Dim cached = verification.TryGet(currentPack.Id)
            If cached IsNot Nothing Then
                ApplyVerifiedReceipt(cached) : RenderState() : Return
            End If
            Await Operation(Async Function(token, progress)
                                installationValid = False : raceReady = False : installedReceipt = Nothing
                                hasReceipt = File.Exists(SafeFiles.Inside(context.GameRoot, TrackPacks.Get(currentPack.Id).Receipt))
                                If Not hasReceipt Then
                                    SetStatus("Not installed", "Not installed · Build once from your own " & TrackPacks.Get(currentPack.Id).SourceName & " files.")
                                    Return
                                End If
                                SetStatus("Checking…", "Checking installed " & currentPack.Name & " files…")
                                Dim receipt = Await Task.Run(Function() verification.Read(TrackPacks.Get(currentPack.Id), token), token)
                                ApplyVerifiedReceipt(receipt)
                            End Function)
        End Function
        Private Sub ApplyVerifiedReceipt(receipt As PackReceipt)
            errorText = ""
            hasReceipt = True : installationValid = True : installedReceipt = receipt : raceReady = TrackPacks.Get(currentPack.Id).SupportsRace(receipt, preferences.ForPack(currentPack.Id).LayoutId)
            installedLayouts = receipt.Sessions.Select(Function(s) s.LayoutId).ToHashSet(StringComparer.Ordinal)
            SetStatus("Installed · Ready offline", receipt.Sessions.Length.ToString() & " of " & currentPack.Layouts.Length.ToString() & " layouts installed · Ready offline")
            If currentPack.Id = "misty-loch" OrElse currentPack.Id = "nordschleife" Then status.Text &= " · " & If(receipt.HighQualityAssets, "High quality assets", "Standard assets")
            If currentPack.External IsNot Nothing Then status.Text &= " · External pack; author-declared modes"
            If Not raceReady AndAlso currentPack.Id = AspenPack.Id Then status.Text &= ". Rebuild from source to enable AI races."
            If layouts.SelectedItem Is Nothing Then status.Text &= ". Your saved layout is unavailable; choose a layout."
            If cars.SelectedItem Is Nothing Then status.Text &= ". Your saved car is unavailable; choose an installed car."
            RefreshRaceOptions()
        End Sub
        Private Async Function InstallPack() As Task
            If working OrElse Not currentPack.Available OrElse currentPack.External IsNot Nothing Then Return
            CaptureSelection()
            Await Operation(Async Function(token, progress)
                                context.RequireClosed()
                                Dim offer = CustomTrackService.Profile(currentPack.Id), selected = preferences.ForPack(currentPack.Id)
                                Dim picker As New TrackBuildWindow(selected.SourceFolder, CustomTrackService.SourceFolders(currentPack.Id), offer, selected.BuildLayoutIds, installedReceipt, selected.HighQualityAssets, selected.PerformanceAssets)
                                If Not picker.Prompt(Me) Then Return
                                selected.SourceFolder = picker.SourceFolder : selected.BuildLayoutIds = picker.SelectedLayoutIds : selected.HighQualityAssets = picker.HighQualityAssets : selected.PerformanceAssets = picker.PerformanceAssets : preferences.Save(context)
                                SetStatus("Building…", "Building " & selected.BuildLayoutIds.Length.ToString() & " selected " & currentPack.Name & " layouts…")
                                verification.Invalidate(currentPack.Id)
                                Await CustomTrackService.InstallAsync(context, offer, selected.SourceFolder, progress, token, selected.BuildLayoutIds, selected.HighQualityAssets, selected.PerformanceAssets)
                                ' InstallAsync has committed successfully; a late stop must not misreport it as cancelled.
                                installedReceipt = Await Task.Run(Function() verification.Read(TrackPacks.Get(currentPack.Id), CancellationToken.None))
                                installationValid = True : hasReceipt = True
                                installedLayouts = installedReceipt.Sessions.Select(Function(s) s.LayoutId).ToHashSet(StringComparer.Ordinal) : RefreshRaceOptions()
                                SetStatus("Installed · Ready offline", selected.BuildLayoutIds.Length.ToString() & " layouts built · " & installedLayouts.Count.ToString() & " of " & offer.Layouts.Length.ToString() & " installed. Choose a layout, then Launch.")
                                If currentPack.Id = "misty-loch" OrElse currentPack.Id = "nordschleife" Then status.Text &= " · " & If(installedReceipt.HighQualityAssets, "High quality assets", "Standard assets")
                            End Function)
        End Function
        Private Async Function Operation(action As Func(Of CancellationToken, IProgress(Of TrackProgress), Task)) As Task
            If working Then Return
            working = True : errorText = "" : progressBar.Value = 0
            cancellation = New CancellationTokenSource() : cancelButton.IsEnabled = True : RenderState()
            Dim operationCancellation = cancellation
            Try
                Dim progress As New Progress(Of TrackProgress)(Sub(value)
                                                                   If IsClosed OrElse Not working OrElse cancellation IsNot operationCancellation Then Return
                                                                   cancelButton.IsEnabled = value.CanCancel AndAlso Not operationCancellation.IsCancellationRequested
                                                                   If operationCancellation.IsCancellationRequested AndAlso value.CanCancel Then Return
                                                                   progressBar.Value = Math.Clamp(value.Percent, 0, 100) : status.Text = value.Message
                                                               End Sub)
                Await action(cancellation.Token, progress)
            Catch ex As OperationCanceledException
                SetStatus(If(installationValid, "Installed · Ready offline", "Not verified"), "Cancelled. Existing tracks are kept. You can verify or build again.")
            Catch ex As Exception
                errorText = ex.Message
                SetStatus(If(installationValid, "Installed · Build failed", "Needs attention"), If(installationValid, "Build failed; your installed pack is still available. ", "This pack could not be verified or built. ") & "Check Details for the affected file and remedy.")
            Finally
                cancellation.Dispose() : cancellation = Nothing : working = False
                If Not IsClosed Then RefreshFilterInventory()
            End Try
        End Function
        Private Shared Function PackDescription(pack As CustomTrackPack) As String
            Dim subtitle = If(pack.External IsNot Nothing, "External · " & If(pack.Available, pack.Layouts.Length & " layouts", "Needs attention"), If(pack.Id = "nordschleife", "Standard circuit · 20.7 km", If(pack.Id = "mizu-mountain", "Point-to-point · 10.4 km · Race and VR", If(pack.Id = "misty-loch", "Full circuit · 6.45 km · Race and VR", If(pack.Available, pack.Layouts.Length & " layouts · Race and VR", "Saved selection")))))
            If pack.Id = "spa-francorchamps" Then subtitle = "GP circuit · 7 km · Race and VR"
            Return subtitle
        End Function
    End Class

    Friend Class CustomTrackBrowser
        Inherits StackPanel
        Public ReadOnly Filters As New CustomTrackFilters()
        ' Tracks under collapsible headings, which Theme.xaml draws. The up and down keys also
        ' stop at the headings; Space, Enter, Left and Right collapse or expand them.
        Friend Class PackListBox
            Inherits ListBox
            Private Class ByGroup
                Inherits GroupDescription
                Private ReadOnly groups As CustomTrackGroups
                Public Sub New(value As CustomTrackGroups)
                    groups = value
                End Sub
                Public Overrides Function GroupNameFromItem(item As Object, level As Integer, culture As Globalization.CultureInfo) As Object
                    Return groups.Find(DirectCast(item, CustomTrackPack))
                End Function
            End Class
            Public ReadOnly Groups As New CustomTrackGroups
            Public Property Describe As Func(Of CustomTrackPack, String)
            Public Sub New()
                SetResourceReference(StyleProperty, GetType(ListBox))
                ScrollViewer.SetHorizontalScrollBarVisibility(Me, ScrollBarVisibility.Disabled)
                ScrollViewer.SetCanContentScroll(Me, False) ' By pixel; by item would jump a whole group.
                IsSynchronizedWithCurrentItem = False
                GroupStyle.Add(New GroupStyle())
            End Sub
            Public Sub SetTracks(packs As CustomTrackPack())
                Dim view As New ListCollectionView(packs)
                view.GroupDescriptions.Add(New ByGroup(Groups))
                ItemsSource = view
            End Sub
            Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
                Dim heading = TryCast(TryCast(TryCast(e.OriginalSource, FrameworkElement)?.DataContext, CollectionViewGroup)?.Name, CustomTrackGroup)
                If heading IsNot Nothing AndAlso {Key.Enter, Key.Left, Key.Right}.Contains(e.Key) Then
                    heading.Collapsed = If(e.Key = Key.Enter, Not heading.Collapsed, e.Key = Key.Left)
                    e.Handled = True
                Else
                    MyBase.OnKeyDown(e)
                End If
            End Sub
            Protected Overrides Sub PrepareContainerForItemOverride(element As DependencyObject, item As Object)
                MyBase.PrepareContainerForItemOverride(element, item)
                DirectCast(element, ListBoxItem).Content = New Label With {.Text = Describe(DirectCast(item, CustomTrackPack))}
            End Sub
        End Class

        Public ReadOnly PackList As New PackListBox With {.Name = "CustomPacks", .MaxHeight = 440}
        Public ReadOnly Detail As New StackPanel()
        Public ReadOnly EmptyMessage As New Label()
        Public Sub New()
            Dim columns As New Columns()
            columns.Left.Children.Add(PackList)
            columns.Right.Children.AddRange({Detail, EmptyMessage})
            Children.AddRange({Filters, columns})
        End Sub
        Public Property SelectionVisible As Boolean
            Get
                Return Detail.Visibility = Visibility.Visible
            End Get
            Set(value As Boolean)
                SetShown(Detail, value)
                SetShown(EmptyMessage, Not value)
            End Set
        End Property
    End Class
End Namespace
