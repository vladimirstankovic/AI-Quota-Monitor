using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;

public sealed class Preferences {
 public string Language=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="sr"?"sr":"en";
 public bool Codex,Claude,Scan,Code,History;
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
 public static bool LocalPath(string path){
  try{
   if(String.IsNullOrWhiteSpace(path) || path.Length<4 || !Char.IsLetter(path[0]) ||
      path[1]!=':' || path[2]!='\\' || path.IndexOf(':',2)>=0 ||
      !String.Equals(path,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase) ||
      !String.Equals(Path.GetFileName(path),"codex.exe",StringComparison.OrdinalIgnoreCase))return false;
   DriveType kind=new DriveInfo(path.Substring(0,3)).DriveType;
   return kind==DriveType.Fixed || kind==DriveType.Removable;
  }catch{return false;}
 }
 public static bool Valid(string path){return LocalPath(path) && File.Exists(path);}

}
partial class Monitor5 {
 Preferences pref=new Preferences();
 const string config="preferences.json";
 bool editing;
 bool Configure(bool preview=false,bool providersPreview=false){
  if(editing || busy || scanning){
   MessageBox.Show(L("Sačekaj završetak provere i pokušaj ponovo."));return false;
  }
  editing=true;
  try{
   using(Form f=new AdaptiveForm()){
    using(ToolTip hint=new ToolTip())
    using(Font normal=new Font("Segoe UI",14,GraphicsUnit.Pixel))
    using(Font strong=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel))
    using(Font heading=new Font("Segoe UI",25,FontStyle.Bold,GraphicsUnit.Pixel)){
    f.Font=normal;f.StartPosition=FormStartPosition.CenterScreen;
    f.AutoScaleMode=AutoScaleMode.None;f.ClientSize=new Size(648,570);
    f.BackColor=baseBg;f.ForeColor=ink;f.FormBorderStyle=FormBorderStyle.FixedDialog;
    f.MaximizeBox=f.MinimizeBox=false;f.Icon=Icon;
    bool openGem=false;
    bool initial=preview?!providersPreview:!(pref.Claude || pref.Codex);
    ComboBox lang=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Language / Jezik"};
    lang.Items.AddRange(new object[]{"English","Srpski (latinica)"});
    Label title=new Label{Font=heading},intro=new Label{ForeColor=sub},caption=new Label{ForeColor=sub};
    CheckBox a=new Toggle{Text="ChatGPT / Codex",Font=strong,Checked=pref.Codex};
    CheckBox b=new Toggle{Text="Claude",Font=strong,Checked=pref.Claude};
    Label desc=new Label{ForeColor=sub},manual=new Label{ForeColor=sub};
    Label badge=new Label{ForeColor=Hex("89430B"),BackColor=Hex("FFF0CF"),TextAlign=ContentAlignment.MiddleCenter};
    string cli=preview?@"C:\Programs\Codex\codex.exe":String.IsNullOrEmpty(pref.Cli)?Preferences.FindCli():pref.Cli;
    LinkLabel location=new LinkLabel{LinkColor=blue,ActiveLinkColor=ink,TextAlign=ContentAlignment.MiddleLeft};
    Button browse=new Button(),ok=new Button(),cancel=new Button{DialogResult=DialogResult.Cancel};
    CheckBox scan=new CheckBox{Checked=pref.Scan};
    Label msg=new Label{ForeColor=sub};
    Label brand=new Label{Text="AI Quota Monitor",Font=strong};
    Label ver=new Label{ForeColor=sub};
    brand.SetBounds(85,12,312,26);ver.SetBounds(86,39,340,24);
    f.Controls.AddRange(new Control[]{brand,ver});
    Action<Control,int,int,int,int> add=delegate(Control c,int x,int y,int w,int h){
     c.SetBounds(x,c==caption||c==lang?y:y+67,w,h);f.Controls.Add(c);
     if(y>=100 && y<462 && c!=badge)c.BackColor=Color.White;
    };
    add(title,21,16,427,39);add(intro,23,60,431,28);
    if(initial){add(caption,460,18,163,22);add(lang,461,43,163,30);}
    else{
     f.ClientSize=new Size(648,640);
     var gemBtn=new Button{Text=T("Sačuvaj i podesi…","Save & configure…").Replace("&","&&"),FlatStyle=FlatStyle.Flat,ForeColor=blue,BackColor=Color.White};
     var tag=new Label{Text=T("Eksperimentalno","Experimental"),ForeColor=Hex("784600"),BackColor=Hex("FFF0CF"),TextAlign=ContentAlignment.MiddleCenter};
     add(new Label{Text="Gemini",Font=strong},42,393,128,31);add(tag,176,391,149,28);add(gemBtn,426,388,176,34);
     gemBtn.Click+=delegate{ok.PerformClick();openGem=f.DialogResult==DialogResult.OK;};
    }
    add(a,96,112,510,31);add(desc,95,147,505,23);
    add(location,95,175,378,32);add(browse,480,174,122,34);
    add(b,96,245,510,31);add(badge,380,248,148,26);badge.BringToFront();
    add(manual,95,279,512,24);add(scan,98,305,513,31);
    add(msg,31,initial?375:460,590,44);msg.BackColor=baseBg;
    add(cancel,321,initial?435:510,118,41);add(ok,451,initial?435:510,173,41);
    foreach(Button btn in new[]{browse,cancel,ok}){
     btn.FlatStyle=FlatStyle.Flat;btn.FlatAppearance.BorderColor=btn==ok?blue:Hex("BCCFE7");
     btn.BackColor=btn==ok?blue:Color.White;btn.ForeColor=btn==ok?Color.White:blue;
     btn.Cursor=Cursors.Hand;
    }
    f.Paint+=delegate(object sender,PaintEventArgs e){
     Graphics g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     Brand(g,22,10,52);
     g.TranslateTransform(0,67);
     foreach(int y in new[]{100,233,361}){
      if(y==361 && initial)continue;
      int h=y==100?120:y==233?115:87;
      Round(g,(y==100 && a.Checked)||(y==233 && b.Checked)?Hex("87B5EB"):Hex("CFDFF1"),22,y,604,h,15);
      Round(g,Color.White,23,y+1,602,h-2,14);
     }
     Logo(g,41,119,false,40);Logo(g,41,252,true,40);
    };
    string original=locale;
    Action refresh=delegate{
     bool sr=locale=="sr";
     bool found=preview || Preferences.Valid(cli);
     f.Text="AI Quota Monitor";
     ver.Text=T("Verzija","Version")+" 1.0.0 · Beta 3 · WPF";
     title.Text=initial?(sr?"Šta želiš da pratiš?":"What would you like to track?"):T("Servisi","Providers");
     intro.Text=!initial?T("Izaberi Codex ili Claude i po želji dodaj Gemini.","Choose Codex or Claude and optionally add Gemini."):sr?"Izaberi jedan ili oba servisa. Izbor možeš promeniti kasnije.":"Choose one or both services. You can change this later.";
     caption.Text=sr?"Jezik":"Language";
     desc.Text=sr?"Koristi postojeću prijavu u Codex CLI preko ChatGPT pretplate.":"Uses your existing ChatGPT subscription sign-in in Codex CLI.";
     location.Text=found?(sr?"Codex CLI je pronađen  ·  Proveri putanju":"Codex CLI found  ·  Review path"):(sr?"Pronađi zvanični codex.exe":"Locate the official codex.exe");
     hint.SetToolTip(location,cli);
     browse.Text=found?(sr?"Promeni…":"Change…"):L("Pronađi CLI");
     badge.Text=sr?"Eksperimentalno":"Experimental";
     manual.Text=sr?"Podatke možeš uneti ručno ili očitati iz Claude Desktopa.":"Enter usage manually or read it from Claude Desktop.";
     scan.Text=L("Očitavaj otvoreni Claude Desktop → Settings → Usage");scan.Enabled=b.Checked;

     msg.Text=sr?"Aplikacija ne šalje poruke modelima. Istorija ostaje na ovom računaru.":"The app sends no prompts to models. Usage history stays on this PC.";
     ok.Text=initial?(sr?"Pokreni praćenje":"Start monitoring"):L("Sačuvaj");
     ok.Enabled=a.Checked||b.Checked;ok.BackColor=ok.Enabled?blue:track;
     cancel.Text=L("Odustani");f.Invalidate();
    };
    location.LinkClicked+=delegate{
     if(String.IsNullOrEmpty(cli))browse.PerformClick();
     else MessageBox.Show(f,cli,"Codex CLI");
    };
    lang.SelectedIndexChanged+=delegate{locale=lang.SelectedIndex==1?"sr":"en";refresh();};
    a.CheckedChanged+=delegate{refresh();};b.CheckedChanged+=delegate{refresh();};
    lang.SelectedIndex=pref.Language=="sr"?1:0;
    f.FormClosed+=delegate{if(f.DialogResult!=DialogResult.OK)locale=original;};
    f.AcceptButton=ok;f.CancelButton=cancel;
    if(preview){
     f.FormBorderStyle=FormBorderStyle.None;
     try{
      a.Checked=b.Checked=false;
      if(ok.Enabled||scan.Enabled)throw new Exception("Empty selection");
      a.Checked=true;if(!ok.Enabled||scan.Enabled)throw new Exception("Codex only");
      a.Checked=false;b.Checked=true;if(!ok.Enabled||!scan.Enabled)throw new Exception("Claude only");
      a.Checked=true;
      foreach(int index in new[]{0,1}){
       if(providersPreview && index!=(original=="sr"?1:0))continue;
       lang.SelectedIndex=index;
       foreach(Control c in f.Controls){
        if(!f.ClientRectangle.Contains(c.Bounds))throw new Exception("Setup bounds");
        foreach(Control d in f.Controls)if(c!=d && !(c==b && d==badge || c==badge && d==b) && c.Bounds.IntersectsWith(d.Bounds))throw new Exception("Setup overlap");
       }
       using(Bitmap image=new Bitmap(f.Width,f.Height)){
        f.DrawToBitmap(image,new Rectangle(Point.Empty,f.Size));
        using(Graphics canvas=Graphics.FromImage(image)){
         foreach(Control child in f.Controls){
          if(child==badge)continue;
          using(Bitmap part=new Bitmap(child.Width,child.Height)){
           PreviewControl(child,part);
           canvas.DrawImageUnscaled(part,child.Location);
          }
         }
         using(Bitmap part=new Bitmap(badge.Width,badge.Height)){
          PreviewControl(badge,part);canvas.DrawImageUnscaled(part,badge.Location);
         }
        }
        using(Bitmap client=image.Clone(new Rectangle(f.PointToScreen(Point.Empty).X-f.Left,f.PointToScreen(Point.Empty).Y-f.Top,648,initial?570:640),image.PixelFormat))
         client.Save(Path.Combine("previews",locale+(initial?"-setup.png":"-providers.png")),System.Drawing.Imaging.ImageFormat.Png);
       }
      }
      return true;
     }finally{locale=original;}
    }
    browse.Click+=delegate{
     using(OpenFileDialog choose=new OpenFileDialog{Filter="Codex CLI|codex.exe",RestoreDirectory=true}){
      if(choose.ShowDialog(f)==DialogResult.OK){cli=choose.FileName;a.Checked=true;refresh();}
     }
    };
    ok.Click+=delegate{
     if(!a.Checked && !b.Checked){MessageBox.Show(L("Odaberi bar jedan servis."));return;}
     if(a.Checked && !Preferences.Valid(cli)){MessageBox.Show(L("Pronađi zvanični codex.exe ili isključi ChatGPT."));return;}
     if(a.Checked && (!pref.Codex || !String.Equals(pref.Cli,cli,StringComparison.OrdinalIgnoreCase)) &&
        MessageBox.Show(f,T("Pokretati ovaj program za proveru kvote? Potvrdi samo ako je ovo zvanični Codex CLI.","Run this program for quota checks? Confirm only if this is the official Codex CLI.")+Environment.NewLine+cli,
        "Codex CLI",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     Preferences next=new Preferences{Code=pref.Code,Language=locale,Codex=a.Checked,Claude=b.Checked,Scan=b.Checked && scan.Checked,History=pref.History,Cli=a.Checked?cli:""};
     try{
      File.WriteAllText(config+".tmp",new JavaScriptSerializer().Serialize(next));
      if(File.Exists(config))File.Replace(config+".tmp",config,null);else File.Move(config+".tmp",config);
     }catch{MessageBox.Show(L("Nije moguće sačuvati podešavanja."));return;}
     pref=next;f.DialogResult=DialogResult.OK;
    };
    if(f.ShowDialog()!=DialogResult.OK)return false;
    if(openGem)BeginInvoke(new Action(()=>GemMenu(settings)));
    due=nextCheck=scanDue=0;return true;
    }
   }
  }finally{editing=false;}
 }
 bool SetupProfile(){
  try{
   if(File.Exists(config)){
    pref=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(config))??new Preferences();
    if(pref.Codex || pref.Claude){locale=pref.Language=="sr"?"sr":"en";return true;}
   }
  }catch{pref=new Preferences();}
  return Configure();
 }
}
