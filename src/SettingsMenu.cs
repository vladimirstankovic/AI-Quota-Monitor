using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Collections.Generic;
using B=System.Windows.Controls.Button;

partial class Monitor5 {
 void RefreshAll(){
  if(s.paused)return;
  due=scanDue=nextCheck=gemDue=0;Poll();
 }
 void ChangeLanguage(){
  var p=Ui.Panel(370,162);
  var w=Modal(T("Jezik","Language"),p);
  var choose=Ui.Pick(p,T("Jezik","Language"),new[]{"English","Srpski (latinica)"},locale=="sr"?1:0,22,21,326);
  Ui.Button(p,L("Odustani"),105,96,116,()=>w.Close()).IsCancel=true;
  Ui.Button(p,L("Sačuvaj"),229,96,120,()=>{
   string before=pref.Language;
   try{pref.Language=choose.SelectedIndex==1?"sr":"en";WriteJson(config,pref);}
   catch{pref.Language=before;System.Windows.Forms.MessageBox.Show(L("Nije moguće sačuvati podešavanja."));return;}
   ApplyLanguage();w.Close();
  },true).IsDefault=true;
  w.ShowDialog();
 }
 void ShowSettings(B anchor,bool preview=false){
  var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=anchor,Placement=anchor==null?PlacementMode.MousePoint:PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true};
  var p=Ui.Panel(294,280);p.Background=Brushes.Transparent;
  var card=Ui.Put(p,new Border{CornerRadius=new CornerRadius(10),Background=Brushes.White,BorderBrush=Ui.B("Track"),BorderThickness=new Thickness(1)},9,7,276,264);
  card.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=11,ShadowDepth=2,Opacity=.23};
  var buttons=new List<B>();
  int y=12;
  Action<string,string,Action> add=(title,icon,click)=>{
   var b=Ui.Button(p,title,14,y,266,delegate{popup.IsOpen=false;click();},false,true);
   b.Height=32;b.HorizontalContentAlignment=HorizontalAlignment.Left;
   var row=new StackPanel{Orientation=Orientation.Horizontal};
   row.Children.Add(new TextBlock{Text=icon,FontFamily=new FontFamily("Segoe MDL2 Assets"),Width=35,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
   row.Children.Add(new TextBlock{Text=title});b.Content=row;
   System.Windows.Automation.AutomationProperties.SetName(b,title);
   int i=buttons.Count;
   b.PreviewKeyDown+=delegate(object o,KeyEventArgs e){
    if(e.Key==Key.Escape){popup.IsOpen=false;e.Handled=true;}
    if(e.Key==Key.Up||e.Key==Key.Down){buttons[(i+buttons.Count+(e.Key==Key.Up?-1:1))%buttons.Count].Focus();e.Handled=true;}
   };
   buttons.Add(b);y+=32;
  };
  Action divider=()=>{Ui.Put(p,new Border{Background=Ui.B("Track")},23,y+6,248,1);y+=14;};
  add(T("Opšta podešavanja","General settings"),"\uE713",()=>General());
  add(T("Servisi","Providers"),"\uE8F1",()=>{if(Configure()){ApplyLanguage();Poll();}});
  add(T("Jezik","Language"),"\uE774",ChangeLanguage);
  add(T("Obaveštenja","Notifications"),"\uEA8F",()=>Alerts());
  divider();
  add(L("Mini prikaz uvek na vrhu"),pinned?"\uE73E":"",()=>commands[pin](pin,EventArgs.Empty));
  divider();
  add(L("Otvori dnevnik"),"\uE8A5",()=>{
   try{if(!File.Exists(log))Log("Open log");Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+log+"\"");}
   catch{System.Windows.Forms.MessageBox.Show(T("Dnevnik nije dostupan.","Log unavailable."));}
  });
  add(T("O aplikaciji","About"),"\uE946",()=>About());
  KeyboardNavigation.SetTabNavigation(p,KeyboardNavigationMode.Cycle);
  if(preview){Ui.Shot(p,"settings-menu");return;}
  popup.Child=p;
  popup.Opened+=delegate{buttons[0].Focus();};
  popup.Closed+=delegate{if(anchor!=null)anchor.Focus();};
  popup.IsOpen=true;
 }
}
