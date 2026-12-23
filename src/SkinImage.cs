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
class SkinImage {
 public BitmapSource Bitmap; public double Width,Height,Left,Top;
 internal static string SourceFile(string name){ return Path.Combine(TextureApp.Root,"assets","papers",name+".png"); }
 public static void Validate(){
  foreach(string name in Names){
   try{
    using(var f=File.OpenRead(SourceFile(name))){
     var decoder=BitmapDecoder.Create(f,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
     if(decoder.Frames.Count==0 || decoder.Frames[0].PixelWidth<2)throw new IOException();
    }
   }catch(Exception e){throw new IOException(L.T("missingSkin",name+".png"),e);}
  }
 }
 static Dictionary<string,SkinImage> cache=new Dictionary<string,SkinImage>();
 public static string[] Names { get { return new[]{"纯色纸","方格纸-1","方格纸-2","方格纸-3","方格纸-4","方格纸-5","作业纸-1","作业纸-2","作业纸-3","作业纸-4","作业纸-5"}; } }
 public static SkinImage Get(string name,int tint) {
  try{return Decode(name,tint);}
  catch(Exception e){throw new IOException(L.T("missingSkin",name+".png"),e);}
 }
 static SkinImage Decode(string name,int tint) {
  if(!Names.Contains(name)) name="纯色纸"; tint=Math.Max(0,Math.Min(4,tint)); string key=name+tint;
  SkinImage value; if(cache.TryGetValue(key,out value)) return value;
  var source=new BitmapImage(); source.BeginInit(); source.UriSource=new Uri(SourceFile(name)); source.CacheOption=BitmapCacheOption.OnLoad; source.EndInit();
  var converted=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0); int w=converted.PixelWidth,h=converted.PixelHeight,stride=w*4; byte[] data=new byte[stride*h]; converted.CopyPixels(data,stride,0);
  int left=w,top=h,right=0,bottom=0;
  for(int y=0;y<h;y++) for(int x=0;x<w;x++) { int p=y*stride+x*4; if(data[p+3]>=250) { left=Math.Min(left,x); right=Math.Max(right,x); top=Math.Min(top,y); bottom=Math.Max(bottom,y); } }
  if(right<=left || bottom<=top)throw new IOException("Empty paper image");
  if(name=="纯色纸" && tint>0) {
   int[,] targets={{250,246,150},{245,211,217},{202,226,241},{213,232,199},{243,236,217}};
   for(int y=0;y<h;y++) for(int x=0;x<w;x++) { int p=y*stride+x*4; double r=data[p+2],g=data[p+1],b=data[p]; if(data[p+3]==0 || r<110 || g<100 || b>r*0.96) continue; double brightness=(r+g)/2/248; data[p+2]=(byte)Math.Min(255,targets[tint,0]*brightness); data[p+1]=(byte)Math.Min(255,targets[tint,1]*brightness); data[p]=(byte)Math.Min(255,targets[tint,2]*brightness); }
  }
  var bitmap=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,stride); bitmap.Freeze(); double sx=300.0/(right-left+1),sy=300.0/(bottom-top+1);
  value=new SkinImage { Bitmap=bitmap,Width=w*sx,Height=h*sy,Left=left*sx,Top=top*sy }; cache[key]=value; return value;
 }
}



