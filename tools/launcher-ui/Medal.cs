using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DiRT2VR.Modern;

// Gold, silver and bronze for places 1 to 3 of a leaderboard. Classic uses the same picture as a bitmap.
public static class Medal
{
    static readonly string[] names={"Gold medal","Silver medal","Bronze medal"};
    // Bright metal, dark metal, text on a dark surface, text on a light one.
    static readonly string[][] colours={
        new[] {"#FFE27A","#D79A12","#FFD257","#855E00"},
        new[] {"#F4F7FA","#94A1AE","#D6E3F1","#56636F"},
        new[] {"#F0B27F","#A85B28","#F5BB90","#93491C"}};
    static readonly ImageSource[] pictures={Draw(1),Draw(2),Draw(3)};

    public static string Name(int place) => names[place-1];
    public static ImageSource Picture(int place) => pictures[place-1];
    public static Color Ink(int place,bool dark) => Colour(colours[place-1][dark?2:3]);
    static Color Colour(string value) => (Color)ColorConverter.ConvertFromString(value);

    static ImageSource Draw(int place) {
        Brush Fill(string value) => new SolidColorBrush(Colour(value));
        var metal=colours[place-1];
        var group=new DrawingGroup();
        void Add(Brush? fill,Pen? line,Geometry shape) => group.Children.Add(new GeometryDrawing(fill,line,shape));
        // The full square: the same size for every medal, with a little air around it.
        Add(Brushes.Transparent,null,new RectangleGeometry(new Rect(-1.5,-1.5,27,27)));
        Add(Fill("#2F62AD"),null,Geometry.Parse("M18.5,0 L12.5,0 L7.5,10 L13.5,12 Z"));
        Add(Fill("#5B9BEF"),null,Geometry.Parse("M5.5,0 L11.5,0 L16.5,10 L10.5,12 Z"));
        Add(new LinearGradientBrush(Colour(metal[0]),Colour(metal[1]),60),new Pen(Fill(metal[1]),1),new EllipseGeometry(new Point(12,16),7.4,7.4));
        var digit=new FormattedText(place.ToString(CultureInfo.InvariantCulture),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),11,Brushes.Black,1).BuildGeometry(new Point());
        var size=digit.Bounds;
        digit.Transform=new TranslateTransform(12-size.X-size.Width/2,16-size.Y-size.Height/2);
        Add(Fill("#33240C"),null,digit);
        var picture=new DrawingImage(group);
        picture.Freeze();
        return picture;
    }

    public static BitmapSource Bitmap(int place,int pixels) {
        var visual=new DrawingVisual();
        using(var context=visual.RenderOpen()) context.DrawImage(Picture(place),new Rect(0,0,pixels,pixels));
        var bitmap=new RenderTargetBitmap(pixels,pixels,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    // In a list with medals every row leaves room for one, so that the first column stays in line. Place 0 has none.
    public static void Mark(ListBoxItem row,int place) {
        var cells=(Grid)row.Content;
        var first=cells.Children[0];
        cells.Children.RemoveAt(0);
        var medal=new Image {Width=24,Height=24,Margin=new Thickness(2,0,2,0),VerticalAlignment=VerticalAlignment.Center};
        if(place>0) {
            medal.Source=Picture(place);
            AutomationProperties.SetName(medal,Name(place));
            var ink=Ink(place,true);
            row.Foreground=new SolidColorBrush(ink);
            // A faint strip of the metal, as wide as the row. A selected row still shows through.
            ink.A=30;
            row.Content=null;
            row.Content=new Border {Child=cells,Background=new SolidColorBrush(ink),CornerRadius=new CornerRadius(4),
                Margin=new Thickness(-8,-4,-8,-4),Padding=new Thickness(8,4,8,4)};
        }
        var cell=new DockPanel();
        DockPanel.SetDock(medal,Dock.Left);
        cell.Children.Add(medal);cell.Children.Add(first);
        cells.Children.Insert(0,cell);
    }
}
