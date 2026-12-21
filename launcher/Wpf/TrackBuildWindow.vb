Imports System.Windows
Imports System.Windows.Controls
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice
Imports CheckBox = DiRT2VR.Modern.Flag
Imports Microsoft.Win32
Imports DiRT2VR.CustomTracks

Namespace Wpf
    Public Class TrackBuildWindow
        Inherits EditorWindow
        Private ReadOnly source As New ComboBox With {.Name = "Dirt3SourceFolder", .IsEditable = True}
        Private ReadOnly choices As New List(Of CheckBox)
        Private ReadOnly quality As New CheckBox With {.Name = "BuildHighQualityAssets", .Text = "Build with high quality assets"}
        Private ReadOnly performance As New CheckBox With {.Name = "BuildPerformanceAssets", .Text = "Build performance version"}
        Public ReadOnly Property PerformanceAssets As Boolean
            Get
                Return performance.IsOn
            End Get
        End Property
        Public ReadOnly Property HighQualityAssets As Boolean
            Get
                Return quality.IsOn
            End Get
        End Property
        Private ReadOnly selectionStatus As New Label With {.Name = "BuildLayoutCount"}
        Private ReadOnly install As New Button With {.Name = "ConfirmTrackBuild", .Text = "Build and install"}
        Public ReadOnly Property SelectedLayoutIds As String()
            Get
                Return choices.Where(Function(c) c.IsOn).Select(Function(c) CStr(c.Tag)).ToArray()
            End Get
        End Property
        Private Sub UpdateSelection()
            Dim count = SelectedLayoutIds.Length
            selectionStatus.Text = count.ToString() & " of " & choices.Count.ToString() & " layouts selected"
            install.IsEnabled = count > 0
        End Sub
        Public ReadOnly Property SourceFolder As String
            Get
                Return source.Text.Trim().Trim(""""c)
            End Get
        End Property
        Public Sub New(previous As String, detected As String(), offer As ConversionProfile, Optional selectedIds As String() = Nothing, Optional installed As PackReceipt = Nothing, Optional highQualityAssets As Boolean = False, Optional performanceAssets As Boolean = False)
            Dim conditions = offer.Id = "nordschleife" OrElse offer.Id = "misty-loch"
            Dim sourceGame = TrackPacks.Get(offer.Id).SourceName
            source.Name = If(TrackPacks.Get(offer.Id).SourceGame = "assettocorsa", "AssettoCorsaSourceFolder", If(TrackPacks.Get(offer.Id).SourceGame = "grid2", "Grid2SourceFolder", "Dirt3SourceFolder"))
            If TrackPacks.Get(offer.Id).SourceGame = "dirtrally" Then source.Name = "DirtRallySourceFolder"
            Dim content As New StackPanel
            content.Children.Add(New Label With {.Text = "Choose your " & sourceGame & " folder"})
            content.Children.Add(New Label With {.Text = "Select a detected installation, paste its folder path, or use Browse."})
            source.Items.AddRange(detected.Cast(Of Object).ToArray())
            source.Text = If(previous <> "", previous, detected.FirstOrDefault())
            content.Children.Add(source)
            Dim browse As New Button With {.Text = "Browse…"}
            AddHandler browse.Click, Sub()
                                         Dim picker As New OpenFolderDialog With {.Title = "Select " & sourceGame}
                                         If picker.ShowDialog(OwnerOf(Me)) = True Then source.Text = picker.FolderName
                                     End Sub
            content.Children.Add(browse)
            content.Children.Add(New Label With {.Text = "Layouts to build"})
            content.Children.Add(New Label With {.Text = If(conditions, "All lighting presets are built together.", "Only checked layouts are built. Unchecked layouts already installed will be kept.")})
            Dim selectionButtons As New WrapPanel
            Dim all As New Button With {.Name = "SelectAllLayouts", .Text = "Select all"}
            Dim none As New Button With {.Name = "SelectNoLayouts", .Text = "Select none"}
            AddHandler all.Click, Sub()
                                      For Each choice As CheckBox In choices : choice.IsOn = True : Next
                                  End Sub
            AddHandler none.Click, Sub()
                                       For Each choice As CheckBox In choices : choice.IsOn = False : Next
                                   End Sub
            selectionButtons.Children.AddRange({all, none}) : SetShown(selectionButtons, Not conditions) : content.Children.Add(selectionButtons)
            For Each trackLayout In offer.Layouts
                Dim session = installed?.Sessions.FirstOrDefault(Function(s) s.LayoutId = trackLayout.Id)
                Dim status = If(session Is Nothing, "Not installed", "Installed")
                If offer.Id = "pikes-peak" AndAlso session IsNot Nothing Then status &= " · " & If(session.PerformanceAssets, "Performance", "Standard")
                Dim choice As New CheckBox With {.Name = "BuildLayout_" & choices.Count, .Tag = trackLayout.Id,
                    .Text = If(conditions, trackLayout.Condition, trackLayout.Name) & " · " & status,
                    .IsOn = conditions OrElse selectedIds Is Nothing OrElse selectedIds.Contains(trackLayout.Id, StringComparer.Ordinal), .IsEnabled = Not conditions}
                choices.Add(choice) : content.Children.Add(choice)
                AddHandler choice.Toggled, Sub() UpdateSelection()
            Next
            If offer.Id = "misty-loch" OrElse offer.Id = "nordschleife" Then
                content.Children.Add(New Label With {.Name = "InstalledAssetQuality", .Text = "Installed assets: " & If(installed Is Nothing, "Not installed", If(installed.HighQualityAssets, "High quality", "Standard"))})
                quality.IsOn = highQualityAssets
                content.Children.Add(quality)
                content.Children.Add(New Label With {.Text = If(offer.Id = "nordschleife", "Source ambient shading, materials and scenery shadows. Uses the local CSP ambient patch when available; higher GPU and memory use. Requires rebuilding.", "More faithful materials and denser grass. Higher GPU and memory use; requires rebuilding.")})
            End If
            If offer.Id = "pikes-peak" Then
                performance.IsOn = performanceAssets
                content.Children.Add(performance)
                content.Children.Add(New Label With {.Text = "Keeps every tree, with simpler distant trees and smaller scenery textures. Applies to checked layouts on desktop and in VR. Changing this option requires rebuilding those layouts."})
            End If
            content.Children.Add(New Label With {.Text = $"Conversion runs locally. Allow up to {Math.Ceiling(offer.StagingBytes / 1073741824.0)} GB of working space. Your original games stay unchanged."})
            UpdateSelection()
            Dim cancel As New Button With {.Text = "Cancel", .IsCancel = True}
            AddHandler install.Click, Sub()
                                          If SelectedLayoutIds.Length = 0 Then Return
                                          If Not Directory.Exists(IO.Path.Combine(SourceFolder, CustomTrackService.SourceTrackFolder(offer.Id))) Then
                                              Confirm(Me, "Choose the " & sourceGame & " game folder containing the " & offer.Name & " track files.", Title, MessageBoxButton.OK, MessageBoxImage.Information)
                                              Return
                                          End If
                                          DialogResult = True
                                      End Sub
            Layout("Build " & offer.Name & " layouts — " & sourceGame, 740, 690, content, selectionStatus, install, cancel)
        End Sub
    End Class
End Namespace
