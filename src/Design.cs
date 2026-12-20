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
 Button pause,mute,compact,pin,history,settings,left,right;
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
  bool old=stamp<=0 || stamp>t || t-stamp>(c?120:105) || (until>0 && until<=t) || (!c && !String.IsNullOrEmpty(s.error));
  bool warning=old || s.paused || (!c && s.allowed==false);
  string status=s.paused?L("Pauzirano"):stamp==0?L("Čekam podatke"):old?L("Poslednje poznato"):c && idle?L("Čeka prvu poruku"):!c && s.allowed==false?L("Ograničeno"):c?L("Očitano"):L("Ažurno");
  Color accent=c?orange:mint;
  Color wash=warning?Hex("FFF0CF"):Hex("DEF7EC");
  Color text=warning?Hex("864500"):Hex("086A49");
  string name=c?"Claude":"ChatGPT";
  if(small){
   int y=single?6:c?60:6;
   Logo(g,14,y+7,c,32);
   Txt(g,name,54,y,137,46,16,ink,true);
   Round(g,warning?Hex("E4991C"):mint,190,y+19,9,9,5);
   Round(g,wash,211,y+6,69,34,10);
   Txt(g,Pct(five),211,y+5,69,34,17,text,true,StringAlignment.Center);
   Txt(g,LeftTime(until-t),290,y,108,46,20,ink,true,StringAlignment.Center);
   return;
  }
  int x=single?18:c?505:18,y0=single?133:84;
  Round(g,Hex("C8DBF1"),x,y0+2,469,362,17);
  Round(g,Color.White,x,y0,469,362,17);
  Logo(g,x+22,y0+21,c,53);
  Txt(g,name,x+88,y0+11,301,38,24,ink,true);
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
  Txt(g,L("preostalo"),px,py+81,141,28,16,sub,false,StringAlignment.Center);
  Txt(g,L("5 sati  ·  do obnove"),x+210,y0+122,242,31,17,sub,true);
  Txt(g,LeftTime(until-t),x+207,y0+149,249,63,43,ink,true);
  Txt(g,c && idle && seen>0?L("Čeka prvu poruku"):When(until,t),x+211,y0+209,238,32,18,sub);
  Round(g,track,x+22,y0+279,425,1,1);
  Txt(g,L("7 dana"),x+20,y0+289,81,36,17,ink,true);
  Round(g,track,x+100,y0+302,206,11,6);
  if(seven>0)Round(g,accent,x+100,y0+302,206f*seven/100,11,6);
  Txt(g,seven<0?"—":Pct(seven)+L(" preostalo"),x+310,y0+289,139,36,16,ink,false,StringAlignment.Far);
  string note=c?(seen==0?(pref.Scan?L("Otvori Claude Desktop → Settings → Usage"):L("Ručni unos • tri tačke → Unesi tekst")):L(source)+L("  ·  promena u ")+TimeOnly(seen)):
    (!String.IsNullOrEmpty(s.error)?L(s.error):L("Provera u ")+TimeOnly(stamp)+L("   ·   Pretplata ")+(s.allowed==null?"—":s.allowed.Value?L("dostupna"):L("ograničena")));
  Txt(g,note,x+20,y0+322,427,29,14,sub);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);Graphics g=e.Graphics;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
  if(ClientRectangle.Width<=0 || ClientRectangle.Height<=0)return;
  if(!small){
   using(var grad=new LinearGradientBrush(ClientRectangle,Hex("F4F9FF"),Hex("DCEBFC"),66f))g.FillRectangle(grad,ClientRectangle);
   Round(g,blue,20,21,39,39,10);
   for(int i=0;i<3;i++)Round(g,Color.White,29+8*i,40-i*5,5,11+i*5,2);
   Txt(g,"AI Quota Monitor",68,12,239,55,23,ink,true);
   if(!single)Txt(g,s.paused?L("Praćenje je pauzirano"):L("Samo praćenje  ·  bez slanja poruka modelima"),20,456,437,32,14,sub);
   if(single)Txt(g,pref.Claude?(scanning?L("Proveravam otvoreni Usage…"):L(info)):L("Samo praćenje  ·  bez slanja poruka modelima"),16,500,475,32,14,sub);
   else Txt(g,!pref.Claude?"":scanning?"Proveravam otvoreni Usage…":L(info),467,456,503,32,14,sub,false,StringAlignment.Far);
  }else if(!single)Round(g,track,14,55,387,1,1);
  long t=Now();DrawCard(g,false,t);DrawCard(g,true,t);
 }
 Button Tool(string label,int x,int y,int w,EventHandler click){
  Button b=new Button();b.SetBounds(x,y,w,38);b.Text=label;b.Click+=click;
  b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Hex("D4E6FF");
  b.ForeColor=blue;b.BackColor=Color.White;b.Font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel);
  b.Cursor=Cursors.Hand;Controls.Add(b);return b;
 }
 void SwitchMode(bool mini){
  small=mini;
  foreach(Button b in regular)b.Visible=!small;
  pin.Visible=small;
  pause.SetBounds(single?18:303,single?77:22,99,38);
  mute.SetBounds(single?125:411,single?77:22,166,38);
  history.SetBounds(single?299:586,single?77:22,96,38);
  settings.SetBounds(single?339:691,22,149,38);
  left.Top=right.Top=single?154:105;right.Left=single?415:902;
  compact.SetBounds(small?(single?498:412):single?402:849,small?(single?9:60):single?77:22,small?88:single?85:123,38);
  pin.SetBounds(408,9,86,38);
  compact.Text=small?L("Proširi"):single?"Mini":L("Mini prikaz");
  TopMost=small && pinned;
  ClientSize=small?(single?new Size(596,56):new Size(516,110)):(single?new Size(505,541):new Size(992,498));
  BackColor=small?Color.White:baseBg;
  Rectangle bounds=Screen.FromControl(this).WorkingArea;
  Left=Math.Max(bounds.Left,Math.Min(Left,bounds.Right-Width));Top=Math.Max(bounds.Top,Math.Min(Top,bounds.Bottom-Height));
  Render();
 }
 bool pinned=true;
 void Render(){
  left.Visible=!small && pref.Codex;right.Visible=!small && pref.Claude;
  pause.Text=s.paused?L("Nastavi"):L("Pauziraj");
  mute.Text=s.muted?L("Obaveštenja · NE"):L("Obaveštenja · DA");
  pin.Text=pinned?L("Otkači"):L("Zakači");
  Invalidate();
 }
 void History(){
  using(Form dialog=new Form()){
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
   dialog.Controls.Add(list);dialog.ShowDialog(this);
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
  Text="AI Quota Monitor 1.0.0-alpha.2";Icon=new Icon(Path.Combine(root,"clock.ico"));
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  pause=Tool("",303,22,99,delegate{s.paused=!s.paused;due=nextCheck=scanDue=0;Save();Render();});
  mute=Tool("",411,22,166,delegate{s.muted=!s.muted;Save();Render();});
  history=Tool(L("Istorija"),586,22,96,delegate{History();});
  settings=Tool(L("Podešavanja"),691,22,149,delegate{
   var menu=new ContextMenuStrip();
   menu.Items.Add(L("Otvori dnevnik"),null,delegate{Process.Start("notepad.exe","\""+log+"\"");});
   menu.Items.Add(L("Osveži aktivne servise"),null,delegate{due=scanDue=nextCheck=0;Poll();});
   menu.Items.Add(L("Mini prikaz uvek na vrhu"),null,delegate{pinned=!pinned;Render();});
   ((ToolStripMenuItem)menu.Items[2]).Checked=pinned;
   menu.Items.Insert(0,new ToolStripMenuItem(L("Jezik i servisi"),null,delegate{if(Configure()){ApplyLanguage();Poll();}}));
   menu.Items.Add(L("Izađi"),null,delegate{quit=true;Close();});
   menu.Closed+=delegate{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));};menu.Show(settings,0,settings.Height);
  });
  compact=Tool(L("Mini prikaz"),849,22,123,delegate{SwitchMode(!small);});
  pin=Tool(L("Otkači"),412,9,93,delegate{pinned=!pinned;TopMost=pinned;Render();});
  left=Tool("↗",415,105,48,delegate{Process.Start("https://chatgpt.com/codex/settings/usage");});
  tips.SetToolTip(left,L("Otvori ChatGPT Usage"));left.AccessibleName=L("Otvori ChatGPT Usage");
  actions.Items.Add(L("Očitaj sada"),null,delegate{if(pref.Scan)ScanUsage(true);else MessageBox.Show(L("Uključi očitavanje Desktopa u Podešavanjima."));});
  actions.Items.Add(L("Unesi tekst"),null,delegate{PasteUsage();});
  actions.Items.Add(L("Otvori Usage na vebu"),null,delegate{Process.Start("https://claude.ai/settings/usage");});
  right=Tool("•••",902,105,48,delegate{actions.Show(right,0,right.Height);});
  tips.SetToolTip(right,L("Claude • očitavanje i ručni unos"));right.AccessibleName=L("Claude opcije");
  regular=new[]{pause,mute,history,settings,left,right};
  DoubleClick+=delegate{SwitchMode(!small);};SwitchMode(false);
 }
}
