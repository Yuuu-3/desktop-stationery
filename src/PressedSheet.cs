using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;

// Local coordinates are measured on the 300 x 300 sheet, about its actual puncture.
sealed class PressedSheet {
 internal readonly NoteData Note;
 internal readonly BitmapSource Face;
 internal readonly double Angle;
 static readonly Brush curve=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0),GradientStops={
  new GradientStop(Color.FromArgb(23,57,30,10),0),new GradientStop(Color.FromArgb(22,255,251,233),.16),
  new GradientStop(Color.FromArgb(0,252,252,243),.52),new GradientStop(Color.FromArgb(29,68,40,14),.95),new GradientStop(Color.FromArgb(3,255,250,234),1)}};
 static readonly Brush overlay=new LinearGradientBrush(Color.FromArgb(146,46,27,7),Color.FromArgb(2,71,43,20),90);
 static readonly Brush dim=new LinearGradientBrush(Color.FromArgb(22,92,70,36),Color.FromArgb(0,70,38,23),90);
 static readonly Brush contact=new RadialGradientBrush(Color.FromArgb(148,37,20,6),Colors.Transparent);
 static readonly Drawing needle=SpindleArt.Needle(180);
 internal PressedSheet(NoteData data) {
  Note=data;
  Angle=(data.ArchivedAt.Ticks/10000 % 33)-16;
  var preview=new PinnedPaper(data);preview.Unpin();
  var size=new Size(preview.Width,preview.Height);
  preview.Measure(size);preview.Arrange(new Rect(size));preview.UpdateLayout();
  var drawing=new DrawingVisual();
  using(var dc=drawing.RenderOpen()){
   var fill=new VisualBrush(preview){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(preview.Center.X-149.5,preview.Center.Y-149.5,299,299),Stretch=Stretch.Fill};
   dc.DrawRectangle(fill,null,new Rect(0,0,300,300));
  }
  var bmp=new RenderTargetBitmap(300,300,96,96,PixelFormats.Pbgra32);bmp.Render(drawing);bmp.Freeze();Face=bmp;
 }
 internal static Matrix Projection(double x,double y,double size,double depth,double yaw,double roll){
  var m=Matrix.Identity;
  m.Rotate(yaw);m.Scale(size,size*depth);m.Rotate(roll);m.Translate(x,y);return m;
 }
 internal static void DrawAt(DrawingContext d,Drawing image,double x,double y) {
  d.PushTransform(new TranslateTransform(x,y));d.DrawDrawing(image);d.Pop();
 }
 internal static void Spike(DrawingContext d,double x,double tip,double cross){
  if(cross<=tip)return;
  d.PushClip(new RectangleGeometry(new Rect(x-6,tip,12,cross-tip+.5)));
  DrawAt(d,needle,x-10,tip);d.Pop();
 }
 internal void Paint(DrawingContext d,Matrix m,double bow,double puncture,double shade) {
  var center=m.Transform(new Point());
  var area=new Rect(-150,-150,300,300);
  // A short, dense contact shadow followed by the softer cast shadow.
  int slices=Math.Abs(bow)<.45?1:Math.Abs(bow)<3?6:14;
  for(int i=0;i<slices;i++) {
   double u=2.0*i/slices-1,v=2.0*(i+1)/slices-1;
   var map=m;
   map.M12+=bow*(v+u)/150;map.OffsetY-=bow*u*v;
   var below=map;below.Translate(.4,2.25);
   var part=new Rect(u*150,-150,150*(v-u),300);
   d.PushTransform(new MatrixTransform(below));d.DrawRectangle(new SolidColorBrush(Color.FromArgb(45,47,28,12)),null,part);d.Pop();
   below.Translate(-.4,-1.5);
   d.PushTransform(new MatrixTransform(below));d.DrawRectangle(new SolidColorBrush(Color.FromArgb(170,114,92,58)),null,part);d.Pop();
   d.PushTransform(new MatrixTransform(map));
   if(slices>1)d.PushClip(new RectangleGeometry(new Rect(u*150-1.2,-150,150*(v-u)+2.4,300)));
   d.DrawImage(Face,area);
   if(shade>0) {
    d.DrawRectangle(dim,null,area);
    d.DrawRectangle(curve,null,area);
    if(shade>.15){d.PushOpacity(.75);d.DrawRectangle(overlay,null,area);d.Pop();}
    d.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(shade*44),52,36,17)),null,area);
   }
   if(slices>1)d.Pop();
   d.Pop();
  }
  if(puncture>0) {
   d.DrawEllipse(contact,null,center,12,4);
   d.PushTransform(new TranslateTransform(center.X,center.Y));d.PushTransform(new ScaleTransform(.7*puncture,.5*puncture));
   DrawAt(d,SpindleArt.puncture,-12,-9);d.Pop();d.Pop();
  }
 }
 internal static double Limit(double t){return Math.Max(0,Math.Min(1,t));}
 internal static double Ease(double t){t=Limit(t);return t*t*(3-2*t);}
 // The hand guides the centre to the tip first. The tip holds it while the edges
 // continue downward, then pierces the sheet. The remaining travel follows the shaft.
 internal void Drop(DrawingContext dc,Point start,Point tip,double rest,double t){
  double a=Ease(t/.44),touch=Ease((t-.44)/.09),free=Limit((t-.53)/.25);
  double settle=Limit((t-.78)/.22),spring=Math.Sin(settle*Math.PI*2)*Math.Exp(-3.4*settle);
  double x=start.X+(tip.X-start.X)*a;
  double y=start.Y+(tip.Y-start.Y)*a-58*Math.Sin(Math.PI*a)+(rest-tip.Y)*free*(.59+.41*free)-spring*12;
  double bend=-11*Math.Sin(Math.PI*a)+13*touch*(1-free)-7*Math.Sin(free*Math.PI)+spring*13+free*(Angle/11.0+1.4);
  double scale=1-.48*a-.02*free;
  double roll=(start.X>tip.X?-1:1)*9*Math.Sin(a*Math.PI)+spring*4;
  double depth=1-.70*a-.04*free;
  var m=Projection(x,y,scale,depth,Angle*a,roll);
  Paint(dc,m,bend,Ease((t-.52)/.05),.02*free);
  if(t>.53)Spike(dc,x,tip.Y,y);
 }
}

