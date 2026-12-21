using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class Monitor5 {
 volatile GeminiWindow gw;
 GeminiReading gem;
 volatile bool autoGem;
 volatile int generation;
 bool waitingGem,failedGem,busyGem;
 long gemDue,refreshDue,gemDeadline;
 string gemNotice="";
 bool HasGem {get{return gw!=null || waitingGem || gem!=null;}}
 int Extra {get{return HasGem?(small?42:single?145:110):0;}}
 void StopGem(){
  generation++;gw=null;autoGem=false;gem=null;waitingGem=false;gemNotice="";failedGem=false;SwitchMode(small);
 }
 void ConnectGem(){
   if(s.paused){MessageBox.Show(L("Prvo nastavi praćenje."));return;}
   if(MessageBox.Show(this,T("Otvori samo gemini.google.com/usage u zasebnom prozoru na engleskom. Posle OK klikni na taj prozor u roku od 30 s. Monitor će lokalno čitati oznake pristupačnosti i adresu svakog minuta do prekida veze ili izlaska."+(pref.GeminiReload?" Tab će se osvežavati na 5 minuta.":""),"Open only gemini.google.com/usage in a dedicated window in English. After OK click that window within 30 seconds. The monitor reads its accessibility labels and address locally every minute until disconnect or exit."+(pref.GeminiReload?" The tab will reload every 5 minutes.":"")),"Gemini · Experimental",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   StopGem();autoGem=pref.GeminiReload;refreshDue=Now()+300;waitingGem=true;gemDeadline=Now()+30;SwitchMode(small);
 }
 void GemMenu(Control owner){
  var menu=new ContextMenuStrip();
  menu.Items.Add(T("Otvori Gemini Usage","Open Gemini Usage"),null,delegate{try{System.Diagnostics.Process.Start(GeminiWindow.Url);}catch{MessageBox.Show(GeminiWindow.Url);}});
  menu.Items.Add(T("Poveži prozor…","Connect window…"),null,delegate{ConnectGem();});
  if(gw!=null){
   menu.Items.Add(T("Očitaj sada","Read now"),null,delegate{gemDue=0;});
   var item=new ToolStripMenuItem(T("Osvežavaj tab na 5 min","Reload tab every 5 min")){Checked=autoGem};
   item.Click+=delegate{
    if(!autoGem && MessageBox.Show(this,T("Koristi samo namenski prozor sa jednim tabom. Monitor će pokušati da pritisne dugme za osvežavanje u pozadini. Ne menjaj tab tokom provere.","Use a dedicated single-tab window. The monitor will try the browser reload button in the background. Do not switch tabs during checks."),"Gemini · Experimental",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    pref.GeminiReload=!autoGem;
    try{WriteJson(config,pref);}catch{pref.GeminiReload=autoGem;MessageBox.Show(L("Nije moguće sačuvati podešavanja."));return;}
    generation++;autoGem=!autoGem;refreshDue=Now()+300;gemDue=0;gemNotice="";
   };menu.Items.Add(item);
  }
  if(HasGem)menu.Items.Add(T("Prekini vezu","Disconnect"),null,delegate{StopGem();});
  menu.Closed+=delegate{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));};MenuAt(menu,owner);
 }
 async void GemTick(long t,bool wake){
  if(busyGem || s.paused || fixedPreview)return;
  if(waitingGem){
   if(t>gemDeadline){StopGem();return;}
   IntPtr h=GeminiWindow.GetForegroundWindow();
   if(h==IntPtr.Zero || h==Handle || Form.ActiveForm!=null)return;
   try{gw=new GeminiWindow(h);}catch{return;}
   waitingGem=false;gemDue=0;
  }
  var win=gw;if(win==null || (!wake && t<gemDue))return;
  busyGem=true;gemDue=t+60;
  int tag=generation;
  bool request=autoGem && t>=refreshDue && !wake;
  if(request)refreshDue=t+300;
  try{
   bool invoked=false;
   var snapshot=await Task.Run(()=>win.Read(request,()=>tag==generation && !s.paused && autoGem && Now()-t<15,out invoked));
   if(tag!=generation || IsDisposed || s.paused || Now()-t>30)return;
   failedGem=snapshot==null;
   if(snapshot!=null)gem=snapshot;
   if(request){
    gemNotice=invoked?T("Osvežavanje zatraženo","Reload requested"):T("Osvežavanje preskočeno","Reload skipped");
    if(invoked)gemDue=Now()+8;
   }
  }catch{if(tag==generation)failedGem=true;}
  finally{busyGem=false;}
 }
 void PaintGem(Graphics g,long t){
  if(!HasGem)return;
  var r=gem;
  bool good=r!=null && !failedGem && !s.paused && r.Recent(t);
  string status=s.paused?L("Pauzirano"):waitingGem?T("Klikni na Gemini Usage","Click Gemini Usage"):r==null?(failedGem?T("Proveri prozor i URL","Check window and URL"):L("Čekam podatke")):good?T("Očitano","Recently read"):L("Poslednje poznato");
  string five=r==null || t>=r.Reset?"—":Pct(r.Five);
  string weekly=r==null || t>=r.Weekly?"—":Pct(r.Week);
  string timer=LeftTime(r==null?0:r.Reset-t);
  Color state=good?Hex("006C50"):Hex("935000");
  if(small){
   int top=single?103:145;
   Txt(g,"✦  Gemini",12,top,125,40,16,ink,true);
   Round(g,good?mint:Color.Orange,140,top+16,8,8,4);
   Txt(g,five,209,top,68,40,18,ink,true);
   Txt(g,timer,284,top,123,40,20,ink,true,StringAlignment.Far);return;
  }
  int y=single?502:497;
  Round(g,Color.White,18,y,single?469:956,Extra-9,16);
  Txt(g,"✦  Gemini",34,y+7,128,31,20,blue,true);
  Txt(g,"Experimental",166,y+7,108,31,14,sub);
  Txt(g,status,34,y+39,235,26,14,state,true);
  int x=single?280:290;
  Txt(g,"5 h   "+five,x,y+6,155,32,20,ink,true);
  Txt(g,T("Nedeljno  ","Weekly  ")+weekly,x,y+39,185,26,15,ink);
  if(single){Txt(g,timer,34,y+68,144,28,21,ink,true);}
  else{
   Txt(g,T("Obnova limita za","Limit resets in"),486,y+6,188,28,15,sub);
   Txt(g,timer,486,y+32,180,38,26,ink,true);
   if(r!=null)Txt(g,When(r.Reset,t),683,y+10,260,26,16,ink);
  }
  string age=r==null?"":T("Očitano ","Read ")+TimeOnly(r.Read)+T(" · Izvor "," · Source ")+(r.Updated==0?"?":TimeOnly(r.Updated));
  Txt(g,age,34,y+(single?100:68),425,25,13,sub);
  Txt(g,autoGem?"5 min · "+gemNotice:"",single?182:683,y+(single?70:40),269,25,13,sub);
 }
}
