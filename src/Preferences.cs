using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;

public sealed class Preferences {
 public bool Codex,Claude,Scan,History;
 public string Cli="";
 public static string FindCli(){
  string[] paths={@"%LOCALAPPDATA%\Programs\OpenAI\Codex\bin\codex.exe",
   @"%USERPROFILE%\.local\bin\codex.exe",@"%USERPROFILE%\.codex\bin\codex.exe",
   @"%LOCALAPPDATA%\Microsoft\WinGet\Links\codex.exe"};
  foreach(string candidate in paths){
   string file=Environment.ExpandEnvironmentVariables(candidate);
   if(File.Exists(file))return file;
  }
  return "";
 }
 public static bool Valid(string path){
  return !String.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path) &&
   !path.StartsWith(@"\\") && String.Equals(Path.GetFileName(path),"codex.exe",StringComparison.OrdinalIgnoreCase) && File.Exists(path);
 }
}
partial class Monitor5 {
 Preferences pref=new Preferences();
 const string config="preferences.json";
 bool editing;
 bool Configure(){
  if(editing || busy || scanning){
   MessageBox.Show("Sačekaj završetak provere i pokušaj ponovo.");return false;
  }
  editing=true;
  try{
   using(Form f=new Form()){
    f.Text="AI Quota Monitor  •  Izbor servisa";
    f.Font=new Font("Segoe UI",10);f.StartPosition=FormStartPosition.CenterScreen;
    f.ClientSize=new Size(594,365);f.FormBorderStyle=FormBorderStyle.FixedDialog;
    f.MaximizeBox=false;f.MinimizeBox=false;
    CheckBox a=new CheckBox{Text="ChatGPT / Codex   •   prijava preko ChatGPT pretplate",Checked=pref.Codex};
    TextBox path=new TextBox{Text=String.IsNullOrEmpty(pref.Cli)?Preferences.FindCli():pref.Cli,ReadOnly=true};
    Button browse=new Button{Text="Pronađi CLI"};
    CheckBox b=new CheckBox{Text="Claude   •   eksperimentalno, ručni unos ili Desktop",Checked=pref.Claude};
    CheckBox scan=new CheckBox{Text="Očitavaj otvoreni Claude Desktop → Settings → Usage",Checked=pref.Scan};
    CheckBox hist=new CheckBox{Text="Čuvaj lokalnu istoriju promena procenata",Checked=pref.History};
    Label msg=new Label{Text="Odaberi jedan ili oba servisa. Proveri putanju do svog zvaničnog codex.exe pre uključivanja. Aplikacija ne instalira CLI i ne šalje poruke modelima."};
    Button ok=new Button{Text="Sačuvaj"};Button cancel=new Button{Text="Odustani",DialogResult=DialogResult.Cancel};
    a.SetBounds(20,12,550,31);path.SetBounds(22,51,424,30);browse.SetBounds(454,47,117,33);
    b.SetBounds(20,100,550,30);scan.SetBounds(42,134,530,30);hist.SetBounds(20,185,550,30);
    msg.SetBounds(20,232,550,70);ok.SetBounds(454,312,117,36);cancel.SetBounds(330,312,117,36);
    f.Controls.AddRange(new Control[]{a,path,browse,b,scan,hist,msg,ok,cancel});
    f.AcceptButton=ok;f.CancelButton=cancel;scan.Enabled=b.Checked;
    b.CheckedChanged+=delegate{scan.Enabled=b.Checked;};
    browse.Click+=delegate{
     using(OpenFileDialog choose=new OpenFileDialog{Filter="Codex CLI|codex.exe",RestoreDirectory=true}){
      if(choose.ShowDialog(f)==DialogResult.OK){path.Text=choose.FileName;a.Checked=true;}
     }
    };
    ok.Click+=delegate{
     if(!a.Checked && !b.Checked){MessageBox.Show("Odaberi bar jedan servis.");return;}
     if(a.Checked && !Preferences.Valid(path.Text)){MessageBox.Show("Pronađi zvanični codex.exe ili isključi ChatGPT.");return;}
     Preferences next=new Preferences{Codex=a.Checked,Claude=b.Checked,Scan=b.Checked && scan.Checked,History=hist.Checked,Cli=a.Checked?path.Text:""};
     try{
      File.WriteAllText(config+".tmp",new JavaScriptSerializer().Serialize(next));
      if(File.Exists(config))File.Replace(config+".tmp",config,null);else File.Move(config+".tmp",config);
     }catch{MessageBox.Show("Nije moguće sačuvati podešavanja.");return;}
     pref=next;f.DialogResult=DialogResult.OK;
    };
    if(f.ShowDialog()!=DialogResult.OK)return false;
    due=nextCheck=scanDue=0;return true;
   }
  }finally{editing=false;}
 }
 bool SetupProfile(){
  try{
   if(File.Exists(config)){
    pref=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(config))??new Preferences();
    if(pref.Codex || pref.Claude)return true;
   }
  }catch{pref=new Preferences();}
  return Configure();
 }
}
