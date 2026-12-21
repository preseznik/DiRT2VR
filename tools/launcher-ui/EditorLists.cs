using System;
using System.Windows.Media;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using F = System.Windows.Forms;

namespace DiRT2VR.Modern;

public sealed partial class Shell
{
    sealed partial class EditorView
    {
        FrameworkElement Records(F.ListView source) {
            var photos=source.LargeImageList!=null;
            var list=new ListBox { Height=photos?300:220,
                SelectionMode=source.MultiSelect?SelectionMode.Extended:SelectionMode.Single };
            var panel=new StackPanel();
            var widths=source.Columns.Cast<F.ColumnHeader>().Select(c=>Math.Clamp(c.Width,80,360)).ToArray();
            Grid Cells(string[] values) {
                var row=new Grid();
                for(int i=0;i<values.Length;i++) {
                    row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(widths[i],GridUnitType.Star)});
                    var label=Text(values[i]);
                    label.Margin=new Thickness(2,2,6,2);
                    Grid.SetColumn(label,i);
                    row.Children.Add(label);
                }
                return row;
            }
            if(photos) {
                list.ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)));
            } else {
                var heading=Cells(source.Columns.Cast<F.ColumnHeader>().Select(c=>c.Text).ToArray());
                heading.Margin=new Thickness(11,4,22,6);
                TextBlock.SetForeground(heading,shell.Color("Accent"));
                Add(panel,heading);
            }
            Add(panel,list);
            bool updating=false;
            void Sync() {
                updating=true;
                try {
                    list.Items.Clear();
                    foreach(F.ListViewItem entry in source.Items) {
                        FrameworkElement row;
                        if(photos) {
                            var tile=new StackPanel {Width=184};
                            var image=new Image {Width=180,Height=104};
                            Add(tile,image,Text(entry.Text));
                            row=tile;
                        } else row=Cells(entry.SubItems.Cast<F.ListViewItem.ListViewSubItem>().Select(c=>c.Text).ToArray());
                        var item=new ListBoxItem {Content=row,Tag=entry,IsSelected=entry.Selected};
                        if(entry.ToolTipText.Length>0)item.ToolTip=entry.ToolTipText;
                        list.Items.Add(item);
                        if(photos && entry.ImageKey.Length>0 && source.LargeImageList!.Images[entry.ImageKey] is System.Drawing.Image thumb) {
                            using(thumb)SetThumbnail(item,thumb);
                        }
                    }
                    if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);
                } finally { updating=false; }
            }
            list.SelectionChanged+=(_,e)=>{
                if(updating)return;
                foreach(ListBoxItem row in e.RemovedItems)((F.ListViewItem)row.Tag).Selected=false;
                foreach(ListBoxItem row in e.AddedItems)((F.ListViewItem)row.Tag).Selected=true;
            };
            if(photos) {
                void Run(string name) {
                    if(source.Parent?.Controls.Find(name,true).FirstOrDefault() is F.Button button)button.PerformClick();
                }
                list.MouseDoubleClick+=(_,_)=>Run("ViewPhoto");
                list.PreviewKeyDown+=(_,e)=>{
                    if(e.Key is Key.Delete or Key.Enter) {
                        e.Handled=true;
                        Run(e.Key==Key.Delete?"DeletePhoto":"ViewPhoto");
                    }
                };
            }
            Observe(source,Sync);
            return panel;
        }
    }

    static ListBoxItem? Item(F.ListViewItem entry) {
        if(entry.ListView==null || !views.TryGetValue(entry.ListView,out var view))return null;
        var list=(ListBox)((StackPanel)view).Children.OfType<ListBox>().Single();
        if(entry.Index<0 || entry.Index>=list.Items.Count)return null;
        var item=(ListBoxItem)list.Items[entry.Index];
        return item.Tag==entry?item:null;
    }

    public static void Highlight(F.ListViewItem entry,bool pressed) {
        if(Item(entry)?.Content is Grid row)
            row.Background=pressed?(System.Windows.Media.Brush)row.FindResource("AccentDim"):null;
    }

    public static void Thumbnail(F.ListViewItem entry,System.Drawing.Image thumb) {
        if(Item(entry) is ListBoxItem item)SetThumbnail(item,thumb);
    }

    static void SetThumbnail(ListBoxItem item,System.Drawing.Image thumb) {
        var image=(Image)((StackPanel)item.Content).Children[0];
        image.Source=Photo((System.Drawing.Bitmap)thumb);
    }

    static BitmapSource Photo(System.Drawing.Bitmap bitmap) {
        var bits=bitmap.LockBits(new System.Drawing.Rectangle(0,0,bitmap.Width,bitmap.Height),
            System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try {
            return BitmapSource.Create(bitmap.Width,bitmap.Height,96,96,PixelFormats.Bgra32,null,
                bits.Scan0,bits.Stride*bits.Height,bits.Stride);
        } finally { bitmap.UnlockBits(bits); }
    }
}
