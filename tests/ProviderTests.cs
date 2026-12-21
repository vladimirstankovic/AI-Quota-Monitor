using System;
using System.IO;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Monitor5 {
 static void StabilityTests(){
  testStage="Claude snapshots and persistent alerts";
  long t=Now();
  D d=QuotaOnly(new D{{"private","discard"},{"rate_limits",new D{
    {"five_hour",new D{{"used_percentage",20},{"resets_at",t+3600}}},
    {"seven_day",new D{{"used_percentage",101},{"resets_at",t+30000}}}}}},t);
  if(d.Count!=2 || Num(d["five"])!=80)throw new Exception("Quota filter");
  File.Delete(journal);File.Delete("usage.json");
  try{
   using(Monitor5 f=new Monitor5(false,true)){
    f.StoreUsage(d,"Claude Desktop",t-300);f.Claude();
    if(f.seen!=t-300 || File.Exists(journal))throw new Exception("Stale");
    f.StoreUsage(new D{{"five",80},{"fiveEnd",t+3600}},"Claude Desktop",t-1);f.Claude();
    if(f.seen!=t-1 || f.changed!=t-300 || f.confirmed!=0)throw new Exception("Unchanged reading");
   }
   var saved=LoadJournal(journal,new Dictionary<string,long>());
   if(saved["Cseen"]!=t+3600 || Evaluate(new Options{Reset=true},saved,true,100,90,t+21601,0,t+3601,t+3601,false).Count!=1)throw new Exception("Restart");
   File.WriteAllText(journal,"{}");
   using(Monitor5 f=new Monitor5(false,true)){
    if(!f.s.paused || !f.s.muted)throw new Exception("Corrupt state");
   }
  }finally{File.Delete(journal);File.Delete("usage.json");}
 }
 static void ProviderTests(){
  StabilityTests();
  testStage="Provider isolation";
  Preferences p=new Preferences();
  if(p.Codex || p.Claude || p.Scan || p.History || Preferences.Valid(""))throw new Exception("Defaults");
  foreach(string path in new[]{@"codex.exe",@"C:codex.exe",@"\codex.exe",@"\\host\share\codex.exe",@"C:\folder\..\codex.exe",@"C:\test\other.exe","C:\\bad\\\0codex.exe"})
   if(Preferences.LocalPath(path))throw new Exception("Rejected CLI path accepted");
  if(!Preferences.LocalPath(Path.Combine(Path.GetPathRoot(Environment.SystemDirectory),"codex.exe")))throw new Exception("Local path");
  long t=Now();
  testStage="Notification thresholds, stale data, reset, and restart";
  var o=new Options{Reset=true};
  var marks=new Dictionary<string,long>();
  if(Evaluate(o,marks,false,10,10,t+600,t+9000,t,t,true).Count!=0 ||
     Evaluate(o,marks,true,10,10,t+600,t+9000,t-121,t,false).Count!=0 ||
     Evaluate(o,marks,false,11,11,t+601,t+9000,t,t,false).Count!=0 ||
     Evaluate(o,marks,false,10,10,t+600,t+9000,t,t,false).Count!=3)throw new Exception("Boundary");
  var json=new System.Web.Script.Serialization.JavaScriptSerializer();
  marks=json.Deserialize<Dictionary<string,long>>(json.Serialize(marks));
  if(Evaluate(o,marks,false,10,10,t+600,t+9000,t,t,false).Count!=0 ||
     Evaluate(o,marks,false,100,10,t+18600,t+9000,t+602,t+602,false).Count!=1)throw new Exception("Deduplication");
  o.Claude=false;
  if(Evaluate(o,marks,true,10,10,t+600,t+9000,t,t,false).Count!=0)throw new Exception("Provider disabled");
  o.Claude=true;
  if(Evaluate(o,marks,true,10,10,t+600,t+9000,t,t,false).Count!=3 ||
     Evaluate(o,marks,true,10,10,t+630,t+9030,t,t,false).Count!=0)throw new Exception("Claude drift");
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
