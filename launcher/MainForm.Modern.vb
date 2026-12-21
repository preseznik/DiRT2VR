Imports System.Drawing
Imports System.Windows.Forms

' Both presentations use the same commands and the same session owner.
Friend Class LauncherCommand
    Inherits Button
    Public Sub Run()
        If Enabled Then OnClick(EventArgs.Empty)
    End Sub
End Class

Partial Public Class MainForm
    Private Function EditorHint(item As Control) As String
        Return settingsTips.GetToolTip(item)
    End Function

    Private Function CaptureEditorKey(key As Keys) As Boolean
        If keyboardCapture < 0 AndAlso (key And Keys.KeyCode) <> Keys.Escape Then Return False
        Dim args As New KeyEventArgs(key)
        OnKeyDown(args)
        Return args.Handled
    End Function

    Private Sub InstallModern(layout As TableLayoutPanel, header As Control, footer As Control, logs As Button)
        Dim drive = DirectCast(tabs.Controls.Find("LaunchTabs", True).Single(), ModernTabs)
        Dim graphics = DirectCast(tabs.Controls.Find("GraphicsTabs", True).Single(), ModernTabs)
        Dim bindings = DirectCast(tabs.Controls.Find("ControlsTabs", True).Single(), ModernTabs)
        For Each strip In {tabs, drive, graphics, bindings}
            strip.UseExternalNavigation()
        Next
        For i = 0 To drive.TabCount - 1
            shell.Editor(drive.TabPages(i), {"Setup", "Replays", "Photos"}(i), AddressOf DescribeEditor, AddressOf EditorHint)
        Next
        shell.Editor(tabs.TabPages(2), "Profile", AddressOf DescribeEditor, AddressOf EditorHint)
        shell.Editor(graphics.TabPages(0), "Graphics", AddressOf DescribeEditor, AddressOf EditorHint)
        shell.Editor(graphics.TabPages(1), "Filters", AddressOf DescribeEditor, AddressOf filters.EditorHint)
        For i = 0 To bindings.TabCount - 1
            shell.Editor(bindings.TabPages(i), "Controls" & i, AddressOf DescribeEditor, AddressOf EditorHint, AddressOf CaptureEditorKey)
        Next
        shell.Editor(tabs.TabPages(6), "Advanced", AddressOf DescribeEditor, AddressOf EditorHint)
        Dim quick As New TabPage("Quick drive") With {.UseVisualStyleBackColor = False}
        drive.TabPages.Add(quick)
        shell.Add("Drive", "Quick drive", "Quick", 0, drive, 3)
        shell.Add("Drive", "Race setup", "Setup", 0, drive, 0)
        shell.Add("Drive", "Multiplayer", "Multiplayer", 1)
        shell.Add("Drive", "Profile", "Profile", 2)
        shell.Add("Media", "Replays", "Replays", 0, drive, 1)
        shell.Add("Media", "Photos", "Photos", 0, drive, 2)
        shell.Add("Graphics", "Display & VR", "Graphics", 3, graphics, 0)
        shell.Add("Graphics", "Filters", "Filters", 3, graphics, 1)
        For i = 0 To bindings.TabCount - 1
            Dim name = bindings.TabPages(i).Text
            shell.Add("Controls", name, "Controls" & name, 4, bindings, i)
        Next
        shell.Add("Settings", "General", "Settings", 5)
        shell.Add("Settings", "Advanced", "Advanced", 6)
        Dim choices = {launchMode, eventChoice, trackChoice, customCars.ClassFilter, carChoice, customCars.LiveryChoice, raceStart, raceDifficulty, opponentCars}
        quick.Controls.Add(shell.Drive(choices, opponents.SliderControl,
            laps.SliderControl, opponentHint, Function() customTracks.CustomEnabled,
            Sub() SafeAction(Sub() EditCarSetup()), Sub() SafeAction(Sub() ShowPracticeTimes())))
        drive.SelectedTab = If(customTracks.CustomEnabled, drive.TabPages(0), quick)
        layout.SuspendLayout()
        layout.Padding = Padding.Empty
        Dim commandSources As New Panel With {.Visible = False}
        commandSources.Controls.AddRange({header, stateLabel, footer})
        Controls.Add(commandSources)
        layout.SetCellPosition(tabs, New TableLayoutPanelCellPosition(0, 2))
        tabs.Margin = Padding.Empty
        Dim top = shell.Header(Icon, BuildInfo.Channel & " " & BuildInfo.Version, Sub() ShowAbout())
        Dim bottom = shell.Footer({saveButton, recoverButton, logs}, desktopButton, launchButton,
                                  Sub(command) DirectCast(command, LauncherCommand).Run())
        layout.RowStyles(0) = New RowStyle(SizeType.Absolute, Px(Me, 94))
        layout.RowStyles(1) = New RowStyle(SizeType.Absolute, 0)
        layout.RowStyles(3) = New RowStyle(SizeType.Absolute, Px(Me, 66))
        layout.Controls.Add(top, 0, 0)
        layout.Controls.Add(bottom, 0, 3)
        layout.ResumeLayout(True)
    End Sub
End Class
