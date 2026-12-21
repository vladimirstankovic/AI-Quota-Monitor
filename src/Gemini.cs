using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using A=System.Windows.Automation.AutomationElement;

// Only the explicitly selected browser window is inspected. No credentials or network calls.
internal sealed class GeminiReading {
 internal int Five,Week;
 internal long Reset,Weekly,Read,Updated;
 internal static long Epoch(DateTime local){return (long)(local.ToUniversalTime()-new DateTime(1970,1,1)).TotalSeconds;}
 const string Clock=@"(?:0?[1-9]|1[0-2]):[0-5]\d\s*[ap]m\b";
 static string Unique(string text,string pattern){
  var m=Regex.Matches(text,pattern);
  return m.Count==1?m[0].Groups[1].Value:null;
 }
 internal static GeminiReading Parse(string text,DateTime local){
  string s=Regex.Replace(text.ToLowerInvariant(),@"\s+"," ");
  string[] parts=Regex.Split(s,@"\bcurrent usage\b|\bweekly limit\b");
  if(parts.Length!=3 || !parts[0].Contains("usage limits") || s.IndexOf("current usage")>s.IndexOf("weekly limit"))return null;
  const string pct=@"(?<![\d.,-])(100|[1-9]?\d)\s*%\s*used\b";
  int a,b;
  if(!int.TryParse(Unique(parts[1],pct),out a)||!int.TryParse(Unique(parts[2],pct),out b))return null;
  string time=Unique(parts[1],@"resets at ("+Clock+")");
  string date=Unique(parts[2],@"resets ([a-z]{3} \d{1,2} at "+Clock+")");
  DateTime h,w;
  var ci=CultureInfo.InvariantCulture;
  if(time==null||date==null||!DateTime.TryParseExact(time.Replace(" ",""),"h:mmtt",ci,DateTimeStyles.NoCurrentDateDefault,out h))return null;
  h=local.Date+h.TimeOfDay;
  if(h<=local)h=h.AddDays(1);
  if(!DateTime.TryParseExact(date.Replace(" at "," ").Replace(" am","am").Replace(" pm","pm")+" "+local.Year,"MMM d h:mmtt yyyy",ci,DateTimeStyles.None,out w))return null;
  if(w<=local && local.Month==12 && w.Month==1)w=w.AddYears(1);
  long t=Epoch(local),end=Epoch(h),week=Epoch(w);
  if(end<=t || end>t+18060 || week<=t || week>t+604860)return null;
  long updated=0;
  string age=Unique(s,@"updated (just now|\d{1,3} (?:min|mins|minutes?) ago)\b");
  if(age!=null)updated=t-(age=="just now"?0:int.Parse(age.Split(' ')[0])*60);
  return new GeminiReading{Five=100-a,Week=100-b,Reset=end,Weekly=week,Read=t,Updated=updated};
 }
 internal bool Recent(long t){return t>=Read && t-Read<=105 && Updated>0 && t-Updated<180 && t<Reset && t<Weekly;}
 internal static void Test(){
  var t=new DateTime(2026,12,21,15,22,6);
  const string sample="Usage limits PRO Updated just now Current usage 1% used Resets at 3:42 PM Weekly limit Resets Dec 23 at 9:42 AM 23% used";
  var r=Parse(sample,t);
  if(r==null || r.Five!=99 || r.Week!=77 || r.Reset-r.Read!=1194 || !r.Recent(r.Read) || r.Recent(r.Read+106))throw new Exception("Gemini baseline");
  foreach(string bad in new[]{sample.Replace("1%","101%"),sample.Replace("1%","1% used 2%"),sample.Replace("3:42","2:42"),sample.Replace("Dec 23","Dec 30"),sample.Replace("Weekly limit","")})
   if(Parse(bad,t)!=null)throw new Exception("Gemini ambiguous");
  if(Parse(sample.Replace("just now","8 min ago"),t).Recent(r.Read) || Parse(sample.Replace("just now","unknown"),t).Recent(r.Read))throw new Exception("Gemini age");
  if(Parse(sample.Replace("Dec 23","Jan 2").Replace("3:42 PM","12:42 AM"),new DateTime(2026,12,31,23,52,0))==null)throw new Exception("Gemini rollover");
 }
}
internal sealed class GeminiWindow {
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 internal readonly IntPtr Handle;
 readonly int pid;
 readonly long started;
 internal const string Url="https://gemini.google.com/usage";
 internal GeminiWindow(IntPtr handle){
  Handle=handle;int id;GetWindowThreadProcessId(handle,out id);pid=id;
  using(var p=Process.GetProcessById(pid)){
   if(!Regex.IsMatch(p.ProcessName,"^(chrome|msedge|firefox|brave|opera|vivaldi)$",RegexOptions.IgnoreCase))throw new InvalidOperationException();
   started=p.StartTime.Ticks;
  }
 }
 static bool Outside(A node,A root){
  for(int i=0;i<20 && node!=null;i++){
   if(Automation.Compare(node,root))return true;
   if(node.Current.ControlType==ControlType.Document)return false;
   node=TreeWalker.RawViewWalker.GetParent(node);
  }
  return false;
 }
 static string Value(A n){
  object value;
  return n.TryGetCurrentPattern(ValuePattern.Pattern,out value)?((ValuePattern)value).Current.Value:"";
 }
 static bool Address(A root,A doc){
  string url=Value(doc);
  if(!String.IsNullOrEmpty(url) && url.StartsWith("http",StringComparison.OrdinalIgnoreCase))return url==Url;
  foreach(A edit in root.FindAll(TreeScope.Descendants,new PropertyCondition(A.ControlTypeProperty,ControlType.Edit))){
   if(edit.Current.IsOffscreen || edit.Current.IsPassword || edit.Current.HasKeyboardFocus || !Outside(edit,root))continue;
   if(!Regex.IsMatch(edit.Current.AutomationId+" "+edit.Current.Name,"urlbar|address|location bar|adresna|adresa",RegexOptions.IgnoreCase))continue;
   string v=Value(edit);
   if(v==Url || v=="gemini.google.com/usage")return true;
  }
  return false;
 }
 internal GeminiReading Read(bool refresh,Func<bool> permitted,out bool invoked){
  invoked=false;
  int id;GetWindowThreadProcessId(Handle,out id);
  if(pid!=id || IsIconic(Handle))return null;
  using(var p=Process.GetProcessById(pid))if(p.StartTime.Ticks!=started)return null;
  A root=A.FromHandle(Handle);
  var visible=new PropertyCondition(A.IsOffscreenProperty,false);
  var docs=root.FindAll(TreeScope.Descendants,new AndCondition(visible,new PropertyCondition(A.ControlTypeProperty,ControlType.Document)));
  if(docs.Count!=1 || !Address(root,docs[0]))return null;
  A doc=docs[0];
  var nodes=doc.FindAll(TreeScope.Descendants,Condition.TrueCondition);
  if(nodes.Count>1500)return null;
  string last="";var buf=new StringBuilder();
  foreach(A node in nodes){
   var c=node.Current;
   if(c.IsPassword || c.ControlType==ControlType.Edit)continue;
   string n=(c.Name??"").Trim();
   if(n.Length>450 || n==last || !Regex.IsMatch(n,@"usage limits|current usage|weekly limit|updated |resets |%|^used$|^\d{1,3}$|^\d{1,2}:\d{2}|^at |^am$|^pm$",RegexOptions.IgnoreCase))continue;
   buf.Append(" ").Append(n);last=n;
  }
  var reading=GeminiReading.Parse(buf.ToString(),DateTime.Now);
  if(reading==null || !Address(root,doc))return null;
  if(!refresh || GetForegroundWindow()==Handle)return reading;
  var tabs=root.FindAll(TreeScope.Descendants,new PropertyCondition(A.ControlTypeProperty,ControlType.TabItem));
  if(tabs.Count!=1 || !Outside(tabs[0],root))return reading;
  foreach(A btn in root.FindAll(TreeScope.Descendants,new AndCondition(visible,new PropertyCondition(A.ControlTypeProperty,ControlType.Button)))){
   if(!Regex.IsMatch(btn.Current.Name??"", @"^(reload|refresh)( this| current)?( page| tab)?( \(ctrl\+r\))?$|^ponovo učitaj( stranicu)?$|^osveži$",RegexOptions.IgnoreCase)||!Outside(btn,root))continue;
   object action;
   if(btn.TryGetCurrentPattern(InvokePattern.Pattern,out action) && Address(root,doc) && GetForegroundWindow()!=Handle && permitted()){
    ((InvokePattern)action).Invoke();invoked=true;
   }
   break;
  }
  return reading;
 }
}
