using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Documents;

partial class TextureApp {
    static string ContentOf(RichTextBox editor){
        return new TextRange(editor.Document.ContentStart,editor.Document.ContentEnd).Text.TrimEnd('\r','\n');
    }
    static double PrintedSize(RichTextBox box){
        var pos=box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        return (double)new TextRange(pos,pos.GetPositionAtOffset(1)).GetPropertyValue(TextElement.FontSizeProperty);
    }
    static int RowCount(RichTextBox box){
        var start=box.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        var end=box.Document.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
        var a=start.GetCharacterRect(LogicalDirection.Forward);
        var b=end.GetCharacterRect(LogicalDirection.Backward);
        return 1+(int)Math.Round((b.Y-a.Y)/NoteLayout.Pitch);
    }
    static void SheetPhoto(FrameworkElement visual,string name){
        visual.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth*1.5),
            (int)Math.Ceiling(visual.ActualHeight*1.5),144,144,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var f=File.Create(Path.Combine(Root,name+".png")))png.Save(f);
    }
    void TestRuled(){
        var report=Path.Combine(Root,"ruled-report.txt");File.WriteAllText(report,"");
        var original=Papers.Single();
        Require(original.LeftColumn!=null && original.LeftHeading!=null,"first launch");
        foreach(string lang in new[]{"zh-Hans","zh-Hant","ja","en","ko"}){
            L.Set(lang);
            Add(Example());
            var paper=Papers.Last();WaitFor(50);paper.UpdateLayout();
            if(lang=="zh-Hans" || lang=="ja"){
                var label=paper.LeftColumn.Document.Blocks.OfType<Paragraph>().ElementAt(4);
                var start=label.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                var end=label.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
                Require(Math.Abs(start.GetCharacterRect(LogicalDirection.Forward).Y-
                    end.GetCharacterRect(LogicalDirection.Backward).Y)<3,"six-character label wrapped on first open");
            }
            Require(paper.LeftColumn.ExtentHeight<=paper.LeftColumn.ViewportHeight+1 &&
                paper.Body.ExtentHeight<=paper.Body.ViewportHeight+1,"example overflow "+lang);
            SheetPhoto((FrameworkElement)paper.Content,"ruled-"+lang);
            Require(Delete(paper),"delete sample");
        }
        L.Set("zh-Hans");
        Add(Example());
        var w=Papers.Last();
        foreach(string skin in SkinImage.Names.Where(NoteLayout.IsRuled)){
            w.Data.Skin=skin;w.SetSkin();w.UpdateLayout();
            SheetPhoto((FrameworkElement)w.Content,"paper-"+skin);
        }
        w.Data.Skin="作业纸-1";w.SetSkin();
        var col=w.LeftColumn;
        var right=ContentOf(w.Body);
        double minimum=0;
        foreach(var label in new[]{"鸡蛋","全脂鲜牛奶","耐高温布丁杯","耐高温的布丁杯","プリンカップ","ガラスの容器皿","Vanilla","12345678","牛奶 250 ml","VanillaExtractBottle","주말에 할 일"}){
            PaperWindow.Fill(col,"",label);WaitFor(45);w.UpdateLayout();
            int count=RowCount(col);
            double size=PrintedSize(col);
            File.AppendAllText(report,label+" size "+size+" lines "+count+Environment.NewLine);
            if(label=="耐高温布丁杯")minimum=size;
            Require(ContentOf(col)==label && ContentOf(w.Body)==right,"text mutation "+label);
            if(label=="耐高温的布丁杯" || label=="ガラスの容器皿" || label=="VanillaExtractBottle")
                Require(count==2 && Math.Abs(size-minimum)<.1,"floor wrap "+label);
            else if(label!="주말에 할 일")Require(count==1,"unintended wrap "+label);
            Require(size>=minimum-.01,"minimum "+label);
        }
        Require(minimum>=11.9 && minimum<14,"minimum out of range");
        col.SelectAll();col.Selection.Text="蛋";WaitFor(60);
        Require(PrintedSize(col)==14,"font did not recover");
        PaperWindow.Fill(col,"","耐高温布丁杯");WaitFor(50);
        col.SelectAll();
        foreach(string kind in new[]{"bold","highlight","underline","strike"})w.Format(col,kind);
        WaitFor(60);Require(RowCount(col)==1,"bold six wrap");
        w.Capture();
        w.Data.Skin="方格纸-2";w.SetSkin();
        Require(col.Visibility==Visibility.Collapsed && Persist(),"hide margin");
        var hidden=Load(DataPath).Notes.Last();
        Require(hidden.LeftText=="耐高温布丁杯","switch retained margin");
        Require(Delete(w),"delete fixture");
        Add(hidden);w=Papers.Last();w.Data.Skin="作业纸-2";w.SetSkin();WaitFor(100);
        col=w.LeftColumn;col.SelectAll();
        Require(ContentOf(col)==hidden.LeftText && ContentOf(w.Body)==right,"restore after switch and restart");
        Require(FontWeights.Bold.Equals(col.Selection.GetPropertyValue(TextElement.FontWeightProperty)),"missing bold");
        var styles=col.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        var highlight=col.Selection.GetPropertyValue(TextElement.BackgroundProperty) as SolidColorBrush;
        File.AppendAllText(report,"decorations "+(styles==null?"null":String.Join(",",styles.Select(d=>d.Location)))+" highlight "+highlight+" font "+PrintedSize(col)+"\r\n");
        Require(styles!=null && styles.Count==2 && highlight!=null && highlight.Color==Colors.Yellow,"lost left formatting");
        Require(Math.Abs(PrintedSize(col)-minimum)<.1 && RowCount(col)==1,"RTF size recovery");
        foreach(string kind in new[]{"highlight","underline","strike","bold"})w.Format(col,kind);
        styles=col.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        Require((styles==null || styles.Count==0) && !(col.Selection.GetPropertyValue(TextElement.BackgroundProperty) is SolidColorBrush) &&
            !FontWeights.Bold.Equals(col.Selection.GetPropertyValue(TextElement.FontWeightProperty)),"toggle saved formatting off");
        col.SelectAll();col.Selection.Text="今天";WaitFor(55);
        Require(PrintedSize(col)==14,"short label after reopening");
        col.CaretPosition=col.Document.ContentEnd;col.AppendText("一共六字");WaitFor(55);
        Require(Math.Abs(PrintedSize(col)-minimum)<.1 && RowCount(col)==1,"six after typing");
        col.AppendText("呀");WaitFor(55);
        Require(Math.Abs(PrintedSize(col)-minimum)<.1 && RowCount(col)==2,"seven after typing");
        Global(true,70,true);Require(col.IsReadOnly && w.IsClickThrough(),"lock left");
        Global(false,null,false);
        PaperWindow.Fill(col,"",String.Join(Environment.NewLine,Enumerable.Repeat("書く",25)));
        WaitFor(60);w.Capture();
        var pinned=new PinnedPaper(w.Data);
        pinned.Measure(new Size(pinned.Width,pinned.Height));pinned.Arrange(new Rect(0,0,pinned.Width,pinned.Height));pinned.UpdateLayout();
        pinned.Scroll(-120,new Point(35,99));pinned.UpdateLayout();
        Require(pinned.LeftColumn.VerticalOffset>0,"archive column wheel");
        File.AppendAllText(report,"PASS");
    }
}
