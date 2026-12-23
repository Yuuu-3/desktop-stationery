using System;
using System.Windows;
using System.Windows.Media;

// Local anchors: socket (105,32), puncture (12,9), point (10,0).
static class SpindleArt {
 sealed class Part : FrameworkElement {
  public readonly Drawing drawing;
  public Part(double width, double height, Drawing drawing) {
   Width=width; Height=height; this.drawing=drawing;
   IsHitTestVisible=false; Focusable=false;
  }
  protected override void OnRender(DrawingContext dc) { dc.DrawDrawing(drawing); }
 }
 static Drawing Make(Action<DrawingContext> paint) {
  var d=new DrawingGroup();
  using(var dc=d.Open()) paint(dc);
  d.Freeze();
  return d;
 }
 static Color C(string hex) { return (Color)ColorConverter.ConvertFromString("#"+hex); }
 static Brush Ink(string hex) { return new SolidColorBrush(C(hex)); }
 static Brush Metal(params string[] colors) {
  var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
  for(int i=0;i<colors.Length;i++) g.GradientStops.Add(new GradientStop(C(colors[i]),i/(colors.Length-1.0)));
  return g;
 }
 static Brush Shade(string color) {
  return new RadialGradientBrush(C(color),Color.FromArgb(0,39,21,10));
 }
 static void Oval(DrawingContext dc, double x, double y, double rx, double ry, Brush fill) {
  dc.DrawEllipse(fill,null,new Point(x,y),rx,ry);
 }
 static void Shape(DrawingContext dc,string path,Brush fill) { dc.DrawGeometry(fill,null,Geometry.Parse(path)); }
 static void Edge(DrawingContext dc,string path,string hex,double width) {
  dc.DrawGeometry(null,new Pen(Ink(hex),width),Geometry.Parse(path));
 }

 // Turned wood and the brass inlay share the same elliptical projection.
 internal static readonly Drawing foot=Make(delegate(DrawingContext dc) {
  Oval(dc,107,58,103,32,Shade("8C24190D"));
  Oval(dc,104,54,94,26,Shade("D1191109"));
  Oval(dc,105,49,83,22,Ink("98221913"));
  Brush brass=Metal("553316","AD804D","FFE4A0","CA9A54","8E5E27","AC7B3C","503419","AF7F45","493319");
  Brush wood=Metal("29150F","6A3820","905333","6B3620","502716","462016","2F180F","4B2615","1B110D");
  Shape(dc,"M22,42 C22,12 188,12 188,42 L188,48 C186,78 24,78 22,48 Z",wood);
  Edge(dc,"M22,47 C24,76 186,76 188,47","C0190E09",2.3);
  Edge(dc,"M24,47 C31,74 183,73 186,47","8BFFCA75",.7);
  Shape(dc,"M22,41 C22,12 188,12 188,41 L188,44 C187,74 23,74 22,44 Z",brass);
  Oval(dc,105,41,83,22,Ink("3C1E11"));
  Shape(dc,"M26,34 Q27,38 23,41 C23,70 187,70 187,41 Q183,38 184,34 Z",wood);
  Edge(dc,"M24,40 C25,68 185,68 186,40","7021120F",1.6);
  Edge(dc,"M26,39 C31,64 180,65 184,39","72DE9A5A",.9);
  Shape(dc,"M26,31 C23,36 27,39 32,41 C63,60 161,59 180,40 Q187,37 184,31 Z",wood);
  Oval(dc,105,32.5,79.5,21.5,Ink("371C12"));
  Oval(dc,105,32,79,21,Metal("AD6D3B","DFAC73","9A5D32","793A20","623618"));
  var top=new RadialGradientBrush(C("AB6A42"),C("4C2818")){
   Center=new Point(.28,.25),GradientOrigin=new Point(.27,.25),RadiusX=.82,RadiusY=.92};
  Oval(dc,105,31.5,77.5,20,top);
  dc.PushClip(new EllipseGeometry(new Point(105,31.5),77.5,20));
  var random=new Random(978);
  for(int i=0;i<95;i++) {
   double y=11+random.NextDouble()*41;
   double x=18+random.NextDouble()*144;
   double len=10+random.NextDouble()*90;
   var grain=new StreamGeometry();
   using(var line=grain.Open()) {
    line.BeginFigure(new Point(x,y),true,true);
    line.QuadraticBezierTo(new Point(x+len*.23,y-2),new Point(x+len,y+1),true,false);
    line.QuadraticBezierTo(new Point(x+len*.26,y-1+random.NextDouble()),new Point(x,y),true,false);
   }
   dc.DrawGeometry(Ink(i%3==0?"21FFC789":"39190D04"),null,grain);
  }
  dc.Pop();
  dc.DrawEllipse(null,new Pen(Ink("AD321908"),1.7),new Point(105,31.5),71,17.6);
  dc.DrawEllipse(null,new Pen(brass,1),new Point(105,31.5),71,17.6);
  Edge(dc,"M29,35 C40,57 166,59 182,34","7DE09558",.9);
  foreach(double x in new[]{49.0,161.0}) {
   Oval(dc,x,32,4.3,1.9,Ink("81210E02"));
   Oval(dc,x,31.6,3.4,1.4,brass);
   dc.DrawLine(new Pen(Ink("AD261707"),.6),new Point(x-2.4,32.3),new Point(x+2.4,31.1));
  }
  // A raised ferrule with a narrow recess where the spike enters the base.
  Oval(dc,110,37,31,8,Shade("DC220E05"));
  Oval(dc,105,36.5,19,5.9,Ink("3E2415"));
  Shape(dc,"M87,34 L87,36 C87,43 123,43 123,36 L123,34 Z",brass);
  Oval(dc,105,34,18,5,new LinearGradientBrush(C("FFE4A4"),C("8D5928"),55));
  Oval(dc,105,34,14,3.9,Ink("5E3F23"));
  Shape(dc,"M93,34 Q96,33 96,31 L114,31 Q114,33 117,34 C117,38 93,38 93,34 Z",brass);
  Oval(dc,105,31.7,9,2.9,Metal("ECC38C","FFE5A0","A26D31"));
  Oval(dc,105,32,4,1.5,Ink("31201A"));
 });
 public static Drawing Needle(double h){return ((Part)Pin(h)).drawing;}
 public static FrameworkElement Base() { return new Part(210,90,foot); }

