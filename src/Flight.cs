using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows.Threading;

class Flight {
 const double Launch=1.48;
 const double FlightSpeed=1.30;
 const double PlaybackRate=1.25;
 const double WingSlope=.168;
 const double ShoulderSlope=.414213562373095;
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Get(IntPtr h,int i);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int Set(IntPtr h,int i,int s);
 static double Unit(double x){return Math.Min(1,Math.Max(0,x));}
 static double Phase(double t,double start,double end){
  double x=Unit((t-start)/(end-start));return x*x*(3-2*x);
 }
 // Slow pickup, a fast sweep through vertical and a light press at the end.
 static double Press(double t,double start,double end) {
  double u=Unit((t-start)/(end-start));
  double v=u*u*(1.8-.8*u);
  return 1-Math.Pow(1-v,3);
 }
 static readonly Random random=new Random();
 static int previousDirection;
 // Speed is relative to the steady glide speed. Positive angles point down.
 struct Sample {
  public double x,y,angle,speed;
  public Sample(double x,double y,double angle,double speed) {
   this.x=x;this.y=y;this.angle=angle;this.speed=speed;
  }
  public static Sample Lerp(Sample a,Sample b,double t) {
   return new Sample(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t,
     a.angle+(b.angle-a.angle)*t,a.speed+(b.speed-a.speed)*t);
  }
 }
 class Glide {
  const double Hz=120;
  readonly List<Sample> samples=new List<Sample>();
  public readonly int direction;
  public readonly double run,fall,duration,highest,lowest;
  public Glide(int sign,double room,double below,double strength,double degrees) {
   direction=sign;
   // The same launch conditions produce the same trajectory, even on missed frames.
   double speed=strength,angle=degrees*Math.PI/180;
   double x=0,y=0;
   double scale=Math.Max(450,Math.Min(1050,(room+150)*.56));
   var start=new Sample(0,0,angle,speed);
   samples.Add(start);
   const double gravity=2.65;
   while(x<room+154 && y<below+154) {
    // Resolve gravity along and across the velocity. The pitch response
    // damps towards a stable glide. Both aerodynamic terms scale with v².
    double liftCoefficient=Math.Max(.44,Math.Min(1.36,.954+.64*(angle-.305)));
    double dragCoefficient=.252+.05*liftCoefficient*liftCoefficient;
    double turn=gravity*(Math.Cos(angle)-liftCoefficient*speed*speed)/speed;
    double accel=gravity*(Math.Sin(angle)-dragCoefficient*speed*speed);
    x+=scale*speed*Math.Cos(angle)/Hz;
    y+=scale*speed*Math.Sin(angle)/Hz;
    speed+=accel/Hz;
    angle+=turn/Hz;
    highest=Math.Min(highest,y);lowest=Math.Max(lowest,y);
    samples.Add(new Sample(x,y,angle,speed));
   }
   run=x;fall=y;
   duration=Launch+Math.Max(.81,Math.Min(2.20,(samples.Count-1)/Hz))/FlightSpeed;
  }
  public Sample At(double t) {
   double frame=Unit((t-Launch)/(duration-Launch))*(samples.Count-1);
   int index=Math.Min(samples.Count-2,(int)frame);
   return Sample.Lerp(samples[index],samples[index+1],frame-index);
  }
  public static Glide Pick(double left,double right,double below,double above) {
   double p=right/(left+right);
   p+=previousDirection==1?-.18:previousDirection==-1?.18:0;
   int sign=left<260?1:right<260?-1:random.NextDouble()<p?1:-1;
   previousDirection=sign;
   double strength=1.01+.54*random.NextDouble();
   double degrees=-14+20*random.NextDouble();
   // Keep the crest on screen when launching from the upper edge.
   double room=sign>0?right:left;
   var path=new Glide(sign,room,below,strength,degrees);
   if(path.highest+above<92) path=new Glide(sign,room,below,Math.Min(strength,1.27),1);
   return path;
  }
 }
 static Matrix3D Turn(double slope,double degrees){
  var m=Matrix3D.Identity;
  m.Rotate(new Quaternion(new Vector3D(slope,1,0),degrees));
  return m;
 }
 // Each panel keeps the original paper coordinates. All hinges run through the nose.
 class Panel {
  public List<Point> uv;
  public Matrix3D transform=Matrix3D.Identity;
  public Panel(List<Point> points){uv=points;}
  public Panel Cut(int side,double slope,int keep) {
   var points=new List<Point>();
   Point prev=uv[uv.Count-1];
   double before=Distance(prev,side,slope)*keep;
   foreach(var p in uv){
    double now=Distance(p,side,slope)*keep;
    if(now*before<0) points.Add(prev+(p-prev)*(before/(before-now)));
    if(now>=0) points.Add(p);
    prev=p;before=now;
   }
   return new Panel(points){transform=this.transform};
  }
  double Distance(Point p,int side,double slope) {
   var a=transform.Transform(new Vector3D(p.X,p.Y,0));
   double v=side*a.X-slope*a.Y; return Math.Abs(v)<1e-7?0:v;
  }
 }
 static List<Panel> Fold(List<Panel> panels,int side,double slope,double degrees) {
  if(Math.Abs(degrees)<.0001)return panels;
  var fixedPart=new List<Panel>();var turned=new List<Panel>();
  var rotation=Turn(side*slope,-side*degrees);
  foreach(var p in panels){
   var a=p.Cut(side,slope,-1);var b=p.Cut(side,slope,1);
   if(a.uv.Count>2)fixedPart.Add(a);
   if(b.uv.Count>2){b.transform.Append(rotation);turned.Add(b);}
  }
  if(Math.Abs(degrees)>90)turned.Reverse();
  if(degrees<0){turned.AddRange(fixedPart);return turned;}
  fixedPart.AddRange(turned);return fixedPart;
 }
 class Pose {
  public double left,right,leftIn,rightIn,spine,wing,bank,yaw,heading,scale,progress,drop;
  public Pose(double t,Glide path){
   // Lead with a readable first fold, compress the following beats, then hold.
   left=Press(t,.01,.42);right=Press(t,.43,.70);
   leftIn=Press(t,.705,.905);rightIn=Press(t,.90,1.05);
   spine=Press(t,1.04,1.19);
   wing=Phase(t,1.17,1.29);
   double rotate=Phase(t,1.025,1.29);
   var sample=path.At(t);
   progress=sample.x/path.run;
   drop=sample.y;
   double pitch=sample.angle*180/Math.PI;
   double settling=1-Math.Exp(-Math.Max(0,t-Launch)*FlightSpeed*2.8);
   bank=path.direction*(-39*spine-13*wing+settling*(pitch-17)*.32);
   yaw=14*wing+settling*4;
   heading=path.direction*(87+pitch)*rotate;
   scale=1-.22*rotate-.17*progress;
  }
  public List<Panel> Half(int side) {
   var panels=new List<Panel>{new Panel(new List<Point>{new Point(0,0),new Point(side*150,0),new Point(side*150,300),new Point(0,300)})};
   panels=Fold(panels,side,1,180*(side<0?left:right));
   panels=Fold(panels,side,ShoulderSlope,180*(side<0?leftIn:rightIn));
   panels=Fold(panels,side,WingSlope,-79*wing);
   foreach(var p in panels){
    p.transform.Append(Turn(0,-side*84*spine));
    p.transform.Append(Turn(0,bank));
    p.transform.Rotate(new Quaternion(new Vector3D(1,0,0),yaw));
   }
   return panels;
  }
 }
 static Geometry Shape(List<Point> points,Matrix map){
  var geo=new StreamGeometry();
  using(var c=geo.Open()){
   c.BeginFigure(map.Transform(points[0]),true,true);
   for(int i=1;i<points.Count;i++)c.LineTo(map.Transform(points[i]),true,false);
  }
  return geo;
 }
 static SolidColorBrush Ink(int alpha,bool light){
  return new SolidColorBrush(light?Color.FromArgb((byte)alpha,255,255,249):Color.FromArgb((byte)alpha,48,36,28));
 }
 static void PaintFace(DrawingContext d,Panel panel,Paper paper,Pose pose){
  var m=panel.transform;
  var map=new Matrix(m.M11,m.M12,m.M21,m.M22,0,0);
  double det=map.Determinant;
  if(Math.Abs(det)<.001)return;
  var clip=Shape(panel.uv,map);
  var n=new Vector3D(m.M31,m.M32,m.M33);
  if(det<0)n=-n;
  double light= -.60*n.X-.42*n.Y+.70*n.Z;
  int tone=(int)Math.Max(-118,Math.Min(104,(light-.70)*115+(det<0?50:0)));
  d.PushClip(clip);d.PushTransform(new MatrixTransform(map));
  d.DrawImage(det>0?paper.front:paper.back,new Rect(-150,0,300,300));d.Pop();
  if(tone!=0)d.DrawGeometry(Ink(Math.Abs(tone),tone>0),null,clip);
  // Shade only creased edges. Paper edges and the unbent centre have no outline.
  Point center=new Point();
  foreach(var vertex in panel.uv){var q=map.Transform(vertex);center.X+=q.X;center.Y+=q.Y;}
  center.X/=panel.uv.Count;center.Y/=panel.uv.Count;
  for(int i=0;i<panel.uv.Count;i++){
   Point a=panel.uv[i],b=panel.uv[(i+1)%panel.uv.Count];
   if(Math.Abs(a.Y-b.Y)<.001 && a.Y>299.999)continue;
   if(det>0 && Math.Abs(a.X-b.X)<.001 && Math.Abs(a.X)>149.999)continue;
   if(det>0 && Math.Abs(a.Y-b.Y)<.001 && a.Y<.001)continue;
   double amount=Math.Abs(a.X)+Math.Abs(b.X)<.001?pose.spine:1;
   if(amount<.001)continue;
   Point v=map.Transform(a),w=map.Transform(b);Vector edge=w-v;
   if(edge.Length<4)continue;
   Vector normal=new Vector(-edge.Y,edge.X);normal.Normalize();
   if(Vector.Multiply(normal,center-v)<0)normal=-normal;
   double depth=Math.Min(7,Math.Abs(Vector.Multiply(normal,center-v))*.7);
   if(depth<.4)continue;
   bool catches=normal.X*.53+normal.Y*.85>0;
   Color color=catches?Color.FromRgb(255,255,248):Color.FromRgb(70,46,19);
   color.A=(byte)((catches?125:56)*amount);
   var stops=new GradientStopCollection();stops.Add(new GradientStop(color,0));
   color.A=(byte)(color.A*.40);stops.Add(new GradientStop(color,.29));
   color.A=0;stops.Add(new GradientStop(color,1));
   var gradient=new LinearGradientBrush(stops,v,v+normal*depth){MappingMode=BrushMappingMode.Absolute};
   d.DrawGeometry(gradient,null,clip);
  }
  d.Pop();
 }
 static void Draw(DrawingContext d,Paper paper,double t,double x,double y,Glide path){
  var pose=new Pose(t,path);
  var panels=pose.Half(-path.direction);panels.AddRange(pose.Half(path.direction));
  d.PushTransform(new TranslateTransform(x+path.direction*path.run*pose.progress,y+pose.drop));
  d.PushTransform(new RotateTransform(pose.heading));
  d.PushTransform(new ScaleTransform(pose.scale,pose.scale));
  d.PushTransform(new TranslateTransform(0,-150));
  foreach(var p in panels){
   var m=p.transform;
   double spread=.19*(1-pose.spine);
   var shadow=Shape(p.uv,new Matrix(m.M11+spread*m.M13,m.M12+spread*m.M13,m.M21+spread*m.M23,m.M22+spread*m.M23,3*pose.spine,3*(1-pose.spine)));
   d.DrawGeometry(Ink(14,false),null,shadow);
  }
  foreach(var p in panels){
   var m=p.transform;
   if(pose.spine==0 && Math.Abs(m.M33)<.996){
    double h=0;
    foreach(var uv in p.uv)h=Math.Max(h,m.M13*uv.X+m.M23*uv.Y);
    var cast=Shape(p.uv,new Matrix(m.M11+.28*m.M13,m.M12+.32*m.M13,m.M21+.28*m.M23,m.M22+.32*m.M23,0,0));
    d.DrawGeometry(Ink((int)Math.Min(46,h*.95),false),null,cast);
   }
   PaintFace(d,p,paper,pose);
  }
  d.Pop();d.Pop();d.Pop();d.Pop();
 }
 class Paper {
  public BitmapSource front,back;
  public Paper(PaperWindow w) {
   w.UpdateLayout();
   var root=(System.Windows.Controls.Canvas)w.Content;
   var bounds=new Rect(System.Windows.Controls.Canvas.GetLeft(w.Paper),System.Windows.Controls.Canvas.GetTop(w.Paper),300,300);
   var brush=new VisualBrush(root){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds,Stretch=Stretch.Fill};
   front=Snapshot(brush);
   var skin=SkinImage.Get(w.Data.Skin,w.Data.Tint);
   var reverse=new ImageBrush(skin.Bitmap){ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Viewbox=new Rect((skin.Left+4)/skin.Width,(skin.Top+78)/skin.Height,292/skin.Width,215/skin.Height)};
   back=Snapshot(reverse);
  }
  static BitmapSource Snapshot(Brush brush) {
   var bmp=new RenderTargetBitmap(600,600,192,192,PixelFormats.Pbgra32);var v=new DrawingVisual();
   using(var d=v.RenderOpen())d.DrawRectangle(brush,null,new Rect(0,0,300,300));
   bmp.Render(v);bmp.Freeze();return bmp;
  }
 }
 class Sheet:FrameworkElement{
  public Paper Img; public double T,X,Y; public Glide Path;
  protected override void OnRender(DrawingContext dc){Draw(dc,Img,T,X,Y,Path);}
 }
 public static void Play(PaperWindow w,bool remove,TextureApp app){
  if(!w.IsVisible || w.Flying)return;
  var center=w.Paper.PointToScreen(new Point(150,150));
  var screen=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)center.X,(int)center.Y)).Bounds;
  var trans=PresentationSource.FromVisual(w).CompositionTarget.TransformFromDevice;
  var p=trans.Transform(center);
  var min=trans.Transform(new Point(screen.Left,screen.Top));
  var max=trans.Transform(new Point(screen.Right,screen.Bottom));
  var path=Glide.Pick(p.X-min.X,max.X-p.X,max.Y-p.Y,p.Y-min.Y);
  double dx=path.direction*path.run;
  double left=Math.Max(min.X,p.X-230+Math.Min(0,dx)),top=Math.Max(min.Y,p.Y-230+path.highest);
  var sheet=new Sheet{Img=new Paper(w),X=p.X-left,Y=p.Y-top,Path=path};
  var overlay=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ShowActivated=false,ShowInTaskbar=false,Topmost=true,ResizeMode=ResizeMode.NoResize,Left=left,Top=top,Width=Math.Min(max.X,p.X+Math.Max(0,dx)+230)-left,Height=Math.Min(max.Y,p.Y+path.lowest+230)-top,Content=sheet};
  overlay.SourceInitialized+=delegate {var h=new WindowInteropHelper(overlay).Handle;Set(h,-20,Get(h,-20)|0x08000020);};
  if(remove && !app.Delete(w))return;
  overlay.Show();w.Flying=true;if(!remove)w.Hide();
  var clock=Stopwatch.StartNew();var timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16)};
  bool done=false;
  Action finish=delegate {
   if(done)return;done=true;timer.Stop();w.Flying=false;
   if(!remove && !w.AllowClose && !w.HideAfterFlight && app.Papers.Contains(w))w.Show();
   w.HideAfterFlight=false;
  };
  overlay.Closed+=delegate {finish();};
  timer.Tick+=delegate {sheet.T=clock.Elapsed.TotalSeconds*PlaybackRate;sheet.InvalidateVisual();if(sheet.T>=path.duration){overlay.Close();finish();}};timer.Start();
 }
