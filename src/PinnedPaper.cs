using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

sealed class PinnedPaper : Canvas {
 readonly RichTextBox title, body;
 internal readonly RichTextBox LeftHeading,LeftColumn;
 readonly FrameworkElement hole;
 const double LineHeight = 21;
 public Point Center { get; private set; }

 public PinnedPaper(NoteData data) {
  var skin = SkinImage.Get(data.Skin, data.Tint);
  Width = skin.Width;
  Height = skin.Height;
  Center = new Point(skin.Left + 150, skin.Top + 150);
  var image = new Image {
   Source = skin.Bitmap, Width = Width, Height = Height,
   Stretch = Stretch.Fill, IsHitTestVisible = false
  };
  RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
  Children.Add(image);

  // Follow the desktop paper's 300 x 300 writing area, excluding the baked-in shadow.
  var sheet = new Canvas { Width = 300, Height = 300, Background = Brushes.Transparent };
  SetLeft(sheet, skin.Left);
  SetTop(sheet, skin.Top);
  Children.Add(sheet);
  title = TextArea(sheet, data.TitleRtf, data.Title);
  body = TextArea(sheet, data.Rtf, data.Text);
  if(NoteLayout.IsRuled(data.Skin)){
   LeftHeading=TextArea(sheet,data.LeftTitleRtf,data.LeftTitle);
   LeftColumn=TextArea(sheet,data.LeftRtf,data.LeftText);
  }
  NoteLayout.Arrange(data.Skin,title,body,LeftHeading,LeftColumn);
  if(LeftColumn!=null){
   MarginSizing.Preview(LeftHeading);
   MarginSizing.Preview(LeftColumn);
  }

  hole = SpindleArt.Hole();
  SetLeft(hole, Center.X - 12);
  SetTop(hole, Center.Y - 9);
  Children.Add(hole);
  PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e) {
   Scroll(e.Delta,e.GetPosition(sheet));
   e.Handled = true;
  };
  // Reveal any lettering directly under the puncture without reflowing the page.
  MouseMove += delegate(object sender, MouseEventArgs e) {
   double distance = (e.GetPosition(this) - Center).Length;
   hole.Opacity = Math.Max(.13, Math.Min(1, (distance - 10) / 18));
  };
  MouseLeave += delegate { hole.Opacity = 1; };
 }

 static RichTextBox TextArea(Canvas sheet, string rtf, string text) {
  var box = new RichTextBox {
   IsReadOnly = true, IsReadOnlyCaretVisible = false, IsHitTestVisible = false,
   Background = Brushes.Transparent, BorderThickness = new Thickness(0),
   Padding = new Thickness(0), FontFamily = new FontFamily(L.Font),
   FontSize = 14, Foreground = new SolidColorBrush(Color.FromRgb(45, 45, 37)),
   HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
   VerticalScrollBarVisibility = ScrollBarVisibility.Hidden
  };
  box.Document.PagePadding = new Thickness(0);
  box.Document.Blocks.Clear();
  box.Document.Blocks.Add(new Paragraph());
  box.Document.LineHeight = LineHeight;
  PaperWindow.Fill(box, rtf, text);
  sheet.Children.Add(box);
  return box;
 }

 public void Scroll(int delta,Point local) {
  NoteLayout.Wheel(delta,local,title,body,LeftHeading,LeftColumn);
 }

 public void Unpin() { hole.Visibility = Visibility.Hidden; }
}

