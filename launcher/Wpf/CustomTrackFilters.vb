Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports CheckBox = DiRT2VR.Modern.Flag
Imports DiRT2VR.CustomTracks

Namespace Wpf
    ' This is a catalogue filter, never a substitute for launch-time file verification.
    Public Class CustomTrackFilters
        Inherits WrapPanel
        Public Event Changed As EventHandler
        Public ReadOnly Sources As New Button With {.Name = "CustomTrackSources"}
        Public ReadOnly InstalledOnly As New CheckBox With {.Name = "CustomInstalledOnly", .Text = "Installed tracks only"}
        Public ReadOnly RefreshList As New Button With {.Name = "RefreshCustomTracks", .Text = "Refresh"}
        Public ReadOnly Folders As New Button With {.Name = "ExternalPackFolders", .Text = "External folders…"}
        Public ReadOnly InstallZip As New Button With {.Name = "InstallPackZip", .Text = "Install ZIP…"}
        Private ReadOnly choices As New ContextMenu
        Private ReadOnly all As New MenuItem With {.Header = "All source games", .StaysOpenOnClick = True}
        Private ReadOnly games As New Dictionary(Of String, MenuItem)(StringComparer.Ordinal)
        Private selected As HashSet(Of String) ' Nothing means all, including future source games.
        Private installedSources As New HashSet(Of String)(StringComparer.Ordinal)
        Public Sub New()
            Name = "CustomTrackFilters"
            Margin = New Thickness(0) : Children.AddRange({Sources, InstalledOnly, RefreshList, Folders, InstallZip})
            Mark(Me, InstallZip)
            Tip(InstallZip, "Install downloaded tracks and cars from their ZIP files." & vbCrLf & "You can also drop the files anywhere on this window.")
            choices.Items.Add(all) : choices.Items.Add(New Separator())
            For Each source In TrackPacks.All.GroupBy(Function(p) p.SourceGame).OrderBy(Function(g) g.First().SourceName)
                Dim id = source.Key, item As New MenuItem With {.Header = source.First().SourceName, .StaysOpenOnClick = True}
                games.Add(id, item) : choices.Items.Add(item)
                AddHandler item.Click, Sub()
                                           If selected Is Nothing Then selected = games.Keys.ToHashSet(StringComparer.Ordinal)
                                           If Not selected.Remove(id) Then selected.Add(id)
                                           If selected.SetEquals(games.Keys) Then selected = Nothing
                                           NotifyChange()
                                       End Sub
            Next
            If Not games.ContainsKey("external") Then
                Dim item As New MenuItem With {.Header = "External", .StaysOpenOnClick = True}
                games.Add("external", item) : choices.Items.Add(item)
                AddHandler item.Click, Sub()
                                           If selected Is Nothing Then selected = games.Keys.ToHashSet(StringComparer.Ordinal)
                                           If Not selected.Remove("external") Then selected.Add("external")
                                           If selected.SetEquals(games.Keys) Then selected = Nothing
                                           NotifyChange()
                                       End Sub
            End If
            AddHandler all.Click, Sub()
                                      selected = Nothing : NotifyChange()
                                  End Sub
            ' Multiple checks in one visit; Escape or clicking outside still closes it.
            AddHandler Sources.Click, Sub()
                                          UpdateChoices()
                                          OpenMenu(Sources, choices)
                                      End Sub
            AddHandler InstalledOnly.Toggled, Sub() NotifyChange()
            UpdateChoices()
        End Sub
        Public Sub Restore(sourceIds As String(), installed As Boolean)
            selected = If(sourceIds Is Nothing, Nothing, sourceIds.Where(Function(id) Not String.IsNullOrWhiteSpace(id)).ToHashSet(StringComparer.Ordinal))
            InstalledOnly.IsOn = installed : UpdateChoices()
        End Sub
        Public ReadOnly Property SourceIds As String()
            Get
                Return selected?.OrderBy(Function(id) id).ToArray()
            End Get
        End Property
        Public Function Includes(pack As CustomTrackPack, isInstalled As Boolean) As Boolean
            Return (Not InstalledOnly.IsOn OrElse isInstalled) AndAlso
                (selected Is Nothing OrElse selected.Contains(pack.SourceGame))
        End Function
        Public Sub SetInstalledSources(ids As IEnumerable(Of String))
            installedSources = ids.ToHashSet(StringComparer.Ordinal)
            UpdateChoices()
        End Sub
        Public Sub ShowAll()
            selected = Nothing
            If InstalledOnly.IsOn Then
                InstalledOnly.IsOn = False
            Else
                NotifyChange()
            End If
        End Sub
        Private Sub NotifyChange()
            UpdateChoices() : RaiseEvent Changed(Me, EventArgs.Empty)
        End Sub
        Private Sub UpdateChoices()
            all.IsChecked = selected Is Nothing
            For Each entry In games
                entry.Value.IsChecked = selected Is Nothing OrElse selected.Contains(entry.Key)
                SetShown(entry.Value, Not InstalledOnly.IsOn OrElse installedSources.Contains(entry.Key))
            Next
            Dim summary = If(selected Is Nothing, "All games", If(selected.Count = 0, "None", If(selected.Count = 1 AndAlso games.ContainsKey(selected.First()), CStr(games(selected.First()).Header), selected.Count.ToString() & " games")))
            Sources.Text = "Source: " & summary & "  ▾"
            Sources.ToolTip = "Choose any combination of source games. Escape closes the menu."
        End Sub
    End Class
End Namespace
