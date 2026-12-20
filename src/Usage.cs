using System;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

static class Usage {
 static readonly Regex pct=new Regex(@"(?<![\d.])(100|[0-9]{1,2})\s*%");
 static readonly Regex clock=new Regex(@"\b([01]?\d|2[0-3]):([0-5]\d)\s*(AM|PM)?\b",RegexOptions.IgnoreCase);
 static long Epoch(DateTime d){return (long)(d.ToUniversalTime()-new DateTime(1970,1,1)).TotalSeconds;}
 static DateTime Reset(string block,DateTime now,bool week){
  Match m=clock.Match(block);
  if(!m.Success || !block.Contains("reset"))return DateTime.MinValue;
  int h=int.Parse(m.Groups[1].Value),min=int.Parse(m.Groups[2].Value);
  string tag=m.Groups[3].Value.ToLowerInvariant();
  if(tag!=""){if(h==0 || h>12)return DateTime.MinValue;h=h%12+(tag=="pm"?12:0);}
  DateTime r=now.Date.AddHours(h).AddMinutes(min);
  if(week){
   int day=Array.FindIndex(CultureInfo.InvariantCulture.DateTimeFormat.DayNames,x=>block.Contains(x.ToLowerInvariant()));
   if(day<0)return DateTime.MinValue;
   r=r.AddDays((day-(int)now.DayOfWeek+7)%7);
   if(r<=now)return DateTime.MinValue;
  }else{
   if(r<=now)r=r.AddDays(1);
   if(r>now.AddMinutes(301))return DateTime.MinValue;
  }
  return r;
 }
 public static D Parse(string raw,DateTime now){
  D d=new D();
  if(String.IsNullOrWhiteSpace(raw)||raw.Length>32000)return d;
  string text=Regex.Replace(raw.ToLowerInvariant(),@"\s+"," ");
  int i=text.IndexOf("current session",StringComparison.Ordinal);
  int k=text.IndexOf("this week",StringComparison.Ordinal);
  if(i<0||k<=i||k-i>450)return d;
  string a=text.Substring(i,k-i);
  string b=Regex.Split(text.Substring(k),@"usage we|claude duet|limit resets|usage credits|extra usage")[0];
  if(b.Length>450)b=b.Substring(0,450);
  foreach(bool week in new[]{false,true}){
   string block=week?b:a;
   MatchCollection ms=pct.Matches(block);
   if(ms.Count!=1)continue;
   int left=100-int.Parse(ms[0].Groups[1].Value);
   if(!week && left==100 && block.Contains("starts with your first message")){d["idle"]=true;continue;}
   DateTime r=Reset(block,now,week);
   if(r==DateTime.MinValue)continue;
   string key=week?"week":"five";
   d[key]=left;d[key+"End"]=Epoch(r);
  }
  return d;
 }
 static AutomationElement Named(AutomationElement parent,string name){
  return parent.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,name,PropertyConditionFlags.IgnoreCase));
 }
 public static D Scan(out string status){
  status="Otvori Claude Desktop → Settings → Usage";
  foreach(Process p in Process.GetProcessesByName("Claude")){
   using(p){
    if(p.MainWindowHandle==IntPtr.Zero)continue;
    AutomationElement win=AutomationElement.FromHandle(p.MainWindowHandle);
    if(win==null)continue;
    AutomationElement a=Named(win,"Current session");
    if(a==null || Named(win,"This week")==null)continue;
    status="Usage je otvoren • proveri tekst";
    AutomationElement scope=a;
    for(int n=0;n<9;n++){
     scope=TreeWalker.ControlViewWalker.GetParent(scope);
     if(scope==null || Automation.Compare(scope,AutomationElement.RootElement))break;
     if(Named(scope,"This week")==null)continue;
     var fields=scope.FindAll(TreeScope.Descendants,new OrCondition(
      new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text),
      new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
      new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Header),
      new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ProgressBar)));
     List<string> parts=new List<string>();
     foreach(AutomationElement field in fields){
      string s=field.Current.Name;
      if(String.IsNullOrWhiteSpace(s) || s.Length>220)continue;
      if(Regex.IsMatch(s,@"^(usage we|claude duet|limit resets|usage credits)",RegexOptions.IgnoreCase))break;
      if(!Regex.IsMatch(s,@"current session|this week|resets|starts with|^\s*\d{1,3}\s*%|\d:\d\d",RegexOptions.IgnoreCase))continue;
      if(parts.Count==0 || parts[parts.Count-1]!=s)parts.Add(s);
     }
     D result=Parse(String.Join(" ",parts),DateTime.Now);
     if(result.Count>0){status="Pročitano iz Claude Desktopa";return result;}
     break;
    }
   }
  }
  return new D();
 }
 public static void Test(){
  DateTime t=new DateTime(2026,12,20,15,34,0);
  D d=Parse("Current session Resets at 8:10 PM Now: 24 min of 5 hr 3% This week Resets Tuesday 11:00 AM 21% Usage we cover 40%",t);
  if(d.Count!=4 || (int)d["five"]!=97 || (int)d["week"]!=79 || (long)d["fiveEnd"]!=Epoch(t.Date.AddHours(20).AddMinutes(10)))throw new Exception("Active session");
  if(Parse("Current session Starts with your first message 0% This week Resets Tuesday 11:00 AM 21%",t).Count!=3)throw new Exception("Idle session");
  if(Parse("Current session Resets at 2:00 PM 70% This week 55%",t).Count!=0)throw new Exception("Expired session");
  if(Parse("Current session Resets at 01:05 4% This week 10%",t.Date.AddHours(23)).Count!=2)throw new Exception("Midnight crossing");
 }
}
