using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed class Leaf {
    internal readonly PressedSheet Sheet;
    BitmapSource flat;
    Rect margin;
    PinnedPaper page;
    internal Slot Slot;
    internal int Index;
    internal double Lift, Read, Hole=1;
    internal bool Away;
    internal Leaf(NoteData data){Sheet=new PressedSheet(data);}
    void Rasterize(){
        // Keep the original paper manufacturer's asymmetric shadow and the sharp lettering.
        if(page==null){
            page=new PinnedPaper(Sheet.Note);
            page.Unpin();
            page.Measure(new Size(page.Width,page.Height));
            page.Arrange(new Rect(0,0,page.Width,page.Height));
            margin=new Rect(-page.Center.X,-page.Center.Y,page.Width,page.Height);
        }
        page.UpdateLayout();
        var target=new RenderTargetBitmap((int)Math.Ceiling(page.Width*1.5),
            (int)Math.Ceiling(page.Height*1.5),144,144,PixelFormats.Pbgra32);
        target.Render(page);target.Freeze();flat=target;
    }
    internal void PreparePreview(){if(flat==null)Rasterize();}
    internal void Scroll(int delta,Point local){
        PreparePreview();
        page.Scroll(delta,local);
        Rasterize();
    }
    internal void ReleasePreview(){page=null;flat=null;}
    public void Paint(DrawingContext d,Matrix pose,double rise,double opacity){
        d.PushTransform(new MatrixTransform(pose));
        if(rise>.005){
            // Slightly soften and lengthen the contact shadow as the sheet rises.
            d.PushOpacity(rise*.044);
            for(int k=0;k<6;k++)d.DrawRoundedRectangle(Brushes.Black,null,
                new Rect(-148-k-3*rise,-147-k+7*rise,296+2*k,296+2*k),3+k,3+k);
            d.Pop();
        }
        d.DrawImage(flat,margin);
        d.PushOpacity(opacity);
        PressedSheet.DrawAt(d,SpindleArt.puncture,-12,-9);
        d.Pop();
        d.Pop();
    }
    internal static bool Contains(Matrix m,Point p,double inset=0){
        m.Invert();
        var uv=m.Transform(p);
        return Math.Abs(uv.X)<=150-inset && Math.Abs(uv.Y)<=150-inset;
    }
}

sealed class SpreadScene:FrameworkElement {
    internal readonly List<Leaf> All=new List<Leaf>();
    internal Leaf Hover, Reading, Hand;
    internal Point Grab;
    internal Point Pointer=new Point(-1000,-1000);
    internal Rect Work;
    internal Point Stand;
    internal double Progress;

