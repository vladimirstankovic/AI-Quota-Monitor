using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Automation;
using System.Web.Script.Serialization;

public sealed class Preferences {
 public string Language=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="sr"?"sr":"en";
 public bool Codex,Claude,Scan,Code,History,Gemini,GeminiReload;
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
 bool SetupProfile(){
  try{
   if(File.Exists(config)){
    pref=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(config))??new Preferences();
    if(pref.Codex || pref.Claude || pref.Gemini){locale=pref.Language=="sr"?"sr":"en";return true;}
   }
  }catch{pref=new Preferences();}
  return Configure();
 }
 bool Configure(bool preview=false,bool providersPreview=false){
  if(editing||busy||scanning||busyGem){
   MessageBox.Show(L("Sačekaj završetak provere i pokušaj ponovo."));return false;
  }
  bool initial=preview?!providersPreview:!(pref.Claude||pref.Codex||pref.Gemini);
  string original=locale;
  editing=true;
  try{
   var p=Ui.Panel(680,initial?694:642);
   var w=Modal("AI Quota Monitor",p);
   if(initial&&!Visible)w.WindowStartupLocation=WindowStartupLocation.CenterScreen;
   var work=SystemParameters.WorkArea;
   double scale=Math.Min(1,Math.Min((work.Height-62)/p.Height,(work.Width-32)/p.Width));
   if(!preview&&scale>0&&scale<1)p.LayoutTransform=new ScaleTransform(scale,scale);
   string cli=preview?@"C:\Programs\Codex\codex.exe":String.IsNullOrEmpty(pref.Cli)?Preferences.FindCli():pref.Cli;
   p.Background=new SolidColorBrush(Color.FromRgb(235,244,254));
   var enabled=new[]{preview||pref.Codex,preview||pref.Claude,preview||pref.Gemini};
   bool scan=preview||pref.Scan,reload=pref.GeminiReload;
   Action draw=null;
   draw=delegate{
    p.Children.Clear();
    int d=initial?0:-52;
    Dashboard.DrawLogo(p,this,-1,25,18,54);
    Ui.Text(p,"AI Quota Monitor",91,17,380,22,true);
    Ui.Text(p,T("Verzija","Version")+" 1.0.0 · Beta 3 · WPF",92,49,345,13,false,"Muted");
    if(initial){
     string title=T("Jezik","Language");
     Ui.Text(p,title,483,12,168,13,false,"Muted");
     var lang=Ui.Pick(p,title,new[]{"English","Srpski (latinica)"},locale=="sr"?1:0,481,32,175);
     lang.SelectionChanged+=delegate{
      locale=lang.SelectedIndex==1?"sr":"en";
      if(!preview)lang.Dispatcher.BeginInvoke(new Action(delegate{
       if(w.IsVisible){draw();foreach(UIElement child in p.Children)if(child is ComboBox)child.Focus();}
      }));
     };
     Ui.Text(p,T("Šta želiš da pratiš?","What would you like to track?"),24,88,635,26,true);
     Ui.Text(p,T("Izaberi jedan ili više servisa. Izbor možeš promeniti kasnije.","Choose one or more services. You can change this later."),25,128,630,14,false,"Muted");
    }else Ui.Text(p,T("Servisi","Providers"),25,78,620,22,true);
    var cards=new Border[3];
    var toggles=new ToggleButton[3];
    Action<int,string,int,int> card=(id,name,y,h)=>{
     cards[id]=Ui.Put(p,new Border{CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1),Background=Brushes.White},19,y,642,h);
     Dashboard.DrawLogo(p,this,id,39,y+17,46);
     Ui.Text(p,name,101,y+12,305,19,true);
     if(id>0){
      Ui.Put(p,new Border{CornerRadius=new CornerRadius(6),Background=new SolidColorBrush(Color.FromRgb(255,239,203))},185,y+14,133,24);
      Ui.Text(p,T("Eksperimentalno","Experimental"),185,y+17,133,12,true,"StateLowBrush",TextAlignment.Center);
     }
     var toggle=Ui.Put(p,new ToggleButton{Style=(Style)Ui.Theme["Switch"],IsChecked=enabled[id]},590,y+9,56,36);
     AutomationProperties.SetName(toggle,name);toggles[id]=toggle;
    };
    int a=161+d,b=288+d,g=407+d;
    card(0,"ChatGPT / Codex",a,116);
    Ui.Text(p,T("Koristi postojeću ChatGPT prijavu u Codex CLI.","Uses your existing ChatGPT sign-in in Codex CLI."),101,a+43,537,14,false,"Muted");
    var found=Ui.Text(p,"",101,a+79,186,14,true);
    var review=Ui.Button(p,T("Proveri putanju","Review path"),286,a+69,133,()=>MessageBox.Show(w,cli,"Codex CLI"),false,true);
    Action sync=null;
    Ui.Button(p,T("Promeni…","Change…"),510,a+69,130,delegate{
     var file=new Microsoft.Win32.OpenFileDialog{Filter="Codex CLI|codex.exe"};
     if(file.ShowDialog(w)==true){cli=file.FileName;toggles[0].IsChecked=true;sync();}
    });
    card(1,"Claude",b,108);
    Ui.Text(p,T("Unesi potrošnju ručno ili je očitaj iz Claude Desktop aplikacije.","Enter usage manually or read it from Claude Desktop."),101,b+42,541,14,false,"Muted");
    Func<string,int,bool,CheckBox> option=(name,y,value)=>Ui.Put(p,new CheckBox{Content=name,Style=(Style)Ui.Theme["ExitCheck"],IsChecked=value,FontSize=14},96,y,546,33);
    var desktop=option(T("Očitaj iz Claude Desktop → Settings → Usage","Read from Claude Desktop → Settings → Usage"),b+66,scan);
    desktop.Click+=delegate{scan=desktop.IsChecked==true;};
    card(2,"Gemini",g,142);
    Ui.Text(p,T("Očitaj potrošnju sa stranice Gemini Usage u pregledaču.","Read usage from the Gemini Usage page in your browser."),101,g+43,543,14,false,"Muted");
    var open=Ui.Button(p,T("Otvori Gemini Usage ↗","Open Gemini Usage ↗"),93,g+65,192,delegate{
     try{System.Diagnostics.Process.Start(GeminiWindow.Url);}catch{MessageBox.Show(w,GeminiWindow.Url);}
    },false,true);
    open.HorizontalContentAlignment=HorizontalAlignment.Left;
    var refreshTab=option(T("Osvežavaj na 5 minuta","Refresh every 5 minutes"),g+101,reload);
    refreshTab.Click+=delegate{
     if(refreshTab.IsChecked==true&&MessageBox.Show(w,T("Koristi zaseban prozor sa jednim tabom. Dozvoljavaš osvežavanje Gemini Usage u pozadini na 5 minuta?","Use a dedicated single-tab window. Allow Gemini Usage to reload in the background every 5 minutes?"),"Gemini",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)refreshTab.IsChecked=false;
     reload=refreshTab.IsChecked==true;
    };
    Ui.Text(p,"\uE72E",29,572+d,26,17,false,"Muted").FontFamily=new FontFamily("Segoe MDL2 Assets");
    Ui.Text(p,T("Aplikacija ne šalje poruke modelima. Istorija ostaje na ovom računaru.","The app sends no prompts to models. Usage history stays on this PC."),57,573+d,598,14,false,"Muted");
    Ui.Button(p,L("Odustani"),321,631+d,130,()=>w.Close()).IsCancel=true;
    var saveBtn=Ui.Button(p,initial?T("Pokreni praćenje","Start monitoring"):L("Sačuvaj"),461,631+d,197,delegate{
     if(enabled[0]&&!Preferences.Valid(cli)){MessageBox.Show(w,L("Pronađi zvanični codex.exe ili isključi ChatGPT."));return;}
     if(enabled[0]&&(!pref.Codex||!String.Equals(pref.Cli,cli,StringComparison.OrdinalIgnoreCase))&&
        MessageBox.Show(w,T("Pokretati ovaj program za proveru kvote? Potvrdi samo ako je ovo zvanični Codex CLI.","Run this program for quota checks? Confirm only if this is the official Codex CLI.")+Environment.NewLine+cli,"Codex CLI",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
     var next=new Preferences{Code=pref.Code,Language=locale,Codex=enabled[0],Claude=enabled[1],Scan=enabled[1]&&scan,
      Gemini=enabled[2],GeminiReload=enabled[2]&&reload,History=pref.History,Cli=enabled[0]?cli:""};
     try{WriteJson(config,next);}catch{MessageBox.Show(w,L("Nije moguće sačuvati podešavanja."));return;}
     pref=next;w.DialogResult=true;
    },true);
    saveBtn.IsDefault=true;
    sync=delegate{
     for(int i=0;i<3;i++){
      enabled[i]=toggles[i].IsChecked==true;
      cards[i].BorderBrush=enabled[i]?new SolidColorBrush(Color.FromRgb(132,181,238)):Ui.B("Track");
     }
     bool valid=preview||Preferences.Valid(cli);
     found.Text=valid?T("✓ Codex CLI pronađen","✓ Codex CLI found"):T("Codex CLI nije pronađen","Codex CLI not found");
     found.Foreground=valid?new SolidColorBrush(Color.FromRgb(16,111,65)):Ui.B("Muted");
     review.IsEnabled=cli.Length>0;
     desktop.IsEnabled=enabled[1];refreshTab.IsEnabled=enabled[2];
     desktop.Foreground=Ui.B(enabled[1]?"Ink":"Muted");refreshTab.Foreground=Ui.B(enabled[2]?"Ink":"Muted");
     saveBtn.IsEnabled=enabled[0]||enabled[1]||enabled[2];
    };
    foreach(var toggle in toggles){toggle.Checked+=delegate{sync();};toggle.Unchecked+=delegate{sync();};}
    sync();
    if(preview){
     Ui.Shot(p,initial?"setup":"providers");
     foreach(var toggle in toggles)toggle.IsChecked=false;
     if(saveBtn.IsEnabled||desktop.IsEnabled||refreshTab.IsEnabled)throw new Exception("Empty selection");
     toggles[2].IsChecked=true;
     if(!saveBtn.IsEnabled||!refreshTab.IsEnabled)throw new Exception("Gemini only");
     if(initial)Ui.Shot(p,"setup-gemini-only");
     foreach(var toggle in toggles)toggle.IsChecked=true;
    }
   };
   if(preview){
    foreach(string langCode in new[]{"en","sr"}){locale=langCode;draw();}
    w.Close();return true;
   }
   draw();if(w.ShowDialog()!=true)return false;
   original=pref.Language;
   if(!pref.Gemini&&HasGem)StopGem();
   else if(gw!=null&&autoGem!=pref.GeminiReload){generation++;autoGem=pref.GeminiReload;refreshDue=Now()+300;}
   due=nextCheck=scanDue=0;return true;
  }finally{locale=original;editing=false;}
 }
}
