using System;
using System.Collections.Generic;
using System.Windows;

internal struct Slot {
    public Point Center;
    public double Scale, Angle;
}

// All distances are relative to the spindle, in desktop DIPs. A wider monitor
// gives us more possible directions, never a larger radius.
static class SpreadLayout {
    struct Spot {
        public Point Center;
        public double Cost;
    }
    static double Clamp(double value,double lo,double hi){return Math.Max(lo,Math.Min(hi,value));}
    static double Direction(double before,double after,double side){
        // Prefer the open side of the spindle. Avoid alternating between sides
        // while the user moves the base near the middle of a large screen.
        if(before>=side*2.2 && after>=side*2.2)return -1;
        return Clamp((after-before)/(side*1.45),-1,1);
    }
    public static Slot[] Arrange(Rect area,Rect stand,int count,int seed){
        if(count<1 || area.IsEmpty || area.Width<=0 || area.Height<=0)return new Slot[0];
        var origin=new Point(stand.Left+stand.Width*.5,stand.Top+stand.Height*.5);
        if(stand.IsEmpty || !stand.IntersectsWith(area)){
            origin=new Point(area.Right-128,area.Bottom-136);
            stand=new Rect(origin.X-104,origin.Y-117.5,208,235);
        }
        double side=count==1?258:count<=3?218:count<=5?196:Math.Max(90,196*Math.Pow(5.0/count,.36));
        double limit=count==1?320:count<=3?392:count<=5?454:524;
        double pitch=count<=3?.775:count<=5?.74:.71;
        var chosen=new List<Point>();
        for(int attempt=0;attempt<32;attempt++,side*=.945){
            var random=new Random(seed);
            // The half diagonal projected on either screen axis, including the
            // slight lift on hover. Neither the needle nor the base is a drop site.
            double half=side*.58+7;
            Rect inside=area;
            inside.Inflate(-half,-half);
            if(inside.IsEmpty)continue;
            double rx=stand.Width*.5+half+3,ry=stand.Height*.5+half+3;
            double dx=Direction(stand.Left-area.Left,area.Right-stand.Right,side);
            double dy=Direction(stand.Top-area.Top,area.Bottom-stand.Bottom,side);
            // A single sheet rests at the side. A group describes a shallow
            // fan toward the free corner, filling near positions first.
            double bx=dx*side*(count==1?.41:.68);
            double by=dy*side*(count==1?.10:.67);
            var options=new List<Spot>();
            double step=Math.Max(6,side*.085);
            double reach=Math.Min(limit,Math.Max(rx,ry)+side*(count==1?.19:count<=3?.68:count<=5?1.08:2.12));
            int steps=(int)Math.Ceiling(reach/step);
            for(int ix=-steps;ix<=steps;ix++)for(int iy=-steps;iy<=steps;iy++){
                double x=(ix+random.NextDouble()-.5)*step,y=(iy+random.NextDouble()-.5)*step;
                if(Math.Abs(x)<rx && Math.Abs(y)<ry)continue;
                double r=x*x+y*y;
                if(r>reach*reach)continue;
                Point p=new Point(origin.X+x,origin.Y+y);
                if(!inside.Contains(p))continue;
                double score=(x-bx)*(x-bx)+1.07*(y-by)*(y-by);
                score+=side*side*.12*random.NextDouble();
                options.Add(new Spot{Center=p,Cost=score});
            }
            options.Sort(delegate(Spot p,Spot q){return p.Cost.CompareTo(q.Cost);});
            chosen.Clear();
            foreach(Spot opt in options){
                bool free=true;
                foreach(Point previous in chosen){
                    Vector diff=opt.Center-previous;
                    double ax=Math.Abs(diff.X),ay=Math.Abs(diff.Y);
                    // Allow corners to overlap, always keep a clear central
                    // patch for picking, and leave more space on diagonals.
                    if(Math.Max(ax,ay)+.19*Math.Min(ax,ay)<pitch*side){free=false;break;}
                }
                if(!free)continue;
                chosen.Add(opt.Center);
                if(chosen.Count==count)break;
            }
            if(chosen.Count!=count)continue;
            // Place the lower sheets in front, so the headings behind them
            // stay visible. The first sheet painted last is also picked first.
            chosen.Sort(delegate(Point a,Point b){return (b.Y+.63*b.X).CompareTo(a.Y+.63*a.X);});
            var slots=new Slot[count];
            int sign=random.Next(2)==0?-1:1;
            for(int i=0;i<count;i++){
                slots[i]=new Slot{Center=chosen[i],Scale=side/300,Angle=sign*(2.2+random.NextDouble()*6.3)};
                if(random.NextDouble()<.8)sign=-sign;
            }
            return slots;
        }
        throw new InvalidOperationException("没有足够的桌面空间铺开便签。");
    }
}
