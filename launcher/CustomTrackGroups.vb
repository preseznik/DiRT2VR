Imports System.ComponentModel

' One heading of the custom track list. Collapsing it never changes the chosen track:
' the heading names that track instead.
Public Class CustomTrackGroup
    Implements INotifyPropertyChanged
    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged
    Private chosen As String = ""
    Public ReadOnly Property Title As String
    Public Sub New(title As String)
        Me.Title = title
    End Sub
    ' Remembered at once with the other collapsed sections of the launcher.
    Public Property Collapsed As Boolean
        Get
            Return SectionMemory.IsCollapsed(Title)
        End Get
        Set(value As Boolean)
            If value = Collapsed Then Return
            SectionMemory.Remember(Title, value) : Changed()
        End Set
    End Property
    ' The chosen track while its row is hidden under this heading; otherwise empty.
    Public ReadOnly Property HiddenChoice As String
        Get
            Return If(Collapsed, chosen, "")
        End Get
    End Property
    Friend Sub Choose(track As String)
        If chosen = track Then Return
        chosen = track : Changed()
    End Sub
    Private Sub Changed()
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs("")) ' Every property.
    End Sub
    ' What a screen reader says for the heading.
    Public ReadOnly Property Spoken As String
        Get
            Return Title & If(Collapsed, ", collapsed", ", expanded") & If(HiddenChoice = "", "", ", " & HiddenChoice)
        End Get
    End Property
    Public Overrides Function ToString() As String
        Return Spoken
    End Function
End Class

' Tracks built from a source game, and packs that come ready made.
Public Class CustomTrackGroups
    Public ReadOnly Built As New CustomTrackGroup("Built from source games")
    Public ReadOnly External As New CustomTrackGroup("External downloads")
    ' A saved pack that the launcher no longer finds was an external one: the others are always listed.
    Public Function Find(pack As CustomTrackPack) As CustomTrackGroup
        Return If(pack.External Is Nothing AndAlso pack.Available, Built, External)
    End Function
    ' Nothing while the filters hide the chosen track.
    Public Sub Choose(pack As CustomTrackPack)
        For Each group In {Built, External}
            group.Choose(If(pack IsNot Nothing AndAlso Find(pack) Is group, pack.Name, ""))
        Next
    End Sub
    ' Headings and the tracks of expanded groups, in the order shown. A group without tracks has no heading.
    Public Function Rows(packs As IEnumerable(Of CustomTrackPack)) As Object()
        Return packs.GroupBy(AddressOf Find).SelectMany(Function(g) {CObj(g.Key)}.Concat(g.Where(Function(p) Not g.Key.Collapsed))).ToArray()
    End Function
End Class
