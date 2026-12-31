Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice

Namespace Wpf
    Public Class LeaderboardPanel
        Inherits StackPanel
        Public ReadOnly Model As LeaderboardPage
        Private ReadOnly online As New Flag With {.Name = "OnlineLeaderboards", .Text = "On"}
        Private ReadOnly viewButtons As RadioButton()
        Private ReadOnly trackFilter As ComboBox = Choice("BoardTrack"), carFilter As ComboBox = Choice("BoardCar")
        Private ReadOnly gradeFilter As ComboBox = Choice("BoardGrade"), headsetFilter As ComboBox = Choice("BoardHeadset")
        Private ReadOnly headers As New ContentControl With {.HorizontalContentAlignment = HorizontalAlignment.Stretch, .Focusable = False}
        Private ReadOnly rows As New TableList With {.Name = "BoardRows", .Height = 340}
        Private ReadOnly status As New Label With {.Name = "BoardStatus"}
        Private ReadOnly openBoard As New Button With {.Text = "Open", .Name = "OpenBoard"}, delete As New Button With {.Text = "Delete online time…", .Name = "DeleteTime"}
        Private ReadOnly previous As New Button With {.Text = "Previous", .Name = "PreviousPage"}, following As New Button With {.Text = "Next", .Name = "NextPage"}
        Private ReadOnly pageLabel As New Label With {.Name = "BoardPage", .Margin = New Thickness(4, 0, 10, 0)}
        Private ReadOnly find As New Button With {.Text = "Find me", .Name = "FindMe"}, refresh As New Button With {.Text = "Refresh", .Name = "RefreshBoard"}
        Private ReadOnly driver As New Label With {.Name = "DriverSummary"}, driverMessage As New Label With {.Name = "DriverMessage"}
        Private ReadOnly nickname As New TextBox With {.Name = "Nickname", .MaxLength = 24, .Width = 240, .HorizontalAlignment = HorizontalAlignment.Left}
        Private ReadOnly join As New Button With {.Name = "JoinLeaderboards"}
        Private ReadOnly code As New TextBox With {.Name = "LinkCode", .MaxLength = 14, .Width = 240, .HorizontalAlignment = HorizontalAlignment.Left}
        Private ReadOnly link As New Button With {.Text = "Link this PC", .Name = "LinkPc"}
        Private ReadOnly newCode As New Button With {.Text = "Get a code for another PC", .Name = "NewLinkCode"}, unlink As New Button With {.Text = "Unlink this PC…", .Name = "UnlinkPc"}
        Private ReadOnly leave As New Button With {.Text = "Leave and delete everything…", .Name = "LeaveLeaderboards"}
        Private ReadOnly linking As StackPanel, joinedActions As WrapPanel
        Private ReadOnly shareNew As New Flag With {.Name = "ShareNewTimes", .Text = "On"}, shareExternal As New Flag With {.Name = "ShareExternalTimes", .Text = "On"}
        Private ReadOnly sharing As New Label With {.Name = "SharingStatus"}, shareMessage As New Label With {.Name = "ShareMessage"}
        Private ReadOnly career As New Flag With {.Name = "IncludeCareer", .Text = LeaderboardText.Career}
        Private ReadOnly list As New Button With {.Text = "List my times", .Name = "ListTimes"}, send As New Button With {.Name = "SendTimes"}
        Private ReadOnly all As New Button With {.Text = "Select all", .Name = "SelectAllTimes"}, none As New Button With {.Text = "Select none", .Name = "SelectNoTimes"}
        Private ReadOnly offered As New TableList With {.Name = "OfferedTimes", .Height = 240}
        Private ReadOnly offer As StackPanel
        ' The tick box, then the columns.
        Private Shared ReadOnly OfferShares As Double() = {0.3}.Concat(LeaderboardPage.ShareColumns.Select(AddressOf LeaderboardPage.Share)).ToArray()
        Private shownOffer As List(Of ShareCandidate)
        Private updating As Boolean
        ' Tests answer the questions themselves.
        Public Property Ask As Func(Of String, String, Boolean) = Function(message, caption) Confirm(Me, message, caption, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) = MessageBoxResult.Yes

        Public Sub New(context As InstallContext)
            Model = New LeaderboardPage(context) : Name = "LeaderboardPanel"
            Dim board = Section(Me, "Leaderboards")
            Field(board, LeaderboardText.Toggle, online)
            board.Children.Add(New Label With {.Text = LeaderboardText.Off})
            viewButtons = LeaderboardPage.Views.Select(Function(title, i) New RadioButton With {.Content = title, .Name = "BoardView" & i, .Tag = i, .GroupName = "BoardView"}).ToArray()
            For Each item In viewButtons
                item.SetResourceReference(StyleProperty, "Segment")
                AddHandler item.Checked, Async Sub(sender, e)
                                             If updating Then Return
                                             Model.ViewIndex = CInt(DirectCast(sender, RadioButton).Tag) : Model.Page = 1
                                             Await Model.LoadAsync()
                                         End Sub
            Next
            Dim viewRow = Row(viewButtons.Cast(Of UIElement)().ToArray()) : viewRow.Margin = New Thickness(0, 8, 0, 6)
            board.Children.Add(viewRow)
            gradeFilter.Items.AddRange({"All grades"}.Concat(CarGrades.Labels)) : headsetFilter.Items.AddRange(LeaderboardPage.Headsets)
            trackFilter.Width = 300 : carFilter.Width = 300 : gradeFilter.Width = 130 : headsetFilter.Width = 160
            Dim filters As New WrapPanel()
            For Each item In {(Title:="Track", Box:=trackFilter), (Title:="Car", Box:=carFilter), (Title:="Grade", Box:=gradeFilter), (Title:="Driven in", Box:=headsetFilter)}
                Dim cell = Stack() : cell.Margin = New Thickness(0, 0, 12, 0)
                Field(cell, item.Title, item.Box) : filters.Children.Add(cell)
                AddHandler item.Box.SelectionChanged, Async Sub()
                                                          If updating Then Return
                                                          ReadFilters()
                                                          Await Model.LoadAsync()
                                                      End Sub
            Next
            board.Children.Add(filters) : board.Children.Add(headers) : board.Children.Add(rows)
            Automation.AutomationProperties.SetName(rows, "Times") : Automation.AutomationProperties.SetName(offered, "Times to send")
            Automation.AutomationProperties.SetLiveSetting(status, Automation.AutomationLiveSetting.Polite)
            board.Children.Add(status) : board.Children.Add(Row(openBoard, delete, previous, pageLabel, following, find, refresh))

            Dim person = Section(Me, "Your driver")
            person.Children.Add(driver)
            Field(person, "Nickname", nickname)
            person.Children.Add(New Label With {.Text = LeaderboardText.Consent})
            person.Children.Add(Row(join))
            linking = Stack() : Field(linking, "Joined on another PC? Enter its code instead", code) : linking.Children.Add(Row(link))
            joinedActions = Row(newCode, unlink, leave)
            person.Children.Add(linking) : person.Children.Add(joinedActions) : person.Children.Add(driverMessage)

            Dim share = Section(Me, "Share your times")
            Field(share, LeaderboardText.ShareNew, shareNew) : share.Children.Add(New Label With {.Text = LeaderboardText.ShareNewDetail})
            Field(share, LeaderboardText.ShareExternal, shareExternal) : share.Children.Add(New Label With {.Text = LeaderboardText.ShareExternalDetail})
            share.Children.Add(sharing)
            share.Children.Add(New Label With {.Text = "Send saved times", .FontWeight = FontWeights.SemiBold, .Margin = New Thickness(0, 12, 0, 4)})
            share.Children.Add(New Label With {.Text = LeaderboardText.Sync})
            share.Children.Add(career) : share.Children.Add(New Label With {.Text = LeaderboardText.CareerDetail})
            share.Children.Add(Row(list))
            offer = Stack(TableList.Cells(OfferShares, {""}.Concat(LeaderboardPage.ShareColumns).ToArray()), offered, Row(all, none, send))
            share.Children.Add(offer) : share.Children.Add(shareMessage)

            AddHandler online.Toggled, Sub() Change(Sub() Model.Account.SetOnline(online.IsOn))
            AddHandler shareNew.Toggled, Sub() Change(Sub() Model.Account.SetShareNew(shareNew.IsOn))
            AddHandler shareExternal.Toggled, Sub() Change(Sub() Model.Account.SetShareExternal(shareExternal.IsOn))
            AddHandler rows.SelectionChanged, Sub() Buttons()
            AddHandler rows.MouseDoubleClick, Async Sub() Await OpenSelectedAsync()
            AddHandler openBoard.Click, Async Sub() Await OpenSelectedAsync()
            AddHandler rows.KeyDown, Async Sub(sender, e)
                                         If e.Key = Input.Key.Enter Then Await OpenSelectedAsync()
                                     End Sub
            AddHandler delete.Click, Async Sub()
                                         Dim line = TryCast(rows.SelectedData, LeaderboardLine)
                                         If line Is Nothing OrElse line.TimeId = 0 Then Return
                                         If Ask("Delete this online time? " & String.Join(", ", line.Cells.Take(4)) & vbCrLf & "It stays saved on this PC. This can't be undone online, but you can send it again.", "Delete online time") Then Await Model.DeleteAsync(line.TimeId)
                                     End Sub
            AddHandler previous.Click, Async Sub() Await TurnAsync(-1)
            AddHandler following.Click, Async Sub() Await TurnAsync(1)
            AddHandler find.Click, Async Sub() Await Model.LoadAsync(find:=True)
            AddHandler refresh.Click, Async Sub() Await Model.EnterAsync()
            AddHandler nickname.TextChanged, Sub() Buttons()
            AddHandler code.TextChanged, Sub() Buttons()
            AddHandler join.Click, Async Sub() Await Model.JoinAsync(nickname.Text)
            AddHandler link.Click, Async Sub() Await Model.LinkAsync(code.Text)
            AddHandler newCode.Click, Async Sub() Await Model.NewCodeAsync()
            AddHandler unlink.Click, Async Sub()
                                         If Ask("Unlink this PC? Your online times stay, and your other PCs still drive as " & Model.Account.DriverName & ".", "Unlink this PC") Then Await Model.LeaveAsync(False)
                                     End Sub
            AddHandler leave.Click, Async Sub()
                                        If Ask("Delete your nickname and all your online times, and unlink every PC? This can't be undone." & vbCrLf & "Times saved on this PC are unchanged.", "Leave the leaderboards") Then Await Model.LeaveAsync(True)
                                    End Sub
            AddHandler list.Click, Async Sub() Await Model.OfferAsync(career.IsOn)
            AddHandler all.Click, Sub() SelectTimes(True)
            AddHandler none.Click, Sub() SelectTimes(False)
            AddHandler send.Click, Async Sub() Await Model.SendAsync(Chosen())
            AddHandler Model.Changed, Sub() Display()
            Display()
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
        Private Sub ReadFilters()
            Dim track = DirectCast(trackFilter.SelectedItem, LeaderboardChoice)
            Model.Track = track.Id : Model.Version = track.Version : Model.Car = DirectCast(carFilter.SelectedItem, LeaderboardChoice).Id
            Model.GradeIndex = gradeFilter.SelectedIndex : Model.HeadsetIndex = headsetFilter.SelectedIndex : Model.Page = 1
        End Sub
        Private Async Function OpenSelectedAsync() As Task
            Dim target = TryCast(rows.SelectedData, LeaderboardLine)?.Opens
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
                box.Items.Clear() : box.Items.AddRange(choices)
            End If
            box.SelectedItem = box.Items.Cast(Of LeaderboardChoice)().FirstOrDefault(Function(c) c.Id = id AndAlso c.Version = version)
            If box.SelectedIndex < 0 Then box.SelectedIndex = 0
        End Sub
        Private Sub Display()
            updating = True
            Try
                online.IsOn = Model.Account.Online
                viewButtons(Model.ViewIndex).IsChecked = True
                Fill(trackFilter, Model.TrackChoices(), Model.Track, Model.Version) : Fill(carFilter, Model.CarChoices(), Model.Car, "")
                gradeFilter.SelectedIndex = Model.GradeIndex : headsetFilter.SelectedIndex = Model.HeadsetIndex
                Dim shares = Model.Columns.Select(AddressOf LeaderboardPage.Share).ToArray()
                headers.Content = If(Model.Columns.Length = 0, Nothing, TableList.Cells(shares, Model.Columns))
                Dim selected = rows.SelectedIndex
                rows.Items.Clear()
                Dim medals = Model.Lines.Any(Function(l) l.Medal > 0)
                For Each entry In Model.Lines
                    Dim item = rows.AddRow(entry, shares, entry.Cells)
                    If entry.Mine Then item.FontWeight = FontWeights.Bold
                    If medals Then Medal.Mark(item, entry.Medal)
                Next
                If selected < rows.Items.Count Then rows.SelectedIndex = selected
                status.Text = Model.Status
                pageLabel.Text = "Page " & Model.Page & " of " & Model.Pages
                driver.Text = Model.DriverSummary() : driverMessage.Text = Model.DriverMessage
                shareNew.IsOn = Model.Account.ShareNew : shareExternal.IsOn = Model.Account.ShareExternal
                sharing.Text = Model.Account.SharingStatus : SetShown(sharing, sharing.Text <> "")
                shareMessage.Text = Model.ShareMessage
                If shownOffer IsNot Model.Offered Then ShowOffer()
            Finally
                updating = False
            End Try
            Buttons()
        End Sub
        Private Sub ShowOffer()
            shownOffer = Model.Offered : offered.Items.Clear()
            If shownOffer Is Nothing Then Return
            For Each item In shownOffer
                Dim cells = LeaderboardPage.Describe(item)
                Dim line = TableList.Cells(OfferShares, {""}.Concat(cells).ToArray())
                Dim tick As New CheckBox With {.IsChecked = Not item.External OrElse Model.Account.ShareExternal, .VerticalAlignment = VerticalAlignment.Center}
                Automation.AutomationProperties.SetName(tick, "Send " & String.Join(", ", cells))
                AddHandler tick.Click, Sub() Buttons()
                line.Children.Add(tick)
                offered.Items.Add(New ListBoxItem With {.Content = line, .Tag = (item, tick), .HorizontalContentAlignment = HorizontalAlignment.Stretch})
            Next
        End Sub
        Private Function Ticks() As IEnumerable(Of (Item As ShareCandidate, Tick As CheckBox))
            Return offered.Items.Cast(Of ListBoxItem)().Select(Function(i) DirectCast(i.Tag, (Item As ShareCandidate, Tick As CheckBox)))
        End Function
        Private Function Chosen() As List(Of ShareCandidate)
            Return Ticks().Where(Function(t) t.Tick.IsChecked.GetValueOrDefault()).Select(Function(t) t.Item).ToList()
        End Function
        Private Sub SelectTimes(value As Boolean)
            For Each item In Ticks() : item.Tick.IsChecked = value : Next
            Buttons()
        End Sub
        Private Sub Buttons()
            If updating Then Return
            Dim on_ = Model.Account.Online, joined = Model.Account.Joined, free = on_ AndAlso Not Model.Working
            Dim line = TryCast(rows.SelectedData, LeaderboardLine)
            SetShown(openBoard, Model.Overview) : openBoard.IsEnabled = line?.Opens IsNot Nothing
            SetShown(delete, Model.ViewIndex = 1) : delete.IsEnabled = free AndAlso line IsNot Nothing AndAlso line.TimeId > 0
            SetShown(find, Model.ViewIndex = 0) : find.IsEnabled = Model.CanFind AndAlso Not Model.Loading
            Tip(find, If(joined, If(Model.Track = "", "Choose a track first.", "Opens the page of this board with your own time."), "Join first."))
            previous.IsEnabled = Not Model.Loading AndAlso Model.Page > 1 : following.IsEnabled = Not Model.Loading AndAlso Model.Page < Model.Pages
            gradeFilter.IsEnabled = Not Model.Overview : headsetFilter.IsEnabled = Not Model.Overview
            nickname.IsEnabled = free : join.Text = If(joined, "Change nickname", "Join") : join.IsEnabled = free AndAlso nickname.Text.Trim().Length >= 2
            SetShown(linking, Not joined) : code.IsEnabled = free : link.IsEnabled = free AndAlso code.Text.Trim().Length >= 12
            SetShown(joinedActions, joined) : joinedActions.IsEnabled = free
            shareNew.IsEnabled = free AndAlso joined : shareExternal.IsEnabled = free AndAlso joined
            career.IsEnabled = free AndAlso joined : list.IsEnabled = free AndAlso joined
            Dim reason = If(Not on_, "Switch on online leaderboards first.", If(Not joined, "Join under Your driver first.", Nothing))
            For Each item In New FrameworkElement() {shareNew, shareExternal, career, list}
                item.ToolTip = reason : ToolTipService.SetShowOnDisabled(item, True)
            Next
            SetShown(offer, Model.Offered IsNot Nothing AndAlso Model.Offered.Count > 0)
            Dim count = Chosen().Count
            send.Text = "Send " & count & If(count = 1, " time", " times") : send.IsEnabled = free AndAlso joined AndAlso count > 0
            all.IsEnabled = Not Model.Working : none.IsEnabled = Not Model.Working : offered.IsEnabled = Not Model.Working
        End Sub
    End Class
End Namespace
