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
partial class TextureApp { void Test() {
  if(Papers.Count==0) Add(new NoteData()); var w=Papers[0];
  foreach(string skin in SkinImage.Names) { w.Data.Skin=skin; w.SetSkin(); if(Math.Abs(w.Paper.Width-300)>0.01 || w.Body.Background!=Brushes.Transparent) throw new Exception("Skin layout"); }
  w.TestFormatting(); Global(true,70,true); Add(new NoteData()); if(!Papers.Last().IsClickThrough()) throw new Exception("New note lock"); Global(false,null,false); if(Papers.Any(p=>p.IsClickThrough())) throw new Exception("Unlock"); Delete(Papers.Last());
  Save(); var restored=Load(DataPath); if(restored.Notes[0].Rtf.Replace("\r\n","\n")!=w.Data.Rtf.Replace("\r\n","\n")) throw new Exception("Saved RTF");
  if(!File.Exists(Path.Combine(Root,"skip-flight"))){Flight.Exercise(w,this,false); Add(new NoteData()); Flight.Exercise(Papers.Last(),this,true);} TestSpindle(); w=Papers.First();
  string[] examples={"纯色纸","纯色纸","方格纸-2","方格纸-4","作业纸-1","作业纸-3"};
  var visual=new DrawingVisual(); using(var dc=visual.RenderOpen()) {
   dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(216,219,217)),null,new Rect(0,0,1140,820));
   for(int i=0;i<examples.Length;i++) { w.Data.Skin=examples[i]; w.Data.Tint=i==1?2:0; w.SetSkin(); w.SetText(i<2?"今天的小事":"随手记","把想法写在纸上\n\n完成一件，再做一件。"); w.UpdateLayout(); var bitmap=new RenderTargetBitmap((int)Math.Ceiling(w.Width),(int)Math.Ceiling(w.Height),96,96,PixelFormats.Pbgra32); bitmap.Render(w.Content as Visual); dc.DrawImage(bitmap,new Rect((i%3)*380,10+(i/3)*405,w.Width,w.Height)); }
  }
  var result=new RenderTargetBitmap(1140,820,96,96,PixelFormats.Pbgra32); result.Render(visual); var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(result)); using(var f=File.Create(Path.Combine(Root,"preview.png"))) encoder.Save(f);
 }
}
partial class PaperWindow { public void TestFormatting() {
  app.Global(false,null,false); SetText("测试标题","中文待办测试"); Body.SelectAll(); Format(Body,"bold"); Format(Body,"underline"); Format(Body,"strike"); Format(Body,"highlight");
  if(!FontWeights.Bold.Equals(Body.Selection.GetPropertyValue(TextElement.FontWeightProperty))) throw new Exception("Bold");
  var ds=Body.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection; if(ds==null || ds.Count!=2) throw new Exception("Decorations");
  string rtf=Rtf(Body); Fill(Body,rtf,""); Body.SelectAll(); Format(Body,"highlight"); Format(Body,"strike");
  ds=Body.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection; if(ds==null || ds.Any(d=>d.Location==TextDecorationLocation.Strikethrough)) throw new Exception("Strike toggle"); Capture();
 }
}

