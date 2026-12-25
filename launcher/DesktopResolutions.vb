Imports System.Drawing

Public Structure DisplayMode
    Public Width, Height, Rate As Integer
    Public Sub New(width As Integer, height As Integer, rate As Integer)
        Me.Width = width : Me.Height = height : Me.Rate = rate
    End Sub
    Public ReadOnly Property Size As Size
        Get
            Return New Size(Width, Height)
        End Get
    End Property
End Structure

' The size of the desktop game's picture, for windowed play and exclusive fullscreen. Borderless
' always uses the desktop's size and VR has its own (VrResolution). At startup the game replaces a
' size it doesn't accept with 1280 × 720: windowed, one larger than the desktop; fullscreen, one the
' main display doesn't offer at the saved refresh rate (dirt2_game.exe RVA 0xac39de). The launcher
' therefore offers and applies only sizes that pass.
Public NotInheritable Class DesktopResolutions
    ' Keeps the size saved in the game.
    Public Const GameSetting As String = "game"
    Private Const CurrentMode As Integer = -1
    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure DevMode
        <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=32)> Public DeviceName As String
        Public SpecVersion, DriverVersion, Size, DriverExtra As UShort
        Public Fields As UInteger
        Public PositionX, PositionY As Integer
        Public Orientation, FixedOutput As UInteger
        Public Color, Duplex, YResolution, TrueTypeOption, Collate As Short
        <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=32)> Public FormName As String
        Public LogPixels As UShort
        Public BitsPerPixel, PixelsWidth, PixelsHeight, DisplayFlags, DisplayFrequency As UInteger
        Public IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight As UInteger
    End Structure
    <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function EnumDisplaySettingsW(device As String, index As Integer, ByRef mode As DevMode) As Boolean
    End Function
    Private Shared Function Read(index As Integer) As DisplayMode?
        Dim mode As New DevMode With {.Size = CUShort(Marshal.SizeOf(Of DevMode)())}
        If Not EnumDisplaySettingsW(Nothing, index, mode) Then Return Nothing
        Return New DisplayMode(CInt(mode.PixelsWidth), CInt(mode.PixelsHeight), CInt(mode.DisplayFrequency))
    End Function
    ' The main display's modes: the same list the game reads. Empty when Windows reports none.
    Public Shared Function Modes() As List(Of DisplayMode)
        Dim result As New List(Of DisplayMode)
        Do
            Dim mode = Read(result.Count)
            If Not mode.HasValue Then Return result
            result.Add(mode.Value)
        Loop
    End Function
    ' The main display's size in real pixels, whatever the Windows scaling.
    Public Shared Function Desktop() As Size
        Return Read(CurrentMode).GetValueOrDefault().Size
    End Function
    ' Sizes to choose from, largest first.
    Public Shared Function Offered(modes As IEnumerable(Of DisplayMode), desktop As Size) As List(Of Size)
        Return modes.Select(Function(m) m.Size).Distinct().
            Where(Function(s) s.Width >= 800 AndAlso s.Height >= 600 AndAlso s.Width <= desktop.Width AndAlso s.Height <= desktop.Height).
            OrderByDescending(Function(s) s.Width).ThenByDescending(Function(s) s.Height).ToList()
    End Function
    ' The setting's values for the drop-down list. A saved size this display lacks stays in it, so
    ' saving other settings doesn't lose it.
    Public Shared Function Choices(saved As String, offered As IEnumerable(Of Size)) As List(Of String)
        Dim values As New List(Of String) From {GameSetting}
        values.AddRange(offered.Select(Function(s) $"{s.Width}x{s.Height}"))
        If Not values.Contains(saved) Then values.Add(saved)
        Return values
    End Function
    Public Shared Function Label(value As String, offered As IEnumerable(Of Size)) As String
        If value = GameSetting Then Return "Game setting"
        Dim size = Parse(value)
        Return $"{size.Width} × {size.Height}" & If(offered.Contains(size), "", " (not available on this display)")
    End Function
    ' Empty for the game's own setting.
    Public Shared Function Parse(value As String) As Size
        If value = GameSetting Then Return Size.Empty
        Dim match = System.Text.RegularExpressions.Regex.Match(If(value, ""), "\A([1-9][0-9]{2,4})x([1-9][0-9]{2,4})\z")
        If Not match.Success Then Throw New IOException("Choose Game setting or a listed desktop resolution.")
        Return New Size(Integer.Parse(match.Groups(1).Value, Globalization.CultureInfo.InvariantCulture), Integer.Parse(match.Groups(2).Value, Globalization.CultureInfo.InvariantCulture))
    End Function
    ' The refresh rate to use with a size in exclusive fullscreen: the saved one where the display
    ' offers it, else the next lower one, else the lowest. Zero when the display lacks the size.
    Public Shared Function RefreshRate(modes As IEnumerable(Of DisplayMode), size As Size, saved As Integer) As Integer
        Dim rates = modes.Where(Function(m) m.Size = size).Select(Function(m) m.Rate).ToList()
        If rates.Count = 0 OrElse rates.Contains(saved) Then Return If(rates.Count = 0, 0, saved)
        Dim lower = rates.Where(Function(r) r < saved).ToList()
        Return If(lower.Count > 0, lower.Max(), rates.Min())
    End Function
End Class
