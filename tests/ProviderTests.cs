using System;
using System.IO;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Monitor5 {
 static void ProviderTests(){
  testStage="Provider isolation";
  Preferences p=new Preferences();
  if(p.Codex || p.Claude || p.Scan || p.History || Preferences.Valid(""))throw new Exception("Defaults");
  long t=Now();
  D b=new D{{"primary",new D{{"windowDurationMins",10080},{"usedPercent",24}}},
    {"secondary",new D{{"windowDurationMins",300},{"usedPercent",0},{"resetsAt",t+18000}}}};
  D r=new D{{"rateLimitsByLimitId",new D{{"codex",b}}}};
  Snapshot a=Parse(r,t);
  if(a.week!=76 || a.h!=100 || a.allowed!=null)throw new Exception("Bucket order");
  b.Remove("primary");
  if(Parse(r,t).week!=-1)throw new Exception("Missing weekly window");
  foreach(int invalid in new[]{-1,101}){
   ((D)b["secondary"])["usedPercent"]=invalid;
   try{Parse(r,t);throw new Exception("Invalid percent");}catch(InvalidDataException){}
  }
  using(Monitor5 f=new Monitor5(false,true)){
   f.pref.Codex=false;f.pref.Claude=true;f.pref.Scan=false;
   f.Poll();
   if(f.busy || f.scanning || f.s.error!="")throw new Exception("Claude only");
   f.pref.Claude=false;f.pref.Codex=true;f.s.paused=true;
   f.Poll();
   if(f.busy || f.scanning)throw new Exception("Pause");
   f.Record(false,88,98,t);
   if(File.Exists("history.tsv"))throw new Exception("History opt-out");
   f.tray.Dispose();
  }
 }
}
