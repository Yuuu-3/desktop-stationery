using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Forms=System.Windows.Forms;

partial class TextureApp {
    SpindleWindow stand;

    public void RefreshStandLanguage() {
        if (stand != null) stand.RefreshLanguage();
    }

    public void Browse(bool preview=true) {
        if (stand == null) stand = new SpindleWindow(this);
        stand.Reveal(preview);
    }

    public void Archive(PaperWindow w) {
        if (!Papers.Contains(w) || Store.Locked || w.Flying) return;
        w.Capture();
        var note = w.Data;
        int index = Store.Notes.IndexOf(note);
        if (index < 0) return;
        Point center = ScreenSpace.FromScreen(w, w.Paper.PointToScreen(new Point(150,150)));
        var previous = note.ArchivedAt;
        bool hidden = Store.StandHidden, punctured = note.Punctured;
        note.ArchivedAt = DateTime.Now;
        note.Punctured = true;
        Store.Notes.RemoveAt(index);
        Store.Archived.Insert(0, note);
        Store.StandHidden = false;
        if (!Persist()) {
            Store.Archived.Remove(note);
            Store.Notes.Insert(index, note);
            note.ArchivedAt = previous;
            note.Punctured = punctured;
            Store.StandHidden = hidden;
            return;
        }
        Papers.Remove(w);
        w.AllowClose = true;
        w.Close();
        if (stand == null) stand = new SpindleWindow(this);
        stand.Receive(center);
    }

    public bool Restore(NoteData note, Point? position=null) {
        int i = Store.Archived.IndexOf(note);
        if (i < 0 || Store.Locked) return false;
        int x = note.X, y = note.Y;
        bool pierced = note.Punctured;
        note.Punctured = true; // Includes imported sheets from pre-puncture builds.
        if (position.HasValue) {
            note.X = (int)Math.Round(position.Value.X);
            note.Y = (int)Math.Round(position.Value.Y);
        }
        var w = new PaperWindow(this, note);
        Store.Archived.RemoveAt(i);
        Store.Notes.Add(note);
        if (!Persist()) {
            Store.Notes.Remove(note);
            Store.Archived.Insert(i, note);
            note.X = x;
            note.Y = y;
            note.Punctured = pierced;
            w.AllowClose = true;
            w.Close();
            return false;
        }
        Papers.Add(w);
        if (stand != null) stand.Removed(note);
        w.Show();
        w.Activate();
        return true;
    }
}

static class ScreenSpace {
    [DllImport("user32.dll", EntryPoint="GetWindowLongW")]
    static extern int Read(IntPtr h, int index);
    [DllImport("user32.dll", EntryPoint="SetWindowLongW")]
    static extern int Write(IntPtr h, int i, int style);

    public static void Through(Window w, bool pass) {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        int flags = Read(h, -20);
        Write(h, -20, pass ? flags|0x08000020 : flags&~0x08000020);
    }

    public static Point FromScreen(Visual v, Point p) {
        return PresentationSource.FromVisual(v).CompositionTarget.TransformFromDevice.Transform(p);
    }

    public static Rect Area(Window w) {
        var r = Forms.Screen.FromHandle(new WindowInteropHelper(w).Handle).WorkingArea;
        return new Rect(FromScreen(w, new Point(r.Left, r.Top)), FromScreen(w, new Point(r.Right, r.Bottom)));
    }

    // Screen and cursor APIs use physical pixels. All window / saved positions are DIPs.
    public static Rect Area(Point desktopDip, Visual reference) {
        var target = PresentationSource.FromVisual(reference).CompositionTarget;
        var px = target.TransformToDevice.Transform(desktopDip);
        var r = Forms.Screen.FromPoint(new System.Drawing.Point((int)Math.Round(px.X), (int)Math.Round(px.Y))).WorkingArea;
        return new Rect(target.TransformFromDevice.Transform(new Point(r.Left, r.Top)),
                        target.TransformFromDevice.Transform(new Point(r.Right, r.Bottom)));
    }

    public static Point CursorDip(Visual reference) {
        var cursor = Forms.Cursor.Position;
        return FromScreen(reference, new Point(cursor.X, cursor.Y));
    }

    public static double Clamp(double v, double a, double b) { return Math.Max(a, Math.Min(v,b)); }

    public static void Float(Window w, double width, double height) {
        w.WindowStyle = WindowStyle.None;
        w.ResizeMode = ResizeMode.NoResize;
        w.AllowsTransparency = true;
        w.ShowInTaskbar = false;
        w.ShowActivated = false;
        w.Topmost = true;
        w.Background = Brushes.Transparent;
        w.Width = width;
        w.Height = height;
    }
}

