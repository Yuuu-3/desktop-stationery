using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Media.Effects;
using System.Diagnostics;

sealed class Falling:Window {
 sealed class MovingPage:FrameworkElement{
  internal PressedSheet page;
  internal Point start,tip;
  internal double rest,t;
  protected override void OnRender(DrawingContext d){page.Drop(d,start,tip,rest,t);}
 }
 readonly MovingPage scene;
 readonly DispatcherTimer tick=new DispatcherTimer(DispatcherPriority.Render);
 readonly Stopwatch watch=new Stopwatch();
 Action finished;
 public Falling(PressedSheet sheet,Point p,Point tip,double rest,Action done){
  finished=done;
  // Keep the layered window small, including when archiving across multiple screens.
  scene=new MovingPage{page=sheet};Content=scene;
  ScreenSpace.Float(this,450,478);
  scene.start=p;scene.tip=tip;scene.rest=rest;
  SourceInitialized+=delegate{ScreenSpace.Through(this,true);};
  Closed+=delegate{tick.Stop();var cb=finished;finished=null;if(cb!=null)cb();};
  tick.Interval=TimeSpan.FromMilliseconds(16);
  tick.Tick+=delegate{double t=watch.Elapsed.TotalMilliseconds/910;if(t>=1)End();else Position(t);};
 }
 Point start,tip;
 double landing;
 void Position(double t){
  double a=PressedSheet.Ease(t/.44);
  Left=Math.Round(start.X+(tip.X-start.X)*a)-225;
  Top=Math.Round(start.Y+(tip.Y-start.Y)*a-58*Math.Sin(Math.PI*a))-218;
  scene.start=new Point(start.X-Left,start.Y-Top);
  scene.tip=new Point(tip.X-Left,tip.Y-Top);scene.rest=landing-Top;
  scene.t=t;scene.InvalidateVisual();
 }
 public void Begin(){
  start=scene.start;tip=scene.tip;landing=scene.rest;
  Position(0);Show();watch.Start();tick.Start();
 }
 public void End(){tick.Stop();Close();}
}
