Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag
Imports Microsoft.Win32

Namespace Wpf
    Public Class FilterPanel
        Inherits StackPanel
        Private ReadOnly store As FilterStore, settings As VrSettings
        Private ReadOnly desktop As New ComboBox With {.Name = "DesktopFilter"}
        Private ReadOnly headset As New ComboBox With {.Name = "VrFilter"}
        Private ReadOnly editor As New ComboBox With {.Name = "EditFilter"}
        Private ReadOnly lighting As New ComboBox With {.Name = "FilterLighting"}
        Private ReadOnly note As New Label
        Private ReadOnly tint As New CheckBox With {.Text = "Override"}
        Private ReadOnly tintColour As New Button
        Private ReadOnly tintStrength As New Modern.ValueSlider("FilterTintStrength", 0, 100, 0, "%")
        Private ReadOnly sliders As New Dictionary(Of String, Modern.ValueSlider)
        Private ReadOnly editableButtons As New List(Of Button)
        Private draft As FilterPreset = New FilterPreset(), baseline As String
        Private loading As Boolean, dirty As Boolean

        Public Sub New(context As InstallContext, preferences As VrSettings)
            settings = preferences : store = New FilterStore(context)
            Name = "FiltersPanel"
            Dim body = Stack()
            Children.Add(body)
            Dim selection = Section(body, "Use on next launch")
            Field(selection, "Desktop preset", desktop) : Field(selection, "VR preset", headset)
            selection.Children.Add(New Label With {.Text = "Editor choices select both modes. Save settings and relaunch to apply."})
            Dim editing = Section(body, "Preset editor")
            Field(editing, "Edit preset", editor)
            Dim actions As New WrapPanel
            editing.Children.Add(actions)
            AddButton(actions, "New", Sub() CreateCopy(False))
            AddButton(actions, "Save as", Sub() CreateCopy(True))
            editableButtons.Add(AddButton(actions, "Rename", AddressOf RenamePreset))
            editableButtons.Add(AddButton(actions, "Delete", AddressOf DeletePreset))
            editableButtons.Add(AddButton(actions, "Reset adjustments", Sub()
                                                                            If lighting.SelectedIndex = 1 Then
                                                                                draft.Night = New FilterVariant()
                                                                            Else
                                                                                draft.Day = New FilterVariant()
                                                                            End If
                                                                            MarkDirty() : ShowVariant()
                                                                        End Sub))
            AddButton(actions, "Import…", AddressOf ImportPreset)
            AddButton(actions, "Export…", AddressOf ExportPreset)
            editing.Children.Add(note)
            lighting.Items.AddRange({"Day", "Night"}) : lighting.SelectedIndex = 0
            Field(editing, "Lighting", lighting)
            Dim columns As New Columns() : body.Children.Add(columns)
            For Each group In FilterParameters.All.Select(Function(p) p.Group).Distinct()
                Dim sectionPanel = Section(If(group = "Colour" OrElse group = "Bloom", columns.Left, columns.Right), group)
                For Each parameter In FilterParameters.All.Where(Function(p) p.Group = group)
                    Dim control As New Modern.ValueSlider("Filter_" & parameter.Key, parameter.Minimum, parameter.Maximum, parameter.DefaultValue, "%", If(parameter.Key = "brightness", 10D, 1D))
                    sliders.Add(parameter.Key, control) : Field(sectionPanel, parameter.Caption, control)
                    Tip(control, parameter.Help)
                    AddHandler control.ValueChanged, Sub()
                                                         If loading Then Return
                                                         CurrentVariant.Values(parameter.Key) = control.Value : MarkDirty()
                                                     End Sub
                Next
                If group = "Colour" Then
                    Field(sectionPanel, "Image tint", tint) : Field(sectionPanel, "Tint colour", tintColour) : Field(sectionPanel, "Tint strength", tintStrength)
                End If
                If group = "Motion blur" Then sectionPanel.Children.Add(New Label With {.Text = "Unavailable in VR: motion blur stays disabled."})
            Next
            AddHandler lighting.SelectionChanged, Sub() ShowVariant()
            AddHandler editor.SelectionChanged, AddressOf ChangeEditor
            AddHandler tint.Toggled, Sub()
                                         If loading Then Return
                                         CurrentVariant.TintEnabled = tint.IsOn : MarkDirty() : TintState()
                                     End Sub
            AddHandler tintStrength.ValueChanged, Sub()
                                                      If loading Then Return
                                                      CurrentVariant.TintStrength = tintStrength.Value : MarkDirty()
                                                  End Sub
            AddHandler tintColour.Click, Sub()
                                             Dim picker As New TintWindow(CurrentVariant.TintRgb)
                                             If Not picker.Prompt(Me) Then Return
                                             CurrentVariant.TintRgb = picker.Rgb
                                             MarkDirty()
                                             ShowVariant()
                                         End Sub
            ReloadLibrary(settings.DesktopFilterId, settings.DesktopFilterId, settings.VrFilterId)
        End Sub
        Private ReadOnly Property CurrentVariant As FilterVariant
            Get
                Return If(lighting.SelectedIndex = 1, draft.Night, draft.Day)
            End Get
        End Property
        Private Function AddButton(parent As Panel, caption As String, action As Action) As Button
            Dim button As New Button With {.Text = caption}
            AddHandler button.Click, Sub()
                                         Try
                                             action()
                                         Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                                             Confirm(Me, ex.Message, "Filters", MessageBoxButton.OK, MessageBoxImage.Warning)
                                         End Try
                                     End Sub
            parent.Children.Add(button) : Return button
        End Function
        Private Shared Function SelectedId(box As ComboBox) As String
            Return TryCast(box.SelectedItem, FilterPreset)?.Id
        End Function
        Private Sub ReloadLibrary(editId As String, Optional desktopId As String = Nothing, Optional vrId As String = Nothing)
            desktopId = If(desktopId, SelectedId(desktop)) : vrId = If(vrId, SelectedId(headset))
            loading = True
            Try
                Dim warning = "", presets As List(Of FilterPreset)
                Try
                    presets = store.List(warning)
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                    warning = ex.Message : presets = BuiltInFilters.All()
                End Try
                For Each box In {desktop, headset, editor}
                    Dim id = If(box Is desktop, desktopId, If(box Is headset, vrId, editId))
                    box.Items.Clear() : box.Items.AddRange(presets.Cast(Of Object)().ToArray())
                    Dim selected = presets.FirstOrDefault(Function(p) p.Id = id)
                    If selected Is Nothing AndAlso box IsNot editor Then
                        selected = New FilterPreset With {.Id = id, .Name = "Unavailable — choose a preset"} : box.Items.Add(selected)
                    End If
                    box.SelectedItem = If(selected, presets(0))
                Next
                LoadDraft(DirectCast(editor.SelectedItem, FilterPreset))
                If warning.Length > 0 Then note.Text = "Some preset files could not be read. " & warning
            Finally
                loading = False
            End Try
            ShowVariant()
        End Sub
        Private Sub LoadDraft(preset As FilterPreset)
            draft = preset.Copy() : baseline = System.Text.Json.JsonSerializer.Serialize(draft, FilterStore.Json) : dirty = False
            UpdateNote()
        End Sub
        Private Sub ChangeEditor(sender As Object, e As EventArgs)
            If loading OrElse editor.SelectedItem Is Nothing Then Return
            Dim nextPreset = DirectCast(editor.SelectedItem, FilterPreset)
            Try
                If Not LeaveDraft() Then
                    loading = True : editor.SelectedItem = editor.Items.Cast(Of FilterPreset)().First(Function(p) p.Id = draft.Id) : loading = False : Return
                End If
                LoadDraft(store.Load(nextPreset.Id)) : ShowVariant() : SelectForLaunch()
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                loading = True : editor.SelectedItem = editor.Items.Cast(Of FilterPreset)().First(Function(p) p.Id = draft.Id) : loading = False
                Confirm(Me, ex.Message, "Filters", MessageBoxButton.OK, MessageBoxImage.Warning)
            End Try
        End Sub
        Private Sub SelectForLaunch()
            For Each box In {desktop, headset}
                box.SelectedItem = box.Items.Cast(Of FilterPreset)().First(Function(p) p.Id = draft.Id)
            Next
        End Sub
        Private Function LeaveDraft() As Boolean
            If Not dirty Then Return True
            Select Case Confirm(Me, "Save changes to " & draft.Name & "?" & vbCrLf & "Yes: save. No: discard. Cancel: keep editing.", "Unsaved filter", MessageBoxButton.YesNoCancel, MessageBoxImage.Question)
                Case MessageBoxResult.Yes : SaveDraft() : Return True
                Case MessageBoxResult.No : Return True
                Case Else : Return False
            End Select
        End Function
        Private Sub SaveDraft()
            If Not dirty Then Return
            Dim current = System.Text.Json.JsonSerializer.Serialize(store.Load(draft.Id), FilterStore.Json)
            If current <> baseline Then Throw New IOException("This preset changed in another launcher. Export your adjustments, then reselect it before editing again.")
            store.Save(draft) : baseline = System.Text.Json.JsonSerializer.Serialize(draft, FilterStore.Json) : dirty = False : UpdateNote()
        End Sub
        Private Sub MarkDirty()
            dirty = True : UpdateNote()
        End Sub
        Private Sub UpdateNote()
            note.Text = If(BuiltInFilters.Contains(draft.Id), BuiltInFilters.Description(draft.Id) & " Built-in preset; use Save as to adjust it.", If(dirty, "Unsaved adjustments — use Save settings to keep them.", "Shared preset. Save settings keeps your adjustments and launch selections."))
        End Sub
        Private Sub TintState()
            tintColour.IsEnabled = Not BuiltInFilters.Contains(draft.Id) AndAlso tint.IsOn
            tintStrength.IsEnabled = tintColour.IsEnabled
        End Sub
        Private Sub ShowVariant()
            Dim wasLoading = loading : loading = True
            Try
                For Each parameter In FilterParameters.All
                    sliders(parameter.Key).Value = CurrentVariant.Value(parameter)
                    sliders(parameter.Key).IsEnabled = Not BuiltInFilters.Contains(draft.Id)
                Next
                tint.IsOn = CurrentVariant.TintEnabled : tint.IsEnabled = Not BuiltInFilters.Contains(draft.Id)
                tintColour.Text = "#" & CurrentVariant.TintRgb : tintStrength.Value = CurrentVariant.TintStrength : TintState()
                For Each button As Button In editableButtons
                    button.IsEnabled = Not BuiltInFilters.Contains(draft.Id)
                Next
            Finally
                loading = wasLoading
            End Try
        End Sub
        Private Function AskName(initial As String) As String
            Dim dialog As New EditorWindow()
            Dim nameBox As New TextBox With {.Text = initial, .MaxLength = 64}
            Dim ok As New Button With {.Text = "OK", .IsDefault = True}
            AddHandler ok.Click, Sub() dialog.DialogResult = True
            AddHandler dialog.Loaded, Sub()
                                          nameBox.Focus()
                                          nameBox.SelectAll()
                                      End Sub
            ok.IsEnabled = Not String.IsNullOrWhiteSpace(initial)
            AddHandler nameBox.TextChanged, Sub() ok.IsEnabled = Not String.IsNullOrWhiteSpace(nameBox.Text)
            dialog.Layout("Preset name", 480, 210, Stack(New Label With {.Text = "Filter preset name"}, nameBox), ok, New Button With {.Text = "Cancel", .IsCancel = True})
            If Not dialog.Prompt(Me) Then Return Nothing
            Dim name = nameBox.Text.Trim()
            If name.Length = 0 Then Throw New IOException("Enter a preset name.")
            Return name
        End Function
        Private Sub CreateCopy(copy As Boolean)
            Dim source = If(copy, draft.Copy(), New FilterPreset())
            Dim name = AskName(If(copy, draft.Name & " copy", "My filter"))
            If name Is Nothing OrElse Not LeaveDraft() Then Return
            source.Id = Guid.NewGuid().ToString("N") : source.Name = name : store.Save(source) : ReloadLibrary(source.Id) : SelectForLaunch()
        End Sub
        Private Sub RenamePreset()
            Dim name = AskName(draft.Name)
            If name Is Nothing Then Return
            draft.Name = name : MarkDirty() : SaveDraft() : ReloadLibrary(draft.Id)
        End Sub
        Private Sub DeletePreset()
            If {SelectedId(desktop), SelectedId(headset), settings.DesktopFilterId, settings.VrFilterId}.Contains(draft.Id) Then Throw New IOException("Select and save another preset for Desktop and VR before deleting this one.")
            If Confirm(Me, "Delete " & draft.Name & " and its adjustments?", "Delete preset", MessageBoxButton.YesNo, MessageBoxImage.Question) <> MessageBoxResult.Yes Then Return
            store.Delete(draft.Id) : ReloadLibrary("original")
        End Sub
        Private Sub ImportPreset()
            If Not LeaveDraft() Then Return
            Dim dialog As New OpenFileDialog With {.Filter = "DiRT2VR filter (*.json)|*.json", .CheckFileExists = True}
            If dialog.ShowDialog(OwnerOf(Me)) <> True Then Return
            Dim preset = store.Import(dialog.FileName) : ReloadLibrary(preset.Id) : SelectForLaunch()
        End Sub
        Private Sub ExportPreset()
            Dim dialog As New SaveFileDialog With {.Filter = "DiRT2VR filter (*.json)|*.json", .FileName = "filter.d2vrfilter.json", .DefaultExt = "json", .AddExtension = True}
            If dialog.ShowDialog(OwnerOf(Me)) = True Then FilterStore.Export(dialog.FileName, draft)
        End Sub
        Public Sub Save(preferences As VrSettings)
            SaveDraft()
            Dim desktopId = SelectedId(desktop), vrId = SelectedId(headset)
            store.Load(desktopId) : store.Load(vrId)
            preferences.DesktopFilterId = desktopId : preferences.VrFilterId = vrId
        End Sub
        Public Sub ResetSelections()
            For Each box In {desktop, headset}
                box.SelectedItem = box.Items.Cast(Of FilterPreset)().First(Function(p) p.Id = "original")
            Next
        End Sub
    End Class

    Friend Class TintWindow
        Inherits EditorWindow
        Private ReadOnly sample As New Border With {.Height = 48}
        Public Property Rgb As String

        Public Sub New(value As String)
            Dim body = Stack(sample)
            Dim red As New Modern.ValueSlider("TintRed", 0, 255, Convert.ToInt32(value.Substring(0, 2), 16))
            Dim green As New Modern.ValueSlider("TintGreen", 0, 255, Convert.ToInt32(value.Substring(2, 2), 16))
            Dim blue As New Modern.ValueSlider("TintBlue", 0, 255, Convert.ToInt32(value.Substring(4, 2), 16))
            Field(body, "Red", red)
            Field(body, "Green", green)
            Field(body, "Blue", blue)
            Dim update As Action = Sub()
                                       Rgb = $"{red.Value:X2}{green.Value:X2}{blue.Value:X2}"
                                       sample.Background = New Media.SolidColorBrush(Media.Color.FromRgb(CByte(red.Value), CByte(green.Value), CByte(blue.Value)))
                                   End Sub
            For Each slider In {red, green, blue}
                AddHandler slider.ValueChanged, Sub() update()
            Next
            update()
            Dim ok As New Button With {.Text = "Apply", .IsDefault = True}
            AddHandler ok.Click, Sub() DialogResult = True
            Layout("Tint colour", 500, 450, body, ok, New Button With {.Text = "Cancel", .IsCancel = True})
        End Sub
    End Class
End Namespace