// A small click-through window follows the pointer even across monitor boundaries.
// The archive owns the sheet until a successful drop commits its new position.
sealed class CarriedSheet : Window {
    sealed class Snapshot : FrameworkElement {
        internal Leaf Leaf;
        protected override void OnRender(DrawingContext dc) {
            Leaf.Paint(dc,PressedSheet.Projection(200,200,1,1,0,0),1,1);
        }
    }
    public CarriedSheet(Leaf leaf, Point center) {
        ScreenSpace.Float(this,400,400);
        SourceInitialized+=delegate{ScreenSpace.Through(this,true);};
        Content=new Snapshot{Leaf=leaf};
        MoveCenter(center);
    }
    public void MoveCenter(Point center){Left=center.X-200;Top=center.Y-200;}
}

sealed partial class SpindleWindow : Window {
    // Stored spindle positions remain compatible with the original 252x263 window.
    const int Capacity=12;
    static readonly Vector Pivot=new Vector(126,203);
    readonly TextureApp app;
    readonly SpreadScene scene=new SpreadScene();
    readonly DispatcherTimer tick=new DispatcherTimer(DispatcherPriority.Render);
    readonly Stopwatch clock=new Stopwatch();
    readonly ContextMenu menu=new ContextMenu();
    readonly MenuItem restore=new MenuItem(), hide=new MenuItem(), toggle=new MenuItem();
    Point anchor,down,initial;
    Leaf pressed,context;
    bool holdingBase,moved,open,expandedSurface;
    CarriedSheet carry;
    public bool Exiting;
    internal Falling falling;
    bool Busy {get{return !IsVisible||falling!=null||app.Store.Locked||Exiting;}}
    bool Tracking {get{return pressed!=null||holdingBase;}}

