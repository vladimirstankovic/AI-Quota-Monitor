using System.Collections.Generic;
using System.Globalization;
partial class Monitor5 {
 static string locale=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="sr"?"sr":"en";
 static readonly Dictionary<string,string> English=new Dictionary<string,string>{
  {"Jezik i servisi","Language and providers"},
  {"AI Quota Monitor  •  Izbor servisa","AI Quota Monitor  •  Choose providers"},
  {"ChatGPT / Codex   •   prijava preko ChatGPT pretplate","ChatGPT / Codex   •   sign in with your ChatGPT subscription"},
  {"Pronađi CLI","Browse…"},
  {"Claude   •   eksperimentalno, ručni unos ili Desktop","Claude   •   experimental, manual input or Desktop"},
  {"Očitavaj otvoreni Claude Desktop → Settings → Usage","Read the open Claude Desktop → Settings → Usage screen"},
  {"Čuvaj lokalnu istoriju promena procenata","Save quota changes locally"},
  {"Odaberi jedan ili oba servisa. Proveri putanju do svog zvaničnog codex.exe pre uključivanja. Aplikacija ne instalira CLI i ne šalje poruke modelima.","Select one or both providers. Verify the path to your official codex.exe before enabling it. This app does not install the CLI or send model prompts."},
  {"Sačuvaj","Save"},
  {"Odustani","Cancel"},
  {"Sačekaj završetak provere i pokušaj ponovo.","Wait for the current check to finish, then try again."},
  {"Odaberi bar jedan servis.","Select at least one provider."},
  {"Pronađi zvanični codex.exe ili isključi ChatGPT.","Choose the official codex.exe or turn off ChatGPT."},
  {"Nije moguće sačuvati podešavanja.","Could not save settings."},
  {"Čeka se obnova","Waiting for reset"},
  {"Danas","Today"},
  {"Sutra","Tomorrow"},
  {" u "," at "},
  {"Pauzirano","Paused"},
  {"Čekam podatke","Waiting for data"},
  {"Poslednje poznato","Last known"},
  {"Čeka prvu poruku","Awaiting first prompt"},
  {"Ograničeno","Limited"},
  {"Očitano","Read"},
  {"Ažurno","Up to date"},
  {"preostalo","remaining"},
  {" preostalo"," left"},
  {"5 sati  ·  do obnove","5-hour limit  ·  resets in"},
  {"7 dana","7 days"},
  {"Otvori Claude Desktop → Settings → Usage","Open Claude Desktop → Settings → Usage"},
  {"Ručni unos • tri tačke → Unesi tekst","Manual input • three dots → Paste usage"},
  {"  ·  promena u ","  ·  changed at "},
  {"Provera u ","Checked at "},
  {"   ·   Pretplata ","   ·   Plan "},
  {"dostupna","available"},
  {"ograničena","limited"},
  {"Praćenje je pauzirano","Monitoring paused"},
  {"Samo praćenje  ·  bez slanja poruka modelima","Monitoring only  ·  no model prompts"},
  {"Proveravam otvoreni Usage…","Reading the Usage screen…"},
  {"Proširi","Expand"},
  {"Mini prikaz","Mini view"},
  {"Nastavi","Resume"},
  {"Pauziraj","Pause"},
  {"Obaveštenja · NE","Alerts · Off"},
  {"Obaveštenja · DA","Alerts · On"},
  {"Otkači","Unpin"},
  {"Zakači","Pin"},
  {"Istorija promena kvota","Quota history"},
  {"Vreme promene","Change time"},
  {"Servis","Provider"},
  {"5 h preostalo","5 h left"},
  {"7 d preostalo","7 d left"},
  {"Još nema promena kvota.","No quota changes yet."},
  {"Istorija je isključena. Uključi je u Podešavanjima.","History is off. Enable it in Settings."},
  {"Istorija","History"},
  {"Podešavanja","Settings"},
  {"Otvori dnevnik","Open log"},
  {"Osveži aktivne servise","Refresh active providers"},
  {"Mini prikaz uvek na vrhu","Keep mini view on top"},
  {"Izađi","Exit"},
  {"Otvori ChatGPT Usage","Open ChatGPT Usage"},
  {"Očitaj sada","Read now"},
  {"Uključi očitavanje Desktopa u Podešavanjima.","Enable Desktop reading in Settings."},
  {"Unesi tekst","Paste usage"},
  {"Otvori Usage na vebu","Open Usage in browser"},
  {"Claude • očitavanje i ručni unos","Claude • refresh and manual input"},
  {"Claude opcije","Claude options"},
  {"Claude • meni sa tri tačke za unos","Claude • use the three-dot menu to enter usage"},
  {"Desktop nedostupan • koristi Unesi tekst","Desktop unavailable • use Paste usage"},
  {"Prvo nastavi praćenje.","Resume monitoring first."},
  {"Nalepi deo Usage od Current session do procenta za This week","Paste Usage from Current session through the This week percentage"},
  {"Učitaj","Import"},
  {"Nedostaju oznake, procenti ili vreme obnove.","Missing labels, percentages or reset time."},
  {"Ručni unos","Manual entry"},
  {"Upis nije uspeo.","Could not save."},
  {"Nečitljivi podaci • proveri dnevnik","Unreadable data • check the log"},
  {"Oko ","About "},
  {" min do obnove prema poslednjem podatku."," min to reset based on last known data."},
  {"Obnova za oko ","Reset in about "},
  {" min. Preostalo je "," min. Remaining "},
  {"Proveri ChatGPT prijavu","Check ChatGPT sign-in"},
  {"Proveri putanju do CLI-ja","Check the CLI path"},
  {"Proveri CLI i mrežu","Check CLI and network"},
  {"Greška upisa","Write error"},
  {"Otvori","Open"},
  {"Nema dozvole za lokalni upis.","Cannot write to the local data directory."},
  {"Monitor već radi. Otvori ga preko ikone pored sata.","Already running. Open the monitor from the system tray."},
  {"Usage je otvoren • proveri tekst","Usage is open • check the text"},
  {"Pročitano iz Claude Desktopa","Read from Claude Desktop"},
 };
 static string L(string key){
  string value;
  return locale=="en" && key!=null && English.TryGetValue(key,out value)?value:key;
 }
 void ApplyLanguage(){
  locale=pref.Language=="sr"?"sr":"en";
  history.Text=L("Istorija");settings.Text=L("Podešavanja");
  actions.Items[0].Text=L("Očitaj sada");
  actions.Items[1].Text=L("Unesi tekst");
  actions.Items[2].Text=L("Otvori Usage na vebu");
  tips.SetToolTip(left,L("Otvori ChatGPT Usage"));left.AccessibleName=L("Otvori ChatGPT Usage");
  tips.SetToolTip(right,L("Claude • očitavanje i ručni unos"));right.AccessibleName=L("Claude opcije");
  actions.Items[4].Text=T("Detalji očitavanja","Reading details");
  if(tray.ContextMenu!=null){
   tray.ContextMenu.MenuItems[0].Text=L("Otvori");
   tray.ContextMenu.MenuItems[1].Text=L("Izađi");
   tray.ContextMenu.MenuItems[2].Text=T("O aplikaciji","About");
  }
  SwitchMode(small);
 }
}
