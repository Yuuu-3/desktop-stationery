#if TEST
using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// Test builds run in an isolated data directory with a single synthetic sheet.
partial class TextureApp {
    internal static void WaitFor(int ms) {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer{ Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += delegate { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    void TestSpindle() {
        if (!Testing || Papers.Count != 1 || Store.Archived.Count != 0)
            throw new Exception("A clean spindle fixture is required.");
        var orig = Papers.Single();
        orig.Hide();
        Add(new NoteData {
            Title="今日できたこと",
            Text="朝の散歩で写真を撮る\n友だちに絵はがきを送る\n机の上を片付ける",
            Skin="作业纸-1",LeftTitle="記録",LeftText="写真と散歩"+Environment.NewLine+"絵はがき"
        });
        var w = Papers.Last();
        w.Body.SelectAll();
        w.Format(w.Body,"strike");
        Archive(w);
        WaitFor(1170);
        var data = Load(DataPath);
        if (stand.falling != null || data.Archived.Count != 1 || data.Notes.Count != 1 ||
            data.Archived[0].ArchivedAt.Date != DateTime.Today || !data.Archived[0].Punctured)
            throw new Exception("Punctured archive did not persist.");
        Store.Archived = data.Archived;
        var focus = Store.Archived[0];
        for (int j=0; j<14; j++) {
            var sample = new NoteData {
                Title="週末の予定",Text="本屋に行く\n花を買う",Skin="纯色纸",Tint=1+j%4,
                ArchivedAt=new DateTime(2026,12,17,19,26,0).AddDays(-j).AddMilliseconds(j*8),
                Punctured=true
            };
            if (j<3) Store.Archived.Insert(0,sample);
            else Store.Archived.Add(sample);
        }
        stand.Reset();
        stand.Inspect();
        stand.CheckReturn();
        Global(true,80,true);
        if (!stand.IsClosedStack()) throw new Exception("Preview left open when locking.");
        Global(false,null,false);

        Store.Archived.RemoveAll(n=>n!=focus);
        stand.Reset();
        var end=stand.ExerciseDrag(focus);
        var after = Load(DataPath);
        if (after.Archived.Count!=0 || !after.Notes.Last().Punctured || after.Notes.Last().LeftTitle!="記録" || !after.Notes.Last().LeftText.Contains("絵はがき"))
            throw new Exception("Drag-out did not persist the puncture.");
        var back = Papers.Last();
        var center = ScreenSpace.FromScreen(back, back.Paper.PointToScreen(new Point(150,150)));
        if ((center-end).Length > 4) throw new Exception("Wrong landing coordinates.");
        back.Capture();
        if (back.Data.Rtf.Split(new[]{@"\strike"},StringSplitOptions.None).Length<4 ||
            !back.Data.Text.Contains("絵はがき")) throw new Exception("Lost text or strike after drop.");
        Delete(back);
        orig.Show();
        Archive(orig);
        WaitFor(1170);
        if (Load(DataPath).Notes.Count != 0 || !stand.IsVisible) throw new Exception("Last note.");
        stand.Stow();
        Browse();
        if (!stand.ContainsOpen(orig.Data)) throw new Exception("Reopen.");
        if (!Restore(orig.Data)) throw new Exception("Context restore.");
        stand.Exiting = true;
        stand.Close();
        stand = null;
    }
}

sealed partial class SpindleWindow {
    internal bool ContainsOpen(NoteData n){
        return open && scene.All.Any(l=>!l.Away && l.Sheet.Note==n);
    }
    internal bool IsClosedStack(){
        return !open && scene.Progress==0 && scene.Reading==null && carry==null;
    }
    void SettleForTest(){
        for(int i=0;tick.IsEnabled && i<80;i++)TextureApp.WaitFor(45);
        if(tick.IsEnabled)throw new Exception("Spread animation stalled.");
    }
    internal void CheckReturn(){
        Toggle();SettleForTest();
        if(!IsClosedStack())throw new Exception("Gather animation failed.");
        Toggle();
    }
    internal void Inspect(){
        Down(anchor);Up(anchor);SettleForTest();
        if(scene.Progress!=1||scene.All.Count!=12)throw new Exception("First spread page.");
        foreach(var leaf in scene.All){
            var point=Desktop(leaf.Slot.Center);
            MoveAt(point);
            if(scene.Hover!=leaf)throw new Exception("Overlapping hit "+leaf.Index);
        }
        Step(1);
        if(scene.All.Count!=3 || !ContainsOpen(app.Store.Archived.Last()))
            throw new Exception("Wheel page forward.");
        Step(-1);
        if(scene.All.Count!=12 || !ContainsOpen(app.Store.Archived.First()))
            throw new Exception("Wheel page backward.");
        var chosen=scene.All[3];
        var click=Desktop(chosen.Slot.Center);
        Down(click);Up(click);SettleForTest();
        if(scene.Reading!=chosen || !chosen.Sheet.Note.Punctured)
            throw new Exception("Read in place.");
        Snapshot("sample");
        if(Environment.GetEnvironmentVariable("STATIONERY_DEMO")=="1"){
            Directory.CreateDirectory(Path.Combine(TextureApp.Root,"frames"));
            scene.ClearFocus();
            for(int i=0;i<144;i++){
                double t=i/30.0;
                scene.Progress=PressedSheet.Limit((t-.3)/scene.Duration)*PressedSheet.Limit((4.65-t)/(scene.Duration/1.1));
                scene.Hover=t>=1.69 && t<3.18?chosen:null;
                scene.Reading=t>=2.04 && t<2.96?chosen:null;
                scene.Blend(1/30.0);
                Snapshot("frames/"+i.ToString("000"));
            }
            scene.Progress=1;
        }
    }
    void Snapshot(string name){
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(232,227,215)),null,scene.Work);
            scene.Draw(dc);
        }
        var bmp=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(Path.Combine(TextureApp.Root,name+".png")))encoder.Save(f);
    }
    internal Point ExerciseDrag(NoteData focus){
        Toggle();SettleForTest();
        var leaf=scene.All.Single();
        if(!ContainsOpen(focus))throw new Exception("Single preview.");
        var start=Desktop(leaf.Slot.Center);
        var area=ScreenSpace.Area(start,this);
        var end=new Point(area.Left+area.Width*.5,area.Top+area.Height*.5);
        if((end-start).Length<12)end.X+=35;
        Down(start);MoveAt(end);Cancel();
        if(!ContainsOpen(focus)||carry!=null)throw new Exception("Cancelled drag.");
        Down(start);Up(start);SettleForTest();
        if(!ContainsOpen(focus)||scene.Reading!=leaf)throw new Exception("Single click.");
        start=Desktop(scene.AtRest(leaf).Transform(new Point()));
        Down(start);MoveAt(end);Up(end);
        TextureApp.WaitFor(90);
        return end;
    }
}
#endif

