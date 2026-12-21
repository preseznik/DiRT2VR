Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports DiRT2VR.Profiles

Namespace Wpf
    Public Class ProfilePanel
        Inherits StackPanel
        Private ReadOnly context As InstallContext
        Private ReadOnly service As ProfileService
        Private ReadOnly careers As New ListBox With {.Name = "CareerList", .Height = 210}
        Private ReadOnly selectedLabel As New Label With {.Name = "SelectedCareer"}
        Private ReadOnly detailLabels As New Dictionary(Of String, Label)
        Private ReadOnly message As New Label With {.Name = "ProfileMessage"}
        Private ReadOnly useButton As New Button With {.Text = "Use this profile", .Name = "UseProfile"}
        Private ReadOnly deleteButton As New Button With {.Text = "Delete profile…", .Name = "DeleteProfile"}
        Private selectedId As String
        Private reloading As Boolean
        Private Class CareerItem
            Public Id As String
            Public Caption As String
            Public Details As ProfileDetails
            Public Problem As String
            Public Overrides Function ToString() As String
                Return Caption
            End Function
        End Class

        Public Sub New(value As InstallContext)
            context = value : service = New ProfileService(context)
            Name = "Profiles" : Margin = New Thickness(0)
            Children.Add(selectedLabel)
            Children.Add(careers)
            Dim commands As New WrapPanel
            Dim refresh As New Button With {.Text = "Refresh", .Name = "RefreshProfiles"}
            Dim create As New Button With {.Text = "Create new profile…", .Name = "CreateProfile"}
            commands.Children.AddRange({useButton, refresh, create, deleteButton}) : Children.Add(commands)
            For Each title In {"Name", "Completion", "Level", "Money", "Cars owned", "Last saved"}
                Dim label As New Label With {.Name = "Profile" & title.Replace(" ", ""), .Text = "Unavailable"}
                detailLabels.Add(title, label)
                Field(Me, title, label)
            Next
            Children.Add(message)
            AddHandler careers.SelectionChanged, Sub() If Not reloading Then ShowDetails()
            AddHandler refresh.Click, Sub() Reload()
            AddHandler useButton.Click, Sub() ChooseCareer()
            AddHandler create.Click, Sub() CreateCareer()
            AddHandler deleteButton.Click, Sub() DeleteCareer()
            Reload()
        End Sub
        Public Sub Reload(Optional highlight As String = Nothing)
            reloading = True
            Try
                Dim previous = TryCast(careers.SelectedItem, CareerItem)
                Dim warning As String = Nothing
                selectedId = Nothing
                Try
                    selectedId = service.SelectedId()
                Catch ex As Exception
                    warning = "The selected profile is unavailable. Choose another profile explicitly before launching. " & ex.Message
                End Try
                careers.Items.Clear()
                Dim current As New CareerItem With {.Id = ProfileStore.CurrentCareer, .Caption = "Current game career"}
                Try
                    Dim saveRoot = IO.Path.Combine(IO.Path.GetDirectoryName(IO.Path.GetDirectoryName(context.GraphicsPath)), "savegame")
                    If Directory.Exists(saveRoot) Then
                        Dim saves = Directory.GetDirectories(saveRoot, "Autosave*").Where(Function(p) System.Text.RegularExpressions.Regex.IsMatch(IO.Path.GetFileName(p), "^Autosave[0-9]+$")).ToArray()
                        If saves.Length = 1 Then
                            current.Details = ProfileDetails.Inspect(saves(0))
                        ElseIf saves.Length > 1 Then
                            current.Problem = "Several careers are saved in the game. Choose between them in the game's Load Profile menu."
                        End If
                    End If
                Catch ex As Exception
                    current.Problem = "Career details are unavailable. " & ex.Message
                End Try
                careers.Items.Add(current)
                For Each entry In service.Store.List()
                    Dim item As New CareerItem With {.Id = entry.Id, .Caption = If(entry.Info?.Name, "Unavailable profile"), .Problem = entry.Error}
                    If entry.Info IsNot Nothing Then
                        item.Details = ProfileDetails.Inspect(IO.Path.Combine(service.Store.ProfileRoot(entry.Id), "savegame", "Autosave0"))
                        If Not String.IsNullOrWhiteSpace(item.Details.Name) Then item.Caption = item.Details.Name
                    End If
                    careers.Items.Add(item)
                Next
                Dim active = careers.Items.Cast(Of CareerItem)().FirstOrDefault(Function(item) item.Id = selectedId)
                selectedLabel.Text = "Used for all launches: " & If(active?.Caption, "Unavailable — select a profile")
                Dim focus = If(highlight, If(previous?.Id, selectedId))
                careers.SelectedItem = careers.Items.Cast(Of CareerItem)().FirstOrDefault(Function(item) item.Id = focus)
                If careers.SelectedIndex < 0 Then careers.SelectedIndex = 0
                ShowDetails()
                If warning IsNot Nothing Then message.Text = warning
            Catch ex As Exception
                message.Text = "Could not refresh profiles. " & ex.Message
                useButton.IsEnabled = False
            Finally
                reloading = False
            End Try
        End Sub

        Private Sub ShowDetails()
            Dim item = TryCast(careers.SelectedItem, CareerItem)
            For Each label As Label In detailLabels.Values
                label.Text = "Unavailable"
            Next
            useButton.IsEnabled = item IsNot Nothing AndAlso item.Id <> selectedId AndAlso (item.Id = ProfileStore.CurrentCareer OrElse item.Problem Is Nothing)
            deleteButton.IsEnabled = item IsNot Nothing AndAlso item.Id <> ProfileStore.CurrentCareer
            If item Is Nothing Then Return
            Dim details = item.Details
            If details IsNot Nothing Then
                detailLabels("Name").Text = If(String.IsNullOrWhiteSpace(details.Name), "Unavailable", details.Name)
                If details.Completion.HasValue Then detailLabels("Completion").Text = details.Completion.Value.ToString() & "%"
                If details.Level.HasValue Then detailLabels("Level").Text = details.Level.Value.ToString()
                If details.Money.HasValue Then detailLabels("Money").Text = details.Money.Value.ToString("N0") & " credits"
                If details.CarsOwned.HasValue Then detailLabels("Cars owned").Text = details.CarsOwned.Value.ToString()
                If details.LastSavedUtc.HasValue Then detailLabels("Last saved").Text = details.LastSavedUtc.Value.ToLocalTime().ToString("g")
            End If
            message.Text = If(item.Problem, "Graphics settings and launcher controls are shared. Existing careers stay unchanged when you create a new one.")
        End Sub

        Private Sub ChooseCareer()
            Dim item = TryCast(careers.SelectedItem, CareerItem)
            If item Is Nothing Then Return
            Try
                service.SelectProfile(item.Id)
                Reload(item.Id)
            Catch ex As Exception
                message.Text = "Could not select this profile. " & ex.Message
            End Try
        End Sub

        Private Sub DeleteCareer()
            Dim item = TryCast(careers.SelectedItem, CareerItem)
            If item Is Nothing OrElse item.Id = ProfileStore.CurrentCareer Then Return
            If item.Id = selectedId Then
                message.Text = "Choose another career and click Use this profile before deleting this one."
                Return
            End If
            If Confirm(Me, "Permanently delete " & ChrW(34) & item.Caption & ChrW(34) & " and all its saves?" & vbCrLf & vbCrLf &
                "This removes it from all DiRT2VR installations on this Windows account. This cannot be undone.",
                "Delete profile", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) <> MessageBoxResult.Yes Then Return
            Try
                service.DeleteProfile(item.Id)
                Reload(selectedId)
                message.Text = "Profile deleted."
            Catch ex As Exception
                message.Text = "Could not delete this profile. " & ex.Message
            End Try
        End Sub

        Private Sub CreateCareer()
            Dim dialog As New CreateProfileWindow(service)
            If dialog.Prompt(Me) Then
                Reload(dialog.CreatedId)
                message.Text = "Profile created and active for your next launch."
            End If
        End Sub
    End Class

    Public Class CreateProfileWindow
        Inherits EditorWindow
        Private ReadOnly profileName As New TextBox With {.Name = "NewProfileName", .MaxLength = 24}
        Private ReadOnly fresh As New RadioButton With {.Name = "FreshCareer", .Content = "Fresh career", .IsChecked = True}
        Private ReadOnly completed As New RadioButton With {.Name = "CompletedCareer", .Content = "100% completed career"}
        Private ReadOnly problem As New Label With {.Name = "CreationError"}
        Public CreatedId As String
        Public Sub New(service As ProfileService)
            Dim content = Stack()
            fresh.SetResourceReference(StyleProperty, "Segment")
            completed.SetResourceReference(StyleProperty, "Segment")
            content.Children.Add(New Label With {.Text = "Profile name"})
            content.Children.Add(profileName)
            content.Children.Add(New Label With {.Text = "1–24 letters (A–Z) or numbers (0–9). No spaces or symbols.", .Name = "ProfileNameHint"})
            content.Children.Add(Row(fresh, completed))
            content.Children.Add(New Label With {.Text = "Creates a separate career. Your existing saves are not changed."})
            Dim create As New Button With {.Text = "Create", .Name = "ConfirmCreateProfile"}
            content.Children.Add(problem)
            Layout("Create new profile", 560, 335, content, create, New Button With {.Text = "Cancel", .IsCancel = True})
            create.IsDefault = True
            AddHandler Loaded, Sub() profileName.Focus()
            create.IsEnabled = False
            AddHandler profileName.TextChanged, Sub()
                                                    create.IsEnabled = ProfileStore.IsValidNewName(profileName.Text)
                                                    problem.Text = If(create.IsEnabled OrElse profileName.Text.Length = 0, "", "Use letters (A-Z) and numbers (0-9) only.")
                                                End Sub
            AddHandler create.Click, Sub()
                                         Try
                                             Dim created = service.Create(profileName.Text, completed.IsChecked.GetValueOrDefault())
                                             CreatedId = created.Id : DialogResult = True
                                         Catch ex As Exception
                                             problem.Text = ex.Message
                                         End Try
                                     End Sub
        End Sub
    End Class
End Namespace
