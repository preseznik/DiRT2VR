Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports DiRT2VR.Modern
Imports Button = DiRT2VR.Modern.CommandButton
Imports Label = DiRT2VR.Modern.Notice

Namespace Wpf
    Friend Module Views
        Public Function OwnerOf(child As DependencyObject) As Window
            Return If(TryCast(child, Window), If(child Is Nothing, Nothing, Window.GetWindow(child)))
        End Function

        Public Function Confirm(child As DependencyObject, message As String, caption As String,
                                Optional buttons As MessageBoxButton = MessageBoxButton.OK,
                                Optional image As MessageBoxImage = MessageBoxImage.None,
                                Optional defaultResult As MessageBoxResult = MessageBoxResult.None) As MessageBoxResult
            Dim owner = OwnerOf(child)
            If owner Is Nothing OrElse Not owner.IsVisible Then Return MessageBox.Show(message, caption, buttons, image, defaultResult)
            Return MessageBox.Show(owner, message, caption, buttons, image, defaultResult)
        End Function

        Public Sub SetShown(item As DependencyObject, show As Boolean)
            DirectCast(item, UIElement).Visibility = If(show, Visibility.Visible, Visibility.Collapsed)
        End Sub

        <Runtime.CompilerServices.Extension>
        Public Sub AddRange(items As ItemCollection, values As Collections.IEnumerable)
            For Each value In values
                items.Add(value)
            Next
        End Sub

        <Runtime.CompilerServices.Extension>
        Public Sub AddRange(items As UIElementCollection, values As UIElement())
            For Each value In values
                items.Add(value)
            Next
        End Sub

        Public Function Stack(ParamArray values As UIElement()) As StackPanel
            Dim result As New StackPanel()
            result.Children.AddRange(values)
            Return result
        End Function

        Public Function Row(ParamArray values As UIElement()) As WrapPanel
            Dim result As New WrapPanel()
            result.Children.AddRange(values)
            Return result
        End Function

        Public Function Scroll(child As UIElement) As ScrollViewer
            Return New ScrollViewer With {.Content = child, .VerticalScrollBarVisibility = ScrollBarVisibility.Auto, .Padding = New Thickness(14, 8, 14, 16)}
        End Function

        Public Function Section(parent As Panel, title As String) As StackPanel
            Dim heading As New Primitives.ToggleButton With {.Content = title, .IsChecked = SectionMemory.IsCollapsed(title)}
            heading.SetResourceReference(FrameworkElement.StyleProperty, "SectionHeading")
            Dim body As New StackPanel With {.Margin = New Thickness(2, 6, 2, 4)}
            SetShown(body, Not heading.IsChecked.GetValueOrDefault())
            AddHandler heading.Click, Sub()
                                          Dim collapsed = heading.IsChecked.GetValueOrDefault()
                                          SetShown(body, Not collapsed)
                                          SectionMemory.Remember(title, collapsed)
                                      End Sub
            Dim card As New Border With {.Child = Stack(heading, body), .CornerRadius = New CornerRadius(8),
                .Margin = New Thickness(0, 0, 0, 12), .Padding = New Thickness(16, 10, 16, 12)}
            card.SetResourceReference(Border.BackgroundProperty, "Panel")
            parent.Children.Add(card)
            Return body
        End Function

        Public Sub Mark(parent As Panel, item As FrameworkElement)
            If Not NewFeatures.IsNew(item.Name) Then Return
            Dim badge As New Label With {.Text = "NEW", .FontSize = 11, .FontWeight = FontWeights.Bold, .Margin = New Thickness(8, 0, 0, 0)}
            badge.SetResourceReference(TextBlock.ForegroundProperty, "Good")
            parent.Children.Add(badge)
        End Sub

        Public Function Field(parent As Panel, title As String, item As FrameworkElement) As Label
            Dim caption As Label = Nothing
            Dim fieldRow As New StackPanel With {.Margin = New Thickness(0, 3, 0, 6)}
            If title <> "" Then
                caption = New Label With {.Text = title, .FontSize = 13}
                caption.SetResourceReference(TextBlock.ForegroundProperty, "Muted")
                Dim line = Row(caption)
                Mark(line, item)
                fieldRow.Children.Add(line)
                Automation.AutomationProperties.SetName(item, title)
            End If
            fieldRow.Children.Add(item)
            parent.Children.Add(fieldRow)
            Return caption
        End Function

        Public Function MenuOption(menu As ContextMenu, title As String, Optional action As Action = Nothing) As MenuItem
            Dim item As New MenuItem With {.Header = title}
            If action IsNot Nothing Then AddHandler item.Click, Sub() action()
            menu.Items.Add(item)
            Return item
        End Function

        Public Sub OpenMenu(target As FrameworkElement, menu As ContextMenu)
            menu.PlacementTarget = target
            menu.Placement = Primitives.PlacementMode.Bottom
            menu.IsOpen = True
        End Sub

        Public Sub Tip(item As FrameworkElement, message As String)
            item.ToolTip = message
            ToolTipService.SetShowOnDisabled(item, True)
            ToolTipService.SetShowDuration(item, 15000)
        End Sub

        Public Function HelpLink(action As Action) As Button
            Dim link As New Button With {.Text = "Help", .HorizontalAlignment = HorizontalAlignment.Left}
            AddHandler link.Click, Sub() action()
            Return link
        End Function

        ' Replacing a WPF ComboBox item can clear the current selection.
        Public Sub Relabel(box As ComboBox, index As Integer, label As String)
            If CStr(box.Items(index)) = label Then Return
            Dim selected = box.SelectedIndex
            box.Items(index) = label
            box.SelectedIndex = selected
        End Sub

        Public Function Choice(name As String) As ComboBox
            Return New ComboBox With {.Name = name, .MaxDropDownHeight = 360}
        End Function

        Public Function VirtualKey(e As KeyEventArgs) As Integer
            Return KeyInterop.VirtualKeyFromKey(If(e.Key = Key.System, e.SystemKey, e.Key))
        End Function
    End Module
End Namespace
