using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Diagnostics;
using Microsoft.Win32;
public class Options {
 public bool Chat=true,Claude=true,Sound=true,Reminder=true,Low=true,Weekly=true,Reset=true,Gemini=true;
 public int Minutes=10,Five=10,Week=10;
 public bool Pin=true,Hidden,ExitX,SkipExitConfirmation,SystemTheme,Hint;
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
}
partial class Monitor5 {
 class Toggle:CheckBox{
  public Toggle(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   float factor=Height/35f;int x=Width-(int)(48*factor),y=Height/2-(int)(11*factor);
   TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,x-4,Height),Enabled?ink:sub,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
   g.ScaleTransform(factor,factor);x=(int)(x/factor);y=(int)(y/factor);
   Round(g,Checked && Enabled?blue:Hex("A9B6C4"),x,y,44,22,11);
   g.FillEllipse(Brushes.White,x+(Checked?25:3),y+3,16,16);
   g.ResetTransform();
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
}
