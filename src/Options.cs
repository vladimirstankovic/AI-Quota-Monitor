using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Diagnostics;
using Microsoft.Win32;
public class Options {
 public bool Chat=true,Claude=true,Sound=true,Reminder=true,Low=true,Weekly=true,Reset;
 public int Minutes=10,Five=10,Week=10;
 public bool Pin=true,Hidden,ExitX,SystemTheme,Hint;
 public int X=int.MinValue,Y;
}
partial class Monitor5 {
 static string T(string sr,string en){return locale=="sr"?sr:en;}
 Options opt=new Options();
 const string optionsFile="options.json";
 static void WriteJson(string file,object obj){
  File.WriteAllText(file+".tmp",new JavaScriptSerializer().Serialize(obj));
  if(File.Exists(file))File.Replace(file+".tmp",file,null);else File.Move(file+".tmp",file);
 }
 bool Store(){
  try{WriteJson(optionsFile,opt);return true;}
  catch{MessageBox.Show(L("Nije moguće sačuvati podešavanja."));return false;}
 }
 static List<string> Evaluate(Options o,Dictionary<string,long> marks,bool c,int h,int w,long reset,long weekly,long stamp,long t,bool disabled){
  var result=new List<string>();
  if(disabled || !(c?o.Claude:o.Chat) || stamp<=0 || stamp>t || t-stamp>(c?120:105))return result;
  string id=c?"C":"A";
  Action<string,long,bool,string> once=delegate(string kind,long epoch,bool active,string text){
   long prior;marks.TryGetValue(id+kind,out prior);
   if(active && epoch>prior+(c?90:0)){marks[id+kind]=epoch;result.Add(text);}
  };
  if(h>=0 && h<=100 && reset>t && reset<=t+18300){
   long previous;marks.TryGetValue(id+"seen",out previous);
   once("reset",reset,o.Reset && previous>0 && previous<=stamp && reset>previous+90,T("Limit je obnovljen.","Limit reset."));
   marks[id+"seen"]=reset;
   once("soon",reset,o.Reminder && reset-t<=60L*o.Minutes,T("Obnova za oko ","Reset in about ")+((reset-t+59)/60)+" min · "+h+T("% preostalo.","% left."));
   once("low",reset,o.Low && h<=o.Five,T("Petočasovna kvota","5-hour quota")+" · "+h+T("% preostalo.","% left."));
  }
  if(w>=0 && w<=100 && weekly>t && weekly<=t+605100)
   once("week",weekly,o.Weekly && w<=o.Week,T("Nedeljna kvota","Weekly quota")+" · "+w+T("% preostalo.","% left."));
  return result;
 }
 void CheckLimits(bool c){
  if(s.events==null)s.events=new Dictionary<string,long>();
  var list=Evaluate(opt,s.events,c,c?cf:s.h,c?week:s.week,c?end:s.reset,c?we:s.weekReset,c?seen:s.checkedAt,Now(),s.paused||s.muted||(!c && !String.IsNullOrEmpty(s.error)));
  if(list.Count==0)return;
  Save();if(!s.paused)Notify(c?"Claude":"ChatGPT / Codex",String.Join("  ",list));
 }
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 struct Balloon {
  public int size;public IntPtr window;public int id,flags,callback;public IntPtr icon;
  [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=128)]public string tip;
  public int state,mask;
  [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=256)]public string info;
  public int timeout;
  [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr,SizeConst=64)]public string title;
  public int infoFlags;public Guid guid;public IntPtr large;
 }
 [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern bool Shell_NotifyIcon(int command,ref Balloon data);
 Balloon balloon;
 Timer removeBalloon=new Timer{Interval=30000};
 void Notify(string title,string text,bool? sound=null){
  if(sound??opt.Sound)tray.ShowBalloonTip(10000,title,text,ToolTipIcon.Info);
  else{
   balloon=new Balloon{size=System.Runtime.InteropServices.Marshal.SizeOf(typeof(Balloon)),window=Handle,id=4421,flags=2|4,tip="AI Quota Monitor",icon=Icon.Handle};
   removeBalloon.Stop();Shell_NotifyIcon(2,ref balloon);
   if(!Shell_NotifyIcon(0,ref balloon)){Log("Windows notification failed");return;}
   balloon.flags=16;balloon.infoFlags=17;balloon.title=title;balloon.info=text;
   if(!Shell_NotifyIcon(1,ref balloon))Log("Windows notification failed");
   removeBalloon.Start();
  }
  Log("Windows notification: "+title);
 }
 static readonly string startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"AI Quota Monitor Preview.lnk");
 static bool Portable(){return File.Exists(Path.Combine(root,"portable.flag"));}
 void Startup(bool enable){
  if(Portable() || File.Exists(startup)==enable)return;
  if(!enable){File.Delete(startup);return;}
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic shortcut=shell.CreateShortcut(startup);
  shortcut.TargetPath=Application.ExecutablePath;shortcut.Arguments="--login";shortcut.WorkingDirectory=root;shortcut.Save();
 }
 class Page:Form{
  public void Preview(){
   FormBorderStyle=FormBorderStyle.None;
   using(Bitmap img=new Bitmap(Width,Height)){
    DrawToBitmap(img,ClientRectangle);
    using(Graphics g=Graphics.FromImage(img)){
     foreach(Control child in Controls){
      if(child==cancel && ok.DialogResult==DialogResult.OK)continue;
      if(!ClientRectangle.Contains(child.Bounds))throw new Exception("Bounds "+Text);
      using(Bitmap part=new Bitmap(child.Width,child.Height)){
       PreviewControl(child,part);g.DrawImageUnscaled(part,child.Location);
      }
     }
    }
    img.Save(Path.Combine("previews",locale+"-"+Text+".png"),System.Drawing.Imaging.ImageFormat.Png);
   }
  }
  public Button ok,cancel;
  public Page(string name,int h){
   Text=name;Font=new Font("Segoe UI",11);ForeColor=ink;BackColor=Color.White;
   AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
   FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;ClientSize=new Size(610,h);
   cancel=Btn(L("Odustani"),336,h-58,116);cancel.DialogResult=DialogResult.Cancel;CancelButton=cancel;
   ok=Btn(L("Sačuvaj"),462,h-58,126);ok.BackColor=blue;ok.ForeColor=Color.White;AcceptButton=ok;
  }
  public C Put<C>(C c,int x,int y,int w,int h) where C:Control{c.SetBounds(x,y,w,h);Controls.Add(c);return c;}
  public Button Btn(string t,int x,int y,int w){
   var b=Put(new Button{Text=t,FlatStyle=FlatStyle.Flat,ForeColor=blue,BackColor=Color.White},x,y,w,37);b.FlatAppearance.BorderColor=track;return b;
  }
  public void Section(string t,int y){Put(new Label{Text="  "+t,Font=new Font(Font,FontStyle.Bold),BackColor=baseBg,TextAlign=ContentAlignment.MiddleLeft},20,y,570,32);}
  public CheckBox Box(string text,int y,bool value,int x=30,int w=540){CheckBox b=w==540?new Toggle():new CheckBox();b.Text=text;b.Checked=value;return Put(b,x,y,w,35);}
  public ComboBox Pick(int y,string[] items,int i){
   var box=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},353,y,226,32);box.Items.AddRange(items);box.SelectedIndex=Math.Max(0,i);return box;
  }
 }
 void Alerts(bool preview=false){
  using(var p=new Page(T("Obaveštenja","Notifications"),538)){
   var enabled=p.Box(T("Windows obaveštenja","Windows notifications"),12,!s.muted);
   p.Section(T("Servisi","Services"),58);
   var chat=p.Box("ChatGPT / Codex",94,opt.Chat,30,250);chat.Enabled=pref.Codex;
   var claude=p.Box("Claude",94,opt.Claude,310,250);claude.Enabled=pref.Claude;
   p.Section(T("Upozorenja","Alerts"),140);
   int[] mins={5,10,15,30,60},pct={5,10,15,20,25};
   var rem=p.Box(T("Podseti me pre obnove limita","Remind me before reset"),180,opt.Reminder,30,317);
   var min=p.Pick(183,Array.ConvertAll(mins,x=>x+" min"),Array.IndexOf(mins,opt.Minutes));
   var low=p.Box(T("Petočasovna kvota padne na","5-hour quota drops to"),226,opt.Low,30,317);
   var five=p.Pick(229,Array.ConvertAll(pct,x=>x+"%"),Array.IndexOf(pct,opt.Five));
   var weekly=p.Box(T("Nedeljna kvota padne na","Weekly quota drops to"),272,opt.Weekly,30,317);
   var weekBox=p.Pick(275,Array.ConvertAll(pct,x=>x+"%"),Array.IndexOf(pct,opt.Week));
   var renewed=p.Box(T("Obavesti me kada se limit obnovi","Notify me after the 5-hour limit resets"),318,opt.Reset);
   var sound=p.Box(T("Zvučno obaveštenje","Notification sound"),360,opt.Sound);
   p.Put(new Label{ForeColor=sub,Text=T("Jednom po vrsti upozorenja, servisu i periodu.","Once per alert type, service and period.")},30,414,550,50);
   p.Btn(T("Testiraj obaveštenje","Test notification"),22,480,215).Click+=delegate{Notify("AI Quota Monitor",T("Probno obaveštenje","Test notification"),sound.Checked);};
   p.ok.Click+=delegate{
    opt.Chat=chat.Checked;opt.Claude=claude.Checked;opt.Sound=sound.Checked;opt.Reminder=rem.Checked;opt.Low=low.Checked;opt.Weekly=weekly.Checked;opt.Reset=renewed.Checked;
    opt.Minutes=mins[min.SelectedIndex];opt.Five=pct[five.SelectedIndex];opt.Week=pct[weekBox.SelectedIndex];
    if(Store()){s.muted=!enabled.Checked;Save();Render();p.Close();}
   };
   if(preview)p.Preview();else p.ShowDialog(this);
  }
 }
 void General(bool preview=false){
  using(var p=new Page(T("Opšta podešavanja","General settings"),510)){
   p.Section(T("Pokretanje i zatvaranje","Startup and closing"),16);
   var login=p.Box(T("Pokreni pri prijavi u Windows","Start at sign-in"),55,!Portable() && File.Exists(startup));login.Enabled=!Portable();
   var hidden=p.Box(T("Pokreni u sistemskoj traci","Start in the system tray"),95,opt.Hidden);
   p.Put(new Label{Text=T("Klik na X","Close button")},30,145,290,28);
   var exit=p.Pick(142,new[]{T("Sakrij u sistemsku traku","Hide in system tray"),T("Potvrdi izlazak","Confirm exit")},opt.ExitX?1:0);
   p.Section(T("Izgled","Appearance"),190);
   p.Put(new Label{Text=T("Tema","Theme")},30,240,290,30);
   var theme=p.Pick(236,new[]{T("Svetla","Light"),T("Sistemska","System")},opt.SystemTheme?1:0);
   var top=p.Box(L("Mini prikaz uvek na vrhu"),280,pinned);
   p.Section(T("Privatnost","Privacy"),326);
   var hist=p.Box(T("Čuvaj istoriju potrošnje na ovom računaru","Save usage history on this computer"),370,pref.History);
   p.Btn(T("Vrati podrazumevana podešavanja","Restore defaults"),20,452,298).Click+=delegate{
    if(MessageBox.Show(p,T("Vrati opšta podešavanja? Istorija i servisi ostaju sačuvani.","Restore general defaults? History and services will be kept."),p.Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
    login.Checked=!Portable();hidden.Checked=hist.Checked=false;top.Checked=true;exit.SelectedIndex=theme.SelectedIndex=0;
   };
   p.ok.Click+=delegate{
    try{
     Startup(login.Checked);pref.History=hist.Checked;WriteJson(config,pref);
     opt.Hidden=hidden.Checked;opt.ExitX=exit.SelectedIndex==1;opt.SystemTheme=theme.SelectedIndex==1;pinned=opt.Pin=top.Checked;
     if(Store()){Render();p.Close();}
    }catch{MessageBox.Show(L("Nije moguće sačuvati podešavanja."));}
   };
   if(preview)p.Preview();else p.ShowDialog(this);
  }
 }
 void About(bool preview=false){
  using(var p=new Page(T("O aplikaciji","About"),415)){
   p.Icon=Icon;
   p.Paint+=delegate(object sender,PaintEventArgs e){Brand(e.Graphics,24,22,66);};
   p.Put(new Label{Text="AI Quota Monitor",Font=new Font("Segoe UI",19,FontStyle.Bold)},102,17,465,42);
   p.Put(new Label{Text=T("Verzija","Version")+" 1.0.0 · Alpha 5  ·  "+T("Besplatna aplikacija","Free application" )},104,63,465,32);
   p.Put(new Label{Text=T("Pratite preostale kvote i vreme obnove limita za ChatGPT, Codex i Claude na jednom mestu.","Monitor remaining quotas and reset times for ChatGPT, Codex and Claude in one place.")},24,112,555,58);
   p.Section(T("Privatnost","Privacy"),175);
   p.Put(new Label{Text=T("Aplikacija ne šalje poruke AI modelima. Ako uključite istoriju, podaci se čuvaju na ovom računaru.","No prompts are sent to AI models. Optional usage history is stored locally on this computer.")},24,219,553,57);
   p.Put(new Label{Text="© 2026 Vladimir Stanković\n"+T("Nezavisan projekat bez veze sa kompanijama OpenAI i Anthropic.","Independent project unaffiliated with OpenAI or Anthropic."),ForeColor=sub},24,280,563,65);
   const string url="https://github.com/vladimirstankovic/ai-quota-monitor";
   p.Btn("GitHub ↗",24,357,110).Click+=delegate{Process.Start(url);};
   p.Btn(T("Prijavi problem","Report issue")+" ↗",142,357,170).Click+=delegate{Process.Start(url+"/issues");};
   p.cancel.Visible=false;p.ok.Text=T("Zatvori","Close");p.ok.DialogResult=DialogResult.OK;if(preview)p.Preview();else p.ShowDialog(this);
  }
 }
 bool Confirm(){
  using(var p=new Page(T("Da li želite da zatvorite aplikaciju?","Exit AI Quota Monitor?"),169)){
   p.Put(new Label{Text=T("Praćenje kvota i obaveštenja biće zaustavljeni dok ponovo ne pokrenete aplikaciju.","Quota monitoring and notifications will stop until you reopen the application.")},28,24,550,74);
   p.cancel.Text=T("Ne","No");p.cancel.BackColor=blue;p.cancel.ForeColor=Color.White;
   p.ok.Text=T("Da, izađi","Yes, exit");p.ok.ForeColor=Color.Firebrick;p.ok.BackColor=Color.White;p.ok.DialogResult=DialogResult.OK;
   p.AcceptButton=p.cancel;p.ActiveControl=p.cancel;return p.ShowDialog()==DialogResult.OK;
  }
 }
 void LeaveApp(){if(Confirm()){quit=true;Close();}}
}
partial class Monitor5 {
 class Toggle:CheckBox{
  public Toggle(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   int x=Width-48,y=Height/2-11;
   TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,x-4,Height),Enabled?ink:sub,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
   Round(g,Checked && Enabled?blue:Hex("A9B6C4"),x,y,44,22,11);
   g.FillEllipse(Brushes.White,x+(Checked?25:3),y+3,16,16);
   if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
  }
 }
 static void PreviewControl(Control child,Bitmap part){
  child.DrawToBitmap(part,new Rectangle(Point.Empty,child.Size));
  ComboBox box=child as ComboBox;
  if(box==null)return;
  if(box.SelectedIndex<0 || String.IsNullOrEmpty(box.Text))throw new Exception("Missing selection");
  using(Graphics g=Graphics.FromImage(part)){
   Rectangle area=new Rectangle(3,3,part.Width-24,part.Height-6);
   g.FillRectangle(Brushes.White,area);TextRenderer.DrawText(g,box.Text,box.Font,area,ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
  }
 }
 void Brand(Graphics g,int x,int y,int size){
  using(var logo=new Icon(Path.Combine(root,"clock.ico"),size,size))g.DrawIcon(logo,new Rectangle(x,y,size,size));
 }
 void Daily(Graphics g,ListView list){
  var now=DateTime.Today;
  Txt(g,T("Poslednje očitavanje po danu · preostala kvota (5 h)","Last reading per day · remaining 5-hour quota"),12,3,550,25,15,ink,true);
  for(int k=0;k<7;k++){
   var day=now.AddDays(k-6);
   int x=16+k*85;
   Txt(g,day.ToString("dd.MM."),x,105,80,24,12,sub);
   for(int n=0;n<2;n++){
    string service=n==0?"ChatGPT":"Claude";
    foreach(ListViewItem item in list.Items){
     if(item.SubItems[1].Text!=service || !item.Text.StartsWith(day.ToString("dd.MM.yyyy.")))continue;
     int value;
     if(int.TryParse(item.SubItems[2].Text.TrimEnd('%'),out value) && value>=0 && value<=100){
      int h=Math.Max(1,value*55/100);
      Round(g,n==0?mint:orange,x+n*32,103-h,26,h,3);
      Txt(g,value.ToString(),x+n*32-2,82-h,34,20,12,ink);
     }
     break;
    }
   }
  }
  Txt(g,"● ChatGPT",16,130,112,23,13,Hex("087550"),true);
  Txt(g,"● Claude",132,130,110,23,13,Hex("AC481A"),true);
 }
}
