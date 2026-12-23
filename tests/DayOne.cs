using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Documents;

partial class TextureApp {
    static void Require(bool pass,string reason){if(!pass)throw new Exception(reason);}
    void RunChecks(){
        try{
            string phase=Environment.GetEnvironmentVariable("STATIONERY_TEST_PHASE");
            if(phase=="ruled"){
                TestRuled();Quit();return;
            }
            if(phase=="interrupt"){
                ChangeLanguage("ja");
                var first=Papers.Single();first.SetText("保存テスト","次の打ち合わせ");
                first.Body.SelectAll();first.Format(first.Body,"strike");
                PaperWindow.Fill(first.LeftHeading,"","明日");
                PaperWindow.Fill(first.LeftColumn,"","六个汉字一行\n予定");
                first.LeftColumn.SelectAll();first.Format(first.LeftColumn,"bold");
                WaitFor(850);
                Require(!pending,"idle timer before interruption");
                Environment.Exit(23);
            }
            if(phase=="shutdown"){
                var first=Papers.Single();
                Require(first.Data.Text=="次の打ち合わせ" && L.Code=="ja","unclean shutdown recovery");
                Require(first.Data.LeftText.Contains("六个汉字一行") && first.Data.LeftTitle=="明日","left column recovery");
                first.LeftColumn.AppendText("変更");
                first.Body.AppendText("・終了直前");
                Require(SaveSession(),"shutdown save path");
                Environment.Exit(24);
            }
            if(phase=="restart"){
                var first=Papers.Single();
                first.Capture();
                Require(first.Data.Text.Contains("終了直前") && first.Data.Rtf.Contains(@"\strike"),"reopen after shutdown");
                Require(first.Data.LeftText.EndsWith("予定変更") && first.Data.LeftRtf.Contains(@"\b"),"left rich reopen");
                Quit();return;
            }
            File.WriteAllText(Path.Combine(Root,"test-pass.txt"),"IN PROGRESS");
            TestStorage();
            TestLanguages();
            Test();
            Require(ConfirmExit(),"final checkpoint");
            File.WriteAllText(Path.Combine(Root,"test-pass.txt"),
                "PASS: isolated storage, auto-save and session saves, rollback, backup recovery, import, tray, five languages, formatting, lock, flight, compact spread, paging and restore.");
            Quit();
        }catch(Exception e){Stop();Failure(e);}
    }
    void TestStorage(){
        Require(DataPath.StartsWith(Root,StringComparison.OrdinalIgnoreCase),"test isolation");
        var w=Papers.Single();
        Require(w.Data.LeftTitle==L.T("exampleHeading") && w.Data.Skin=="作业纸-1","first sheet");
        w.SetText("朝の予定","本を返す\n排版確認");
        WaitFor(750);
        Require(Load(DataPath).Notes.Single().Text.Contains("本を返す"),"idle save");
        var before=Load(DataPath).Notes.Single().Text;
        for(int i=0;i<19;i++){
            w.Body.AppendText("あ");WaitFor(182);
        }
        Require(Load(DataPath).Notes[0].Text!=before,"save under continuous typing");
        w.Body.AppendText("終");
        Require(SaveSession() && Load(DataPath).Notes[0].Text.EndsWith("終"),"session save");
        var lastGood=File.ReadAllBytes(DataPath);
        // A sharing violation simulates a temporarily unavailable destination.
        using(var held=new FileStream(DataPath+".tmp",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
            w.Body.AppendText("再試行");
            Require(!ConfirmExit(),"exit must not silently discard edits");
            Require(!Delete(w) && Papers.Contains(w) && w.IsVisible && Store.Notes.Contains(w.Data),"delete rollback");
            Archive(w);
            Require(!w.Data.Punctured && Store.Archived.Count==0 && Store.Notes.Contains(w.Data),"archive rollback");
            Require(File.ReadAllBytes(DataPath).SequenceEqual(lastGood),"last copy preserved");
        }
        Require(Persist() && Load(DataPath).Notes.Single().Text.EndsWith("再試行"),"retry");
        var path=Path.Combine(Path.GetDirectoryName(DataPath),"backup-test.xml");
        NoteFile.Write(path,new NoteStore{Language="ja"},false);
        NoteFile.Write(path,new NoteStore{Language="ko"},false);
        File.WriteAllText(path,"<broken>");
        bool fromBackup;
        var prior=NoteFile.Recover(path,out fromBackup);
        Require(fromBackup && prior.Language=="ja","restore backup");
        NoteFile.Write(path,prior,true);
        Require(Load(path+".bak").Language=="ja" && Load(path).Language=="ja","backup intact");
        File.WriteAllText(path,"<NoteStore><Notes><NoteData><Title>旧版</Title><Text>legacy</Text></NoteData></Notes></NoteStore>");
        Require(Merge(Load(path))==1 && Store.Notes.Last().Text=="legacy","import");
        Require(Delete(Papers.Last()),"cleanup import");
        Spawn(w,false);
        Require(Math.Abs(Papers.Last().Left-w.Left)>10 || Math.Abs(Papers.Last().Top-w.Top)>10,"spawn offset");
        Require(Delete(Papers.Last()),"cleanup spawn");
        w.Data.Skin="纯色纸";
        w.SetSkin();w.UpdateLayout();
        foreach(double factor in new[]{1.0,1.25,1.5}){
            var sheet=new RenderTargetBitmap((int)(300*factor),(int)(300*factor),96*factor,96*factor,PixelFormats.Pbgra32);
            sheet.Render(w.Paper);
            byte[] pixels=new byte[sheet.PixelWidth*sheet.PixelHeight*4];
            sheet.CopyPixels(pixels,sheet.PixelWidth*4,0);
            int ink=0;
            for(int k=3;k<pixels.Length;k+=4)if(pixels[k]>100)ink++;
            Require(ink>70 && w.Body.ActualHeight>0 && w.Paper.ActualWidth==300,"scaled rendering "+factor);
        }
        string last=SkinImage.SourceFile("作业纸-5");
        using(var locked=new FileStream(last,FileMode.Open,FileAccess.Read,FileShare.None)){
            try{SkinImage.Validate();throw new Exception("missing asset not detected");}
            catch(IOException e){Require(e.Message.Contains("作业纸-5.png"),"asset guidance");}
        }
        SkinImage.Validate();
    }
    void TestLanguages(){
        var old=Papers.First();old.Capture();
        string text=old.Data.Text;
        Require(L.Resolve("zh-HK")=="zh-Hant" && L.Resolve("ja-JP")=="ja" && L.Resolve("it-IT")=="en","locale routing");
        SetupTray();
        foreach(var entry in L.Languages.ToList()){
            if(entry.Key=="")continue;
            ChangeLanguage(entry.Key);
            var labels=old.Paper.ContextMenu.Items.OfType<System.Windows.Controls.MenuItem>()
                .Select(item=>item.Header as string).ToList();
            Require(labels.Last()==L.T("delete") && labels[labels.Count-2]==L.T("hide"),
                "only delete follows hide in "+entry.Key);
            Require(L.Code==entry.Key && Load(DataPath).Language==entry.Key && old.Data.Text==text,"language persistence");
            Require(tray.Text==L.T("tray")+" · "+L.T("beta") && old.Title==L.T("app"),"menu refresh");
            var sample=new NoteData{Title=L.T("sampleTitle"),Text=L.T("sampleBody")};
            Add(sample);
            var w=Papers.Last();w.StrikeFirstLine();w.UpdateLayout();
            Require(w.Body.ExtentHeight<=w.Body.ViewportHeight+2,"onboarding overflow "+entry.Key);
            var visual=new RenderTargetBitmap((int)Math.Ceiling(w.Width),(int)Math.Ceiling(w.Height),96,96,PixelFormats.Pbgra32);
            visual.Render((Visual)w.Content);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(visual));
            using(var file=File.Create(Path.Combine(Root,"first-"+entry.Key+".png")))encoder.Save(file);
            Require(Delete(w),"sample cleanup");
        }
        ChangeLanguage("ja");
        tray.Visible=false;
    }
}


