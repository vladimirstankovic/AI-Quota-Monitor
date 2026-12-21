using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms.Integration;
using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using I=System.Windows.Media.Imaging;
using F=System.Windows.Forms;
using Dg=System.Drawing;

partial class Monitor5 {
 readonly Dictionary<F.Button,EventHandler> commands=new Dictionary<F.Button,EventHandler>();
 ElementHost host;
 Dashboard dashboard;
 void MenuAt(F.ContextMenuStrip menu,F.Control sourceControl){
  if(host!=null)menu.Show(F.Cursor.Position);else menu.Show(sourceControl,0,sourceControl.Height);
 }
 void OpenDashboard(){
  if(host!=null)return;
  foreach(var ctrl in commands.Keys){ctrl.Visible=false;ctrl.TabStop=false;}
  host=new ElementHost{Dock=F.DockStyle.Fill,TabStop=true};
  Controls.Add(host);host.BringToFront();SwitchMode(small);
 }
 void DisplayMode(bool mini){
  bool transition=small!=mini;
  if(transition && mini)fullPos=Location;
  small=mini;TopMost=small && pinned;
  FormBorderStyle=small?F.FormBorderStyle.None:F.FormBorderStyle.FixedSingle;
  if(transition && !small)Location=fullPos;
  if(transition && small && opt.X!=int.MinValue)Location=new Dg.Point(opt.X,opt.Y);
  dashboard=new Dashboard(this);
  var area=ScreenArea();
  zoom=Fit(dashboard.Size,area,renderDpi);
  ClientSize=new Dg.Size(Px(dashboard.Size.Width,zoom),Px(dashboard.Size.Height,zoom));
  host.Child=new C.Viewbox{Child=dashboard.canvas,Stretch=M.Stretch.Uniform};
  Clamp(this,area);dashboard.Update();
 }
 Dg.Rectangle ScreenArea(){return F.Screen.FromControl(this).WorkingArea;}
 sealed class Dashboard {
  readonly Monitor5 app;
  internal readonly C.Canvas canvas=new C.Canvas();
  internal Dg.Size Size;
  readonly List<Action<long>> changes=new List<Action<long>>();
  readonly List<C.TextBlock> labels=new List<C.TextBlock>();
  const string Ink="#101D35",Muted="#52657F",Blue="#1257AF",Line="#E2E9F2",Paper="#FFFFFF";
  const int H=562;
  static M.Brush Brush(string color){
   var b=new M.SolidColorBrush((M.Color)M.ColorConverter.ConvertFromString(color));b.Freeze();return b;
  }
  