    public SpindleWindow(TextureApp owner) {
        app=owner;
        ScreenSpace.Float(this,252,263);
        Content=scene;
        scene.Cursor=Cursors.Hand;
        var area=SystemParameters.WorkArea;
        Left=double.IsNaN(app.Store.StandX)?area.Right-Width-16:app.Store.StandX;
        Top=double.IsNaN(app.Store.StandY)?area.Bottom-Height-12:app.Store.StandY;
        anchor=new Point(Left,Top)+Pivot;
        SourceInitialized+=delegate { Fit(false); SetLock(); };
        Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
            if(!Exiting){e.Cancel=true;Stow();}
        };
        Closed+=delegate {tick.Stop();menu.IsOpen=false;Cancel();};
        tick.Interval=TimeSpan.FromMilliseconds(16);
        tick.Tick+=delegate{
            double dt=Math.Max(.001,Math.Min(.12,clock.Elapsed.TotalSeconds));clock.Restart();
            double delta=dt/scene.Duration;
            scene.Progress=open?Math.Min(1,scene.Progress+delta):Math.Max(0,scene.Progress-1.1*delta);
            bool active=scene.Blend(dt);
            scene.InvalidateVisual();
            if(!active && scene.Progress==(open?1:0)){
                tick.Stop();
                if(!open)Compact();
            }
        };
        PreviewMouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
            if(Busy || Tracking)return;
            Activate();scene.Focus();
            Down(ScreenSpace.CursorDip(this));
            if(Tracking && !CaptureMouse())Cancel();
            e.Handled=true;
        };
        PreviewMouseMove+=delegate(object s,MouseEventArgs e){
            if(Busy||menu.IsOpen)return;
            if(Tracking && e.LeftButton!=MouseButtonState.Pressed)Cancel();
            else MoveAt(ScreenSpace.CursorDip(this));
        };
        PreviewMouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e){
            if(!Tracking)return;
            Up(ScreenSpace.CursorDip(this));e.Handled=true;
        };
        LostMouseCapture+=delegate{if(Tracking&&!IsMouseCaptured)Cancel();};
        MouseLeave+=delegate{
            if(Tracking || menu.IsOpen || !open)return;
            scene.Hover=null;scene.Pointer=new Point(-999,-999);Wake();
        };
        PreviewMouseWheel+=delegate(object s,MouseWheelEventArgs e){
            if(Busy||Tracking||e.Delta==0)return;
            var p=e.GetPosition(scene);
            if(scene.Reading!=null && scene.Hit(p)==scene.Reading){
                var m=scene.AtRest(scene.Reading);m.Invert();
                scene.Reading.Scroll(e.Delta,m.Transform(p)+new Vector(150,150));
                scene.InvalidateVisual();
            }else Step(-Math.Sign(e.Delta));
            e.Handled=true;
        };
        PreviewKeyDown+=delegate(object s,KeyEventArgs e){
            if(Busy)return;
            if(e.Key==Key.Escape){
                if(Tracking)Cancel();
                else if(scene.Reading!=null){scene.Reading=null;Wake();}
                else if(open)Toggle();
            }else if(!Tracking && e.Key==Key.PageDown)Step(1);
            else if(!Tracking && e.Key==Key.PageUp)Step(-1);
            else if(!Tracking && e.Key==Key.Space)Toggle();
            else return;
            e.Handled=true;
        };
        menu.Items.Add(toggle);menu.Items.Add(restore);menu.Items.Add(hide);
        PreviewMouseRightButtonUp+=delegate(object s,MouseButtonEventArgs e){
            e.Handled=true;
            if(Busy)return;
            if(Tracking){Cancel();return;}
            var p=e.GetPosition(scene);
            context=scene.Hit(p);
            if(context==null && !scene.OverStand(p))return;
            restore.Visibility=context!=null?Visibility.Visible:Visibility.Collapsed;
            toggle.Header=L.T(open?"gather":"preview");
            toggle.IsEnabled=app.Store.Archived.Count>0;
            menu.PlacementTarget=scene;
            menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.IsOpen=true;
        };
        restore.Click+=delegate{if(context!=null)app.Restore(context.Sheet.Note);};
        toggle.Click+=delegate{Toggle();};
        hide.Click+=delegate{Stow();};
        RefreshLanguage();
    }
    public void RefreshLanguage(){
        Title=L.T("stand");
        hide.Header=L.T("hideStand");
        restore.Header=L.T("restore");
        menu.FontFamily=new FontFamily(L.Font);
    }
    Point Local(Point p){return new Point(p.X-Left,p.Y-Top);}
    Point Desktop(Point p){return new Point(p.X+Left,p.Y+Top);}
    void Fit(bool expanded){
        expandedSurface=expanded;
        var area=ScreenSpace.Area(anchor,this);
        anchor=new Point(ScreenSpace.Clamp(anchor.X,area.Left+126,area.Right-126),
                         ScreenSpace.Clamp(anchor.Y,area.Top+203,area.Bottom-60));
        // Restrict the transparent surface to the neighbourhood of the spindle.
        var bounds=expanded?new Rect(anchor.X-760,anchor.Y-830,1520,1530):new Rect(anchor-Pivot,new Size(252,263));
        if(expanded)bounds.Intersect(area);
        Left=bounds.Left;Top=bounds.Top;Width=bounds.Width;Height=bounds.Height;
        scene.Work=new Rect(0,0,Width,Height);
        scene.Stand=Local(anchor);
    }
    void Wake(){
        if(!tick.IsEnabled){clock.Restart();tick.Start();}
        scene.InvalidateVisual();
    }
    void Cancel(){
        if(holdingBase && moved && !Exiting){anchor=initial;Fit(false);}
        holdingBase=moved=false;
        scene.Hand=pressed=null;
        if(carry!=null){carry.Close();carry=null;}
        if(IsMouseCaptured)ReleaseMouseCapture();
        scene.Cursor=Cursors.Hand;scene.InvalidateVisual();
    }
    void Compact(){
        tick.Stop();open=false;
        scene.ClearFocus();scene.Progress=0;
        foreach(var leaf in scene.All)leaf.ReleasePreview();
        Fit(false);
        Fill(0);
    }
    void Fill(int first){
        var archive=app.Store.Archived;
        int start=Math.Max(0,Math.Min(first,Math.Max(0,archive.Count-1)/Capacity*Capacity));
        // With fractional DPI the compact 263 DIP window can round up to
        // 263.2. Only the actual spread surface should calculate a layout.
        scene.Load(archive,start,Capacity,expandedSurface);
    }
    void Toggle(){
        if(Busy||app.Store.Archived.Count==0)return;
        Cancel();scene.ClearFocus();
        if(!open && scene.Progress==0){Fit(true);Fill(0);}
        open=!open;Wake();
    }
    void Step(int direction){
        if(Busy||app.Store.Archived.Count==0)return;
        if(!open){Toggle();return;}
        int next=scene.First+direction*Capacity;
        if(next>=0 && next<app.Store.Archived.Count){
            Fill(next);scene.Progress=1;Wake();
        }
    }
    void Down(Point p){
        down=p;initial=anchor;moved=false;
        var pos=Local(p);
        pressed=scene.Hit(pos);
        holdingBase=pressed==null && scene.OverStand(pos);
        if(pressed!=null){
            var matrix=scene.AtRest(pressed);
            matrix.Invert();
            scene.Grab=matrix.Transform(pos);
        }
    }
    void MoveAt(Point p){
        var pos=scene.Pointer=Local(p);
        if(!Tracking){
            if(open && scene.Progress==1){scene.Hover=scene.Hit(pos);Wake();}
            return;
        }
        if(!moved && (p-down).Length<6)return;
        if(holdingBase && (open||scene.Progress>0))return;
        moved=true;scene.Cursor=Cursors.SizeAll;
        if(holdingBase){
            anchor=initial+(p-down);
            Left=anchor.X-Pivot.X;Top=anchor.Y-Pivot.Y;
        }else{
            var center=Desktop(scene.InHand);
            if(carry==null){
                scene.Hover=scene.Reading=null;
                scene.Hand=pressed;
                carry=new CarriedSheet(pressed,center){Owner=this};
                carry.Show();Wake();
            }else carry.MoveCenter(center);
        }
    }
    void Up(Point p){
        MoveAt(p);
        bool wasBase=holdingBase,drag=moved;
        var leaf=pressed;
        var center=Desktop(scene.InHand);
        holdingBase=false;
        Cancel();
        if(wasBase){
            if(!drag){Toggle();return;}
            Fit(false);
            app.Store.StandX=Left;app.Store.StandY=Top;
            app.Changed();app.FlushPending();
        }else if(leaf!=null){
            if(!drag){
                scene.Reading=scene.Reading==leaf?null:leaf;
                scene.Hover=leaf;
            }else if(!scene.OverStand(Local(p)) && (p-down).Length>=6){
                var data=leaf.Sheet.Note;
                var skin=SkinImage.Get(data.Skin,data.Tint);
                var area=ScreenSpace.Area(p,this);
                var target=new Point(ScreenSpace.Clamp(center.X-150-skin.Left,area.Left,area.Right-skin.Width),
                                     ScreenSpace.Clamp(center.Y-150-skin.Top,area.Top,area.Bottom-skin.Height));
                app.Restore(data,target);
            }
            if(open)Wake();
        }
    }
    internal void Removed(NoteData note){
        if(!open){Reset();return;}
        var leaf=scene.All.FirstOrDefault(a=>a.Sheet.Note==note);
        if(leaf==null){Fill(scene.First);return;}
        leaf.Away=true;scene.Total--;
        if(scene.Hover==leaf)scene.Hover=null;
        if(scene.Reading==leaf)scene.Reading=null;
        // Never move a neighbour out from under the cursor after a drag.
        // Pull one note forward only when another full page is waiting.
        int next=scene.First+Capacity-1;
        if(next<scene.Total){
            var newLeaf=new Leaf(app.Store.Archived[next]){Index=leaf.Index,Slot=leaf.Slot};
            newLeaf.PreparePreview();
            scene.All[leaf.Index]=newLeaf;
        }
        if(scene.Remaining==0){
            if(scene.Total==0)Compact();else Fill(scene.First-Capacity);
        }else scene.InvalidateVisual();
    }
    void FinishDrop(){if(falling!=null)falling.End();}
    public void Reset(){FinishDrop();Cancel();Compact();}
    public void Stow(){
        Reset();Hide();app.Store.StandHidden=true;app.Changed();
    }
    public void SetLock(){
        if(app.Store.Locked)Reset();
        ScreenSpace.Through(this,app.Store.Locked);
        Opacity=app.Store.Locked?.15:1;
    }
    public void Reveal(bool preview){
        if(!IsVisible)Show();
        else {Topmost=false;Topmost=true;}
        Reset();
        app.Store.StandHidden=false;app.Changed();
        if(preview && !app.Store.Locked){Activate();scene.Focus();Toggle();}
    }
    public void Receive(Point p){
        if(!IsVisible)Show();
        else {Topmost=false;Topmost=true;}
        Reset();
        var incoming=scene.All[0];
        incoming.Away=true;
        var tip=Desktop(scene.Tip);
        double rest=anchor.Y-20-scene.Remaining*2.85;
        falling=new Falling(incoming.Sheet,p,tip,rest,delegate{
            falling=null;incoming.Away=false;scene.InvalidateVisual();
        });
        falling.Begin();
    }
}


