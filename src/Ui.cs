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
  var p=Ui.Panel(610,612);
  var w=Modal(T("Obaveštenja","Notifications"),p);
  Func<string,int,int,int,bool,ToggleButton> toggle=(name,x,y,width,on)=>Ui.Put(p,new ToggleButton{Content=name,IsChecked=on,Style=(Style)Ui.Theme["Switch"]},x,y,width,36);
  Ui.Text(p,T("Opšte","General"),25,11,550,17,true);
  var master=toggle(T("Windows obaveštenja","Windows notifications"),18,38,574,preview||!s.muted);
  var sound=toggle(T("Zvuk obaveštenja","Notification sound"),18,75,574,opt.Sound);
  Ui.Text(p,T("Servisi","Services"),25,122,550,17,true);
  var chat=toggle("ChatGPT / Codex",18,148,187,opt.Chat);
  var claude=toggle("Claude",214,148,170,opt.Claude);
  var google=toggle("Gemini",393,148,199,opt.Gemini);
  Ui.Text(p,T("Gemini · izbor se čuva, slanje upozorenja još nije podržano.","Gemini · preference saved, alert delivery not yet supported."),25,186,560,12,false,"Muted");
  Ui.Text(p,T("Upozorenja","Alerts"),25,214,550,17,true);
  Ui.Text(p,T("Jednom po vrsti upozorenja, servisu i periodu.","Once per alert type, service and period."),25,239,560,13,false,"Muted");
  int[] mins={5,10,15,30,60},pct={5,10,15,20,25};
  Ui.Text(p,T("Pre dostizanja limita","Before the limit"),25,268,550,14,true,"Muted");
  var rem=toggle(T("Podseti me pre obnove limita","Remind me before reset"),18,295,444,opt.Reminder);
  var min=Ui.Pick(p,(string)rem.Content,Array.ConvertAll(mins,x=>x+" min"),Array.IndexOf(mins,opt.Minutes),472,295,120);
  var low=toggle(T("Upozori kada petočasovna kvota padne na ili ispod","Warn when the 5-hour quota is at or below"),18,338,444,opt.Low);
  var five=Ui.Pick(p,(string)low.Content,Array.ConvertAll(pct,x=>x+"%"),Array.IndexOf(pct,opt.Five),472,338,120);
  var weekly=toggle(T("Upozori kada nedeljna kvota padne na ili ispod","Warn when the weekly quota is at or below"),18,381,444,opt.Weekly);
  var weekBox=Ui.Pick(p,(string)weekly.Content,Array.ConvertAll(pct,x=>x+"%"),Array.IndexOf(pct,opt.Week),472,381,120);
  Ui.Text(p,T("Nakon obnove","After reset"),25,436,550,14,true,"Muted");
  var renewed=toggle(T("Obavesti me nakon obnove petočasovnog limita","Notify me after the 5-hour limit resets"),18,463,444,opt.Reset);
  Ui.Put(p,new Border{Background=Ui.B("Track")},24,520,562,1);
  var test=Ui.Button(p,T("Probno obaveštenje","Test notification"),18,546,160,()=>Notify("AI Quota Monitor",T("Probno obaveštenje","Test notification"),sound.IsChecked==true),false,true);
  Ui.Button(p,L("Odustani"),333,546,119,()=>w.Close()).IsCancel=true;
  Ui.Button(p,L("Sačuvaj"),461,546,131,()=>{
   opt.Chat=chat.IsChecked==true;opt.Claude=claude.IsChecked==true;opt.Gemini=google.IsChecked==true;
   opt.Sound=sound.IsChecked==true;opt.Reminder=rem.IsChecked==true;opt.Low=low.IsChecked==true;opt.Weekly=weekly.IsChecked==true;opt.Reset=renewed.IsChecked==true;
   opt.Minutes=mins[min.SelectedIndex];opt.Five=pct[five.SelectedIndex];opt.Week=pct[weekBox.SelectedIndex];
   if(Store()){s.muted=master.IsChecked!=true;Save();Render();w.Close();}
  },true).IsDefault=true;
  Action sync=delegate{
   bool on=master.IsChecked==true;
   foreach(Control control in new Control[]{sound,google,rem,low,weekly,renewed,test})control.IsEnabled=on;
   google.IsEnabled=false;
   chat.IsEnabled=on&&pref.Codex;claude.IsEnabled=on&&pref.Claude;
   min.IsEnabled=on&&rem.IsChecked==true;five.IsEnabled=on&&low.IsChecked==true;weekBox.IsEnabled=on&&weekly.IsChecked==true;
  };
  foreach(var b in new[]{master,rem,low,weekly}){b.Checked+=delegate{sync();};b.Unchecked+=delegate{sync();};}
  sync();
  if(preview){
   if(google.IsEnabled)throw new Exception("Gemini alerts unavailable");
   google.IsChecked=false;Ui.Shot(p,"notifications-gemini-off");
   google.IsChecked=true;Ui.Shot(p,"notifications-gemini-on");
   google.IsChecked=opt.Gemini;Ui.Shot(p,"notifications-on");master.IsChecked=false;
   if(test.IsEnabled||sound.IsEnabled||five.IsEnabled||google.IsEnabled)throw new Exception("Notification master");
   Ui.Shot(p,"notifications-off");w.Close();
  }else w.ShowDialog();
 }

 static TextBlock Paragraph(Canvas p,string text,int x,int y,int width,int height,double size=14,string color="Ink"){
  var block=Ui.Text(p,text,x,y,width,size,false,color);
  block.Height=height;block.TextWrapping=TextWrapping.Wrap;return block;
 }
 bool GeneralPrompt(Window owner,bool clear,bool preview=false){
  var p=Ui.Panel(460,166);
  string title=clear?T("Obriši istoriju","Clear history"):T("Vrati podrazumevana podešavanja","Restore defaults");
  var w=new Window{Title=title,Content=p,Icon=owner.Icon,SizeToContent=SizeToContent.WidthAndHeight,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false};
  Paragraph(p,clear?T("Obrisati celu istoriju potrošnje? Ova radnja se ne može opozvati.","Clear all usage history? This cannot be undone."):
   T("Vratiti sva opšta podešavanja na podrazumevane vrednosti?","Restore all general settings to their defaults?"),24,24,412,66,16);
  var cancel=Ui.Button(p,L("Odustani"),50,105,125,()=>w.Close(),true);
  cancel.IsCancel=cancel.IsDefault=true;
  var ok=Ui.Button(p,title,184,105,256,()=>w.DialogResult=true);
  if(clear)ok.Foreground=Ui.B("StateCriticalBrush");
  if(preview){Ui.Shot(p,clear?"general-confirm-clear":"general-confirm-restore");w.Close();return false;}
  w.Owner=owner;return w.ShowDialog()==true;
 }
 void General(bool preview=false){
  var p=Ui.Panel(610,566);
  var w=Modal(T("Opšta podešavanja","General settings"),p);
  Func<string,int,bool,ToggleButton> row=(name,y,value)=>Ui.Put(p,new ToggleButton{
   Content=name,IsChecked=value,Style=(Style)Ui.Theme["Switch"]},18,y,574,36);
  Ui.Text(p,T("Pokretanje i zatvaranje","Startup and closing"),25,14,550,17,true);
  bool portable=!preview && Portable();
  var login=row(T("Pokreni pri prijavi u Windows","Start at sign-in"),43,!portable&&(preview||File.Exists(startup)));
  login.IsEnabled=!portable;
  var reason=Ui.Text(p,T("Nije dostupno u prenosivoj verziji.","Not available in the portable version."),25,76,552,12,false,"Muted");
  reason.Visibility=portable?Visibility.Visible:Visibility.Hidden;
  var hidden=row(T("Pokreni u sistemskoj traci","Start in the system tray"),95,opt.Hidden);
  string closeLabel=T("Kada zatvorim prozor","When I close the window");
  Ui.Text(p,closeLabel,25,143,300);
  var exit=Ui.Pick(p,closeLabel,new[]{T("Sakrij u sistemsku traku","Hide in system tray"),T("Potvrdi izlazak","Confirm exit")},opt.ExitX?1:0,339,134,247);
  var ask=row(T("Pitaj pre izlaska","Ask before exiting"),174,!opt.SkipExitConfirmation);
  Ui.Text(p,T("Izgled","Appearance"),25,222,550,17,true);
  string themeName=T("Tema","Theme");
  Ui.Text(p,themeName,25,263,300);
  var theme=Ui.Pick(p,themeName,new[]{T("Svetla","Light"),T("Sistemska","System")},opt.SystemTheme?1:0,339,254,247);
  var top=row(L("Mini prikaz uvek na vrhu"),295,pinned);
  Ui.Text(p,T("Privatnost","Privacy"),25,346,550,17,true);
  var hist=row(T("Čuvaj istoriju potrošnje na ovom računaru","Save usage history on this computer"),377,!preview&&pref.History);
  var clear=Ui.Button(p,T("Obriši istoriju…","Clear history…"),18,418,155,delegate{
   if(!GeneralPrompt(w,true))return;
   try{ClearHistory();}catch{MessageBox.Show(w,T("Brisanje istorije nije uspelo.","Could not clear history."));}
  },false,true);
  clear.HorizontalContentAlignment=HorizontalAlignment.Left;clear.Padding=new Thickness(5);
  Action refresh=()=>clear.IsEnabled=HasHistory();
  refresh();
  var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  timer.Tick+=delegate{refresh();};
  Ui.Put(p,new Border{Background=Ui.B("Track")},24,476,562,1);
  Ui.Button(p,T("Vrati podrazumevana podešavanja","Restore defaults"),17,501,259,delegate{
   if(!GeneralPrompt(w,false))return;
   login.IsChecked=!portable;hidden.IsChecked=hist.IsChecked=false;
   ask.IsChecked=top.IsChecked=true;exit.SelectedIndex=theme.SelectedIndex=0;
  },false,true);
  Ui.Button(p,L("Odustani"),333,501,119,()=>w.Close()).IsCancel=true;
  var saveGeneral=Ui.Button(p,L("Sačuvaj"),461,501,131,delegate{
   try{
    Startup(login.IsChecked==true);pref.History=hist.IsChecked==true;WriteJson(config,pref);
    opt.Hidden=hidden.IsChecked==true;opt.ExitX=exit.SelectedIndex==1;opt.SystemTheme=theme.SelectedIndex==1;
    opt.SkipExitConfirmation=ask.IsChecked!=true;pinned=opt.Pin=top.IsChecked==true;
    if(Store()){TopMost=small&&pinned;Render();w.Close();}
   }catch{MessageBox.Show(w,L("Nije moguće sačuvati podešavanja."));}
  },true);
  saveGeneral.IsDefault=true;
  w.PreviewKeyDown+=(sender,e)=>{
   if(e.Key==Key.Enter&&!exit.IsDropDownOpen&&!theme.IsDropDownOpen){
    e.Handled=true;saveGeneral.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   }
  };
  if(preview){
   clear.IsEnabled=false;Ui.Shot(p,"general-default-empty");
   clear.IsEnabled=true;hist.IsChecked=true;Ui.Shot(p,"general-history");
   login.IsChecked=login.IsEnabled=false;reason.Visibility=Visibility.Visible;Ui.Shot(p,"general-portable");
   GeneralPrompt(w,false,true);GeneralPrompt(w,true,true);w.Close();
  }else{timer.Start();try{w.ShowDialog();}finally{timer.Stop();}}
 }
 void About(bool preview=false){
  var p=Ui.Panel(610,454);var w=Modal(T("O aplikaciji","About"),p);
  Ui.Put(p,new Image{Source=w.Icon},24,20,64,64);
  Ui.Text(p,"AI Quota Monitor",102,15,480,25.33,true);
  Ui.Text(p,T("Verzija","Version")+" 1.0.0 · Beta 3 · WPF  ·  "+T("Besplatna aplikacija","Free application"),104,56,476,14.67);
  Paragraph(p,T("Pratite preostale kvote i vreme obnove limita za ChatGPT, Codex, Claude i Gemini (eksperimentalno) na jednom mestu.","Monitor remaining quotas and reset times for ChatGPT, Codex, Claude and Gemini (experimental) in one place."),25,102,558,55,14.67);
  Ui.Text(p,T("Privatnost","Privacy"),25,163,550,17,true);
  Paragraph(p,T("Aplikacija ne šalje poruke AI modelima. Ako uključite istoriju, podaci se čuvaju na ovom računaru.","No prompts are sent to AI models. Optional usage history is stored locally on this computer."),25,197,560,60,14.67);
  Ui.Text(p,"© 2026 Vladimir Stanković",25,265,196,14.67,false,"Muted");
  const string repo="https://github.com/vladimirstankovic/AI-Quota-Monitor";
  Action<string> open=url=>{
   try{System.Diagnostics.Process.Start(url);}catch{MessageBox.Show(w,T("Nije moguće otvoriti vezu.","Could not open the link."));}
  };
  Ui.Button(p,"vladimirstankovic.rs ↗",215,256,170,()=>open("https://www.vladimirstankovic.rs"),false,true);
  Ui.Button(p,T("MIT licenca","MIT licence")+" ↗",16,296,112,()=>open(repo+"/blob/main/LICENSE"),false,true);
  Paragraph(p,T("Nezavisan projekat bez veze sa kompanijama OpenAI, Anthropic ili Google.","Independent project unaffiliated with OpenAI, Anthropic or Google."),25,340,560,48,14.67,"Muted");
  Ui.Button(p,"GitHub ↗",24,395,110,()=>open(repo));
  Ui.Button(p,T("Prijavi problem","Report issue")+" ↗",142,395,170,()=>open(repo+"/issues"));
  var close=Ui.Button(p,T("Zatvori","Close"),462,395,126,()=>w.Close(),true);
  close.IsDefault=close.IsCancel=true;
  w.PreviewKeyDown+=(sender,e)=>{if(e.Key==Key.Enter){e.Handled=true;w.Close();}};
  if(preview){Ui.Shot(p,"about");w.Close();}else w.ShowDialog();
 }
 static bool NeedsExitPrompt(bool skip,bool muted,bool pending){
  return !skip && (!muted || pending);
 }
 bool Confirm(bool direct=false,bool preview=false,bool showTray=false,bool check=false){
  bool canHide=preview?showTray:tray.Visible&&tray.Icon!=null;
  var p=Ui.Panel(474,195);
  var w=Modal(T("Da li želite da zatvorite aplikaciju?","Exit AI Quota Monitor?"),p);
  Ui.Text(p,"⚠",21,21,40,29,false,"StateLowBrush");
  Paragraph(p,T("Praćenje kvota i obaveštenja biće zaustavljeni dok ponovo ne pokrenete aplikaciju.","Quota monitoring and notifications will stop until you reopen the application."),68,23,384,58,15);
  var never=Ui.Put(p,new CheckBox{Style=(Style)Ui.Theme["ExitCheck"],Content=T("Ne pitaj ponovo kada kliknem na „Izađi“","Don't ask again when I click Exit"),IsChecked=check,
   VerticalContentAlignment=VerticalAlignment.Center,FontSize=14,Foreground=Ui.B("Ink")},27,84,422,30);
  never.Visibility=direct?Visibility.Visible:Visibility.Collapsed;
  if(!direct)p.Height=153;
  int y=direct?135:93;
  var keep=Ui.Button(p,T("Nastavi rad","Keep running"),canHide?20:190,y,145,()=>w.Close(),true);
  keep.IsDefault=keep.IsCancel=true;
  bool hide=false,exit=false;
  if(canHide)Ui.Button(p,T("Sakrij u traku","Hide to tray"),173,y,162,()=>{hide=true;w.Close();});
  Ui.Button(p,L("Izađi"),343,y,111,()=>{exit=true;w.Close();}).Foreground=Ui.B("StateCriticalBrush");
  w.PreviewKeyDown+=(sender,e)=>{if(e.Key==Key.Enter||e.Key==Key.Escape){e.Handled=true;w.Close();}};
  w.ContentRendered+=delegate{keep.Focus();};
  if(preview){Ui.Shot(p,"exit-"+(canHide?"tray":"no-tray")+(check?"-checked":"-unchecked"));w.Close();return false;}
  w.ShowDialog();
  if(hide)HideToTray();
  if(exit && direct && never.IsChecked==true){
   opt.SkipExitConfirmation=true;
   if(!Store())opt.SkipExitConfirmation=false;
  }
  return exit;
 }
 void LeaveApp(){
  if(NeedsExitPrompt(opt.SkipExitConfirmation,s.muted,removeBalloon.Enabled)&&!Confirm(true))return;
  quit=true;Close();
 }
}
