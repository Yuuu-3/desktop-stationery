using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

partial class TextureApp : Application {
    public NoteStore Store=new NoteStore();
    public readonly List<PaperWindow> Papers=new List<PaperWindow>();
    readonly DispatcherTimer hover=new DispatcherTimer();
    Forms.NotifyIcon tray;
    Drawing.Icon icon;
    public static string Root { get {return AppDomain.CurrentDomain.BaseDirectory;} }
    public static string StartupLink { get {return Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup),"DesktopStationery.Preview.lnk");} }
#if TEST
    public readonly bool Testing=true;
#else
    public readonly bool Testing=false;
#endif
    [STAThread] static int Main(string[] args){
        L.Set("");
#if TEST
        if(!args.Contains("--test"))return 2;
        const string instance=@"Local\DesktopStationery.Day1.Tests";
#else
        if(args.Contains("--test"))return 2;
        const string instance=@"Local\DesktopStationery.Preview";
#endif
        bool owns;
        using(var mutex=new System.Threading.Mutex(true,instance,out owns)){
            if(!owns){
                MessageBox.Show(L.T("alreadyRunning"),L.T("app"));
                return 1;
            }
            var app=new TextureApp{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            app.Startup+=delegate{
                try{
                    app.Start();
#if TEST
                    app.Dispatcher.BeginInvoke(new Action(app.RunChecks),DispatcherPriority.ApplicationIdle);
#endif
                }catch(Exception e){app.Failure(e);}
            };
            app.Exit+=delegate{app.Stop();};
            return app.Run();
        }
    }
    void Failure(Exception e){
#if TEST
        File.WriteAllText(Path.Combine(Root,"test-error.txt"),e.ToString());
#else
        string reason=e is InvalidDataException?L.T("loadFailed"):L.T("startFailed")+"\n"+e.Message;
        MessageBox.Show(reason,L.T("app"),MessageBoxButton.OK,MessageBoxImage.Warning);
#endif
        Shutdown(1);
    }
    bool SaveSession(){return !ready || Persist();}
    internal static NoteData Example(){
        return new NoteData{Skin="作业纸-1",Title=L.T("exampleRecipe"),Text=L.T("exampleBody"),
            LeftTitle=L.T("exampleHeading"),LeftText=L.T("exampleMargin")};
    }
    void Start(){
        var loaded=NoteFile.Recover(DataPath,out recovered);
        if(loaded!=null)Store=loaded;
        L.Set(Store.Language);
        SkinImage.Validate();
        hover.Interval=TimeSpan.FromMilliseconds(85);
        hover.Tick+=delegate{foreach(var w in Papers)w.RefreshOpacity();};
        hover.Start();
        if(!Testing)SetupTray();
        if(loaded==null)Store.Notes.Add(Example());
        foreach(var n in Store.Notes)Open(n);
        StartSaving();
        if(loaded==null || recovered){
            bool fromBackup=recovered;
            if(Persist() && fromBackup)Notify(L.T("backupRestored"),false);
        }
        if(!Testing && !Store.StandHidden && Store.Archived.Count>0)Browse(false);
        if(Papers.Count==0 && (Store.StandHidden || Store.Archived.Count==0))Notify(L.T("empty"),false);
        SessionEnding+=delegate(object sender,SessionEndingCancelEventArgs e){
            if(!SaveSession())e.Cancel=true;
        };
    }
    void Open(NoteData n){
        var w=new PaperWindow(this,n);
        Papers.Add(w);w.Show();
    }
    public void Add(NoteData data){
        Store.Notes.Add(data);
        Open(data);Changed();
    }
    void NewNote(){
        if(Store.Locked){Notify(L.T("unlock"),false);return;}
        var origin=Papers.LastOrDefault(w=>w.IsVisible);
        Spawn(origin,false);
    }
    internal void Spawn(PaperWindow origin,bool sameSkin){
        Rect area=origin==null?SystemParameters.WorkArea:ScreenSpace.Area(origin);
        double x=origin==null?area.Left+80:origin.Left+32;
        double y=origin==null?area.Top+80:origin.Top+32;
        for(int i=0;i<100;i++){
            if(x>area.Right-350)x=area.Left+22+(i%4)*35;
            if(y>area.Bottom-350)y=area.Top+20+(i%6)*26;
            if(!Papers.Any(w=>Math.Abs(w.Left-x)<20 && Math.Abs(w.Top-y)<20))break;
            x+=32;y+=32;
        }
        var n=new NoteData{X=(int)x,Y=(int)y};
        if(sameSkin && origin!=null){n.Skin=origin.Data.Skin;n.Tint=origin.Data.Tint;}
        Add(n);
        Papers.Last().Body.Focus();
    }
    public bool Delete(PaperWindow window){
        int i=Store.Notes.IndexOf(window.Data);
        if(i<0 || !Papers.Contains(window))return false;
        Store.Notes.RemoveAt(i);
        if(!Persist()){Store.Notes.Insert(i,window.Data);return false;}
        Papers.Remove(window);window.AllowClose=true;window.Close();
        if(Papers.Count==0 && (stand==null || !stand.IsVisible))Notify(L.T("empty"),false);
        return true;
    }
    public void Global(bool? enabled,int? level,bool? locked){
        if(enabled.HasValue)Store.TransparentMode=enabled.Value;
        if(level.HasValue)Store.Transparency=level.Value;
        if(locked.HasValue)Store.Locked=locked.Value;
        foreach(var w in Papers)w.ApplyLock();
        if(stand!=null)stand.SetLock();
        Changed();
    }
    void ShowAll(){
        foreach(var w in Papers){w.HideAfterFlight=false;if(!w.Flying)w.Show();}
        if(Store.Archived.Count>0)Browse(false);
        else if(Papers.Count==0)NewNote();
    }
    void HideAll(){
        foreach(var w in Papers){if(w.Flying)w.HideAfterFlight=true;w.Hide();}
        if(stand!=null)stand.Stow();
        FlushPending();
    }
    void SetupTray(){
        icon=Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
        tray=new Forms.NotifyIcon{Icon=icon};
        tray.DoubleClick+=delegate{NewNote();};
        RebuildTray();tray.Visible=true;
    }
    internal void Notify(string text,bool error){
        if(tray!=null && tray.Visible)tray.ShowBalloonTip(5000,L.T("app"),text,
            error?Forms.ToolTipIcon.Error:Forms.ToolTipIcon.Info);
    }
    void ChangeLanguage(string code){
        Store.Language=code;L.Set(code);
        foreach(var w in Papers)w.Localize();
        RefreshStandLanguage();
        if(tray!=null)RebuildTray();
        Persist();
    }
    void RebuildTray(){
        var previous=tray.ContextMenuStrip;
        var menu=new Forms.ContextMenuStrip();
        var create=new Forms.ToolStripMenuItem(L.T("new"));
        create.Click+=delegate{NewNote();};
        menu.Items.Add(create);
        menu.Items.Add(L.T("browse"),null,delegate{Browse();});
        menu.Items.Add(L.T("showAll"),null,delegate{ShowAll();});
        menu.Items.Add(L.T("hideAll"),null,delegate{HideAll();});
        var unlock=new Forms.ToolStripMenuItem(L.T("unlock"));
        unlock.Click+=delegate{Global(null,null,false);};
        menu.Items.Add(unlock);
        menu.Items.Add(new Forms.ToolStripSeparator());
        var languages=new Forms.ToolStripMenuItem(L.T("language"));
        foreach(var entry in L.Languages){
            string key=entry.Key;
            var choice=new Forms.ToolStripMenuItem(entry.Value){Checked=key==Store.Language};
            choice.Click+=delegate{Dispatcher.BeginInvoke(new Action(delegate{ChangeLanguage(key);}));};
            languages.DropDownItems.Add(choice);
        }
        menu.Items.Add(languages);
        menu.Items.Add(L.T("import"),null,delegate{Dispatcher.BeginInvoke(new Action(Import));});
        var startup=new Forms.ToolStripMenuItem(L.T("startup"));menu.Items.Add(startup);
        menu.Opening+=delegate{startup.Checked=File.Exists(StartupLink);unlock.Enabled=Store.Locked;create.Enabled=!Store.Locked;};
        startup.Click+=delegate{
            try{SetStartup(!File.Exists(StartupLink));}
            catch(Exception e){MessageBox.Show(e.Message,L.T("startupFailed"));}
        };
        menu.Items.Add(L.T("quit"),null,delegate{Dispatcher.BeginInvoke(new Action(Quit));});
        tray.Text=L.T("tray")+" · "+L.T("beta");tray.ContextMenuStrip=menu;
        if(previous!=null)previous.Dispose();
    }
    static void SetStartup(bool enabled){
        if(!enabled){if(File.Exists(StartupLink))File.Delete(StartupLink);return;}
        Type type=Type.GetTypeFromProgID("WScript.Shell");
        object shell=Activator.CreateInstance(type),link=null;
        try{
            link=type.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,
                                   null,shell,new object[]{StartupLink});
            var t=link.GetType();
            string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
            var set=System.Reflection.BindingFlags.SetProperty;
            t.InvokeMember("TargetPath",set,null,link,new object[]{exe});
            t.InvokeMember("WorkingDirectory",set,null,link,new object[]{Root});
            t.InvokeMember("IconLocation",set,null,link,new object[]{exe+",0"});
            t.InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,link,null);
        }finally{
            if(link!=null)Marshal.ReleaseComObject(link);
            Marshal.ReleaseComObject(shell);
        }
    }
    void Quit(){
        if(!ConfirmExit())return;
        Stop();Shutdown();
    }
    void Stop(){
        ready=false;idle.Stop();checkpoint.Stop();hover.Stop();
        if(stand!=null)stand.Exiting=true;
        foreach(var w in Papers)w.AllowClose=true;
        if(tray!=null){
            tray.Visible=false;
            if(tray.ContextMenuStrip!=null)tray.ContextMenuStrip.Dispose();
            tray.Dispose();tray=null;
        }
        if(icon!=null){icon.Dispose();icon=null;}
    }
}



