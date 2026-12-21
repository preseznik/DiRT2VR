using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using F = System.Windows.Forms;

namespace DiRT2VR.Modern;

// The shared editor definitions own validation, device handles and commands. The
// visual tree, focus, layout, scrolling and all user input belong to WPF.
public enum EditorPart { Default, Columns, Field, Section, Binding, Headings, Keys, Assignments,
                         Slider, Meter, Gesture, Badge, Detail, Monitor }

public sealed partial class Shell
{
    static readonly ConditionalWeakTable<F.Control, FrameworkElement> views=new();

    public static void Menu(F.Button anchor,F.ContextMenuStrip source) {
        if(!views.TryGetValue(anchor,out var view)) {
            source.Show(anchor,new System.Drawing.Point(0,anchor.Height));
            return;
        }
        var menu=new ContextMenu { PlacementTarget=view,Placement=PlacementMode.Bottom };
        var choices=new List<(F.ToolStripMenuItem Item, MenuItem Choice)>();
        foreach(F.ToolStripItem item in source.Items) {
            if(!item.Available)continue;
            if(item is F.ToolStripSeparator) { menu.Items.Add(new Separator()); continue; }
            var choice=new MenuItem {Header=item.Text,IsEnabled=item.Enabled,
                IsChecked=item is F.ToolStripMenuItem {Checked:true}};
            if(item is F.ToolStripMenuItem option)choices.Add((option,choice));
            choice.StaysOpenOnClick=anchor.Name=="CustomTrackSources";
            choice.Click+=(_,_)=>{
                item.PerformClick();
                foreach(var (entry,control) in choices) {
                    control.IsChecked=entry.Checked;
                    control.Visibility=entry.Available?Visibility.Visible:Visibility.Collapsed;
                }
            };
            menu.Items.Add(choice);
        }
        menu.IsOpen=true;
    }

    public void Editor(F.ScrollableControl page,string key,Func<F.Control,EditorPart> describe,
                       Func<F.Control,string?> hint,Func<F.Keys,bool>? capture=null) {
        var definitions=page.Controls.Cast<F.Control>().ToArray();
        // Keep the command owners in the same form for device input, async work,
        // DialogResult and disposal. They have no viewport or tab stop.
        var model=new F.ContainerControl {TabStop=false,AutoScaleMode=F.AutoScaleMode.None,
            Width=page.ClientSize.Width,Height=0,AccessibleRole=F.AccessibleRole.None};
        page.SuspendLayout();
        page.AutoScroll=false;
        page.Padding=F.Padding.Empty;
        page.Controls.Add(model);
        model.Controls.AddRange(definitions);
        page.SizeChanged+=(_,_)=>model.Width=page.ClientSize.Width;
        var editor=new EditorView(this,describe,hint);
        var body=new StackPanel { MaxWidth=1320 };
        var layout=new DockPanel();
        foreach(var source in definitions.OrderBy(c=>c.Dock==F.DockStyle.Fill?1:0)) {
            var view=editor.Build(source);
            if(source.Dock==F.DockStyle.Bottom) {
                DockPanel.SetDock(view,Dock.Bottom);
                view.Margin=new Thickness(16,6,16,10);
                layout.Children.Add(view);
            } else if(source is F.PictureBox)layout.Children.Add(view);
            else body.Children.Add(view);
        }
        if(body.Children.Count>0)layout.Children.Add(Scroll(body));
        if(capture!=null)layout.PreviewKeyDown+=(_,e)=>{
            var key=e.Key==Key.System?e.SystemKey:e.Key;
            if(capture((F.Keys)KeyInterop.VirtualKeyFromKey(key)|F.Control.ModifierKeys))e.Handled=true;
        };
        var host=Host("Modern"+key,layout,"Surface");
        page.Controls.Add(host);
        page.ResumeLayout(true);
    }

    sealed partial class EditorView(Shell shell,Func<F.Control,EditorPart> describe,Func<F.Control,string?> hint)
    {
        static readonly Thickness Gap=new(4,4,4,5);

