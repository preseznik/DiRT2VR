Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag

Namespace Wpf
    Public Class RoadSheenControl
        Inherits StackPanel
        Private ReadOnly trackDefault As CheckBox
        Private ReadOnly strength As Modern.ValueSlider
        Private ReadOnly support As New Label
        Private supported As Boolean
        Public Sub New(prefix As String)
            Name = prefix & "RoadSheen" : Margin = New Thickness(0)
            trackDefault = New CheckBox With {.Text = "Use track default", .Name = prefix & "RoadSheenDefault", .IsOn = True}
            strength = New Modern.ValueSlider(prefix & "RoadSheenStrength", 0, 100, 25, "%") With {.IsEnabled = False}
            support.Name = prefix & "RoadSheenSupport"
            Children.AddRange({trackDefault, strength, support})
            AddHandler trackDefault.Toggled, Sub() strength.IsEnabled = supported AndAlso Not trackDefault.IsOn
            SetTrack(Nothing)
        End Sub
        Public Property UseTrackDefault As Boolean
            Get
                Return trackDefault.IsOn
            End Get
            Set(value As Boolean)
                trackDefault.IsOn = value
            End Set
        End Property
        Public Property Percent As Integer
            Get
                Return strength.Value
            End Get
            Set(value As Integer)
                strength.Value = value
            End Set
        End Property
        Public Sub SetTrack(layout As String)
            supported = Nordschleife.RoadSheen.Supports(layout)
            strength.IsEnabled = supported AndAlso Not trackDefault.IsOn
            support.Text = If(supported, "Selected track supports road sheen. Applies next launch.",
                If(layout Is Nothing, "Select a track or replay. Nordschleife and Misty Loch are supported.", "Selected track has no road sheen control. Nordschleife and Misty Loch are supported."))
        End Sub
    End Class

    Friend Class SeatModePicker
        Inherits WrapPanel
        Public Event ValueChanged As EventHandler
        Private ReadOnly vr As New RadioButton With {.Name = "SeatModeVr", .Content = "VR", .IsChecked = True}
        Private ReadOnly desktopButton As New RadioButton With {.Name = "SeatModeDesktop", .Content = "Desktop"}
        Public Sub New()
            For Each optionButton In {vr, desktopButton}
                optionButton.SetResourceReference(StyleProperty, "Segment")
                Children.Add(optionButton)
                AddHandler optionButton.[Checked], Sub() RaiseEvent ValueChanged(Me, EventArgs.Empty)
            Next
        End Sub
        Public Property Desktop As Boolean
            Get
                Return desktopButton.IsChecked.GetValueOrDefault()
            End Get
            Set(value As Boolean)
                If value Then desktopButton.IsChecked = True Else vr.IsChecked = True
            End Set
        End Property
    End Class

    Partial Public Class LauncherWindow
        ' One mode's saved positions plus the edits not yet saved.
        Private Class SeatTarget
            Public ReadOnly Desktop As Boolean
            Public Positions As SeatPositions
            Public ReadOnly Edited As New HashSet(Of String)
            Public UniversalEdited As Boolean
            Public ModeEdited As Boolean
            Public Sub New(context As InstallContext, desktopMode As Boolean)
                Desktop = desktopMode : Positions = SeatPositions.Load(context, Desktop)
            End Sub
            Public ReadOnly Property Dirty As Boolean
                Get
                    Return Edited.Count > 0 OrElse UniversalEdited OrElse ModeEdited
                End Get
            End Property
            Public Sub Reload(context As InstallContext)
                Positions = SeatPositions.Load(context, Desktop)
            End Sub
            Public Sub Save(context As InstallContext)
                If Not Dirty Then Return
                Dim latest = SeatPositions.Load(context, Desktop)
                For Each code In Edited
                    latest.Cars(code) = Positions.GetPosition(code)
                Next
                If UniversalEdited Then latest.Universal = Positions.Universal.Copy()
                If ModeEdited Then latest.UseUniversal = Positions.UseUniversal
                latest.Save(context, Desktop) : Positions = latest : Edited.Clear()
                UniversalEdited = False : ModeEdited = False
            End Sub
        End Class
        Private ReadOnly seatMode As New SeatModePicker With {.Name = "SeatMode"}
        Private ReadOnly seatCar As ComboBox = Choice("SeatCar")
        Private ReadOnly seatHeight As New Modern.ValueSlider("SeatHeight", -100, 100, 0, " cm", 2D)
        Private ReadOnly seatDepth As New Modern.ValueSlider("SeatDepth", -100, 100, 0, " cm", 2D)
        Private ReadOnly seatSide As New Modern.ValueSlider("SeatSideways", -100, 100, 0, " cm", 2D)
        Private ReadOnly desktopCockpitFov As New Modern.ValueSlider("DesktopCockpitFov", DesktopSeatTransaction.MinimumFov, DesktopSeatTransaction.MaximumFov, DesktopSeatTransaction.GameFov,
            valueLabels:=Enumerable.Range(DesktopSeatTransaction.MinimumFov, DesktopSeatTransaction.MaximumFov - DesktopSeatTransaction.MinimumFov + 1).Select(Function(v) v & "°" & If(v = DesktopSeatTransaction.GameFov, " (game)", "")).ToArray())
        Private ReadOnly universalSeat As New CheckBox With {.Text = "Use universal seat position", .Name = "UseUniversalSeat"}
        Private seatTargets As SeatTarget()
        Private activeSeat As SeatTarget
        Private loadingSeat As Boolean
        Private fovEdited As Boolean
        Private seatWasBusy As Boolean
        Private ReadOnly seatKeyButtons As Button() = Enumerable.Range(0, 7).Select(Function(i) New Button).ToArray()
        Private Function Shortcut(action As Integer) As SeatKey
            If action = 0 Then Return New SeatKey With {.Key = settings.ToggleKey, .Modifiers = settings.ToggleModifiers}
            If action = 1 Then Return New SeatKey With {.Key = settings.RecenterKey, .Modifiers = settings.RecenterModifiers}
            Return settings.SeatKeys(action - 2)
        End Function
        Private Sub AssignShortcut(action As Integer, key As Integer, modifiers As Integer)
            If action = 0 Then
                settings.ToggleKey = key : settings.ToggleModifiers = modifiers
            ElseIf action = 1 Then
                settings.RecenterKey = key : settings.RecenterModifiers = modifiers
            Else
                settings.SeatKeys(action - 2) = New SeatKey With {.Key = key, .Modifiers = modifiers}
            End If
        End Sub
        Private Function ShortcutButton(action As Integer) As Button
            Return If(action = 0, toggleButton, If(action = 1, recenterButton, seatKeyButtons(action - 2)))
        End Function
        Private Sub BuildSeatSettings(parent As Panel)
            seatTargets = {New SeatTarget(context, False), New SeatTarget(context, True)}
            activeSeat = seatTargets(0)
            Dim section = Views.Section(parent, "Cockpit seat (Experimental)")
            Field(section, "Positions for", seatMode)
            Tip(seatMode, "VR and desktop keep separate seat positions. Choose which ones the settings below edit.")
            universalSeat.IsOn = activeSeat.Positions.UseUniversal
            section.Children.Add(universalSeat)
            Tip(universalSeat, "Use one seat position for all cars in the selected mode. Your per-car positions are kept for when you turn this off. Save and relaunch to apply.")
            AddHandler universalSeat.Toggled, Sub()
                                                  If loadingSeat OrElse busy Then Return
                                                  activeSeat.Positions.UseUniversal = universalSeat.IsOn
                                                  activeSeat.ModeEdited = True
                                                  LoadSeatSelection()
                                              End Sub
            seatCar.Items.AddRange(RaceCatalog.Current.Cars.Cast(Of Object).ToArray())
            Field(section, "Car", seatCar)
            Tip(seatCar, "Choose the car whose saved seat position you want to adjust. The game selects its actual car automatically while driving.")
            Field(section, "Height", seatHeight) : Field(section, "Forward / back", seatDepth) : Field(section, "Left / right", seatSide)
            Tip(seatHeight, "Raise or lower the seat for the selected mode. In VR you can also adjust it with Tab. Desktop positions are not applied to LAN games.")
            Tip(seatDepth, "Positive moves you toward the dashboard. This does not change world scale.")
            Tip(seatSide, "Positive moves your seat to the right. Edits the shared position when universal mode is on.")
            Dim reset As New Button With {.Text = "Reset seat position", .Name = "ResetSeat"}
            AddHandler reset.Click, Sub()
                                        If busy Then Return
                                        seatHeight.Value = 0 : seatDepth.Value = 0 : seatSide.Value = 0
                                        EditSeat()
                                    End Sub
            Tip(reset, "Reset the active seat position of the selected mode to zero. In universal mode, individual car positions stay unchanged. Save settings to keep the reset.")
            section.Children.Add(reset)
            desktopCockpitFov.Value = settings.DesktopCockpitFov
            Field(section, "Field of view (desktop)", desktopCockpitFov)
            Tip(desktopCockpitFov, "Vertical field of view of the desktop cockpit view, for every car. DiRT 2 uses 52°; raise it to see more of the cockpit, lower it to zoom in. VR uses your headset's own field of view. Not applied to LAN games. Save and relaunch to apply.")
            SetShown(desktopCockpitFov.Parent, False)
            AddHandler seatMode.ValueChanged, Sub()
                                                  activeSeat = seatTargets(If(seatMode.Desktop, 1, 0))
                                                  SetShown(desktopCockpitFov.Parent, seatMode.Desktop)
                                                  loadingSeat = True : universalSeat.IsOn = activeSeat.Positions.UseUniversal : loadingSeat = False
                                                  LoadSeatSelection()
                                              End Sub
            AddHandler desktopCockpitFov.ValueChanged, Sub()
                                                           If Not loadingSeat Then fovEdited = True
                                                       End Sub
            AddHandler seatCar.SelectionChanged, Sub() LoadSeatSelection()
            For Each slider In {seatHeight, seatDepth, seatSide}
                AddHandler slider.ValueChanged, Sub() EditSeat()
            Next
            seatCar.SelectedItem = RaceCatalog.Current.Cars.FirstOrDefault(Function(c) c.Code = settings.CarCode)
            If seatCar.SelectedIndex < 0 Then seatCar.SelectedIndex = 0
        End Sub
        Private Sub LoadSeatSelection()
            Dim car = TryCast(seatCar.SelectedItem, PracticeCar), positions = activeSeat.Positions
            seatCar.IsEnabled = Not busy AndAlso Not positions.UseUniversal
            If car Is Nothing AndAlso Not positions.UseUniversal Then Return
            Dim p = If(positions.UseUniversal, positions.Universal, positions.GetPosition(car.Code))
            loadingSeat = True
            seatHeight.Value = CInt(Math.Round(p.Y * 200))
            seatDepth.Value = -CInt(Math.Round(p.Z * 200))
            seatSide.Value = CInt(Math.Round(p.X * 200))
            loadingSeat = False
        End Sub
        Private Sub EditSeat()
            If loadingSeat OrElse busy Then Return
            Dim p As New SeatPosition With {.X = seatSide.Value / 200.0F, .Y = seatHeight.Value / 200.0F, .Z = -seatDepth.Value / 200.0F}
            If activeSeat.Positions.UseUniversal Then
                activeSeat.Positions.Universal = p : activeSeat.UniversalEdited = True
            Else
                Dim car = TryCast(seatCar.SelectedItem, PracticeCar)
                If car Is Nothing Then Return
                activeSeat.Positions.Cars(car.Code) = p : activeSeat.Edited.Add(car.Code)
            End If
        End Sub
        Private Sub RefreshSeatAvailability()
            universalSeat.IsEnabled = Not busy
            seatCar.IsEnabled = Not busy AndAlso Not activeSeat.Positions.UseUniversal
            For Each slider In {seatHeight, seatDepth, seatSide}
                slider.IsEnabled = Not busy
            Next
            ' Pick up positions and the view angle the game saved during the session, unless edited here.
            If seatWasBusy AndAlso Not busy Then
                If Not fovEdited Then
                    loadingSeat = True : desktopCockpitFov.Value = VrSettings.Load(context).DesktopCockpitFov : loadingSeat = False
                End If
                For Each target In seatTargets.Where(Function(t) Not t.Dirty)
                    target.Reload(context)
                Next
                loadingSeat = True : universalSeat.IsOn = activeSeat.Positions.UseUniversal : loadingSeat = False
                LoadSeatSelection()
            End If
            seatWasBusy = busy
        End Sub
        Private Sub SaveSeats()
            fovEdited = False
            For Each target In seatTargets
                target.Save(context)
            Next
        End Sub
    End Class
End Namespace