 static readonly Brush steel=Metal("312E2A","8DA0A5","FFFFFF","D5DBD8","7A888E","4D5559","92968F","292820");
 public static FrameworkElement Pin(double height) {
  double h=Math.Max(0,height);
  return new Part(20,h,Make(delegate(DrawingContext dc) {
   if(h==0) return;
   double tip=Math.Min(h,23), r=2.6*tip/23;
   var shaft=new StreamGeometry();
   using(var g=shaft.Open()) {
    g.BeginFigure(new Point(10,0),true,true);
    g.LineTo(new Point(10-r,tip),true,false);
    g.LineTo(new Point(10-r,h),true,false);
    g.QuadraticBezierTo(new Point(10,h+1),new Point(10+r,h),true,false);
    g.LineTo(new Point(10+r,tip),true,false);
   }
   dc.DrawGeometry(steel,null,shaft);
   dc.PushClip(shaft);
   dc.DrawRectangle(new LinearGradientBrush(C("10FFF9DE"),C("8F302212"),90),null,new Rect(7,h*.65,6,h*.35));
   dc.DrawLine(new Pen(Ink("C6FFFFFF"),.8),new Point(10,0),new Point(10-r*.65,tip));
   dc.Pop();
  }));
 }

 internal static readonly Drawing puncture=Make(delegate(DrawingContext dc) {
  Oval(dc,12.7,10.2,9.5,6.8,Shade("B4473013"));
  // Small, uneven breaks in the rim. Translucent fibres pick up the colour of each paper.
  Shape(dc,"M8.7,8 L9.8,6.6 9.5,4 11.2,6 15.4,4.7 15,7.2 18.6,8 15.8,9.4 17.3,12.5 14.4,11.8 13,15.1 10.4,12.4 6.5,13 8,10.7 5.4,8.9 Z",Ink("7E6F4C21"));
  Shape(dc,"M8,9 L6.5,7.6 9.4,7 9.5,4 11.5,6.3 15.4,4.7 14.6,8 17,8.8 14.4,10.8 16.4,12.1 13.4,11.5 12.8,13.3 10.3,11.8 7.1,12.1 Z",Ink("E0FFFAE9"));
  Shape(dc,"M8.6,8.4 L10,7.4 10.5,6.7 12.2,6.6 13.7,6.2 14.3,7.5 15.5,8.7 14.8,10.7 13,11.4 11.2,11.6 9.2,10.9 Z",new LinearGradientBrush(C("241A13"),C("765836"),80));
  Edge(dc,"M9.5,10.8 L11.3,11.9 13.4,11.4 15,10.6","D8FFFFF7",.95);
  Edge(dc,"M8.9,9.1 L5.5,9.6 4.4,9.2 M14.6,7.2 L17.6,5.7 M11,12 L10.7,14.1","895E4930",.55);
 });
 public static FrameworkElement Hole() { return new Part(24,18,puncture); }
}