  static readonly M.Brush quiet=Brush(Muted),dark=Brush(Ink),inactive=Ui.B("StateUnknownBrush");
  TControl Put<TControl>(TControl item,double x,double y,double width,double height) where TControl:W.FrameworkElement {
   item.Width=width;item.Height=height;C.Canvas.SetLeft(item,x);C.Canvas.SetTop(item,y);canvas.Children.Add(item);return item;
  }
  C.Border Box(double x,double y,double w,double h,string color,double r=0){
   return Put(new C.Border{Background=Brush(color),CornerRadius=new W.CornerRadius(r)},x,y,w,h);
  }
  C.TextBlock Label(string text,double x,double y,double w,double size,bool bold=false,string color=Ink,W.TextAlignment align=W.TextAlignment.Center){
   var block=Put(new C.TextBlock{Text=text,FontFamily=new M.FontFamily("Segoe UI"),FontSize=size,FontWeight=bold?W.FontWeights.SemiBold:W.FontWeights.Normal,Foreground=Brush(color),TextAlignment=align,TextTrimming=W.TextTrimming.CharacterEllipsis},x,y,w,Math.Ceiling(size*1.55));
   labels.Add(block);return block;
  }
  C.Button Btn(string text,string icon,int x,int y,int w,Action apply,string color=Blue,string tip=null){
   var row=new C.StackPanel{Orientation=C.Orientation.Horizontal};
   var glyph=new C.TextBlock{Text=icon,FontFamily=new M.FontFamily("Segoe MDL2 Assets"),FontSize=16,VerticalAlignment=W.VerticalAlignment.Center};
   var caption=new C.TextBlock{Text=text,FontFamily=new M.FontFamily("Segoe UI"),FontSize=14,FontWeight=W.FontWeights.SemiBold,VerticalAlignment=W.VerticalAlignment.Center,Margin=new W.Thickness(text.Length>0&&icon.Length>0?7:0,0,0,0)};
   row.Children.Add(glyph);row.Children.Add(caption);
   var btn=Put(new C.Button{Content=row,Background=M.Brushes.Transparent,BorderThickness=new W.Thickness(0),Foreground=Brush(color),Cursor=System.Windows.Input.Cursors.Hand,ToolTip=tip??text,Padding=new W.Thickness(0)},x,y,w,36);
   W.Automation.AutomationProperties.SetName(btn,tip??text);
   btn.Click+=delegate{apply();};
   return btn;
  }
  Action Cmd(F.Button b){return delegate{app.commands[b](b,EventArgs.Empty);};}
  void Image(int id,int x,int y,int size){DrawLogo(canvas,app,id,x,y,size);}
  internal static void DrawLogo(C.Canvas target,Monitor5 app,int id,int x,int y,int size){
   if(id==2){
    var star=new System.Windows.Shapes.Path{Data=M.Geometry.Parse("M24,0 C26,15 33,21 48,24 C33,27 27,33 24,48 C21,33 15,27 0,24 C15,21 21,15 24,0 Z"),Stretch=M.Stretch.Fill};
    star.Fill=new M.LinearGradientBrush(M.Colors.DeepSkyBlue,M.Colors.MediumPurple,45);
    Ui.Put(target,star,x,y,size,size);return;
   }
   using(var bm=new Dg.Bitmap(96,96))
   using(var g=Dg.Graphics.FromImage(bm))
   using(var ms=new MemoryStream()){
    g.SmoothingMode=Dg.Drawing2D.SmoothingMode.AntiAlias;
    if(id<0)g.DrawIcon(app.Icon,new Dg.Rectangle(0,0,96,96));else Logo(g,0,0,id==1,96);
    bm.Save(ms,Dg.Imaging.ImageFormat.Png);ms.Position=0;
    var image=new I.BitmapImage();image.BeginInit();image.CacheOption=I.BitmapCacheOption.OnLoad;image.StreamSource=ms;image.EndInit();image.Freeze();
    Ui.Put(target,new C.Image{Source=image},x,y,size,size);
   }
  }
  internal Dashboard(Monitor5 a){
   app=a;
   var ids=new List<int>();if(a.pref.Codex)ids.Add(0);if(a.pref.Claude)ids.Add(1);if(a.pref.Gemini||a.HasGem)ids.Add(2);
   int count=Math.Max(1,ids.Count),width=a.small?480:count==3?1104:count==2?912:640;
   Size=new Dg.Size(width,a.small?48+count*61:H);
   canvas.Width=width;canvas.Height=Size.Height;canvas.Background=M.Brushes.White;
   M.TextOptions.SetTextFormattingMode(canvas,M.TextFormattingMode.Ideal);
   if(a.small){
    Box(0,0,350,46,"#F3F7FD");
    Box(350,0,130,46,"#F3F7FD");
    Image(-1,12,9,28);Label("AI Quota Monitor",49,10,205,17,true,Ink,W.TextAlignment.Left);
    var area=Box(0,0,347,46,"#00000000");area.Cursor=System.Windows.Input.Cursors.SizeAll;
    Dg.Point origin=Dg.Point.Empty;
    area.MouseLeftButtonDown+=delegate(object sender,System.Windows.Input.MouseButtonEventArgs e){
     if(e.ClickCount==2){a.SwitchMode(false);return;}
     origin=a.PointToClient(F.Cursor.Position);area.CaptureMouse();
    };
    area.MouseMove+=delegate{if(area.IsMouseCaptured){var p=F.Cursor.Position;a.Location=new Dg.Point(p.X-origin.X,p.Y-origin.Y);}};
    area.MouseLeftButtonUp+=delegate{area.ReleaseMouseCapture();a.opt.X=a.Left;a.opt.Y=a.Top;a.Store();};
    var pin=Btn("","\uE718",350,5,40,Cmd(a.pin),Blue,T("Uvek na vrhu","Always on top"));
    changes.Add(t=>pin.Background=a.pinned?Brush("#DAE9FD"):M.Brushes.Transparent);
    Btn("","\uE740",394,5,40,Cmd(a.compact),Blue,T("Veliki prikaz","Full view"));
    Btn("","\uE711",436,5,38,Cmd(a.hideMini),Muted,T("Zatvori","Close"));
   }else Header(width);
   for(int i=0;i<ids.Count;i++)Provider(ids[i],i,width/count);
  }
  void Header(int w){
   bool narrow=w<800;
   Image(-1,22,21,44);Label("AI Quota Monitor",78,14,226,22,true,Ink,W.TextAlignment.Left);
   Label("1.0.0   ·   Beta 3   ·   WPF",79,46,216,13,false,Muted,W.TextAlignment.Left);
   int x=w-(narrow?274:610);
   var pause=Btn(narrow?"":L("Pauziraj"),"\uE769",x,25,narrow?45:116,Cmd(app.pause));
   changes.Add(t=>{
    var row=(C.StackPanel)pause.Content;
    string label=app.s.paused?L("Nastavi"):L("Pauziraj");
    ((C.TextBlock)row.Children[0]).Text=app.s.paused?"\uE768":"\uE769";
    ((C.TextBlock)row.Children[1]).Text=narrow?"":label;pause.ToolTip=label;W.Automation.AutomationProperties.SetName(pause,label);
   });
   Btn(narrow?"":T("Obaveštenja","Notifications"),"\uEA8F",x+(narrow?49:118),25,narrow?45:146,Cmd(app.mute),Blue,T("Obaveštenja","Notifications"));
   Btn(narrow?"":L("Istorija"),"\uE81C",x+(narrow?98:266),25,narrow?45:100,Cmd(app.history),Blue,L("Istorija"));
   C.Button anchor=null;anchor=Btn(narrow?"":L("Podešavanja"),"\uE713",x+(narrow?147:368),25,narrow?45:134,()=>app.ShowSettings(anchor),Blue,L("Podešavanja"));
   Box(w-96,33,1,20,Line);
   Btn(narrow?"":L("Izađi"),"\uE7E8",w-90,25,narrow?62:82,Cmd(app.leave),"#B52834",L("Izađi"));
   Box(0,84,w,1,Line);Box(0,506,w,56,"#F5F8FC");Box(0,505,w,1,Line);
   var footer=Label("",24,524,w-315,14,false,Muted,W.TextAlignment.Left);
   changes.Add(t=>footer.Text=app.s.paused?T("Pauza · vreme do obnove i dalje teče","Paused · countdowns continue"):T("Samo praćenje · bez poruka modelima","Monitoring only · no model prompts"));
   Btn(T("Osveži sve","Refresh all"),"\uE72C",w-286,516,132,app.RefreshAll);
   Btn(L("Mini prikaz"),"\uE8A7",w-151,516,136,Cmd(app.compact));
  }
  void Provider(int id,int index,int width){
   var a=app;bool c=id==1,g=id==2,mini=a.small;
   string name=g?"Gemini":c?"Claude":"ChatGPT / Codex";
   int x=index*width,y=47+61*index;
   int inset=Math.Max(27,(width-340)/2);
   int span=width-2*inset;
   C.TextBlock warning=null,status,amount,clock,week=null,when=null,note=null,detail=null;
   C.Border fill=null,weekly=null,pill=null;
   C.Button read=null,connect=null;
   if(mini){
    Box(12,y,456,1,Line);Image(id,15,y+15,31);
    Label(id==0?"ChatGPT":name,56,y+7,150,16,true,Ink,W.TextAlignment.Left);
    status=Label("",56,y+30,155,12,false,Muted,W.TextAlignment.Left);
    amount=Label("",215,y+12,92,24,true);
    clock=Label("",314,y+12,150,23,true,Ink,W.TextAlignment.Right);
   }else{
    if(index>0)Box(x,110,1,366,Line);
    int start=x+inset;
    Image(id,start,110,43);
    Label(name,start+56,103,span-85,21,true,Ink,W.TextAlignment.Left);
    pill=Box(start+55,136,162,24,"#E1F7EE",12);
    status=Label("",start+55,139,162,13,true);
    warning=Label("",start+218,139,span-218,12,true,Muted,W.TextAlignment.Right);
    Btn("",id==0?"\uE8A7":"\uE712",start+span-33,110,34,delegate{
     if(g)a.GemMenu(a.settings);else if(c)a.MenuAt(a.actions,a.right);else Cmd(a.left)();
    },Blue,name+" · "+T("Opcije","Options"));
    amount=Label("",x,164,width,62,true);
    Label(T("preostalo od 5 h kvote","of 5-hour quota remaining"),x,247,width,15,false,Muted);
    Box(start,280,span,9,Line,4.5);fill=Box(start,280,0,9,Blue,4.5);
    Label(T("Obnova limita za","Limit resets in"),x,306,width,15,true,Muted);
    clock=Label("",x,325,width,35,true);
    when=Label("",x,375,width,15,false,Muted);
    Box(start,408,span,1,Line);
    Label(T("Nedeljna kvota","Weekly quota"),start,417,span/2,15,true,Ink,W.TextAlignment.Left);
    week=Label("",start+span/2,417,span/2,15,false,Ink,W.TextAlignment.Right);
    Box(start,445,span,7,Line,3.5);weekly=Box(start,445,0,7,Blue,3.5);
    note=Label("",start,463,span-(g?106:42),13,false,Muted,W.TextAlignment.Left);
    detail=Label("",start,481,span,12,false,Muted,W.TextAlignment.Left);
    if(g)connect=Btn(T("Poveži","Connect"),"\uE71B",start+span-102,459,102,a.ConnectGem,Blue);
    read=Btn("","\uE72C",start+span-36,459,36,delegate{
     if(g){if(a.gw==null)a.GemMenu(a.settings);else{a.gemDue=0;a.Poll();}}
     else Cmd(c?a.readNow:a.refresh)();
    },Blue,g?T("Očitaj otvorenu stranicu","Read the open page"):c?L("Očitaj sada"):L("Osveži"));
   }
   changes.Add(t=>{
    var r=a.gem;bool paused=a.s.paused;
    long stamp=g?(r==null?0:r.Read):c?a.seen:a.s.checkedAt;
    long end=g?(r==null?0:r.Reset):c?a.end:a.s.reset;
    int five=g?(r==null?-1:r.Five):c?(a.idle?100:a.cf):a.s.h;
    long weeklyEnd=g?(r==null?0:r.Weekly):c?a.we:a.s.weekReset;
    int remaining=g?(r==null?-1:r.Week):c?a.week:a.s.week;
    if((end>0 && end<=t) || stamp<=0 || (c && !a.idle && end==0))five=-1;
    if((weeklyEnd>0 && weeklyEnd<=t)||stamp<=0)remaining=-1;
    bool old=stamp<=0||stamp>t||(end>0 && end<=t)||(g?a.failedGem||r==null||!r.Recent(t):c?a.readFailed||t-stamp>120:t-stamp>105||!String.IsNullOrEmpty(a.s.error)||a.s.allowed==false);
    status.Text=paused?L("Pauzirano"):g&&a.waitingGem?T("Klikni Gemini Usage","Click Gemini Usage"):stamp==0?T("Nema podataka","No data available"):old?L("Poslednje poznato"):id==0?L("Ažurno"):T("Nedavno očitano","Recently read");
    if(g&&a.gw==null&&!a.waitingGem&&!paused&&r==null)status.Text=T("Nije povezan","Not connected");
    if(connect!=null){
     bool off=a.gw==null&&r==null;
     connect.Visibility=off?W.Visibility.Visible:W.Visibility.Collapsed;
     connect.IsEnabled=!paused&&!a.waitingGem;
     read.Visibility=off?W.Visibility.Collapsed:W.Visibility.Visible;
    }
    status.Foreground=paused?quiet:old?Brush("#864500"):Brush("#006B4F");
    if(old){five=-1;remaining=-1;}
    string warn=Ui.Warning(five,a.opt.Five);
    string weeklyWarn=Ui.Warning(remaining,a.opt.Week);
    var color=paused?inactive:Ui.ColorFor(five,a.opt.Five);
    var wc=paused?inactive:Ui.ColorFor(remaining,a.opt.Week);
    amount.Text=Pct(five);clock.Text=LeftTime(end-t);
    amount.Foreground=color;clock.Foreground=paused?inactive:dark;
    if(mini){if(warn!=""&&!paused){status.Text+=" · "+warn;status.Foreground=color;}amount.ToolTip=T("Nedeljno ","Weekly ")+Pct(remaining);return;}
    warning.Text=paused?"":warn;warning.Foreground=color;
    pill.Background=Brush(paused?"#EAF0F7":old?"#FFF1D7":"#DFF7EF");
    fill.Width=span*Math.Max(0,five)/100.0;weekly.Width=span*Math.Max(0,remaining)/100.0;
    fill.Background=color;weekly.Background=wc;week.Foreground=wc;
    week.Text=remaining<0?"—":Pct(remaining)+(weeklyWarn!=""&&!paused?" · "+weeklyWarn:T(" preostalo"," left"));
    when.Text=c&&a.idle?L("Čeka prvu poruku"):end>t?When(end,t):T("Vreme nije dostupno","Reset time unavailable");
    read.IsEnabled=!paused;
    note.Text=stamp==0?(g?T("Proveri prozor i URL","Check window and URL"):c?T("Otvori Claude Usage","Open Claude Usage"):T("Čekam Codex","Waiting for Codex")):T("Očitano ","Read ")+TimeOnly(stamp);
    detail.Text=g?T("Eksperimentalno · ","Experimental · ")+(r==null?"Gemini Usage":T("Izvor ","Source ")+(r.Updated==0?"—":TimeOnly(r.Updated)))+(a.autoGem?" · 5 min":""):c?L(a.source):!String.IsNullOrEmpty(a.s.error)?L(a.s.error):a.s.allowed==false?L("Ograničeno"):"Codex CLI";
    if(g && a.gemNotice.Length>0)note.Text+=" · "+a.gemNotice;
    note.ToolTip=note.Text;detail.ToolTip=detail.Text;
   });
  }
  internal void Update(){canvas.Background=app.opt.SystemTheme?W.SystemColors.ControlBrush:M.Brushes.White;long t=Now();foreach(var action in changes)action(t);}
  internal void Preview(string label){
   Update();canvas.Measure(new W.Size(Size.Width,Size.Height));canvas.Arrange(new W.Rect(0,0,Size.Width,Size.Height));canvas.UpdateLayout();
   foreach(var text in labels){
    if(C.Canvas.GetLeft(text)<0||C.Canvas.GetLeft(text)+text.Width>Size.Width+1||C.Canvas.GetTop(text)+text.Height>Size.Height+1)throw new Exception("WPF bounds "+text.Text);
   }
   var bmp=new I.RenderTargetBitmap(Size.Width,Size.Height,96,96,M.PixelFormats.Pbgra32);bmp.Render(canvas);
   var encoder=new I.PngBitmapEncoder();encoder.Frames.Add(I.BitmapFrame.Create(bmp));
   using(var file=File.Create(Path.Combine("previews","wpf-"+label+".png")))encoder.Save(file);
  }
 }
}
