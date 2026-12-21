using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Threading.Tasks;
using CI=System.Globalization.CultureInfo;

partial class Monitor5 {
 sealed class Reading {
  internal DateTime Time;
  internal string Service;
  internal int Five,Week;
  public string DateLabel{get{return Time.ToString(locale=="sr"?"dd.MM.yyyy. HH:mm:ss":"MMM d, yyyy HH:mm:ss",CI.InvariantCulture);}}
  public string Name{get{return Service=="ChatGPT"?"ChatGPT / Codex":Service;}}
  public string Session{get{return Pct(Five);}}
  public string Seven{get{return Pct(Week);}}
  static int ParsePct(string value){
   int n;
   return value.EndsWith("%") && int.TryParse(value.TrimEnd('%'),NumberStyles.None,CI.InvariantCulture,out n)&&n<=100?n:-1;
  }
  internal static Reading Parse(string line){
   string[] cols=line.Split('\t');DateTime dt;
   if(cols.Length!=4 || !Services.Contains(cols[1]) || !DateTime.TryParseExact(cols[0],"dd.MM.yyyy. HH:mm:ss",CI.InvariantCulture,DateTimeStyles.AllowInnerWhite,out dt))return null;
   int a=ParsePct(cols[2]),b=ParsePct(cols[3]);
   return a<0&&b<0?null:new Reading{Time=dt,Service=cols[1],Five=a,Week=b};
  }
  internal string Csv(){
   return Time.ToString("yyyy-MM-ddTHH:mm:ss",CI.InvariantCulture)+","+Name+","+(Five<0?"":Five.ToString(CI.InvariantCulture))+","+(Week<0?"":Week.ToString(CI.InvariantCulture));
  }
 }
 static readonly string[] Services={"ChatGPT","Claude","Gemini"};
 static int[,] Lowest(IEnumerable<Reading> rows,DateTime start,int days,string[] services){
  var a=new int[days,services.Length];
  for(int d=0;d<days;d++)for(int k=0;k<services.Length;k++)a[d,k]=-1;
  foreach(var row in rows){
   int i=(row.Time.Date-start.Date).Days,k=Array.IndexOf(services,row.Service);
   if(i<0||i>=days||k<0||row.Five<0||row.Five>100)continue;
   if(a[i,k]<0||row.Five<a[i,k])a[i,k]=row.Five;
  }
  return a;
 }
 static List<Reading> ReadRows(DateTime today){
  if(!File.Exists("history.tsv"))return new List<Reading>();
  return File.ReadLines("history.tsv",Encoding.UTF8).Select(Reading.Parse).Where(r=>r!=null && r.Time.Date>=today.AddDays(-29)&&r.Time.Date<=today).Reverse().OrderByDescending(r=>r.Time).ToList();
 }
 static string[] Headers(){return new[]{T("Vreme očitavanja","Reading time"),T("Servis","Service"),T("Preostalo za 5 h","5-hour left"),T("Preostalo nedeljno","Weekly left")};}
 static void ExportRows(string file,IEnumerable<Reading> rows){
  using(var w=new StreamWriter(file,false,new UTF8Encoding(true))){
   w.WriteLine(String.Join(",",Headers()));foreach(var row in rows)w.WriteLine(row.Csv());
  }
 }
 static void HistoryTests(){
  testStage="Daily minimum, local midnight and DST";
  var day=new DateTime(2026,10,25);
  var zone=TimeZoneInfo.FindSystemTimeZoneById("Central Europe Standard Time");
  Func<int,DateTime> local=h=>TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(day.AddHours(h).AddMinutes(30),DateTimeKind.Utc),zone);
  if(local(0).Hour!=2||local(1).Hour!=2)throw new Exception("DST fixture");
  var rows=new[]{new Reading{Time=day.AddSeconds(-1),Five=15,Service="Claude"},
   new Reading{Time=day,Five=80,Service="ChatGPT"},new Reading{Time=local(0),Five=9,Service="ChatGPT"},
   new Reading{Time=local(1),Five=97,Service="ChatGPT"},new Reading{Time=day,Five=35,Service="Claude"},
   new Reading{Time=day.AddDays(1),Five=-1,Service="Gemini"}};
  var m=Lowest(rows,day.AddDays(-1),3,Services);
  if(m[0,1]!=15||m[1,0]!=9||m[1,1]!=35||m[2,2]!=-1||m[2,0]!=-1)throw new Exception("Minimum");
  var sample=Reading.Parse("21.12.2026.  15:04:02\tGemini\t0%\t—");
  if(sample==null||sample.Csv()!="2026-12-21T15:04:02,Gemini,0,")throw new Exception("CSV");
  if(Ui.State(-1,25)!="Unknown"||Ui.State(10,5)!="Critical"||Ui.State(20,20)!="Low"||Ui.State(21,20)!="Healthy")throw new Exception("Palette");
  if(!new Options().Reset||!new Options().Gemini||new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Options>("{\"Reset\":false}").Reset)throw new Exception("Defaults");
 }
 async void History(){
  var today=DateTime.Today;
  try{var rows=await Task.Run(()=>ReadRows(today));if(!IsDisposed)HistoryView(rows,today,7,null);}
  catch{System.Windows.Forms.MessageBox.Show(T("Istorija nije dostupna.","History unavailable."));}
 }
 void HistoryShots(){
  var today=new DateTime(2026,12,21);
  ShowSettings(null,true);
  foreach(int n in new[]{0,1,7,30}){
   var rows=new List<Reading>();
   for(int i=0;i<n;i++)for(int j=0;j<2;j++)for(int k=0;k<3;k++)
    rows.Add(new Reading{Time=today.AddDays(-i).AddHours(17-j*4-k),Service=Services[k],Five=j==0?90-i%20:(i*17+k*41+8)%101,Week=60+i});
   HistoryView(rows,today,n==30?30:7,"history-"+n);
  }
 }
 void HistoryView(List<Reading> all,DateTime today,int initial,string shot){
  int width=940;
  var p=Ui.Panel(width,650);var w=Modal(T("Istorija kvota","Quota history"),p);
  Ui.Text(p,T("Istorija kvota","Quota history"),24,17,285,23,true);
  var period=Ui.Pick(p,T("Period","Period"),new[]{T("7 dana","7 days"),T("30 dana","30 days")},initial==7?0:1,367,16,119);
  var filter=Ui.Pick(p,T("Servis","Service"),new[]{T("Svi servisi","All services"),"ChatGPT / Codex","Claude","Gemini"},0,493,16,243);
  var rows=new List<Reading>();
  var export=Ui.Button(p,T("Izvezi CSV","Export CSV"),750,15,166,()=>{
   var save=new Microsoft.Win32.SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="AI-Quota-Monitor.csv",DefaultExt=".csv"};
   if(save.ShowDialog(w)==true)try{ExportRows(save.FileName,rows);}catch{MessageBox.Show(w,T("Izvoz nije uspeo.","Export failed."));}
  });
  Ui.Put(p,new Border{Background=Brushes.White,BorderBrush=Ui.B("Track"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12)},22,68,896,294);
  Ui.Text(p,T("Najniža preostala petočasovna kvota po danu","Lowest 5-hour quota remaining per day"),40,82,550,18,true);
  var legend=Ui.Text(p,"",535,86,364,13,false,"Muted",TextAlignment.Right);
  for(int k=0;k<=4;k++)Ui.Text(p,(100-25*k)+"%",30,133+k*36,55,12,false,"Muted",TextAlignment.Right);
  var scroll=Ui.Put(p,new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=true},94,109,804,218);
  System.Windows.Automation.AutomationProperties.SetName(scroll,T("Dnevni minimum","Daily minimum"));
  var hint=Ui.Text(p,"",40,332,854,13,false,"Muted");
  var list=Ui.Put(p,new ListView{BorderBrush=Ui.B("Track"),BorderThickness=new Thickness(1),FontSize=14,Foreground=Ui.B("Ink")},22,383,896,245);
  var style=new Style(typeof(ListViewItem));
  style.Setters.Add(new Setter(FrameworkElement.HeightProperty,34.0));
  style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center));
  list.ItemContainerStyle=style;VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);
  ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
  var grid=new GridView{AllowsColumnReorder=false};
  var fields=new[]{"DateLabel","Name","Session","Seven"};
  for(int i=0;i<4;i++){
   var header=new GridViewColumnHeader{Content=Headers()[i],Height=35,Background=Ui.B("Track"),Foreground=Ui.B("Ink"),FontWeight=FontWeights.SemiBold,HorizontalContentAlignment=HorizontalAlignment.Left,Padding=new Thickness(8,0,0,0),Focusable=false};
   grid.Columns.Add(new GridViewColumn{Header=header,DisplayMemberBinding=new System.Windows.Data.Binding(fields[i]),Width=new[]{247,220,194,204}[i]});
  }
  list.View=grid;
  var empty=Ui.Text(p,"",32,394,870,15,false,"Muted",TextAlignment.Center);
  Action update=delegate{
   int days=period.SelectedIndex==0?7:30;
   var start=today.AddDays(1-days);int selected=filter.SelectedIndex;
   rows=all.Where(r=>r.Time.Date>=start && r.Time.Date<=today && (selected<=0 || r.Service==Services[selected-1])).ToList();
   list.ItemsSource=rows;list.Visibility=rows.Count==0?Visibility.Collapsed:Visibility.Visible;
   export.IsEnabled=rows.Count>0;
   empty.Text=rows.Count>0?"":!pref.History&&shot==null?L("Istorija je isključena. Uključi je u Podešavanjima."):T("Nema očitavanja za ovaj izbor.","No readings for this selection.");
   int height=rows.Count==0?64:43+34*Math.Min(rows.Count,7);
   list.Height=height;p.Height=383+height+22;
   string[] services=selected>0?new[]{Services[selected-1]}:Services.Where(n=>rows.Any(r=>r.Service==n)).ToArray();
   var values=Lowest(rows,start,days,services);
   legend.Text=String.Join("     ",services.Select((n,i)=>(i+1)+"  "+(n=="ChatGPT"?"ChatGPT / Codex":n)));
   int step=Math.Max(804/days,Math.Max(54,services.Length*34+10));
   var chart=Ui.Panel(Math.Max(804,days*step),196);int first=-1;
   for(int k=0;k<=4;k++)Ui.Put(chart,new Border{Background=Ui.B("Edge")},0,22+k*36,chart.Width,1);
   for(int i=0;i<days;i++){
    double center=(i+.5)*step;
    Ui.Text(chart,start.AddDays(i).ToString(locale=="sr"?"dd.MM.":"MMM d",CI.InvariantCulture),center-step/2,173,step,12,false,"Muted",TextAlignment.Center);
    bool any=false;
    for(int j=0;j<services.Length;j++){
     int v=values[i,j];double x=center+(j-(services.Length-1)/2.0)*34;
     if(v<0)continue;
     any=true;if(first<0)first=i;
     double h=v*1.44;
     var bar=Ui.Put(chart,new Border{Background=Ui.ColorFor(v,opt.Five),CornerRadius=new CornerRadius(3,3,0,0),ToolTip=services[j]+" · "+v+"%"},x-12,166-h,24,h);
     System.Windows.Automation.AutomationProperties.SetName(bar,(string)bar.ToolTip);
     var number=Ui.Text(chart,v.ToString(CI.InvariantCulture),x-16,146-h,32,12,true,"Ink",TextAlignment.Center);number.Background=Brushes.White;
    }
    if(!any)Ui.Text(chart,"—",center-17,139,34,15,false,"Muted",TextAlignment.Center);
   }
   scroll.Content=chart;scroll.ScrollToRightEnd();
   hint.Text=first<0?T("Nema podataka o petočasovnoj kvoti.","No 5-hour quota readings."):first>0?T("Nema podataka pre ","No data before ")+start.AddDays(first).ToString("dd.MM.",CI.InvariantCulture):T("Minimum zabeleženih vrednosti · redosled traka prati legendu.","Recorded minimum · bars follow the legend from left to right.");
   if(days==30)hint.Text+=T("   Pomeraj grafikon vodoravno.","   Scroll horizontally for all dates.");
  };
  period.SelectionChanged+=delegate{update();};filter.SelectionChanged+=delegate{update();};update();
  w.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape)w.Close();};
  if(shot!=null){Ui.Shot(p,shot);w.Close();}else w.ShowDialog();
 }
}
