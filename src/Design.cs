using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
partial class Monitor5 {
 static Color Hex(string code){return ColorTranslator.FromHtml("#"+code);}
 static readonly Color ink=Hex("142235"),blue=Hex("1259B9"),sub=Hex("475D76"),baseBg=Hex("EAF3FF"),track=Hex("DFE9F5");
 static readonly Color mint=Hex("1EAF82"),orange=Hex("DB7049");
 bool small;
 bool single {get{return pref.Codex!=pref.Claude;}}
 Button leave,hideMini,refresh,readNow,pause,mute,compact,pin,history,settings,left,right;
 Button[] regular;
 ToolTip tips=new ToolTip();
 ContextMenuStrip actions=new ContextMenuStrip();
 static void Round(Graphics g,Color color,float x,float y,float w,float h,float r){
  if(w<=0||h<=0)return;
  float d=Math.Min(Math.Min(w,h),r*2);
  using(GraphicsPath path=new GraphicsPath())
  using(SolidBrush brush=new SolidBrush(color)){
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
   path.CloseFigure();g.FillPath(brush,path);
  }
 }
 static void Txt(Graphics g,string text,float x,float y,float width,float height,float size,Color color,bool bold=false,StringAlignment align=StringAlignment.Near){
  using(Font f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(SolidBrush brush=new SolidBrush(color))
  using(StringFormat format=new StringFormat()){
   format.Alignment=align;format.LineAlignment=StringAlignment.Center;format.FormatFlags=StringFormatFlags.NoWrap;
   format.Trimming=StringTrimming.EllipsisCharacter;
   g.DrawString(text,f,brush,new RectangleF(x,y,width,height),format);
  }
 }
 static string Pct(int n){return n<0?"—":n+"%";}
 static string LeftTime(long seconds){return seconds<=0?"--:--:--":TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");}
 static string When(long epoch,long t){
  if(epoch<=t)return L("Čeka se obnova");
  DateTime date=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(epoch).ToLocalTime();
  return (date.Date==DateTime.Today?L("Danas"):date.Date==DateTime.Today.AddDays(1)?L("Sutra"):date.ToString("dd.MM."))+L(" u ")+date.ToString("HH:mm");
 }
 static string TimeOnly(long t){return t<=0?"—":Stamp(t).Substring(13).Trim();}
 static void Logo(Graphics g,float x,float y,bool claude,float size){
  GraphicsState save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/48f,size/48f);
  Round(g,claude?orange:ink,0,0,48,48,12);
  g.TranslateTransform(24,24);
  using(Pen p=new Pen(Color.White,claude?2.6f:2.2f)){
   p.StartCap=p.EndCap=LineCap.Round;
   if(claude){
    for(int i=0;i<12;i++){g.DrawLine(p,0,0,0,i%2==0?-16:-13);g.RotateTransform(30);}
   }else{
    for(int i=0;i<6;i++){g.DrawArc(p,-8,-16,17,20,158,221);g.DrawLine(p,8,-3,0,2);g.RotateTransform(60);}
   }
  }
  g.Restore(save);
 }
 void DrawCard(Graphics g,bool c,long t){
  bool enabled=c?pref.Claude:pref.Codex;
  if(!enabled)return;
  int five=c?(end>t?cf:idle && seen>0?100:-1):s.h;
  int seven=c?(we>t?week:-1):s.week;
  long until=c?end:s.reset,stamp=c?seen:s.checkedAt;
  bool old=(c && readFailed) || stamp<=0 || stamp>t || t-stamp>(c?120:105) || (until>0 && until<=t) || (!c && !String.IsNullOrEmpty(s.error));
  bool warning=old || s.paused || (!c && s.allowed==false);
  string status=s.paused?L("Pauzirano"):stamp==0?(c && readFailed?T("Nedostupno","Unavailable"):L("Čekam podatke")):old?L("Poslednje poznato"):c && idle?L("Čeka prvu poruku"):!c && s.allowed==false?L("Ograničeno"):c?L("Očitano"):L("Ažurno");
  Color accent=c?orange:mint;
  Color wash=warning?Hex("FFF0CF"):Hex("DEF7EC");
  Color text=warning?Hex("864500"):Hex("086A49");
  string name=c?"Claude":"ChatGPT";
  if(small){
   int y=single || !c?61:103;
   Logo(g,12,y+7,c,26);
   Txt(g,name,43,y,98,40,16,ink,true);
   Round(g,warning?Hex("E4991C"):mint,140,y+16,8,8,4);
   using(Pen bg=new Pen(track,4))g.DrawEllipse(bg,179,y+9,22,22);
   if(five>0)using(Pen fg=new Pen(accent,4))g.DrawArc(fg,179,y+9,22,22,-90,3.6f*five);
   Txt(g,Pct(five),209,y,68,40,18,five>=0 && five<10?Color.Firebrick:ink,true);
   Txt(g,LeftTime(until-t),284,y,123,40,20,ink,true,StringAlignment.Far);
   return;
  }
  int x=single?18:c?505:18,y0=single?133:84;
  Round(g,Hex("C8DBF1"),x,y0+2,469,362,17);
  Round(g,Color.White,x,y0,469,362,17);
  Logo(g,x+22,y0+21,c,53);
  Txt(g,c?name:"ChatGPT / Codex",x+88,y0+11,301,38,24,ink,true);
  Round(g,wash,x+91,y0+51,170,27,13);
  Round(g,text,x+102,y0+61,7,7,4);
  Txt(g,status,x+115,y0+49,144,30,14,text,true);
  Round(g,track,x+22,y0+92,425,1,1);
  int px=x+35,py=y0+115;
  using(Pen bg=new Pen(track,13))g.DrawEllipse(bg,px,py,141,141);
  if(five>0)using(Pen arc=new Pen(accent,13)){
   arc.StartCap=arc.EndCap=LineCap.Round;
   if(five>=100)g.DrawEllipse(arc,px,py,141,141);
   else g.DrawArc(arc,px,py,141,141,-90f,3.6f*five);
  }
  Txt(g,Pct(five),px,py+30,141,57,36,ink,true,StringAlignment.Center);
  Txt(g,L("preostalo"),px,py+76,141,28,16,sub,false,StringAlignment.Center);
  Txt(g,T("od 5 h kvote","of 5-hour quota"),px,py+100,141,20,12,sub,false,StringAlignment.Center);
  Txt(g,T("Obnova limita za","Limit resets in"),x+210,y0+122,242,31,17,sub,true);
  Txt(g,LeftTime(until-t),x+207,y0+149,249,63,43,ink,true);
  Txt(g,c && idle && seen>0?L("Čeka prvu poruku"):When(until,t),x+211,y0+209,238,32,18,sub);
  Round(g,track,x+22,y0+279,425,1,1);
  Txt(g,T("Nedeljna kvota","Weekly quota"),x+20,y0+289,133,36,15,ink,true);
  Round(g,track,x+150,y0+302,153,11,6);
  if(seven>0)Round(g,accent,x+150,y0+302,153f*seven/100,11,6);
  Txt(g,seven<0?"—":Pct(seven)+L(" preostalo"),x+310,y0+289,139,36,16,ink,false,StringAlignment.Far);
  string note=c?(seen==0?(pref.Scan?L("Otvori Claude Desktop → Settings → Usage"):L("Ručni unos • tri tačke → Unesi tekst")):L(source)+T(" · očitano "," · read ")+TimeOnly(seen)):
    (!String.IsNullOrEmpty(s.error)?L(s.error):L("Provera u ")+TimeOnly(stamp)+L("   ·   Pretplata ")+(s.allowed==null?"—":s.allowed.Value?L("dostupna"):L("ograničena")));
  Txt(g,note,x+20,y0+322,333,29,13,sub);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);if(host!=null)return;var saved=e.Graphics.Save();try{PaintScaled(e.Graphics);}finally{e.Graphics.Restore(saved);}
 }
 void PaintScaled(Graphics g){
  g.ScaleTransform(zoom,zoom);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
  if(ClientRectangle.Width<=0 || ClientRectangle.Height<=0)return;
  if(!small){
   using(var grad=new LinearGradientBrush(ClientRectangle,Hex("F4F9FF"),Hex("DCEBFC"),66f))g.FillRectangle(grad,ClientRectangle);
   if(opt.SystemTheme)g.Clear(SystemColors.Control);
   g.DrawIcon(Icon,new Rectangle(16,16,48,48));
   Txt(g,"AI Quota Monitor",71,10,single?190:220,34,single?19:22,ink,true);
   Txt(g,T("Verzija","Version")+" 1.0.0 · Beta 3 · WPF",72,42,210,22,13,sub);
   Txt(g,s.paused?L("Praćenje je pauzirano"):L("Samo praćenje  ·  bez slanja poruka modelima"),18,single?500:456,455,32,14,sub);
   if(!single)Txt(g,!pref.Claude?"":scanning?L("Proveravam otvoreni Usage…"):L(info),470,456,355,32,13,sub,false,StringAlignment.Far);
  }else{
   Round(g,baseBg,0,0,420,38,0.1f);
   g.DrawIcon(Icon,new Rectangle(10,5,28,28));
   Txt(g,"AI Quota Monitor",43,0,214,38,18,ink,true);
   Txt(g,L("Servis"),12,38,146,23,13,sub);
   Txt(g,T("Preostalo","Remaining"),177,38,104,23,13,sub);
   Txt(g,T("Obnova limita za","Limit resets in"),270,38,137,23,13,sub,false,StringAlignment.Far);
   Round(g,track,12,61,396,1,1);
   if(!single)Round(g,track,12,102,396,1,1);
  }
  long t=Now();DrawCard(g,false,t);DrawCard(g,true,t);PaintGem(g,t);
 }
 enum Glyph{Pause,Play,Bell,Silent,History,Settings,Exit}
 readonly Dictionary<Glyph,Bitmap> toolbarImages=new Dictionary<Glyph,Bitmap>();
 Bitmap ToolbarImage(Glyph key){
  Bitmap bmp;
  if(toolbarImages.TryGetValue(key,out bmp))return bmp;
  bmp=new Bitmap(Px(23,zoom),Px(20,zoom));
  using(Graphics g=Graphics.FromImage(bmp))
  using(Pen p=new Pen(key==Glyph.Exit?Color.Firebrick:blue,1.8f)){
   g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;
   p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
   switch(key){
    case Glyph.Pause:
     Round(g,blue,4,3,4,14,1);Round(g,blue,12,3,4,14,1);break;
    case Glyph.Play:
     g.FillPolygon(p.Brush,new[]{new Point(5,2),new Point(17,10),new Point(5,18)});break;
    case Glyph.Exit:
     g.DrawArc(p,2,2,15,15,-53,286);g.DrawLine(p,9.5f,1,9.5f,9);break;
    case Glyph.History:
     g.DrawArc(p,2,2,15,15,205,311);
     g.DrawLines(p,new[]{new Point(2,2),new Point(2,7),new Point(7,7)});
     g.DrawLines(p,new[]{new Point(10,5),new Point(10,10),new Point(13,12)});break;
    case Glyph.Settings:
     g.DrawEllipse(p,4,4,12,12);g.DrawEllipse(p,8,8,4,4);
     g.TranslateTransform(10,10);p.Width=3;
     for(int n=0;n<8;n++){g.DrawLine(p,0,-6,0,-7.5f);g.RotateTransform(45);}break;
    default:
     g.DrawLine(p,10,2,10,3);g.DrawArc(p,4,3,12,12,180,180);
     g.DrawLines(p,new[]{new Point(4,9),new Point(2,14),new Point(18,14),new Point(16,9)});
     g.DrawArc(p,8,14,4,4,20,140);
     if(key==Glyph.Silent){using(Pen gap=new Pen(Color.White,4))g.DrawLine(gap,2,2,18,18);g.DrawLine(p,2,2,18,18);}
     break;
   }
  }
  toolbarImages.Add(key,bmp);return bmp;
 }
 void ToolbarIcons(){
  pause.Image=ToolbarImage(s.paused?Glyph.Play:Glyph.Pause);
  mute.Image=ToolbarImage(s.muted?Glyph.Silent:Glyph.Bell);
  mute.AccessibleName=mute.Text+" "+(s.muted?T("isključena","off"):T("uključena","on"));
 }
 Button Tool(string label,int x,int y,int w,EventHandler click){
  Button b=new Button();b.SetBounds(x,y,w,38);b.Text=label;b.Click+=click;commands[b]=click;
  b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Hex("D4E6FF");
  b.ForeColor=blue;b.BackColor=Color.White;b.Font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel);
  b.Cursor=Cursors.Hand;Controls.Add(b);return b;
 }
 void SwitchMode(bool mini){
  if(host!=null){DisplayMode(mini);return;}
  bool changed=small!=mini;
  if(changed && mini)fullPos=Location;
  small=mini;
  FormBorderStyle=small?FormBorderStyle.None:FormBorderStyle.FixedSingle;
  foreach(Button b in regular)b.Visible=!small;
  pin.Visible=hideMini.Visible=small;
  pause.SetBounds(single?12:295,single?77:22,99,38);
  mute.SetBounds(single?116:400,single?77:22,155,38);
  history.SetBounds(single?276:561,single?77:22,96,38);
  settings.SetBounds(single?267:663,22,single?132:149,38);
  leave.SetBounds(single?404:860,22,single?89:100,38);
  left.SetBounds(415,single?154:105,48,38);right.SetBounds(single?415:902,single?154:105,48,38);
  refresh.SetBounds(376,single?453:404,100,32);
  readNow.SetBounds(single?370:857,single?453:404,106,32);
  if(small)compact.SetBounds(336,2,40,34);
  else compact.SetBounds(single?380:849,single?77:453,single?112:123,38);
  pin.SetBounds(291,2,40,34);hideMini.SetBounds(378,2,40,34);
  compact.Text=small?"↗":L("Mini prikaz");
  TopMost=small && pinned;
  ClientSize=small?new Size(420,single?103:145):(single?new Size(505,541):new Size(992,498));
  if(changed && !small)Location=fullPos;
  if(changed && small && opt.X!=int.MinValue)Location=new Point(opt.X,opt.Y);
  BackColor=small?Color.White:baseBg;
  ClientSize=new Size(ClientSize.Width,ClientSize.Height+Extra);
  ScaleDashboard();
  Rectangle bounds=testArea??Screen.FromControl(this).WorkingArea;
  Left=Math.Max(bounds.Left,Math.Min(Left,bounds.Right-Width));Top=Math.Max(bounds.Top,Math.Min(Top,bounds.Bottom-Height));
  Render();
 }
 readonly Font pinGlyph=new Font("Segoe MDL2 Assets",16,FontStyle.Regular,GraphicsUnit.Pixel);
 Point fullPos,drag;bool moving;
 bool pinned=true;
 void Render(){
  if(host!=null){dashboard.Update();return;}
  left.Visible=!small && pref.Codex;right.Visible=!small && pref.Claude;
  refresh.Visible=!small && pref.Codex;readNow.Visible=!small && pref.Claude;
  refresh.Text=T("Osveži","Refresh");readNow.Text=L("Očitaj sada");
  leave.Text=L("Izađi");
  pause.Text=s.paused?L("Nastavi"):L("Pauziraj");
  mute.Text=T("Obaveštenja","Notifications");
  ToolbarIcons();
  pin.Text=pinned?"\uE77A":"\uE718";pin.Font=pinFace??pinGlyph;tips.SetToolTip(pin,pinned?L("Otkači"):L("Zakači"));
  if(pref.Claude && tips.GetToolTip(right)!=ReadDetails())tips.SetToolTip(right,ReadDetails());
  Invalidate();
 }
 void History(){
  using(Form dialog=new AdaptiveForm()){
   dialog.Text=L("Istorija promena kvota");dialog.ClientSize=new Size(620,370);dialog.StartPosition=FormStartPosition.CenterParent;
   ListView list=new ListView();list.Dock=DockStyle.Fill;list.View=View.Details;list.FullRowSelect=true;list.GridLines=false;
   list.Font=new Font("Segoe UI",10);
   foreach(string title in new[]{L("Vreme promene"),L("Servis"),L("5 h preostalo"),L("7 d preostalo")})list.Columns.Add(title,title==L("Vreme promene")?188:135);
   if(File.Exists("history.tsv")){
    string[] rows=File.ReadAllLines("history.tsv");
    for(int i=rows.Length-1;i>=0;i--){string[] cols=rows[i].Split('\t');if(cols.Length==4)list.Items.Add(new ListViewItem(cols));}
   }
   if(list.Items.Count==0){
    Label empty=new Label{Text=pref.History?L("Još nema promena kvota."):L("Istorija je isključena. Uključi je u Podešavanjima."),Dock=DockStyle.Bottom,Height=54,TextAlign=ContentAlignment.MiddleCenter,BackColor=baseBg,ForeColor=ink};
    dialog.Controls.Add(empty);
   }
   dialog.Controls.Add(list);if(list.Items.Count>0){dialog.ClientSize=new Size(620,530);var plot=new Panel{Dock=DockStyle.Top,Height=160,BackColor=Color.White};plot.Paint+=delegate(object sender,PaintEventArgs e){float z=plot.Height/160f;e.Graphics.ScaleTransform(z,z);Daily(e.Graphics,list);};dialog.Controls.Add(plot);}dialog.ShowDialog(this);
  }
 }
 string previousA="",previousB="";
 void Record(bool c,int a,int b,long time){
  if(!pref.History)return;
  if(time<=0 || (a<0 && b<0))return;
  string value=(c?"Claude":"ChatGPT")+"\t"+Pct(a)+"\t"+Pct(b);
  if(value==(c?previousB:previousA))return;
  try{
   const string file="history.tsv";
   if(File.Exists(file) && new FileInfo(file).Length>260000){
    string[] rows=File.ReadAllLines(file);
    File.WriteAllLines(file,new List<string>(rows).GetRange(rows.Length/2,rows.Length-rows.Length/2));
   }
   File.AppendAllText(file,Stamp(time)+"\t"+value+Environment.NewLine,System.Text.Encoding.UTF8);
   if(c)previousB=value;else previousA=value;
  }catch{Log("Istorija nije dostupna");}
 }
 void Design(){
  AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
  Text="AI Quota Monitor 1.0.0-beta.3-wpf.1";Icon=new Icon(Path.Combine(root,"clock.ico"),48,48);
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  pause=Tool("",303,22,99,delegate{generation++;gemDue=0;s.paused=!s.paused;due=nextCheck=scanDue=0;Save();Render();});
  mute=Tool("",411,22,166,delegate{Alerts();});
  history=Tool(L("Istorija"),586,22,96,delegate{History();});
  settings=Tool(L("Podešavanja"),691,22,149,delegate{
   var menu=new ContextMenuStrip();
   menu.Items.Add("Gemini · Experimental",null,delegate{GemMenu(settings);});
   menu.Items.Add(L("Otvori dnevnik"),null,delegate{Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+log+"\"");});
   menu.Items.Add(L("Osveži aktivne servise"),null,delegate{due=scanDue=nextCheck=0;Poll();});
   menu.Items.Add(L("Mini prikaz uvek na vrhu"),null,delegate{opt.Pin=pinned=!pinned;Store();Render();});
   ((ToolStripMenuItem)menu.Items[3]).Checked=pinned;
   menu.Items.Insert(0,new ToolStripMenuItem(L("Jezik i servisi"),null,delegate{if(Configure()){ApplyLanguage();Poll();}}));
   menu.Items.Insert(0,new ToolStripMenuItem(T("Opšta podešavanja","General settings"),null,delegate{General();}));
   menu.Items.Insert(2,new ToolStripMenuItem(T("Obaveštenja","Notifications"),null,delegate{Alerts();}));
   menu.Items.Add(new ToolStripSeparator());
   menu.Items.Add(T("O aplikaciji","About"),null,delegate{About();});
   menu.Closed+=delegate{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));};MenuAt(menu,settings);
  });
  compact=Tool(L("Mini prikaz"),849,22,123,delegate{SwitchMode(!small);});
  pin=Tool(L("Otkači"),412,9,93,delegate{opt.Pin=pinned=!pinned;Store();TopMost=pinned;Render();});
  left=Tool("↗",415,105,48,delegate{Process.Start("https://chatgpt.com/codex/settings/usage");});
  tips.SetToolTip(left,L("Otvori ChatGPT Usage"));left.AccessibleName=L("Otvori ChatGPT Usage");
  actions.Items.Add(L("Očitaj sada"),null,delegate{if(pref.Scan)ScanUsage(true);else MessageBox.Show(L("Uključi očitavanje Desktopa u Podešavanjima."));});
  actions.Items.Add(L("Unesi tekst"),null,delegate{PasteUsage();});
  actions.Items.Add(L("Otvori Usage na vebu"),null,delegate{Process.Start("https://claude.ai/settings/usage");});
  var codeItem=new ToolStripMenuItem("Claude Code · statusLine");
  actions.Items.Add(codeItem);
  actions.Opening+=delegate{codeItem.Checked=pref.Code;};
  codeItem.Click+=delegate{
   pref.Code=!pref.Code;
   try{WriteJson(config,pref);nextCheck=0;}catch{pref.Code=!pref.Code;MessageBox.Show(L("Nije moguće sačuvati podešavanja."));}
  };
  actions.Items.Add(T("Detalji očitavanja","Reading details"),null,delegate{MessageBox.Show(ReadDetails(),"Claude");});
  right=Tool("•••",902,105,48,delegate{actions.Show(right,0,right.Height);});
  tips.SetToolTip(right,L("Claude • očitavanje i ručni unos"));right.AccessibleName=L("Claude opcije");
  leave=Tool("",0,0,100,delegate{LeaveApp();});leave.ForeColor=Color.Firebrick;
  hideMini=Tool("×",0,0,40,delegate{Close();});
  refresh=Tool("",0,0,100,delegate{due=0;Poll();});
  readNow=Tool("",0,0,106,delegate{if(pref.Scan)ScanUsage(true);else PasteUsage();});
  foreach(Button item in new[]{pause,mute,history,settings,leave})
   item.TextImageRelation=TextImageRelation.ImageBeforeText;
  history.Image=ToolbarImage(Glyph.History);
  settings.Image=ToolbarImage(Glyph.Settings);
  leave.Image=ToolbarImage(Glyph.Exit);
  Disposed+=delegate{if(buttonFace!=null)buttonFace.Dispose();if(pinFace!=null)pinFace.Dispose();pinGlyph.Dispose();foreach(Bitmap bmp in toolbarImages.Values)bmp.Dispose();};
  regular=new[]{pause,mute,history,settings,left,right,leave,refresh,readNow};
  MouseDown+=delegate(object obj,MouseEventArgs e){
   if(!small && e.Y>=42*zoom && e.Y<=65*zoom && e.X>=70*zoom && e.X<262*zoom){About();return;}
   if(small && e.Y<38*zoom && e.Button==MouseButtons.Left){drag=e.Location;Capture=moving=true;}
  };
  MouseMove+=delegate(object obj,MouseEventArgs e){
   if(moving){Left+=e.X-drag.X;Top+=e.Y-drag.Y;return;}
   if(small && e.Y>=61*zoom && e.X>=165*zoom && e.X<280*zoom){
    bool c=single?pref.Claude:e.Y>=103*zoom;
    string tip=T("Nedeljna kvota","Weekly quota")+" "+Pct(c?(we>Now()?week:-1):s.week);
    if(HasGem && e.Y>=(single?103:145)*zoom)tip="Gemini · Experimental · "+(gem==null || gem.Weekly<=Now()?"—":Pct(gem.Week));
    if(tips.GetToolTip(this)!=tip)tips.SetToolTip(this,tip);
   }else if(tips.GetToolTip(this)!="")tips.SetToolTip(this,"");
  };
  MouseUp+=delegate{if(moving){Capture=moving=false;opt.X=Left;opt.Y=Top;Store();}};

  DoubleClick+=delegate{SwitchMode(!small);};SwitchMode(false);
 }
}
