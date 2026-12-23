using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

// The editor and every archived view use the same 300 DIP paper coordinates.
internal static class NoteLayout {
    internal const double Pitch=21, Normal=14;
    internal static bool IsRuled(string skin) {
        return skin!=null && skin.StartsWith("作业纸",StringComparison.Ordinal);
    }
    static void Place(RichTextBox box,double x,double y,double w,double h) {
        Canvas.SetLeft(box,x);Canvas.SetTop(box,y);
        box.Width=w;box.Height=h;
        box.ApplyTemplate();
        // The RichTextBox theme inserts 5 DIPs on both sides when its
        // template is applied. Keep that inset for the original full sheets.
        box.Document.PagePadding=w<80?new Thickness(0):new Thickness(5,0,5,0);
    }
    internal static void Arrange(string skin,RichTextBox title,RichTextBox body,
                                 RichTextBox heading,RichTextBox column) {
        bool ruled=IsRuled(skin);
        if(heading!=null)heading.Visibility=column.Visibility=ruled?Visibility.Visible:Visibility.Collapsed;
        if(ruled){
            double rule=skin=="作业纸-5"?79.5:78;
            double start=skin=="作业纸-5"?38:39.5;
            Place(title,rule+4,7,288-rule,25);
            Place(body,rule+4,start,288-rule,254);
            Place(heading,1.7,7,rule-3.4,25);
            Place(column,1.7,start,rule-3.4,254);
        }else if(skin=="纯色纸"){
            Place(title,57,49,220,25);
            Place(body,18,78,264,204);
        }else{
            Place(title,18,18,264,25);
            Place(body,18,54,264,226);
        }
    }
    internal static void Wheel(int delta,Point pt,RichTextBox title,RichTextBox body,
                               RichTextBox heading,RichTextBox column){
        if(column!=null && column.Visibility==Visibility.Visible && pt.X<Canvas.GetLeft(body)){
            title=heading;body=column;
        }
        bool top=pt.Y<Canvas.GetTop(body) && title.ExtentHeight>title.ViewportHeight+.5;
        var target=top?title:body;
        target.ScrollToVerticalOffset(Math.Max(0,target.VerticalOffset-(top?1:3)*Pitch*delta/120.0));
    }
}

// Paragraph styles are presentation only. Soft wraps never insert a new line into
// the stored text. The same minimum is used for CJK, Latin, digits and mixed runs.
internal sealed class MarginSizing {
    readonly RichTextBox box;
    readonly Dictionary<double,Style> sizes=new Dictionary<double,Style>();
    bool pending,fitting,composing;
    internal MarginSizing(RichTextBox input){
        box=input;
        input.TextChanged+=delegate{Request();};
        TextCompositionManager.AddPreviewTextInputStartHandler(input,delegate{composing=true;});
        TextCompositionManager.AddPreviewTextInputHandler(input,delegate{composing=false;Request();});
        input.LostKeyboardFocus+=delegate{composing=false;Request();};
        DataObject.AddPastingHandler(input,delegate(object sender,DataObjectPastingEventArgs e){
            // A web page or spreadsheet can otherwise impose its own font and table widths.
            if(e.DataObject.GetDataPresent(DataFormats.UnicodeText))e.FormatToApply=DataFormats.UnicodeText;
            else if(e.DataObject.GetDataPresent(DataFormats.Text))e.FormatToApply=DataFormats.Text;
            else e.CancelCommand();
        });
    }
    void Request(){
        if(fitting || pending || composing)return;
        pending=true;
        box.Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(delegate{
            pending=false;
            if(!composing && box.IsVisible)Fit();
        }));
    }
    internal void Fit(){
        if(fitting || composing || double.IsNaN(box.Width))return;
        fitting=true;
        try{Apply(box,sizes);}finally{fitting=false;}
    }
    static double Measure(string text,RichTextBox box){
        if(text.Length==0)return 0;
        var face=new Typeface(box.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
        var sample=new FormattedText(text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
            face,NoteLayout.Normal,Brushes.Black,1.0);
        return sample.WidthIncludingTrailingWhitespace;
    }
    static void InheritSize(InlineCollection inlines){
        foreach(Inline inline in inlines){
            if(inline.ReadLocalValue(TextElement.FontSizeProperty)!=DependencyProperty.UnsetValue)
                inline.ClearValue(TextElement.FontSizeProperty);
            Span span=inline as Span;
            if(span!=null)InheritSize(span.Inlines);
        }
    }
    // RTF stores rounded half-point sizes. Recompute the display size on load
    // so a save/reopen cycle cannot progressively shrink the margin text.
    internal static void Prepare(RichTextBox box){
        foreach(var block in box.Document.Blocks.OfType<Paragraph>()){
            block.ClearValue(TextElement.FontSizeProperty);
            InheritSize(block.Inlines);
        }
    }
    internal static void Preview(RichTextBox box){
        Prepare(box);
        Apply(box,new Dictionary<double,Style>());
    }
    static void Apply(RichTextBox box,Dictionary<double,Style> sizes){
        double usable=box.Width-1;
        double basis=Measure("耐高温布丁杯",box);
        double floor=Math.Floor(100*NoteLayout.Normal*usable/basis)/100;
        foreach(var block in box.Document.Blocks.OfType<Paragraph>()){
            string text=new TextRange(block.ContentStart,block.ContentEnd).Text;
            double wide=Measure(text.Length>128?text.Substring(0,128):text,box);
            double size=wide<=usable ? NoteLayout.Normal :
                Math.Max(floor,Math.Floor(100*NoteLayout.Normal*usable/wide)/100);
            Style style;
            if(!sizes.TryGetValue(size,out style)){
                style=new Style(typeof(Paragraph));
                style.Setters.Add(new Setter(TextElement.FontSizeProperty,size));
                style.Setters.Add(new Setter(Block.LineHeightProperty,NoteLayout.Pitch));
                style.Setters.Add(new Setter(Block.LineStackingStrategyProperty,LineStackingStrategy.BlockLineHeight));
                style.Setters.Add(new Setter(Block.MarginProperty,new Thickness(0)));
                style.Seal();sizes.Add(size,style);
            }
            if(block.Style!=style)block.Style=style;
        }
    }
}
