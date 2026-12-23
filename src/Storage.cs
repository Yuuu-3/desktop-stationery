using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

[Serializable]
public class NoteData {
    public DateTime ArchivedAt;
    public bool Punctured;
    public string Text="", Title="", Rtf="", TitleRtf="", Skin="纯色纸";
    // Optional margin content survives a change to a plain or grid background.
    public string LeftTitle="", LeftText="", LeftTitleRtf="", LeftRtf="";
    public int Tint, X=100, Y=100, Width=300, Height=300, ColorIndex;
    // These fields also allow import from the original WinForms editions.
    public bool TransparentMode, Locked;
    public int Transparency=70;
}

[Serializable]
public class NoteStore {
    public string Language="";
    public double StandX=double.NaN, StandY=double.NaN;
    public bool StandHidden, HasGlobalSettings=true, TransparentMode, Locked;
    public int Transparency=70;
    public List<NoteData> Archived=new List<NoteData>(), Notes=new List<NoteData>();
}

static class NoteFile {
    static readonly XmlSerializer Serializer = new XmlSerializer(typeof(NoteStore));
    public static NoteStore Read(string path) {
        var options=new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null };
        using(var input=File.OpenRead(path))
        using(var reader=XmlReader.Create(input,options)) {
            var store=(NoteStore)Serializer.Deserialize(reader);
            if(store==null || store.Notes==null || store.Archived==null) throw new InvalidDataException();
            foreach(var n in store.Notes.Concat(store.Archived)) {
                if(n==null) throw new InvalidDataException();
                if(!SkinImage.Names.Contains(n.Skin)) n.Skin="纯色纸";
                n.Tint=Math.Min(4,Math.Max(0,n.Tint));
            }
            if(double.IsInfinity(store.StandX)||double.IsInfinity(store.StandY))
                store.StandX=store.StandY=double.NaN;
            store.Transparency=Math.Min(85,Math.Max(0,store.Transparency));
            return store;
        }
    }
    // After recovery, never let the damaged primary replace the good backup.
    public static NoteStore Recover(string path,out bool recovered) {
        recovered=false;
        Exception last=null;
        foreach(string candidate in new[]{path,path+".bak",path+".tmp"}) {
            try {
                NoteStore store=Read(candidate);
                recovered=candidate!=path;
                return store;
            } catch(FileNotFoundException) {
            } catch(DirectoryNotFoundException) {
            } catch(InvalidOperationException error) {last=error;
            } catch(InvalidDataException error) {last=error;}
        }
        if(last!=null) throw new InvalidDataException("No readable notes file.",last);
        return null;
    }
    public static void Write(string path,NoteStore store,bool recovered) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        // Use a different staging file if a previous first save stopped mid-commit.
        string temp=path+(recovered?".recovering":".tmp");
        using(var file=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){
            Serializer.Serialize(file,store);
            file.Flush(true);
        }
        if(File.Exists(path))
            File.Replace(temp,path,recovered?path+".damaged":path+".bak");
        else File.Move(temp,path);
    }
}

partial class TextureApp {
    static readonly string DataFolder =
#if TEST
        TestDataFolder();
#else
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DesktopStationery","Preview");
#endif
#if TEST
    static string TestDataFolder(){
        Guid run;
        if(!Guid.TryParse(Environment.GetEnvironmentVariable("STATIONERY_TEST_RUN"),out run))run=Guid.NewGuid();
        return Path.Combine(Root,"runs",run.ToString("N"));
    }
#endif
    public static string DataPath { get { return Path.Combine(DataFolder,"notes.xml"); } }
    static NoteStore Load(string path){return NoteFile.Read(path);}
    readonly DispatcherTimer idle=new DispatcherTimer(), checkpoint=new DispatcherTimer();
    bool pending, recovered, saving, ready;
    string lastError;
    DateTime lastWarning=DateTime.MinValue;

    void StartSaving(){
        idle.Interval=TimeSpan.FromMilliseconds(400);
        idle.Tick+=delegate{idle.Stop();FlushPending();};
        // A long stream of edits cannot postpone this second timer.
        checkpoint.Interval=TimeSpan.FromSeconds(3);
        checkpoint.Tick+=delegate{FlushPending();};
        ready=true;
    }
    public void Changed(){
        if(!ready)return;
        pending=true;
        idle.Stop();idle.Start();
        if(!checkpoint.IsEnabled)checkpoint.Start();
    }
    public void FlushPending(){if(pending && ready)Persist();}
    public void Save(){Persist();}
    public bool Persist(){
        if(!ready || saving)return false;
        saving=true;
        try {
            foreach(var w in Papers)w.Capture();
            NoteFile.Write(DataPath,Store,recovered);
            recovered=false;pending=false;lastError=null;
            idle.Stop();checkpoint.Stop();
            return true;
        } catch(Exception e){
            lastError=e.Message;
            pending=true;
            if(!checkpoint.IsEnabled)checkpoint.Start();
            if(DateTime.UtcNow-lastWarning>TimeSpan.FromSeconds(30)){
                lastWarning=DateTime.UtcNow;
                Notify(L.T("saveFailed")+"\n"+lastError,true);
            }
            return false;
        } finally {saving=false;}
    }
    bool ConfirmExit(){
        while(ready && !Persist()){
            if(Testing)return false;
            var choice=MessageBox.Show(L.T("saveExit",lastError),L.T("app"),
                         MessageBoxButton.YesNoCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel);
            if(choice==MessageBoxResult.Cancel)return false;
            if(choice==MessageBoxResult.No)break;
        }
        return true;
    }
    // Legacy import is explicit and additive. Source files and global settings are untouched.
    internal int Merge(NoteStore old){
        foreach(var w in Papers)w.Capture();
        int before=Store.Notes.Count, archiveBefore=Store.Archived.Count;
        var active=old.Notes.Where(n=>!Store.Notes.Any(m=>Equivalent(n,m))).ToList();
        var saved=old.Archived.Where(n=>!Store.Archived.Any(m=>Equivalent(n,m))).ToList();
        foreach(var n in saved)n.Punctured=true;
        if(active.Count+saved.Count==0)return 0;
        Store.Notes.AddRange(active); Store.Archived.AddRange(saved);
        if(!Persist()){
            Store.Notes.RemoveRange(before,active.Count);
            Store.Archived.RemoveRange(archiveBefore,saved.Count);
            return -1;
        }
        foreach(var n in active)Open(n);
        if(saved.Count>0)Browse(false);
        return active.Count+saved.Count;
    }
    static bool Equivalent(NoteData a,NoteData b){
        return a.Title==b.Title && a.Text==b.Text && a.Skin==b.Skin && a.Tint==b.Tint &&
               a.X==b.X && a.Y==b.Y && a.ArchivedAt==b.ArchivedAt &&
               a.Rtf==b.Rtf && a.TitleRtf==b.TitleRtf &&
               a.LeftTitle==b.LeftTitle && a.LeftText==b.LeftText &&
               a.LeftRtf==b.LeftRtf && a.LeftTitleRtf==b.LeftTitleRtf;
    }
    void Import(){
        var dialog=new Microsoft.Win32.OpenFileDialog{
            Title=L.T("chooseFile"),Filter="notes.xml|notes.xml;notes.xml.bak|XML|*.xml;*.bak",
            CheckFileExists=true,Multiselect=false
        };
        if(dialog.ShowDialog()!=true)return;
        try{
            int count=Merge(Load(dialog.FileName));
            if(count>=0)Notify(L.T("imported",count),false);
        }catch(Exception){MessageBox.Show(L.T("importFailed"),L.T("app"));}
    }
}

