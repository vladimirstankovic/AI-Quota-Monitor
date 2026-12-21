using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
partial class Monitor5 {
 void PreviewTest(){
  string previous=locale;
  if(NeedsExitPrompt(true,false,true)||NeedsExitPrompt(false,true,false)||!NeedsExitPrompt(false,true,true)||!NeedsExitPrompt(false,false,false))throw new Exception("Exit conditions");
  var serializer=new System.Web.Script.Serialization.JavaScriptSerializer();
  var restored=serializer.Deserialize<Options>("{}");
  if(restored.SkipExitConfirmation)throw new Exception("Default ask");
  foreach(bool skip in new[]{true,false}){restored.SkipExitConfirmation=skip;restored=serializer.Deserialize<Options>(serializer.Serialize(restored));if(restored.SkipExitConfirmation!=skip)throw new Exception("Exit preference");}
  testStage="Clear isolated history without changing the preference";
  string oldDir=Environment.CurrentDirectory;
  string temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
  bool previousHistory=pref.History;
  try{
   Environment.CurrentDirectory=temp;
   pref.History=true;
   if(HasHistory())throw new Exception("History should be empty");
   Record(false,40,89,Now());
   if(!HasHistory())throw new Exception("Missing history");
   ClearHistory();
   if(HasHistory()||!pref.History)throw new Exception("Clear history");
   Record(false,40,89,Now());
   if(!HasHistory())throw new Exception("History did not resume");
   ClearHistory();
  }finally{
   Environment.CurrentDirectory=oldDir;
   pref.History=previousHistory;
   Directory.Delete(temp,true);
  }
  testStage="Dialog previews";
  Directory.CreateDirectory("previews");
  Render();
  Image beforePause=pause.Image,beforeMute=mute.Image;
  s.paused=s.muted=true;Render();
  if(pause.Image==beforePause || mute.Image==beforeMute)throw new Exception("Toolbar state icons");
  s.paused=s.muted=false;Render();
  foreach(Button item in new[]{pause,mute,history,settings,leave}){
   Bitmap icon=item.Image as Bitmap;
   if(icon==null || item.TextImageRelation!=TextImageRelation.ImageBeforeText)throw new Exception("Missing icon "+item.Text);
   int pixels=0;
   for(int y=0;y<icon.Height;y++)for(int x=0;x<icon.Width;x++)if(icon.GetPixel(x,y).A>100)pixels++;
   if(pixels<30)throw new Exception("Empty icon "+item.Text);
  }
  if(!Configure(true))throw new Exception("Setup preview");
  source="Claude Desktop";info="Pročitano iz Claude Desktopa";s.allowed=true;
  foreach(string language in new[]{"sr","en"}){
   foreach(string mode in new[]{"both","claude","codex"}){
    foreach(bool extra in new[]{false,true}){
    gem=extra?new GeminiReading{Five=76,Week=75,Reset=Now()+1200,Weekly=Now()+120000,Read=Now(),Updated=Now()}:null;
    pref.Language=language;pref.Codex=mode!="claude";pref.Claude=mode!="codex";
    ApplyLanguage();
    if(!extra && mode=="both"){if(!Configure(true,true))throw new Exception("Providers preview");
     Alerts(true);HistoryShots();General(true);About(true);
     foreach(bool hasTray in new[]{false,true})foreach(bool check in new[]{false,true})Confirm(true,true,hasTray,check);}
    foreach(bool mini in new[]{false,true}){
     string label=language+"-"+mode+(mini?"-mini":"-full");
     if(extra)label+="-gemini";testStage=label;
     SwitchMode(mini);
     if(settings.Text!=(language=="sr"?"Podešavanja":"Settings"))throw new Exception("Language");
     List<Button> shown=new List<Button>();
     if(mini)shown.AddRange(new[]{pin,hideMini});
     else{
      shown.AddRange(new[]{pause,mute,history,settings,leave});
      if(pref.Claude)shown.AddRange(new[]{right,readNow});
      if(pref.Codex)shown.AddRange(new[]{left,refresh});
     }
     shown.Add(compact);
     new Dashboard(this).Preview(label);
     if(extra && mode=="both" && !mini){
      var oldFive=opt.Five;var oldH=s.h;
      opt.Five=20;s.h=10;gem.Five=17;new Dashboard(this).Preview(label+"-states");
      opt.Five=oldFive;s.h=oldH;gem.Five=76;
      s.paused=true;new Dashboard(this).Preview(label+"-paused");s.paused=false;
     }
     foreach(int dpi in new[]{96,120,144,168,192}){
      foreach(Size screen in new[]{new Size(1366,728),new Size(2560,1400)}){
       testArea=null;Adjust(96);
       Size basis=mini?new Size(420,single?103:145):(single?new Size(505,541):new Size(992,498));
       basis.Height+=Extra;
       float simulated=Fit(basis,new Rectangle(Point.Empty,screen),dpi);
       foreach(Button btn in shown)if(!Scaled(new Rectangle(Point.Empty,basis),simulated).Contains(Scaled(btn.Bounds,simulated)))throw new Exception("Simulated bounds "+btn.Text);
       testArea=new Rectangle(Point.Empty,screen);Adjust(dpi);
       if(ClientSize.Width>screen.Width || ClientSize.Height>screen.Height)throw new Exception("Work area");
       foreach(Button item in shown){
        if(!ClientRectangle.Contains(item.Bounds))throw new Exception("Scaled bounds "+item.Text+" "+item.Bounds+" client "+ClientRectangle+" dpi "+dpi+" zoom "+zoom+" area "+screen);
        foreach(Button other in shown)if(other!=item && item.Bounds.IntersectsWith(other.Bounds))throw new Exception("Scaled overlap "+item.Text);
       }
      }
     }
     testArea=null;Adjust(96);
     using(Bitmap b=new Bitmap(ClientSize.Width,ClientSize.Height)){
      using(Graphics g=Graphics.FromImage(b)){
       g.Clear(BackColor);
       OnPaint(new PaintEventArgs(g,ClientRectangle));
       foreach(Button button in shown){
        if(!ClientRectangle.Contains(button.Bounds))throw new Exception("Bounds "+button.Text);
        foreach(Button other in shown)
         if(other!=button && button.Bounds.IntersectsWith(other.Bounds))throw new Exception("Overlap "+button.Text);
        using(Bitmap buffer=new Bitmap(button.Width,button.Height)){
         button.DrawToBitmap(buffer,new Rectangle(Point.Empty,button.Size));
         g.DrawImageUnscaled(buffer,button.Location);
        }
       }
      }
      b.Save(Path.Combine("previews",label+".png"),ImageFormat.Png);
     }
    }
   }
  }
  }
  gem=null;
  var baseline=pref;
  foreach(string code in new[]{"sr","en"}){
   pref=serializer.Deserialize<Preferences>(serializer.Serialize(new Preferences{Gemini=true,Language=code}));
   if(!pref.Gemini||pref.Codex||pref.Claude||pref.GeminiReload)throw new Exception("Gemini-only restart");
   ApplyLanguage();SwitchMode(false);new Dashboard(this).Preview(code+"-gemini-disconnected");
  }
  pref=baseline;pref.Codex=pref.Claude=true;pref.Language=previous;ApplyLanguage();
 }
}
