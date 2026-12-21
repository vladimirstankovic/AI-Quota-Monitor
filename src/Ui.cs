using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Automation;

partial class Monitor5 {
 static class Ui {
  internal static readonly ResourceDictionary Theme=Load();
  static ResourceDictionary Load(){
   using(var stream=typeof(Monitor5).Assembly.GetManifestResourceStream("Theme.xaml"))
    return (ResourceDictionary)System.Windows.Markup.XamlReader.Load(stream);
  }
  internal static Brush B(string key){return (Brush)Theme[key];}
  internal static string State(int value,int limit){
   return value<0||value>100?"Unknown":value<=10?"Critical":value<=limit?"Low":"Healthy";
  }
  internal static Brush ColorFor(int value,int limit){return B("State"+State(value,limit)+"Brush");}
  internal static string Warning(int v,int limit){
   string state=State(v,limit);
   return state=="Critical"?T("Pri kraju","Almost out"):state=="Low"?T("Nisko","Low"):"";
  }
  internal static Canvas Panel(int w,int h){
   var p=new Canvas{Width=w,Height=h,Background=Brushes.White};
   TextElementFont(p);return p;
  }
  internal static void TextElementFont(DependencyObject p){
   p.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty,new FontFamily("Segoe UI"));
   p.SetValue(System.Windows.Documents.TextElement.FontSizeProperty,14.0);
   p.SetValue(System.Windows.Documents.TextElement.ForegroundProperty,B("Ink"));
  }
  internal static C Put<C>(Canvas p,C v,double x,double y,double w,double h) where C:FrameworkElement{
   v.Width=w;v.Height=h;Canvas.SetLeft(v,x);Canvas.SetTop(v,y);p.Children.Add(v);return v;
  }
  internal static TextBlock Text(Canvas p,string text,double x,double y,double w,double size=14,bool strong=false,string color="Ink",TextAlignment align=TextAlignment.Left){
   return Put(p,new TextBlock{Text=text,FontSize=size,Foreground=B(color),FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,TextAlignment=align,TextTrimming=TextTrimming.CharacterEllipsis},x,y,w,size*1.6);
  }
  internal static Button Button(Canvas p,string title,int x,int y,int w,Action click,bool primary=false,bool link=false){
   var b=Put(p,new Button{Style=(Style)Theme["Flat"],Content=title,HorizontalContentAlignment=HorizontalAlignment.Center},x,y,w,38);
   if(primary){b.Background=B("Blue");b.Foreground=Brushes.White;b.BorderBrush=B("Blue");}
   if(link)b.BorderBrush=Brushes.Transparent;
   b.Click+=delegate{click();};return b;
  }
  internal static ComboBox Pick(Canvas p,string name,string[] items,int index,int x,int y,int w){
   var c=Put(p,new ComboBox{Style=(Style)Theme["Select"],ItemsSource=items,SelectedIndex=Math.Max(0,index)},x,y,w,36);
   AutomationProperties.SetName(c,name);return c;
  }
  internal static void Shot(FrameworkElement p,string name){
   int w=(int)p.Width,h=(int)p.Height;
   p.Measure(new Size(w,h));p.Arrange(new Rect(0,0,w,h));p.UpdateLayout();
   var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(p);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
   using(var file=File.Create(Path.Combine("previews",locale+"-"+name+".png")))enc.Save(file);
  }
 }
 Window Modal(string title,FrameworkElement content){
  var dialog=new Window{Title=title,Content=content,SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=new FontFamily("Segoe UI"),FontSize=14};
  dialog.Icon=Imaging.CreateBitmapSourceFromHIcon(Icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
  new WindowInteropHelper(dialog).Owner=Handle;
  return dialog;
 }
 void Alerts(bool preview=false){
  var p=Ui.Panel(610,518);
  var w=Modal(T("Obaveštenja","Notifications"),p);
  Func<string,int,int,int,bool,ToggleButton> toggle=(name,x,y,width,on)=>Ui.Put(p,new ToggleButton{Content=name,IsChecked=on,Style=(Style)Ui.Theme["Switch"]},x,y,width,36);
  var master=toggle(T("Windows obaveštenja","Windows notifications"),18,10,574,preview||!s.muted);
  var sound=toggle(T("Zvuk obaveštenja","Notification sound"),18,47,574,opt.Sound);
  Ui.Text(p,T("Servisi","Services"),25,93,550,17,true);
  var chat=toggle("ChatGPT / Codex",18,119,187,opt.Chat);
  var claude=toggle("Claude",214,119,170,opt.Claude);
  var google=toggle("Gemini",393,119,199,opt.Gemini);
  Ui.Text(p,T("Gemini · izbor se čuva, slanje upozorenja još nije podržano.","Gemini · preference saved, alert delivery not yet supported."),25,157,560,12,false,"Muted");
  Ui.Text(p,T("Upozorenja","Alerts"),25,186,550,17,true);
  Ui.Text(p,T("Jednom po vrsti upozorenja, servisu i periodu.","Once per alert type, service and period."),25,211,560,13,false,"Muted");
  int[] mins={5,10,15,30,60},pct={5,10,15,20,25};
  var rem=toggle(T("Podseti me pre obnove limita","Remind me before reset"),18,240,444,opt.Reminder);
  var min=Ui.Pick(p,(string)rem.Content,Array.ConvertAll(mins,x=>x+" min"),Array.IndexOf(mins,opt.Minutes),472,240,120);
  var low=toggle(T("Upozori kada petočasovna kvota padne na ili ispod","Warn when the 5-hour quota is at or below"),18,283,444,opt.Low);
  var five=Ui.Pick(p,(string)low.Content,Array.ConvertAll(pct,x=>x+"%"),Array.IndexOf(pct,opt.Five),472,283,120);
  var weekly=toggle(T("Upozori kada nedeljna kvota padne na ili ispod","Warn when the weekly quota is at or below"),18,326,444,opt.Weekly);
  var weekBox=Ui.Pick(p,(string)weekly.Content,Array.ConvertAll(pct,x=>x+"%"),Array.IndexOf(pct,opt.Week),472,326,120);
  var renewed=toggle(T("Obavesti me nakon obnove petočasovnog limita","Notify me after the 5-hour limit resets"),18,369,444,opt.Reset);
  Ui.Put(p,new Border{Background=Ui.B("Track")},24,428,562,1);
  var test=Ui.Button(p,T("Probno obaveštenje","Test notification"),18,454,160,()=>Notify("AI Quota Monitor",T("Probno obaveštenje","Test notification"),sound.IsChecked==true),false,true);
  Ui.Button(p,L("Odustani"),333,454,119,()=>w.Close()).IsCancel=true;
  Ui.Button(p,L("Sačuvaj"),461,454,131,()=>{
   opt.Chat=chat.IsChecked==true;opt.Claude=claude.IsChecked==true;opt.Gemini=google.IsChecked==true;
   opt.Sound=sound.IsChecked==true;opt.Reminder=rem.IsChecked==true;opt.Low=low.IsChecked==true;opt.Weekly=weekly.IsChecked==true;opt.Reset=renewed.IsChecked==true;
   opt.Minutes=mins[min.SelectedIndex];opt.Five=pct[five.SelectedIndex];opt.Week=pct[weekBox.SelectedIndex];
   if(Store()){s.muted=master.IsChecked!=true;Save();Render();w.Close();}
  },true).IsDefault=true;
  Action sync=delegate{
   bool on=master.IsChecked==true;
   foreach(Control control in new Control[]{sound,google,rem,low,weekly,renewed,test})control.IsEnabled=on;
   chat.IsEnabled=on&&pref.Codex;claude.IsEnabled=on&&pref.Claude;
   min.IsEnabled=on&&rem.IsChecked==true;five.IsEnabled=on&&low.IsChecked==true;weekBox.IsEnabled=on&&weekly.IsChecked==true;
  };
  foreach(var b in new[]{master,rem,low,weekly}){b.Checked+=delegate{sync();};b.Unchecked+=delegate{sync();};}
  sync();
  if(preview){
   Ui.Shot(p,"notifications-on");master.IsChecked=false;
   if(test.IsEnabled||sound.IsEnabled||five.IsEnabled||google.IsEnabled)throw new Exception("Notification master");
   Ui.Shot(p,"notifications-off");w.Close();
  }else w.ShowDialog();
 }
}
