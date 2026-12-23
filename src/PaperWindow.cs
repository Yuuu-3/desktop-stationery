using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Serialization;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;
partial class PaperWindow:Window {
 public NoteData Data; readonly TextureApp app; readonly Canvas root=new Canvas(); readonly Image image=new Image();
 public Canvas Paper=new Canvas(); public RichTextBox Body=new RichTextBox(); readonly RichTextBox title=new RichTextBox(); readonly ContextMenu menu=new ContextMenu();
 RichTextBox target; public bool AllowClose,Flying,HideAfterFlight; bool loading=true;
 internal RichTextBox LeftHeading,LeftColumn;
 MarginSizing headingSize,columnSize;
 public PaperWindow(TextureApp owner,NoteData data) {
  app=owner; Data=data; Title=L.T("app"); WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; AllowsTransparency=true; Background=Brushes.Transparent; ShowInTaskbar=false; Topmost=true; SizeToContent=SizeToContent.Manual;
  Content=root; root.Children.Add(image); image.IsHitTestVisible=false; root.Children.Add(Paper); Paper.Background=Brushes.Transparent; Paper.Width=300; Paper.Height=300;
  Paper.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) { if(!app.Store.Locked && e.OriginalSource==Paper) { if(e.LeftButton==MouseButtonState.Pressed){DragMove();app.FlushPending();} e.Handled=true; } };
  Configure(title); Configure(Body); target=Body;
  Fill(title,data.TitleRtf,data.Title); Fill(Body,data.Rtf,data.Text);
  Localize(); Paper.ContextMenu=menu;
  Paper.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
   if(app.Store.Locked)return;
   NoteLayout.Wheel(e.Delta,e.GetPosition(Paper),title,Body,LeftHeading,LeftColumn);
   e.Handled=true;
  };
  menu.Opened+=delegate { if(app.Store.Locked) menu.IsOpen=false; };
  SetSkin(); Left=data.X; Top=data.Y;
  if(data.Punctured){
   var hole=SpindleArt.Hole();Paper.Children.Add(hole);
   Canvas.SetLeft(hole,138);Canvas.SetTop(hole,141);
   Paper.MouseMove+=delegate(object sender,MouseEventArgs e){
    double distance=(e.GetPosition(Paper)-new Point(150,150)).Length;
    hole.Opacity=Math.Max(.12,Math.Min(1,(distance-9)/18));
   };
   Paper.MouseLeave+=delegate{hole.Opacity=1;};
  }
  SourceInitialized+=delegate{
   var area=ScreenSpace.Area(new Point(Left+Width/2,Top+Height/2),this);
   Left=ScreenSpace.Clamp(Left,area.Left,area.Right-Width);
   Top=ScreenSpace.Clamp(Top,area.Top,area.Bottom-Height);
   ApplyLock();
  };
  Deactivated+=delegate{if(!AllowClose)app.FlushPending();};
  LocationChanged+=delegate { if(!loading) app.Changed(); };
  Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e) { if(!AllowClose) { e.Cancel=true; Hide(); app.FlushPending(); } };
  loading=false;
 }
 void Configure(RichTextBox box) {
  Paper.Children.Add(box);
  box.ContextMenu=menu;
  box.PreviewMouseRightButtonDown+=delegate { target=box; };
  box.GotKeyboardFocus+=delegate { target=box; };
  box.Background=Brushes.Transparent; box.BorderThickness=new Thickness(0); box.Padding=new Thickness(0); box.FontFamily=new FontFamily(L.Font); box.FontSize=14; box.Foreground=new SolidColorBrush(Color.FromRgb(45,45,37));
  box.VerticalScrollBarVisibility=ScrollBarVisibility.Hidden; box.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
  box.Document.PagePadding=new Thickness(0); box.Document.Blocks.Clear(); box.Document.Blocks.Add(new Paragraph()); box.Document.LineHeight=21;
  box.Document.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
  box.TextChanged+=delegate { if(!loading) app.Changed(); };
  box.PreviewKeyDown+=delegate(object sender,KeyEventArgs e) {
   ModifierKeys mods=Keyboard.Modifiers;
   if(mods==ModifierKeys.Control && (e.Key==Key.B || e.Key==Key.U)) { Format(box,e.Key==Key.B?"bold":"underline"); e.Handled=true; }
   if(mods==(ModifierKeys.Control|ModifierKeys.Shift) && (e.Key==Key.X || e.Key==Key.H)) { Format(box,e.Key==Key.X?"strike":"highlight"); e.Handled=true; }
  };
 }
 void CreateMargin(){
  LeftHeading=new RichTextBox();LeftColumn=new RichTextBox();
  bool wasLoading=loading;loading=true;
  try{
   Configure(LeftHeading);Configure(LeftColumn);
   Fill(LeftHeading,Data.LeftTitleRtf,Data.LeftTitle);
   Fill(LeftColumn,Data.LeftRtf,Data.LeftText);
   MarginSizing.Prepare(LeftHeading);MarginSizing.Prepare(LeftColumn);
   headingSize=new MarginSizing(LeftHeading);columnSize=new MarginSizing(LeftColumn);
   LeftHeading.IsReadOnly=LeftColumn.IsReadOnly=app.Store.Locked;
  }finally{loading=wasLoading;}
 }
 internal static void Fill(RichTextBox box,string rtf,string text) {
  var range=new TextRange(box.Document.ContentStart,box.Document.ContentEnd);
  if(!String.IsNullOrEmpty(rtf)) { try { using(var f=new MemoryStream(Encoding.UTF8.GetBytes(rtf))) range.Load(f,DataFormats.Rtf); } catch { range.Text=text??""; } } else range.Text=text??"";
  box.Document.PagePadding=new Thickness(0);
  foreach(var paragraph in box.Document.Blocks.OfType<Paragraph>()) {
   paragraph.Margin=new Thickness(0); paragraph.LineHeight=21; paragraph.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
   if(!String.IsNullOrEmpty(rtf))RestoreMarks(paragraph.Inlines,null,null);
  }
 }
 // RTF may reopen highlights and decorations on an outer span. Apply them
 // to the runs so a second shortcut can clear just the selected characters.
 static void RestoreMarks(InlineCollection content,Brush background,TextDecorationCollection decorations){
  foreach(var inline in content.ToArray()){
   var span=inline as Span;
   var color=inline.Background??background;
   var lines=inline.TextDecorations!=null && inline.TextDecorations.Count>0?inline.TextDecorations:decorations;
   if(span!=null){
    RestoreMarks(span.Inlines,color,lines);
    span.ClearValue(TextElement.BackgroundProperty);
    span.ClearValue(Inline.TextDecorationsProperty);
   }else if(inline is Run){
    if(color!=null)inline.Background=color;
    if(lines!=null)inline.TextDecorations=lines;
   }
  }
 }
 MenuItem Item(string label,Action action) { var item=new MenuItem { Header=label }; item.Click+=delegate { action(); }; return item; }
 public void SetSkin() {
  var skin=SkinImage.Get(Data.Skin,Data.Tint); image.Source=skin.Bitmap; image.Width=skin.Width; image.Height=skin.Height; image.Stretch=Stretch.Fill; Width=skin.Width; Height=skin.Height; root.Width=Width; root.Height=Height;
  Canvas.SetLeft(Paper,skin.Left); Canvas.SetTop(Paper,skin.Top);
  bool ruled=NoteLayout.IsRuled(Data.Skin);
  if(ruled && LeftColumn==null)CreateMargin();
  NoteLayout.Arrange(Data.Skin,title,Body,LeftHeading,LeftColumn);
  if(ruled){headingSize.Fit();columnSize.Fit();}
  else if(target==LeftHeading || target==LeftColumn)target=Body;
  RefreshOpacity();
 }
 public void SetText(string heading,string body) { Fill(title,"",heading); Fill(Body,"",body); }
 static string Plain(RichTextBox box){
  string value=new TextRange(box.Document.ContentStart,box.Document.ContentEnd).Text;
  return value.EndsWith("\r\n",StringComparison.Ordinal)?value.Substring(0,value.Length-2):value;
 }
 public void Capture(){
  Data.X=(int)Left; Data.Y=(int)Top; Data.Width=300; Data.Height=300;
  Data.Title=Plain(title);Data.Text=Plain(Body);
  Data.Rtf=Rtf(Body);Data.TitleRtf=Rtf(title);
  if(LeftColumn!=null){
   Data.LeftText=Plain(LeftColumn);Data.LeftTitle=Plain(LeftHeading);
   Data.LeftRtf=Data.LeftText.Length==0?"":Rtf(LeftColumn);
   Data.LeftTitleRtf=Data.LeftTitle.Length==0?"":Rtf(LeftHeading);
  }
 }
 static string Rtf(RichTextBox box) { using(var stream=new MemoryStream()) { new TextRange(box.Document.ContentStart,box.Document.ContentEnd).Save(stream,DataFormats.Rtf); return Encoding.UTF8.GetString(stream.ToArray()); } }
 public void Format(RichTextBox box,string kind) {
  if(app.Store.Locked) return;
  var selection=box.Selection;
  if(kind=="bold") selection.ApplyPropertyValue(TextElement.FontWeightProperty,FontWeights.Bold.Equals(selection.GetPropertyValue(TextElement.FontWeightProperty))?FontWeights.Normal:FontWeights.Bold);
  else if(kind=="highlight") { var brush=selection.GetPropertyValue(TextElement.BackgroundProperty) as SolidColorBrush; selection.ApplyPropertyValue(TextElement.BackgroundProperty,brush!=null && brush.Color==Colors.Yellow ? null : Brushes.Yellow); }
  else {
   var old=selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection; var next=old==null?new TextDecorationCollection():old.Clone(); var location=kind=="strike"?TextDecorationLocation.Strikethrough:TextDecorationLocation.Underline;
   bool has=next.Any(d=>d.Location==location); if(has) { foreach(var d in next.Where(d=>d.Location==location).ToArray()) next.Remove(d); } else next.Add(kind=="strike"?TextDecorations.Strikethrough[0]:TextDecorations.Underline[0]); selection.ApplyPropertyValue(Inline.TextDecorationsProperty,next);
  }
  app.Changed();
 }
 public void RefreshOpacity() { Opacity=app.Store.Locked?0.15:!app.Store.TransparentMode || Paper.IsMouseOver || menu.IsOpen?1:1-app.Store.Transparency/100.0; }
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr h,int index);
 public bool IsClickThrough() { return (GetStyle(new WindowInteropHelper(this).Handle,-20)&0x20)!=0; }
 public void ApplyLock() {
  Body.IsReadOnly=title.IsReadOnly=app.Store.Locked;
  if(LeftColumn!=null)LeftColumn.IsReadOnly=LeftHeading.IsReadOnly=app.Store.Locked;
  RefreshOpacity();ScreenSpace.Through(this,app.Store.Locked);
 }
}


