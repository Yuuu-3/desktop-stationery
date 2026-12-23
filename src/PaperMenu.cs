using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

partial class PaperWindow {
    public void Localize(){
        Title=L.T("app");
        menu.FontFamily=new FontFamily(L.Font);
        menu.Items.Clear();
        MakeMenu();
    }
    public void StrikeFirstLine(){
        var first=Body.Document.Blocks.FirstBlock;
        if(first==null)return;
        var range=new TextRange(first.ContentStart,first.ContentEnd);
        range.ApplyPropertyValue(Inline.TextDecorationsProperty,TextDecorations.Strikethrough);
        Body.CaretPosition=Body.Document.ContentEnd;
        Body.ScrollToHome();
    }
    void MakeMenu(){
        var items=menu.Items;
        items.Add(Item("＋ "+L.T("new"),delegate{app.Spawn(this,true);}));
        items.Add(Item(L.T("archive"),delegate{Dispatcher.BeginInvoke(new Action(delegate{app.Archive(this);}));}));
        items.Add(Item(L.T("browse"),delegate{app.Browse();}));
        var skins=new MenuItem{Header=L.T("paper")};
        items.Add(skins);
        foreach(string kind in new[]{"plain","grid","ruled"}){
            var parent=new MenuItem{Header=L.T(kind)};
            skins.Items.Add(parent);
            for(int i=0;i<5;i++){
                int tint=kind=="plain"?i:0;
                string skin=kind=="plain"?"纯色纸":(kind=="grid"?"方格纸-":"作业纸-")+(i+1);
                parent.Items.Add(Item(L.T(kind+i),delegate{
                    try{SkinImage.Get(skin,tint);}
                    catch(System.IO.IOException e){MessageBox.Show(this,e.Message,L.T("app"));return;}
                    Data.Skin=skin;Data.Tint=tint;SetSkin();app.Changed();
                }));
            }
        }
        items.Add(new Separator());
        items.Add(Item(L.T("transparent"),delegate{app.Global(!app.Store.TransparentMode,null,false);}));
        var opacity=new MenuItem{Header=L.T("opacity")};
        foreach(int level in new[]{30,50,70,85}){
            int value=level;
            opacity.Items.Add(Item(value+"%",delegate{app.Global(true,value,null);}));
        }
        items.Add(opacity);
        items.Add(Item(L.T("lock"),delegate{app.Global(null,null,true);}));
        items.Add(new Separator());
        AddFormat("bold","Ctrl+B");
        AddFormat("underline","Ctrl+U");
        AddFormat("strike","Ctrl+Shift+X");
        AddFormat("highlight","Ctrl+Shift+H");
        items.Add(Item(L.T("clearHighlight"),delegate{
            target.Selection.ApplyPropertyValue(TextElement.BackgroundProperty,null);app.Changed();
        }));
        items.Add(Item(L.T("copy"),delegate{target.Copy();}));
        items.Add(Item(L.T("paste"),delegate{target.Paste();}));
        items.Add(new Separator());
        items.Add(Item(L.T("hide"),delegate{Hide();app.FlushPending();}));
        items.Add(Item(L.T("delete"),delegate{
            if(MessageBox.Show(this,L.T("confirmDelete"),L.T("app"),MessageBoxButton.YesNo,
                MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)LaunchDeletion();
        }));
    }
    void AddFormat(string key,string keys){
        var item=Item(L.T(key),delegate{Format(target,key);});
        item.InputGestureText=keys;
        menu.Items.Add(item);
    }
    void LaunchDeletion(){
        Dispatcher.BeginInvoke(new Action(delegate{
            if(app.Papers.Contains(this) && !app.Store.Locked)Flight.Play(this,true,app);
        }));
    }
}

