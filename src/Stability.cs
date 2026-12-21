using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Monitor5 {
 const string journal="notification-state.json", bridge="claude-code-limits.json";
 long attempted,changed,confirmed,codeStamp;
 bool readFailed;
 static long Seconds(D data,string key){
  object raw=Val(data,key);
  return raw==null?0:Num(raw);
 }
 static D QuotaOnly(D input,long now){
  D limits=Val(input,"rate_limits") as D,output=new D();
  foreach(string k in new[]{"five_hour","seven_day"}){
   D section=Val(limits,k) as D;
   object value=Val(section,"used_percentage");
   if(!(value is int || value is long || value is double || value is decimal))continue;
   double used=Convert.ToDouble(value);
   long reset=Seconds(section,"resets_at");
   bool five=k=="five_hour";
   if(Double.IsNaN(used)||used<0||used>100||reset<=now||reset>now+(five?18300:605100))continue;
   string field=five?"five":"week";
   output[field]=100-(int)Math.Round(used,MidpointRounding.AwayFromZero);
   output[field+"End"]=reset;
  }
  return output;
 }
 static int StatusInput(){
  try{
   char[] buffer=new char[65537];
   int count=Console.In.ReadBlock(buffer,0,buffer.Length);
   if(count==0 || count>=buffer.Length)return 0;
   D clean=QuotaOnly(new JavaScriptSerializer{RecursionLimit=24}.Deserialize<D>(new string(buffer,0,count)),Now());
   if(clean.Count==0)return 0;
   clean["read"]=Now();
   WriteJson(bridge,clean);
   Console.WriteLine("Claude "+(clean.ContainsKey("five")?clean["five"]+"%":"—")+" / "+(clean.ContainsKey("week")?clean["week"]+"%":"—"));
   return 0;
  }catch{return 1;}
 }
 bool FromCode(long t){
  if(!pref.Code || !File.Exists(bridge))return false;
  try{
   if(new FileInfo(bridge).Length>2048)return false;
   D obj=new JavaScriptSerializer().Deserialize<D>(File.ReadAllText(bridge));
   long stamp=Seconds(obj,"read");
   if(stamp<=0 || stamp>t || t-stamp>120 || stamp<seen)return false;
   if(codeStamp==stamp && source=="Claude Code")return true;
   obj.Remove("read");
   if(!obj.ContainsKey("five")&&!obj.ContainsKey("week"))return false;
   foreach(string key in obj.Keys)if(key!="five" && key!="week" && key!="fiveEnd" && key!="weekEnd")return false;
   StoreUsage(obj,"Claude Code",stamp);codeStamp=stamp;return true;
  }catch{return false;}
 }
 static bool SameValues(D old,D current){
  foreach(string key in new[]{"five","week","fiveEnd","weekEnd","idle"})
   if(!String.Equals(Convert.ToString(Val(old,key)),Convert.ToString(Val(current,key)),StringComparison.Ordinal))return false;
  return true;
 }
 void StoreUsage(D d,string from,long stamp=0){
  if(stamp==0)stamp=Now();
  if(stamp<seen)return;
  D old=null;
  try{if(File.Exists("usage.json"))old=new JavaScriptSerializer().Deserialize<D>(File.ReadAllText("usage.json"));}catch{}
  bool same=old!=null && SameValues(old,d);
  long prior=same?Seconds(old,"change"):0;
  d["source"]=from;
  d["read"]=stamp;
  d["change"]=prior>0 && prior<=stamp?prior:stamp;
  // None of the local sources proves a provider-side refresh.
  d["confirmed"]=0;
  WriteJson("usage.json",d);
  attempted=stamp;readFailed=false;nextCheck=0;
 }
 string ReadDetails(){
  return T("Izvor","Source")+" · "+source+Environment.NewLine+
   T("Pokušaj","Attempt")+" · "+Stamp(attempted)+Environment.NewLine+
   T("Očitano","Read")+" · "+Stamp(seen)+Environment.NewLine+
   T("Promena","Change")+" · "+Stamp(changed)+Environment.NewLine+
   T("Potvrda servera","Server confirmation")+" · "+Stamp(confirmed);
 }
 static Dictionary<string,long> LoadJournal(string file,Dictionary<string,long> fallback){
  if(!File.Exists(file))return new Dictionary<string,long>(fallback);
  var marks=new JavaScriptSerializer().Deserialize<Dictionary<string,long>>(File.ReadAllText(file));
  if(marks==null || marks.Count==0)throw new InvalidDataException();
  foreach(var pair in marks)if(pair.Value<0 || pair.Value>Now()+605100)throw new InvalidDataException();
  return marks;
 }
 static bool UpdateJournal(string file,Dictionary<string,long> before,Dictionary<string,long> after){
  if(before.Count==after.Count){
   bool same=true;
   foreach(var item in after){long prior;if(!before.TryGetValue(item.Key,out prior)||prior!=item.Value){same=false;break;}}
   if(same)return false;
  }
  WriteJson(file,after);return true;
 }
 void CheckLimits(bool c){
  var next=new Dictionary<string,long>(s.events);
  long t=Now();
  bool estimate=c && (source!="Claude Code" || confirmed==0);
  var list=Evaluate(opt,next,c,c?cf:s.h,c?week:s.week,c?end:s.reset,c?we:s.weekReset,c?seen:s.checkedAt,t,s.paused||s.muted||(c?readFailed:!String.IsNullOrEmpty(s.error)));
  try{
   if(UpdateJournal(journal,s.events,next))s.events=next;
  }catch{Log("Cannot persist notification state");s.paused=true;Save();return;}
  if(list.Count==0)return;
  Save();
  if(!s.paused)Notify(c?(estimate?T("Claude · lokalno očitavanje","Claude · local reading"):"Claude"):"ChatGPT / Codex",String.Join("  ",list));
 }
}