    internal int First,Total;
    internal int Remaining{get{return All.Count(a=>!a.Away);}}
    internal double Duration{get{return .76+.045*(All.Count-1);}}
    internal Rect Footprint{get{return new Rect(Stand.X-104,Stand.Y-183,208,235);}}
    internal Point Tip{get{return new Point(Stand.X,Stand.Y-180);}}
    internal SpreadScene(){
        Focusable=true;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
    }
    internal void Load(List<NoteData> archive,int first,int count,bool expanded){
        ClearFocus();
        var previous=All.ToArray();
        All.Clear();
        First=first;Total=archive.Count;
        foreach(var n in archive.Skip(first).Take(count)){
            var leaf=previous.FirstOrDefault(a=>!a.Away && a.Sheet.Note==n)??new Leaf(n);
            leaf.Index=All.Count;
            All.Add(leaf);
        }
        if(expanded){
            var slots=SpreadLayout.Arrange(Work,Footprint,All.Count,530+first);
            for(int i=0;i<All.Count;i++){
                All[i].Slot=slots[i];
                All[i].PreparePreview();
            }
        }
        InvalidateVisual();
    }
    Rect BaseArea{
        get{
            double top=Progress==0 && Remaining>0?51+(Remaining-1)*2.85:28;
            return new Rect(Stand.X-99,Stand.Y-top,198,top+38);
        }
    }
    Rect ShaftArea{get{return new Rect(Stand.X-16,Tip.Y-2,32,184);}}
    internal bool OverStand(Point p){return BaseArea.Contains(p)||ShaftArea.Contains(p);}
    static double Bound(double a,double left,double right){return Math.Max(left,Math.Min(right,a));}
    static double Ease(double u){return PressedSheet.Ease(u);}
    static double Limit(double u){return PressedSheet.Limit(u);}
    internal double PerLeaf(Leaf leaf){
        if(Progress>=1)return 1;
        return Limit((Progress*Duration-.045*leaf.Index)/.76);
    }
    internal Matrix AtRest(Leaf leaf){
        Slot slot=leaf.Slot;
        Rect room=Work;
        // Keep the sheet on the same side of the spindle as it opens. A zoom
        // near the tip should expand away from the brass, never cover it.
        double read=leaf.Read;
        if(read>0){
            var block=Footprint;
            double w=slot.Center.X<block.Left?block.Left-Work.Left:
                slot.Center.X>block.Right?Work.Right-block.Right:0;
            double h=slot.Center.Y<block.Top?block.Top-Work.Top:
                slot.Center.Y>block.Bottom?Work.Bottom-block.Bottom:0;
            double dx=Math.Max(block.Left-slot.Center.X,slot.Center.X-block.Right);
            double dy=Math.Max(block.Top-slot.Center.Y,slot.Center.Y-block.Bottom);
            if(dx<slot.Scale*171)w=0;
            if(dy<slot.Scale*171)h=0;
            if(Math.Min(342,w)+.01*dx>=Math.Min(342,h)+.01*dy)
                room=new Rect(slot.Center.X<block.Left?Work.Left:block.Right,Work.Top,w,Work.Height);
            else room=new Rect(Work.Left,slot.Center.Y<block.Top?Work.Top:block.Bottom,Work.Width,h);
        }
        double scale=slot.Scale*(1+.027*leaf.Lift);
        scale+=(1.105-scale)*read;
        double angle=slot.Angle*(1-read)* (1-.11*leaf.Lift);
        double rad=Math.Abs(angle)*Math.PI/180;
        double span=300*(Math.Cos(rad)+Math.Sin(rad));
        scale=Math.Min(scale,(Math.Min(room.Width,room.Height)-10)/span);
        double extent=scale*span*.5+5;
        double x=Bound(slot.Center.X,room.Left+extent,room.Right-extent);
        double y=Bound(slot.Center.Y-5*leaf.Lift,room.Top+extent,room.Bottom-extent);
        return PressedSheet.Projection(x,y,scale,1,angle,0);
    }
    internal Leaf Hit(Point p){
        if(Progress<1)return null;
        if(Reading!=null && !Reading.Away && Leaf.Contains(AtRest(Reading),p))return Reading;
        if(Hover!=null && !Hover.Away && Leaf.Contains(AtRest(Hover),p,-1))return Hover;
        foreach(var leaf in All){
            if(leaf.Away)continue;
            // The target stays on the tabletop even when its corners are lifted.
            var s=leaf.Slot;
            if(Leaf.Contains(PressedSheet.Projection(s.Center.X,s.Center.Y,s.Scale,1,s.Angle,0),p))return leaf;
        }
        return null;
    }
    internal Point InHand{get{return new Point(Pointer.X-Grab.X,Pointer.Y-Grab.Y);}}
    internal bool Blend(double dt){
        bool moving=false;
        foreach(var leaf in All){
            double hover=leaf==Hover||leaf==Reading ? 1:0;
            double reading=leaf==Reading ? 1:0;
            var anchor=AtRest(leaf);
            double hole=(Pointer-new Point(anchor.OffsetX,anchor.OffsetY)).Length<23?.13:1;
            moving|=Follow(ref leaf.Lift,hover,dt*9);
            moving|=Follow(ref leaf.Read,reading,dt*6.6);
            moving|=Follow(ref leaf.Hole,hole,dt*12);
        }
        return moving;
    }
    static bool Follow(ref double value,double target,double step){
        if(Math.Abs(target-value)<step){value=target;return false;}
        value+=Math.Sign(target-value)*step;return true;
    }
    internal void ClearFocus(){
        Reading=Hover=Hand=null;
        foreach(var leaf in All){leaf.Lift=leaf.Read=0;leaf.Hole=1;}
    }
    // While sliding up the spike, keep the puncture centred and redraw only
    // the shaft in front of the paper. Release the sheet after it clears the tip.
    internal void Transit(DrawingContext d,Leaf leaf,double time,int level){
        var slot=leaf.Slot;
        var rest=AtRest(leaf);
        double launch=Ease(time/.32);
        double free=Limit((time-.32)/.68);
        double flight=1-Math.Pow(1-free,2.2)*(1+2.2*free);
        double arch=Math.Sin(free*Math.PI);
        double wave=Math.Sin(free*Math.PI*2);
        double dir=slot.Center.X<Stand.X?-1:1;
        double y0=Stand.Y-20-level*2.85;
        double along=y0+(Tip.Y-10-y0)*launch;
        double x=Stand.X+(rest.OffsetX-Stand.X)*flight;
        double y=along+(rest.OffsetY-along)*flight;
        x+=dir*arch*(24+(leaf.Index%4)*5);
        y-=arch*Math.Min(66,Math.Max(7,(along-Work.Top)*.25));
        var flutter=Math.Sin(Math.PI*launch);
        double yaw=leaf.Sheet.Angle+(slot.Angle-leaf.Sheet.Angle)*flight+dir*arch*8;
        double size=.5+(slot.Scale-.5)*flight+.04*arch;
        double depth=.255+.745*Ease(free*1.21);
        double bend=flutter*11 + arch*7-5*wave;
        double lean=dir*(arch*7+wave*3);
        // Bend away from the edge when lifting from a high-mounted spindle.
        double pad=size*(150+150*Math.Abs(Math.Sin(yaw*Math.PI/180)));
        x=Bound(x,Work.Left+pad,Work.Right-pad);
        double vertical=pad*depth+size*Math.Abs(lean)*3.1;
        y=Bound(y,Work.Top+vertical,Work.Bottom-vertical);
        var pose=PressedSheet.Projection(x,y,size,depth,yaw,lean);
        if(free>.76){
            leaf.Paint(d,pose,arch*.5,1);
        }else{
            leaf.Sheet.Paint(d,pose,bend,1,(1-flight)*(level==Remaining-1?.05:.26));
        }
        if(y>=Tip.Y && free==0)PressedSheet.Spike(d,Stand.X,Tip.Y,y);
    }
    internal void Draw(DrawingContext d){
        PressedSheet.DrawAt(d,SpindleArt.foot,Stand.X-105,Stand.Y-32);
        PressedSheet.Spike(d,Stand.X,Tip.Y,Stand.Y);
        int level=0;
        for(int j=All.Count-1;j>=0;j--){
            var leaf=All[j];if(leaf.Away)continue;
            double t=PerLeaf(leaf);
            if(t>=1){
                if(leaf!=Hover && leaf!=Reading && leaf!=Hand)leaf.Paint(d,AtRest(leaf),leaf.Lift,leaf.Hole);
            }else Transit(d,leaf,t,level);
            level++;
        }
        if(Hover!=null && Hover!=Reading && Hover!=Hand && !Hover.Away && PerLeaf(Hover)>=1)
            Hover.Paint(d,AtRest(Hover),Hover.Lift,Hover.Hole);
        if(Reading!=null && Reading!=Hand && !Reading.Away && PerLeaf(Reading)>=1)
            Reading.Paint(d,AtRest(Reading),Reading.Lift,Reading.Hole);
        if(Progress==1 && (First>0||First+Remaining<Total)){
            var label=new FormattedText((First+1)+"–"+(First+Remaining)+" / "+Total,
                System.Globalization.CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
                new Typeface("Segoe UI Semibold"),11,Brushes.SaddleBrown,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var plaque=new Rect(Stand.X-label.Width/2-6,Stand.Y+12,label.Width+12,18);
            d.DrawRoundedRectangle(Brushes.Wheat,new Pen(Brushes.Sienna,1),plaque,3,3);
            d.DrawText(label,new Point(plaque.Left+6,plaque.Top+1));
        }
    }
    protected override void OnRender(DrawingContext d){
        Draw(d);
        var hit=new SolidColorBrush(Color.FromArgb(1,0,0,0));
        d.DrawRectangle(hit,null,ShaftArea);
        d.DrawRectangle(hit,null,BaseArea);
    }
}

