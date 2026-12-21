using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;

[assembly:System.Reflection.AssemblyProduct("AI Quota Monitor")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.0.0-beta.3-wpf.2")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.0.3")]
public class Snapshot {
 public int h=-1,week=-1;
 public Dictionary<string,long> events=new Dictionary<string,long>();
 public long weekReset;
 public long claudeNotified,reset,checkedAt,notified;
 public bool? allowed;
 public bool paused,muted;
 public string error="";
}
partial class Monitor5 : AdaptiveForm {
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string state=Path.Combine(root,"state.json");
 static string log=Path.Combine(root,"activity.log");
 static long Now(){return (long)(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds;}
 static string Stamp(long t){return t<=0?"—":new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(t).ToLocalTime().ToString("dd.MM.yyyy.  HH:mm:ss");}
 static object Val(D d,string k){object v;return d!=null && d.TryGetValue(k,out v)?v:null;}
 static long Num(object v){if(!(v is int || v is long))throw new InvalidDataException();return Convert.ToInt64(v);}
 static Snapshot Parse(D d,long now){
  D all=Val(d,"rateLimitsByLimitId") as D;
  D b=(all!=null && all.Count>0?Val(all,"codex"):Val(d,"rateLimits")) as D;
  if(b==null || (Val(b,"limitId")!=null && !object.Equals(Val(b,"limitId"),"codex")))throw new InvalidDataException();
  Snapshot s=new Snapshot();s.checkedAt=now;s.allowed=Val(d,"ordinaryUsageAllowed") as bool?;
  foreach(string key in new[]{"primary","secondary"}){
   D w=Val(b,key) as D;if(w==null)continue;
   long m=Num(Val(w,"windowDurationMins"));if(m!=300 && m!=10080)continue;
   long u=Num(Val(w,"usedPercent"));if(u<0 || u>100)throw new InvalidDataException();
   if(m==300){
    if(s.h>=0)throw new InvalidDataException();
    s.h=100-(int)u;
    if(Val(w,"resetsAt")!=null){
     s.reset=Num(w["resetsAt"]);if(s.reset<1 || s.reset>now+18120)throw new InvalidDataException();
    }
   }else{
    s.week=100-(int)u;
    if(Val(w,"resetsAt")!=null)s.weekReset=Num(w["resetsAt"]);
   }
  }
  if(s.h<0 && s.week<0)throw new InvalidDataException();
  return s;
 }
 static D Call(Process p,int id,string method,object args){
  JavaScriptSerializer j=new JavaScriptSerializer();
  p.StandardInput.WriteLine(j.Serialize(new{id=id,method=method,@params=args}));
  p.StandardInput.Flush();
  string line;
  while((line=p.StandardOutput.ReadLine())!=null){
   D d=j.Deserialize<D>(line);
   if(!object.Equals(Val(d,"id"),id) || d.ContainsKey("method"))continue;
   if(!(Val(d,"result") is D))throw new InvalidDataException();
   return (D)d["result"];
  }
  throw new IOException();
 }
 static Snapshot Read(string cli){

  if(!Preferences.Valid(cli))throw new FileNotFoundException();
  ProcessStartInfo info=new ProcessStartInfo(cli,"app-server");
  info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardInput=true;
  info.RedirectStandardOutput=true;info.RedirectStandardError=true;info.StandardOutputEncoding=Encoding.UTF8;
  using(Process p=Process.Start(info)){
   p.BeginErrorReadLine();
   using(var timer=new System.Threading.Timer(delegate(object o){try{p.Kill();}catch{}},null,35000,-1)){
    try{
     Call(p,1,"initialize",new{clientInfo=new{name="ai_quota_monitor",title="AI Quota Monitor",version="1.0.0-beta.3-wpf.2"}});
     p.StandardInput.WriteLine("{\"method\":\"initialized\",\"params\":{}}");
     D account=Val(Call(p,2,"account/read",new{refreshToken=false}),"account") as D;
     if(!object.Equals(Val(account,"type"),"chatgpt"))throw new UnauthorizedAccessException();
     D usage=Call(p,3,"account/rateLimits/read",new{excludeResetCreditDetails=true});
     return Parse(usage,Now());
    }finally{
     try{p.StandardInput.Close();if(!p.WaitForExit(1500))p.Kill();}catch{}
    }
   }
  }
 }
 static void Log(string msg){
  try{
   if(File.Exists(log)&&new FileInfo(log).Length>262144){File.Delete(log+".1");File.Move(log,log+".1");}
   File.AppendAllText(log,Stamp(Now())+"  "+msg+Environment.NewLine,Encoding.UTF8);
  }catch{}
 }
 Snapshot s=new Snapshot();
 void Save(){
  try{
   File.WriteAllText(state+".tmp",new JavaScriptSerializer().Serialize(s));
   if(File.Exists(state))File.Replace(state+".tmp",state,null);else File.Move(state+".tmp",state);
  }catch{Log("Greška upisa stanja");s.error="Greška upisa";s.paused=true;}
 }
 NotifyIcon tray=new NotifyIcon();
 Timer tick=new Timer();
 bool busy,first=true,quit;
 long due,last;
 static bool Alert(Snapshot a,long t){return !a.paused && !a.muted && a.h>=0 && a.reset>t && a.reset-t<=600 && a.notified<a.reset;}
 long nextCheck,seen;
 int cf=-1,week=-1;
 long end,we;

 bool scanning,idle;
 long scanDue;
 string info="Claude • meni sa tri tačke za unos",source="—";
 async void ScanUsage(bool manual){
  if(scanning || s.paused || !pref.Claude || !pref.Scan)return;
  scanning=true;attempted=Now();scanDue=attempted+60;
  try{
   string msg="";
   D d=await Task.Run(()=>Usage.Scan(out msg));
   if(s.paused || IsDisposed || attempted!=scanDue-60)return;
   readFailed=d.Count==0;info=msg;
   if(d.Count>0)StoreUsage(d,"Claude Desktop");
   if(manual || d.Count>0)Log(msg);
  }catch(Exception ex){readFailed=true;info="Desktop nedostupan • koristi Unesi tekst";Log("Desktop "+ex.GetType().Name);}
  finally{scanning=false;nextCheck=0;}
 }
 void PasteUsage(){
  if(s.paused){MessageBox.Show(L("Prvo nastavi praćenje."));return;}
  using(Form f=new AdaptiveForm()){
   f.Text=L("Nalepi deo Usage od Current session do procenta za This week");
   f.ClientSize=new Size(565,235);f.StartPosition=FormStartPosition.CenterParent;
   TextBox box=new TextBox();box.Multiline=true;box.ScrollBars=ScrollBars.Vertical;box.SetBounds(12,12,540,160);f.Controls.Add(box);
   Button ok=new Button();ok.Text=L("Učitaj");ok.SetBounds(420,182,132,38);f.Controls.Add(ok);
   ok.Click+=delegate{
    attempted=Now();D d=Usage.Parse(box.Text,DateTime.Now);
    if(d.Count==0){MessageBox.Show(L("Nedostaju oznake, procenti ili vreme obnove."));return;}
    try{StoreUsage(d,"Ručni unos");f.Close();}catch{MessageBox.Show(L("Upis nije uspeo."));}
   };
   f.ShowDialog(this);
  }
 }
 void Claude(){
  long t=Now();
  if(!s.paused && (t>=nextCheck || t<nextCheck-4)){
   nextCheck=t+3;
   if(!FromCode(t) && pref.Scan && (t>=scanDue || scanDue-t>65))ScanUsage(false);
   try{
    string file="usage.json";
    if(File.Exists(file)){
     D d=new JavaScriptSerializer().Deserialize<D>(File.ReadAllText(file));
     long modified=(long)(File.GetLastWriteTimeUtc(file)-new DateTime(1970,1,1)).TotalSeconds;
     if(d.ContainsKey("read"))modified=Num(d["read"]);
     changed=Seconds(d,"change");if(changed<=0)changed=modified;
     confirmed=0;if(attempted==0)attempted=modified;
     int f=d.ContainsKey("five")?(int)Num(d["five"]):-1;
     int wv=d.ContainsKey("week")?(int)Num(d["week"]):-1;
     long e=f<0?0:Num(d["fiveEnd"]),ew=wv<0?0:Num(d["weekEnd"]);
     if(modified<=0 || e<0 || ew<0 || f< -1 || wv< -1 || f>100 || wv>100 || modified>t+5 || e>t+18300 || ew>t+605100)throw new InvalidDataException();
     source=Convert.ToString(Val(d,"source"));
     idle=object.Equals(Val(d,"idle"),true) && t-modified<120;
     cf=f;week=wv;end=e;we=ew;seen=modified;
     if(t-modified<=120)Record(true,e>t?f:idle?100:-1,ew>t?wv:-1,modified);
    }else{seen=end=we=0;idle=false;}
   }catch{seen=end=we=0;idle=false;readFailed=true;info="Nečitljivi podaci • proveri dnevnik";}
   CheckLimits(true);
  }
 }
 async void Poll(){
  long t=Now();
  if(editing)return;
  bool wake=last>0 && (t-last>8 || t<last);last=t;
  if(wake){nextCheck=scanDue=0;readFailed=true;}
  GemTick(t,wake);if(pref.Claude)Claude();if(Visible)Render();
  if(!pref.Codex)return;
  if(busy || s.paused || (!wake && t<due))return;
  busy=true;due=t+60;
  try{
   Snapshot v=await Task.Run(()=>Read(pref.Cli));
   if(s.paused || Now()-t>45 || Now()<t){due=0;return;}
   if(first || !String.IsNullOrEmpty(s.error))Log("Očitavanje uspešno");
   first=false;
   if(s.reset>0 && s.reset<=Now() && v.reset!=s.reset)Log("Promena perioda nakon isteka");
   v.claudeNotified=s.claudeNotified;v.notified=s.notified;v.events=s.events;v.muted=s.muted;s=v;Record(false,s.h,s.week,s.checkedAt);
   CheckLimits(false);
  }catch(Exception e){
   s.error=e is UnauthorizedAccessException?"Proveri ChatGPT prijavu":e is FileNotFoundException?"Proveri putanju do CLI-ja":"Proveri CLI i mrežu";
   Log("Provera nije uspela "+e.GetType().Name);
  }finally{busy=false;Save();if(Visible)Render();}
 }
 void OpenPanel(){Show();WindowState=FormWindowState.Normal;Activate();Render();}
 void HideToTray(){
  Hide();
  if(!opt.Hint && !s.muted){opt.Hint=true;Store();Notify("AI Quota Monitor",T("Aplikacija nastavlja rad u sistemskoj traci.","The app is still running in the system tray."));}
 }
 Monitor5(bool hidden,bool testOnly=false){
  try{if(File.Exists(state))s=new JavaScriptSerializer().Deserialize<Snapshot>(File.ReadAllText(state))??new Snapshot();}catch{s.paused=true;}
  try{if(!testOnly && File.Exists(optionsFile))opt=new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(optionsFile))??new Options();}catch{Log("Options read failed");}
  fixedPreview=testOnly;pinned=opt.Pin;
  if(s.events==null)s.events=new Dictionary<string,long>();
  if(!s.events.ContainsKey("Asoon"))s.events["Asoon"]=s.notified;
  if(!s.events.ContainsKey("Csoon"))s.events["Csoon"]=s.claudeNotified;
  try{s.events=LoadJournal(journal,s.events);}
  catch{Log("Notification state corrupt; paused");s.paused=true;s.muted=true;}
  Design();
  if(testOnly)return;
  OpenDashboard();
  tray.Icon=Icon;tray.Text=Text;tray.Visible=true;tray.DoubleClick+=delegate{OpenPanel();};
  tray.ContextMenu=new ContextMenu(new[]{new MenuItem(L("Otvori"),delegate{OpenPanel();}),new MenuItem(L("Izađi"),delegate{LeaveApp();}),new MenuItem(T("O aplikaciji","About"),delegate{About();})});
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(!quit && e.CloseReason==CloseReason.UserClosing){if(opt.ExitX){e.Cancel=!Confirm();return;}
   e.Cancel=true;HideToTray();}}};
  Shown+=delegate{if(hidden || opt.Hidden)Hide();Poll();};
  removeBalloon.Tick+=delegate{removeBalloon.Stop();Shell_NotifyIcon(2,ref balloon);};
  tick.Interval=1000;tick.Tick+=delegate{

   if(File.Exists("update.exit") && !busy && !scanning){quit=true;Close();return;}
   if(File.Exists("show.flag")){try{File.Delete("show.flag");OpenPanel();}catch{}}
   Poll();
  };
  FormClosed+=delegate{generation++;autoGem=false;removeBalloon.Dispose();if(balloon.size>0)Shell_NotifyIcon(2,ref balloon);tick.Stop();tick.Dispose();actions.Dispose();tips.Dispose();};
  Shown+=delegate{tick.Start();Log("Pokretanje");};Render();
 }
 static string testStage="Claude Usage";
 static void CheckCard(Bitmap bitmap,int x,string name){
  int white=0;
  for(int dx=9;dx<=15;dx++)for(int y=122;y<=138;y++){
   Color pixel=bitmap.GetPixel(x+dx,y);
   if(pixel.A==255 && pixel.R>=250 && pixel.G>=250 && pixel.B>=250)white++;
  }
  if(white<110)throw new InvalidOperationException("Card "+name+" - white pixels "+white+"/119");
 }
 static void Test(){
  testStage="Gemini";GeminiReading.Test();HistoryTests();
  Usage.Test();
  ProviderTests();
  testStage="Countdown and percent format";
  if(LeftTime(3107)!="00:51:47" || Pct(-1)!="—" || Pct(0)!="0%")throw new Exception();
  testStage="Window initialization";
  using(Monitor5 form=new Monitor5(false,true)){
   form.pref.Codex=form.pref.Claude=true;form.s.h=40;form.s.week=89;form.s.reset=Now()+3107;form.s.checkedAt=Now();
   form.cf=88;form.week=77;form.end=Now()+15672;form.we=Now()+100000;form.seen=Now()-180;
   form.PreviewTest();
   using(var mounted=new Monitor5(false,true)){
    mounted.pref.Codex=mounted.pref.Claude=true;
    mounted.OpenDashboard();mounted.SwitchMode(true);mounted.SwitchMode(false);
    mounted.Render();if(mounted.host.Child==null)throw new Exception("WPF host");
    mounted.tray.Dispose();
   }
   foreach(bool mini in new[]{false,true}){
    testStage=mini?"Mini layout":"Main layout";
    form.SwitchMode(mini);
    using(Bitmap b=new Bitmap(form.ClientSize.Width,form.ClientSize.Height))
    using(Graphics g=Graphics.FromImage(b)){
     form.OnPaint(new PaintEventArgs(g,form.ClientRectangle));
     if(!mini){
      CheckCard(b,18,"ChatGPT");CheckCard(b,505,"Claude");
     }else if(b.Width!=420 || b.Height!=145)throw new InvalidOperationException("Mini size "+b.Width+"x"+b.Height);
    }
   }
   form.tray.Dispose();
  }
  long t=Now();
  D d=new D{{"rateLimits",new D{{"primary",new D{{"usedPercent",13},{"windowDurationMins",300},{"resetsAt",t+600}}},{"secondary",new D{{"usedPercent",100},{"windowDurationMins",10080}}}}}};
  testStage="Quota parse and 10 minute boundary";
  Snapshot a=Parse(d,t);
  if(a.h!=87 || a.week!=0 || !Alert(a,t) || Alert(a,t-1))throw new Exception();
  testStage="Disabled notifications";
  a.muted=true;if(Alert(a,t))throw new Exception();
  testStage="Pause";
  a.muted=false;a.paused=true;if(Alert(a,t))throw new Exception();
  testStage="Duplicate notification";
  a.paused=false;a.notified=a.reset;if(Alert(a,t))throw new Exception();
  testStage="JSON state";
  if(new JavaScriptSerializer().Deserialize<Snapshot>(new JavaScriptSerializer().Serialize(a)).notified!=a.reset)throw new Exception();
  testStage="Invalid quota response";
  try{Parse(new D(),t);throw new Exception();}catch(InvalidDataException){}
 }
 [STAThread] static int Main(string[] args){
  string data=File.Exists(Path.Combine(root,"portable.flag"))?Path.Combine(root,"Data"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AIQuotaMonitorPreview","Data");
  if(args.Length>0 && args[0]=="--test")data=Path.Combine(root,"TestData");
  try{Directory.CreateDirectory(data);Directory.SetCurrentDirectory(data);}catch{MessageBox.Show(L("Nema dozvole za lokalni upis."));return 2;}
  state=Path.Combine(data,"state.json");log=Path.Combine(data,"activity.log");
  string mode=args.Length>0?args[0]:"";
  if(mode=="--claude-status")return StatusInput();
  if(mode=="--test"){try{Test();return 0;}catch(Exception e){File.WriteAllText(Path.Combine(root,"test-error.txt"),"Test: "+testStage+Environment.NewLine+e.GetType().Name+" "+e.Message+Environment.NewLine+e.StackTrace);return 1;}}
  bool fresh;
  using(var mutex=new System.Threading.Mutex(true,@"Local\AIQuotaMonitorAlpha1",out fresh)){
   if(!fresh){if(mode!="--tray")MessageBox.Show(L("Monitor već radi. Otvori ga preko ikone pored sata."));return 0;}
   Application.EnableVisualStyles();
   using(Monitor5 f=new Monitor5(mode=="--tray")){if(f.SetupProfile()){f.ApplyLanguage();Application.Run(f);}f.tray.Dispose();}
  }
  return 0;
 }
}
