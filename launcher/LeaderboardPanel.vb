Imports System.Drawing
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Medal = DiRT2VR.Modern.Medal

' The Classic look of the Leaderboards page; Wpf/LeaderboardPanel.vb is the Modern one.
Public Class LeaderboardPanel
    Inherits VerticalStack
    Public ReadOnly Model As LeaderboardPage
    Private ReadOnly online As New CheckBox With {.Name = "OnlineLeaderboards", .Text = "On", .AutoSize = True}
    Private ReadOnly viewButtons As RadioButton()
    Private ReadOnly trackFilter As ComboBox = Choice("BoardTrack", "Track"), carFilter As ComboBox = Choice("BoardCar", "Car")
    Private ReadOnly gradeFilter As ComboBox = Choice("BoardGrade", "Grade"), headsetFilter As ComboBox = Choice("BoardHeadset", "Driven in")
    Private ReadOnly rows As New ListView With {.Name = "BoardRows", .AccessibleName = "Times", .View = View.Details, .FullRowSelect = True, .HideSelection = False, .MultiSelect = False, .Height = 340}
    Private ReadOnly status As Label = Words("BoardStatus")
    Private ReadOnly openBoard As Button = Command("Open", "OpenBoard"), delete As Button = Command("Delete online time…", "DeleteTime")
    Private ReadOnly previous As Button = Command("Previous", "PreviousPage"), following As Button = Command("Next", "NextPage")
    Private ReadOnly pageLabel As New Label With {.Name = "BoardPage", .AutoSize = True, .Margin = New Padding(4, 9, 10, 0)}
    Private ReadOnly find As Button = Command("Find me", "FindMe"), refreshBoard As Button = Command("Refresh", "RefreshBoard")
    Private ReadOnly driver As Label = Words("DriverSummary"), driverMessage As Label = Words("DriverMessage")
    Private ReadOnly nickname As New TextBox With {.Name = "Nickname", .MaxLength = 24}
    Private ReadOnly join As Button = Command("Change nickname", "JoinLeaderboards")
    Private ReadOnly code As New TextBox With {.Name = "LinkCode", .MaxLength = 14}
    Private ReadOnly link As Button = Command("Link this PC", "LinkPc")
    Private ReadOnly newCode As Button = Command("Get a code for another PC", "NewLinkCode"), unlink As Button = Command("Unlink this PC…", "UnlinkPc")
    Private ReadOnly leaveAll As Button = Command("Leave and delete everything…", "LeaveLeaderboards")
    Private ReadOnly person As VerticalStack, share As VerticalStack
    Private ReadOnly codeRow As SettingRow, linkRow As FlowLayoutPanel, joinedActions As FlowLayoutPanel
    Private ReadOnly shareNew As New CheckBox With {.Name = "ShareNewTimes", .Text = "On", .AutoSize = True}, shareExternal As New CheckBox With {.Name = "ShareExternalTimes", .Text = "On", .AutoSize = True}
    Private ReadOnly sharing As Label = Words("SharingStatus"), shareMessage As Label = Words("ShareMessage")
    Private ReadOnly career As New CheckBox With {.Name = "IncludeCareer", .Text = LeaderboardText.Career, .AutoSize = True}
    Private ReadOnly listTimes As Button = Command("List my times", "ListTimes"), send As Button = Command("Send 1000 times", "SendTimes")
    Private ReadOnly all As Button = Command("Select all", "SelectAllTimes"), none As Button = Command("Select none", "SelectNoTimes")
    Private ReadOnly offered As New ListView With {.Name = "OfferedTimes", .AccessibleName = "Times to send", .View = View.Details, .CheckBoxes = True, .FullRowSelect = True, .Height = 240}
    Private ReadOnly offerActions As FlowLayoutPanel
    Private shownOffer As List(Of ShareCandidate)
    Private medals As ImageList
    Private updating As Boolean
    ' Tests answer the questions themselves.
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Ask As Func(Of String, String, Boolean) = Function(message, caption) MessageBox.Show(Me, message, caption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) = DialogResult.Yes

    Private Shared Function Choice(name As String, title As String) As ComboBox
        Return New ComboBox With {.Name = name, .AccessibleName = title, .DropDownStyle = ComboBoxStyle.DropDownList, .DropDownWidth = 600, .Dock = DockStyle.Fill}
    End Function
    Private Shared Function Words(name As String) As Label
        Return New Label With {.Name = name, .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(0, 6, 0, 6)}
    End Function
    Private Shared Function Note(text As String) As Label
        Return New Label With {.Text = text, .AutoSize = True, .UseMnemonic = False, .Margin = New Padding(0, 2, 0, 8)}
    End Function
    Private Shared Function Command(text As String, name As String) As Button
        Return New Button With {.Text = text, .Name = name, .AutoSize = True}
    End Function
    Private Shared Function Line(ParamArray items As Control()) As FlowLayoutPanel
        Dim result As New FlowLayoutPanel With {.AutoSize = True, .WrapContents = True}
        result.Controls.AddRange(items)
        Return result
    End Function

    Public Sub New(context As InstallContext)
        Model = New LeaderboardPage(context) : Name = "LeaderboardPanel" : Dock = DockStyle.Top : Margin = New Padding(0)
        Dim board = Section(Me, "Leaderboards")
        Field(board, LeaderboardText.Toggle, online)
        board.Controls.Add(Note(LeaderboardText.Off))
        viewButtons = LeaderboardPage.Views.Select(Function(title, i) New RadioButton With {.Text = title, .Name = "BoardView" & i, .Tag = i, .AutoSize = True, .Margin = New Padding(0, 6, 14, 6)}).ToArray()
        For Each item In viewButtons
            AddHandler item.CheckedChanged, Async Sub(sender, e)
                                                Dim button = DirectCast(sender, RadioButton)
                                                If updating OrElse Not button.Checked Then Return
                                                Model.ViewIndex = CInt(button.Tag) : Model.Page = 1
                                                Await Model.LoadAsync()
                                            End Sub
        Next
        board.Controls.Add(Line(viewButtons))
        gradeFilter.Items.AddRange({"All grades"}.Concat(CarGrades.Labels).Cast(Of Object).ToArray()) : headsetFilter.Items.AddRange(LeaderboardPage.Headsets)
        For Each item In {trackFilter, carFilter, gradeFilter, headsetFilter}
            StyleChoice(item, Me) : Field(board, item.AccessibleName, item)
            AddHandler item.SelectedIndexChanged, Async Sub()
                                                      If updating Then Return
                                                      ReadFilters()
                                                      Await Model.LoadAsync()
                                                  End Sub
        Next
        board.Controls.Add(rows) : board.Controls.Add(status)
        board.Controls.Add(Line(openBoard, delete, previous, pageLabel, following, find, refreshBoard))

        person = Section(Me, "Your driver")
        person.Controls.Add(driver)
        Field(person, "Nickname", nickname)
        person.Controls.Add(Note(LeaderboardText.Consent)) : person.Controls.Add(Line(join))
        codeRow = New SettingRow("Joined on another PC? Enter its code instead", code) : linkRow = Line(link)
        joinedActions = Line(newCode, unlink, leaveAll)
        person.Controls.Add(codeRow) : person.Controls.Add(linkRow) : person.Controls.Add(joinedActions) : person.Controls.Add(driverMessage)

        share = Section(Me, "Share your times")
        Field(share, LeaderboardText.ShareNew, shareNew) : share.Controls.Add(Note(LeaderboardText.ShareNewDetail))
        Field(share, LeaderboardText.ShareExternal, shareExternal) : share.Controls.Add(Note(LeaderboardText.ShareExternalDetail))
        share.Controls.Add(sharing)
        share.Controls.Add(New Label With {.Text = "Send saved times", .AutoSize = True, .Font = New Font("Segoe UI", 10, FontStyle.Bold), .Margin = New Padding(0, 12, 0, 4)})
        share.Controls.Add(Note(LeaderboardText.Sync)) : share.Controls.Add(Line(career)) : share.Controls.Add(Note(LeaderboardText.CareerDetail)) : share.Controls.Add(Line(listTimes))
        For Each title In LeaderboardPage.ShareColumns : offered.Columns.Add(title, 130) : Next
        offerActions = Line(all, none, send)
        share.Controls.Add(offered) : share.Controls.Add(offerActions) : share.Controls.Add(shareMessage)

        AddHandler online.CheckedChanged, Sub() Change(Sub() Model.Account.SetOnline(online.Checked))
        AddHandler shareNew.CheckedChanged, Sub() Change(Sub() Model.Account.SetShareNew(shareNew.Checked))
        AddHandler shareExternal.CheckedChanged, Sub() Change(Sub() Model.Account.SetShareExternal(shareExternal.Checked))
        AddHandler rows.SelectedIndexChanged, Sub() Buttons()
        AddHandler rows.ItemActivate, Async Sub() Await OpenSelectedAsync()
        AddHandler rows.SizeChanged, Sub() FitColumns(rows)
        ' Light and dark have their own shades.
        AddHandler rows.BackColorChanged, Sub() ColourMedals()
        AddHandler offered.SizeChanged, Sub() FitColumns(offered)
        AddHandler openBoard.Click, Async Sub() Await OpenSelectedAsync()
        AddHandler delete.Click, Async Sub()
                                     Dim selected = SelectedLine()
                                     If selected Is Nothing OrElse selected.TimeId = 0 Then Return
                                     If Ask("Delete this online time? " & String.Join(", ", selected.Cells.Take(4)) & vbCrLf & "It stays saved on this PC. This can't be undone online, but you can send it again.", "Delete online time") Then Await Model.DeleteAsync(selected.TimeId)
                                 End Sub
        AddHandler previous.Click, Async Sub() Await TurnAsync(-1)
        AddHandler following.Click, Async Sub() Await TurnAsync(1)
        AddHandler find.Click, Async Sub() Await Model.LoadAsync(find:=True)
        AddHandler refreshBoard.Click, Async Sub() Await Model.EnterAsync()
        AddHandler nickname.TextChanged, Sub() Buttons()
        AddHandler code.TextChanged, Sub() Buttons()
        AddHandler join.Click, Async Sub() Await Model.JoinAsync(nickname.Text)
        AddHandler link.Click, Async Sub() Await Model.LinkAsync(code.Text)
        AddHandler newCode.Click, Async Sub() Await Model.NewCodeAsync()
        AddHandler unlink.Click, Async Sub()
                                     If Ask("Unlink this PC? Your online times stay, and your other PCs still drive as " & Model.Account.DriverName & ".", "Unlink this PC") Then Await Model.LeaveAsync(False)
                                 End Sub
        AddHandler leaveAll.Click, Async Sub()
                                       If Ask("Delete your nickname and all your online times, and unlink every PC? This can't be undone." & vbCrLf & "Times saved on this PC are unchanged.", "Leave the leaderboards") Then Await Model.LeaveAsync(True)
                                   End Sub
        AddHandler listTimes.Click, Async Sub() Await Model.OfferAsync(career.Checked)
        AddHandler all.Click, Sub() SelectTimes(True)
        AddHandler none.Click, Sub() SelectTimes(False)
        AddHandler offered.ItemChecked, Sub() Buttons()
        AddHandler send.Click, Async Sub() Await Model.SendAsync(Chosen())
        AddHandler Model.Changed, Sub() Display()
        Display()
    End Sub
    Private Shared Sub FitColumns(list As ListView)
        Dim columns = list.Columns.Cast(Of ColumnHeader)().ToArray(), shares = columns.Sum(Function(c) LeaderboardPage.Share(c.Text))
        ' A narrow window scrolls sideways rather than cutting every name short.
        Dim width = Math.Max(Px(list, CInt(95 * shares)), list.ClientSize.Width - 4)
        For Each column In columns : column.Width = CInt(Math.Floor(width * LeaderboardPage.Share(column.Text) / shares)) : Next
    End Sub
    Private Sub Change(action As Action)
        If updating Then Return
        Try
            action()
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            status.Text = "This setting could not be saved. " & ex.Message
        End Try
    End Sub
    ' From Best times: straight to a track's board.
    Public Async Function OpenAsync(trackId As String, carId As String) As Task
        Model.SelectTrack(trackId) : Model.Car = carId : Model.Page = 1
        Await Model.EnterAsync()
    End Function
    Private Function SelectedLine() As LeaderboardLine
        Return If(rows.SelectedItems.Count = 0, Nothing, DirectCast(rows.SelectedItems(0).Tag, LeaderboardLine))
    End Function
    Private Sub ReadFilters()
        Dim track = DirectCast(trackFilter.SelectedItem, LeaderboardChoice)
        Model.Track = track.Id : Model.Version = track.Version : Model.Car = DirectCast(carFilter.SelectedItem, LeaderboardChoice).Id
        Model.GradeIndex = gradeFilter.SelectedIndex : Model.HeadsetIndex = headsetFilter.SelectedIndex : Model.Page = 1
    End Sub
    Private Async Function OpenSelectedAsync() As Task
        Dim target = SelectedLine()?.Opens
        If target Is Nothing Then Return
        Model.Track = target.Id : Model.Version = target.Version : Model.Page = 1
        Await Model.LoadAsync()
    End Function
    Private Async Function TurnAsync(pages As Integer) As Task
        Model.Page = Math.Clamp(Model.Page + pages, 1, Model.Pages)
        Await Model.LoadAsync()
    End Function
    Private Shared Sub Fill(box As ComboBox, choices As List(Of LeaderboardChoice), id As String, version As String)
        If Not box.Items.Cast(Of LeaderboardChoice)().Select(Function(c) (c.Id, c.Version, c.ToString())).SequenceEqual(choices.Select(Function(c) (c.Id, c.Version, c.ToString()))) Then
            box.BeginUpdate() : box.Items.Clear() : box.Items.AddRange(choices.Cast(Of Object).ToArray()) : box.EndUpdate()
        End If
        box.SelectedItem = box.Items.Cast(Of LeaderboardChoice)().FirstOrDefault(Function(c) c.Id = id AndAlso c.Version = version)
        If box.SelectedIndex < 0 Then box.SelectedIndex = 0
    End Sub
    Private Sub Display()
        If IsDisposed Then Return
        updating = True
        Try
            online.Checked = Model.Account.Online
            viewButtons(Model.ViewIndex).Checked = True
            Fill(trackFilter, Model.TrackChoices(), Model.Track, Model.Version) : Fill(carFilter, Model.CarChoices(), Model.Car, "")
            gradeFilter.SelectedIndex = Model.GradeIndex : headsetFilter.SelectedIndex = Model.HeadsetIndex
            rows.BeginUpdate()
            Dim selected = If(rows.SelectedIndices.Count = 0, -1, rows.SelectedIndices(0))
            rows.Items.Clear()
            If Not rows.Columns.Cast(Of ColumnHeader)().Select(Function(c) c.Text).SequenceEqual(Model.Columns) Then
                rows.Columns.Clear()
                For Each title In Model.Columns : rows.Columns.Add(title, 100) : Next
                FitColumns(rows)
            End If
            rows.SmallImageList = If(Model.Lines.Any(Function(l) l.Medal > 0), MedalPictures(), Nothing)
            For Each item In Model.Lines
                Dim entry As New ListViewItem(item.Cells, item.Medal - 1) With {.Tag = item}
                If item.Mine Then entry.Font = New Font(rows.Font, FontStyle.Bold)
                rows.Items.Add(entry)
            Next
            ColourMedals()
            If selected >= 0 AndAlso selected < rows.Items.Count Then rows.Items(selected).Selected = True
            rows.EndUpdate()
            status.Text = Model.Status
            pageLabel.Text = "Page " & Model.Page & " of " & Model.Pages
            driver.Text = Model.DriverSummary() : driverMessage.Text = Model.DriverMessage
            shareNew.Checked = Model.Account.ShareNew : shareExternal.Checked = Model.Account.ShareExternal
            sharing.Text = Model.Account.SharingStatus : shareMessage.Text = Model.ShareMessage
            If shownOffer IsNot Model.Offered Then ShowOffer()
        Finally
            updating = False
        End Try
        Buttons()
    End Sub
    ' The same medals as in Modern, drawn at this window's scale.
    Private Function MedalPictures() As ImageList
        If medals IsNot Nothing Then Return medals
        Dim size = Px(rows, 20)
        medals = New ImageList With {.ColorDepth = ColorDepth.Depth32Bit, .ImageSize = New Size(size, size)}
        For place = 1 To 3
            Dim encoder As New System.Windows.Media.Imaging.PngBitmapEncoder()
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(Medal.Bitmap(place, size)))
            Using data As New IO.MemoryStream()
                encoder.Save(data)
                ' The list reads its pictures only when it is first shown, so it gets one that needs no stream.
                Using picture As New Bitmap(data) : medals.Images.Add(New Bitmap(picture)) : End Using
            End Using
        Next
        Return medals
    End Function
    Private Sub ColourMedals()
        For Each entry As ListViewItem In rows.Items
            Dim place = DirectCast(entry.Tag, LeaderboardLine).Medal
            If place = 0 Then Continue For
            Dim ink = Medal.Ink(place, LauncherAppearance.Dark), back = rows.BackColor, plain = SystemInformation.HighContrast
            entry.ForeColor = If(plain, rows.ForeColor, Color.FromArgb(ink.R, ink.G, ink.B))
            Dim tint = Function(metal As Integer, under As Integer) CInt(under + (metal - under) * 0.1)
            entry.BackColor = If(plain, back, Color.FromArgb(tint(ink.R, back.R), tint(ink.G, back.G), tint(ink.B, back.B)))
        Next
    End Sub
    Private Sub ShowOffer()
        shownOffer = Model.Offered
        offered.BeginUpdate() : offered.Items.Clear()
        If shownOffer IsNot Nothing Then
            For Each item In shownOffer
                offered.Items.Add(New ListViewItem(LeaderboardPage.Describe(item)) With {.Tag = item, .Checked = Not item.External OrElse Model.Account.ShareExternal})
            Next
        End If
        offered.EndUpdate()
    End Sub
    Private Function Chosen() As List(Of ShareCandidate)
        Return offered.CheckedItems.Cast(Of ListViewItem)().Select(Function(i) DirectCast(i.Tag, ShareCandidate)).ToList()
    End Function
    Private Sub SelectTimes(value As Boolean)
        updating = True
        For Each item As ListViewItem In offered.Items : item.Checked = value : Next
        updating = False
        Buttons()
    End Sub
    Private Sub Buttons()
        If updating Then Return
        Dim on_ = Model.Account.Online, joined = Model.Account.Joined, free = on_ AndAlso Not Model.Working
        Dim selected = SelectedLine()
        openBoard.Visible = Model.Overview : openBoard.Enabled = selected?.Opens IsNot Nothing
        delete.Visible = Model.ViewIndex = 1 : delete.Enabled = free AndAlso selected IsNot Nothing AndAlso selected.TimeId > 0
        find.Visible = Model.ViewIndex = 0 : find.Enabled = Model.CanFind AndAlso Not Model.Loading
        previous.Enabled = Not Model.Loading AndAlso Model.Page > 1 : following.Enabled = Not Model.Loading AndAlso Model.Page < Model.Pages
        gradeFilter.Enabled = Not Model.Overview : headsetFilter.Enabled = Not Model.Overview
        nickname.Enabled = free : join.Text = If(joined, "Change nickname", "Join") : join.Enabled = free AndAlso nickname.Text.Trim().Length >= 2
        person.Exclude(codeRow, joined) : person.Exclude(linkRow, joined) : person.Exclude(joinedActions, Not joined) : person.Exclude(driverMessage, driverMessage.Text = "")
        code.Enabled = free : link.Enabled = free AndAlso code.Text.Trim().Length >= 12 : joinedActions.Enabled = free
        For Each item In New Control() {shareNew, shareExternal, career, listTimes} : item.Enabled = free AndAlso joined : Next
        Dim offering = Model.Offered IsNot Nothing AndAlso Model.Offered.Count > 0, count = offered.CheckedItems.Count
        share.Exclude(sharing, sharing.Text = "") : share.Exclude(offered, Not offering) : share.Exclude(offerActions, Not offering) : share.Exclude(shareMessage, shareMessage.Text = "")
        send.Text = "Send " & count & If(count = 1, " time", " times") : send.Enabled = free AndAlso joined AndAlso count > 0
        all.Enabled = Not Model.Working : none.Enabled = Not Model.Working : offered.Enabled = Not Model.Working
    End Sub
End Class
