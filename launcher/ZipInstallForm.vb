Imports DiRT2VR.CustomCars
Imports System.Drawing
Imports System.Windows.Forms

' Install ZIP: what is in the chosen or dropped files, the question, the progress and the result, in one window.
Public Class ZipInstallForm
    Inherits LauncherForm
    Private ReadOnly flow As ZipInstall
    Private ReadOnly heading As New Label With {.Name = "ZipInstallHeading", .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(0, 0, 0, 8)}
    Private ReadOnly notice As New Label With {.Name = "ZipInstallNotice", .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(0, 0, 0, 8)}
    ' The heading and the notice, then what is in the files.
    Private ReadOnly packs As New VerticalStack With {.Name = "ZipInstallPacks", .Dock = DockStyle.Top}
    Private ReadOnly scroller As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True}
    Private ReadOnly bar As New ProgressBar With {.Name = "ZipInstallProgress", .Dock = DockStyle.Fill, .Maximum = 100, .Margin = New Padding(0, 4, 0, 4)}
    Private ReadOnly message As New Label With {.Name = "ZipInstallMessage", .Dock = DockStyle.Fill, .AutoEllipsis = True, .UseMnemonic = False}
    Private ReadOnly install As New Button With {.Name = "ZipInstallStart", .AutoSize = True}
    Private ReadOnly choose As New Button With {.Name = "ZipInstallChoose", .AutoSize = True}
    Private ReadOnly dismiss As New Button With {.Name = "ZipInstallClose", .AutoSize = True}

    Public ReadOnly Property Installed As IReadOnlyList(Of PackOffer)
        Get
            Return flow.Installed
        End Get
    End Property
    ' The installed pack that the player wants to drive now.
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Chosen As PackOffer

    Public Shared Function Pick(owner As IWin32Window) As String()
        Using picker As New OpenFileDialog With {.Title = "Choose tracks or cars to install", .Filter = "ZIP files (*.zip)|*.zip", .Multiselect = True}
            Return If(picker.ShowDialog(owner) = DialogResult.OK, picker.FileNames, Array.Empty(Of String)())
        End Using
    End Function

    Public Sub New(context As InstallContext, archives As IEnumerable(Of String))
        flow = New ZipInstall(context, archives)
        Text = "Install ZIP" : Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
        StartPosition = FormStartPosition.CenterParent : AutoScaleMode = AutoScaleMode.Dpi
        Font = New Font("Segoe UI", 10)
        ClientSize = New Size(620, 420) : MinimumSize = New Size(460, 320)
        MaximizeBox = False : MinimizeBox = False : ShowInTaskbar = False
        heading.Font = New Font("Segoe UI", 14, FontStyle.Bold)
        packs.Controls.AddRange({heading, notice})
        scroller.Controls.Add(packs)
        Dim commands As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .FlowDirection = FlowDirection.RightToLeft, .Margin = New Padding(0, 6, 0, 0)}
        commands.Controls.AddRange({dismiss, install, choose})
        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(16), .ColumnCount = 1, .RowCount = 4}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 26))
        layout.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        layout.Controls.Add(scroller, 0, 0) : layout.Controls.Add(bar, 0, 1) : layout.Controls.Add(message, 0, 2) : layout.Controls.Add(commands, 0, 3)
        Controls.Add(layout)
        AcceptButton = install : CancelButton = dismiss
        AutoScaleDimensions = New SizeF(96, 96)
        AddHandler scroller.ClientSizeChanged, Sub() Wrap()
        AddHandler flow.Changed, Sub() Render()
        AddHandler flow.Progressed, Sub() RenderProgress()
        AddHandler install.Click, Async Sub() Await flow.InstallAsync()
        AddHandler choose.Click, Sub()
                                     Chosen = flow.Installed(0) : Close()
                                 End Sub
        AddHandler dismiss.Click, Sub() Close()
        AddHandler FormClosing, Sub(sender, e)
                                    ' Files on their way into the game folder arrive whole or not at all.
                                    e.Cancel = flow.Step = ZipInstallStep.Installing
                                    flow.Stop()
                                End Sub
        AddHandler Shown, Async Sub() Await flow.CheckAsync()
    End Sub

    Private Sub Render()
        If IsDisposed Then Return
        Dim working = flow.Step = ZipInstallStep.Checking OrElse flow.Step = ZipInstallStep.Installing
        heading.Text = flow.Heading
        notice.Text = flow.Notice : packs.Exclude(notice, flow.Notice = "")
        For Each old In packs.Controls.Cast(Of Control).Skip(2).ToArray() : old.Dispose() : Next
        For Each offer In flow.Offers
            AddPack(offer)
        Next
        Wrap()
        bar.Visible = working : message.Visible = working
        Dim one = flow.Installed.Count = 1 AndAlso flow.Step = ZipInstallStep.Finished
        choose.Visible = one
        If one Then choose.Text = "Select this " & flow.Installed(0).Kind
        install.Visible = flow.Step = ZipInstallStep.Installing OrElse flow.Step = ZipInstallStep.Review AndAlso flow.Remaining.Length > 0
        install.Enabled = Not working
        If flow.Remaining.Length > 0 Then install.Text = flow.InstallLabel
        dismiss.Text = If(flow.Step = ZipInstallStep.Installing, "Stop", If(working OrElse flow.Remaining.Length > 0, "Cancel", "Close"))
        LauncherAppearance.Apply(packs)
        Colour()
        RenderProgress()
        ActiveControl = If(one, choose, If(install.Visible AndAlso install.Enabled, install, dismiss))
    End Sub
    Private Sub RenderProgress()
        If IsDisposed Then Return
        bar.Style = If(flow.Step = ZipInstallStep.Checking OrElse Not flow.CanStop, ProgressBarStyle.Marquee, ProgressBarStyle.Continuous)
        bar.Value = flow.Percent : message.Text = flow.Message
        dismiss.Enabled = flow.Step <> ZipInstallStep.Installing OrElse flow.CanStop
    End Sub
    Private Sub AddPack(offer As PackOffer)
        packs.Controls.Add(New Label With {.Text = offer.Name, .AutoSize = True, .UseMnemonic = False, .Font = New Font(Font, FontStyle.Bold), .Margin = New Padding(0, 10, 0, 2)})
        For Each detail In {(Text:=ZipInstall.Facts(offer), Tag:=""), (Text:=offer.Description, Tag:=""), (Text:=flow.Effect(offer), Tag:=If(flow.Installed.Contains(offer), "good", "")),
                          (Text:=offer.Warning, Tag:="warning"), (Text:=offer.Problem, Tag:="problem")}
            If detail.Text <> "" Then packs.Controls.Add(New Label With {.Text = detail.Text, .Tag = detail.Tag, .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(0, 2, 0, 2)})
        Next
    End Sub
    Private Sub Wrap()
        For Each label In packs.Controls.OfType(Of Label)
            label.MaximumSize = New Size(Math.Max(1, scroller.ClientSize.Width), 0)
        Next
    End Sub
    ' Applying the appearance gives every label the ordinary ink again.
    Private Sub Colour()
        If SystemInformation.HighContrast Then Return
        notice.ForeColor = Ink("problem")
        For Each label In packs.Controls.OfType(Of Label).Where(Function(l) If(TryCast(l.Tag, String), "") <> "")
            label.ForeColor = Ink(CStr(label.Tag))
        Next
    End Sub
    Private Shared Function Ink(tag As String) As Color
        If tag = "good" Then Return LauncherAppearance.Accent
        If tag = "warning" Then Return If(LauncherAppearance.Dark, Color.FromArgb(242, 188, 82), Color.FromArgb(140, 84, 0))
        Return If(LauncherAppearance.Dark, Color.FromArgb(242, 122, 114), Color.FromArgb(170, 30, 22))
    End Function
End Class