        public FrameworkElement Build(F.Control source) {
            if(views.TryGetValue(source,out var cached))return cached;
            var kind=describe(source);
            var view=Create(source,kind);
            views.Add(source,view);
            if(!string.IsNullOrEmpty(source.Name)) {
                AutomationProperties.SetAutomationId(view,source.Name);
                if(char.IsLetter(source.Name[0]) && source.Name.All(c=>char.IsLetterOrDigit(c)||c=='_'))view.Name=source.Name;
            }
            if(source.AccessibleName is string name)AutomationProperties.SetName(view,name);
            var tip=hint(source);
            if(!string.IsNullOrEmpty(tip) && view.ToolTip==null) {
                view.ToolTip=tip;
                ToolTipService.SetShowOnDisabled(view,true);
                ToolTipService.SetShowDuration(view,20000);
            }
            view.Margin=Gap;
            view.IsEnabled=source.Enabled;
            source.EnabledChanged+=(_,_)=>view.IsEnabled=source.Enabled;
            Show(view,source.Visible);
            source.VisibleChanged+=(_,_)=>Show(view,source.Visible);
            return view;
        }

        FrameworkElement Create(F.Control source,EditorPart kind) {
            switch(kind) {
                case EditorPart.Section:
                    var header=(F.Button)source;
                    var section=shell.Styled(new ToggleButton(),"SectionHeading");
                    void Heading() {
                        section.Content=header.AccessibleName;
                        section.IsChecked=header.Text.StartsWith("▸");
                    }
                    Heading();
                    header.TextChanged+=(_,_)=>Heading();
                    section.Click+=(_,_)=>{header.PerformClick();Heading();};
                    return section;
                case EditorPart.Field:
                case EditorPart.Detail:
                    var field=new DockPanel {LastChildFill=true};
                    var label=Build(source.Controls[0]);
                    label.Width=kind==EditorPart.Detail?150:158;
                    if(source.Controls.Count>2) {
                        var mark=Build(source.Controls[2]);
                        DockPanel.SetDock(mark,Dock.Right);
                        Add(field,mark);
                    }
                    Add(field,label,Build(source.Controls[1]));
                    field.SizeChanged+=(_,_)=> {
                        bool stack=field.ActualWidth<430;
                        DockPanel.SetDock(label,stack?Dock.Top:Dock.Left);
                        label.Width=stack?double.NaN:Math.Min(170,field.ActualWidth*.37);
                    };
                    return field;
                case EditorPart.Binding:
                case EditorPart.Headings:
                    var row=new Grid();
                    foreach(var weight in new[]{.30,.24,.46})
                        row.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(weight,GridUnitType.Star) });
                    var items=source.Controls;
                    var title=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
                    Add(title,Build(items[0]));
                    if(items.Count>5)Add(title,Build(items[5]));
                    var keyboard=Build(items[kind==EditorPart.Headings?1:2]);
                    var gamepad=Build(items[kind==EditorPart.Headings?2:4]);
                    Grid.SetColumn(keyboard,1);Grid.SetColumn(gamepad,2);
                    Add(row,title,keyboard,gamepad);
                    return row;
                case EditorPart.Columns:
                    var columns=Columns();
                    var left=Build(source.Controls[0]);
                    var right=Build(source.Controls[1]);
                    columns.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);
                    columns.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
                    columns.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
                    Add(columns,left,right);
                    columns.SizeChanged+=(_,_)=>{
                        bool wide=columns.ActualWidth>=860;
                        Grid.SetColumn(right,wide?2:0);Grid.SetRow(right,wide?0:1);
                        Grid.SetColumnSpan(left,wide?1:3);Grid.SetColumnSpan(right,wide?1:3);
                    };
                    return columns;
                case EditorPart.Slider: return Value(source);
                case EditorPart.Meter: return Meter(source);
                case EditorPart.Gesture: return Gesture(source);
                case EditorPart.Assignments: return Group(source.Controls[1],true);
                case EditorPart.Keys: return Group(source,true);
                case EditorPart.Monitor: return Monitor(source.Controls[0]);
            }
            switch(source) {
                case F.LinkLabel link: return shell.ActionButton(link.Text,()=>((F.IButtonControl)link).PerformClick(),"Quiet");
                case F.Label caption:
                    var text=Text(caption.Text);
                    if(kind==EditorPart.Badge || caption.Text=="RECOMMENDED") {
                        text.Foreground=shell.Color("Good");text.FontSize=12;
                    } else if(caption.Font.Bold) {
                        text.FontWeight=FontWeights.SemiBold;
                        text.FontSize=caption.Font.Size>11?18:14;
                    } else text.Foreground=shell.Color("Muted");
                    caption.TextChanged+=(_,_)=>text.Text=caption.Text;
                    return text;
                case F.Button command:
                    var button=shell.ActionButton(command.Text,command.PerformClick,
                        command.DialogResult==F.DialogResult.OK?"Primary":null);
                    button.HorizontalAlignment=HorizontalAlignment.Left;
                    command.TextChanged+=(_,_)=>button.Content=command.Text;
                    if(command.Tag is "binding" or "remove" || command.Name=="AddControllerBinding")
                        button.ToolTip=command.AccessibleName;
                    return button;
                case F.RadioButton radio:
                    var option=new RadioButton {Content=radio.Text,IsChecked=radio.Checked};
                    if(radio.Appearance==F.Appearance.Button)shell.Styled(option,"Segment");
                    option.Checked+=(_,_)=>radio.Checked=true;
                    radio.CheckedChanged+=(_,_)=>option.IsChecked=radio.Checked;
                    radio.TextChanged+=(_,_)=>option.Content=radio.Text;
                    return option;
                case F.CheckBox check:
                    var checkText=Text(check.Text);
                    var box=new CheckBox { Content=checkText,IsChecked=check.Checked,VerticalAlignment=VerticalAlignment.Center };
                    box.Click+=(_,_)=>{check.Checked=box.IsChecked==true;box.IsChecked=check.Checked;};
                    check.CheckedChanged+=(_,_)=>box.IsChecked=check.Checked;
                    check.TextChanged+=(_,_)=>checkText.Text=check.Text;
                    return box;
                case F.ComboBox combo:return Choice(combo);
                case F.ListBox list:return Options(list);
                case F.ListView table:return Records(table);
                case F.PictureBox picture:
                    var image=new Image {Stretch=Stretch.Uniform};
                    Observe(picture,()=>image.Source=picture.Image is System.Drawing.Bitmap bitmap?Photo(bitmap):null);
                    image.MouseLeftButtonDown+=(_,e)=>{
                        if(e.ClickCount==2 && picture.Parent?.Controls.Find("FullScreenPhoto",true).FirstOrDefault() is F.Button full)
                            full.PerformClick();
                    };
                    return image;
                case F.TextBox input:
                    var edit=new TextBox {Text=input.Text,IsReadOnly=input.ReadOnly,MaxLength=input.MaxLength,
                        TextWrapping=input.Multiline?TextWrapping.Wrap:TextWrapping.NoWrap,MinWidth=130};
                    edit.TextChanged+=(_,_)=>{if(input.Text!=edit.Text)input.Text=edit.Text;};
                    input.TextChanged+=(_,_)=>{if(input.Text!=edit.Text)edit.Text=input.Text;};
                    return edit;
                case F.ProgressBar progress:return Progress(progress);
                case F.FlowLayoutPanel flow when flow.FlowDirection!=F.FlowDirection.TopDown:
                    return Group(source,true);
                case F.TableLayoutPanel table when table.ColumnCount>1:
                    return Group(source,true);
                default:
                    var stack=Group(source,false);
                    if(source.Controls.Count>0 && describe(source.Controls[0])==EditorPart.Section)
                        return new Border {Background=shell.Color("Panel"),Padding=new Thickness(12,6,12,10),
                            CornerRadius=new CornerRadius(7),Child=stack};
                    return stack;
            }
        }

        // Custom content and binding rows can appear, move or be removed during an edit.
        // Reorder only the direct children, preserving their selection and subscriptions.
        Panel Group(F.Control source,bool wrap) {
            Panel group=wrap?new WrapPanel():new StackPanel();
            void Arrange() {
                group.Children.Clear();
                var children=source.Controls.Cast<F.Control>();
                if(source is F.FlowLayoutPanel {FlowDirection:F.FlowDirection.RightToLeft}) {
                    children=children.Reverse();group.HorizontalAlignment=HorizontalAlignment.Right;
                }
                foreach(var child in children) {
                    var item=Build(child);
                    if(item.Parent is Panel old)old.Children.Remove(item);
                    if(wrap && item is ComboBox)item.MaxWidth=360;
                    if(wrap && child.Tag is "binding")item.MaxWidth=360;
                    group.Children.Add(item);
                }
            }
            Arrange();
            bool pending=false;
            void Changed(object? sender,F.ControlEventArgs e) {
                if(pending)return;
                pending=true;
                group.Dispatcher.InvokeAsync(()=>{pending=false;if(!source.IsDisposed)Arrange();},DispatcherPriority.DataBind);
            }
            source.ControlAdded+=Changed;source.ControlRemoved+=Changed;
            return group;
        }
    }
}