#if TEST
 public static void Exercise(PaperWindow w,TextureApp app,bool remove){
  var frame=new DispatcherFrame(); var wait=new DispatcherTimer{Interval=TimeSpan.FromSeconds(Launch+2.55)};
  wait.Tick+=delegate {wait.Stop();frame.Continue=false;}; Play(w,remove,app);wait.Start(); Dispatcher.PushFrame(frame);
  if(w.Flying || (remove?app.Papers.Contains(w):!w.IsVisible))throw new Exception("Flight end state");
 }
 public static void Check(PaperWindow w){
  var firm=new Glide(1,549,348,1.52,-13);
  var soft=new Glide(-1,549,348,1.04,3);
  var held=new Pose(1.37,firm);
  if(held.progress!=0 || held.wing!=1 || held.spine!=1 || held.drop!=0)throw new Exception("Pre-launch hold");
  if(firm.highest>-32 || firm.fall<0 || soft.highest<-.1 || soft.fall<firm.fall+50)throw new Exception("Throw response");
  foreach(int room in new[]{175,510,1400,3700})foreach(int below in new[]{150,350,920,1800}){
   for(int j=0;j<12;j++){
    var test=Glide.Pick(room,room,below,150+j*60); double last=0;
    for(int k=0;k<=100;k++){
     var frame=new Pose(Launch+(test.duration-Launch)*k/100,test);
     if(frame.progress<last || Double.IsNaN(frame.heading))throw new Exception("Glide continuity");
     last=frame.progress;
    }
    if(test.run<room+120 && test.fall<below+120)throw new Exception("Glide exit");
   }
  }
  w.Data.Skin="纯色纸";w.Data.Tint=0;w.SetSkin();
  w.SetText("今天的小事","整理桌面\n\n去公园散步");var img=new Paper(w);
  var dir=Path.Combine(TextureApp.Root,"frames");Directory.CreateDirectory(dir);
  for(int j=0;j<2;j++){
  var path=j==0?firm:soft;
  const int frames=72;
  for(int i=0;i<frames;i++){
   var visual=new DrawingVisual();using(var d=visual.RenderOpen()){
    d.DrawRectangle(new SolidColorBrush(Color.FromRgb(228,226,219)),null,new Rect(0,0,760,550));
    Draw(d,img,i/30.0*PlaybackRate,j==0?211:549,202,path);
   }
   var frame=new RenderTargetBitmap(760,550,96,96,PixelFormats.Pbgra32);frame.Render(visual);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(frame));using(var file=File.Create(Path.Combine(dir,(j*frames+i).ToString("000")+".png")))png.Save(file);
  }
  }
}
#endif
}

