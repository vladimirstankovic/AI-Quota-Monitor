# AI Quota Monitor 1.0.0-beta.2

Development build. Test the portable package separately with the previous monitor closed. No automatic prompts. Windows may warn about unsigned binaries.

- Claude → Reading details separates attempts, local reads and changes. A local read never proves that the server refreshed the screen. Alerts can reflect old screen content.
- Optional Claude Code integration. Enable Claude Code in the Claude menu and pass the JSON from your Claude Code statusLine command to the absolute path of AIQuotaMonitor.exe with argument --claude-status via stdin. Example for an existing bash status line using a portable copy in C:/Tools/Monitor, before consuming stdin, use `tee >("C:/Tools/Monitor/AIQuotaMonitor.exe" --claude-status >/dev/null) | your_existing_command` replacing the final command with your current reader. Keep your existing configuration backed up. No automatic setup. Missing rate_limits means no update. Disable the hook separately to stop writes.
- Notification markers persist across restarts. Invalid marker files pause and mute the app. Close the app, back up and rename notification-state.json in Data, then restart and review settings. Recovery can repeat alerts.
- DPI-aware dashboard and dialogs. Please test moving between monitors.

## Srpski

U meniju Claude otvori Detalji očitavanja. Isti procenat može biti ponovo očitan sa starog ekrana. Potvrda servera ostaje prazna. Claude Code je opcioni izvor koji zahteva posebno povezivanje statusne linije opisano iznad. Samo uključivanje u meniju ne pokreće Claude Code. Za probu koristi prenosivu verziju u zasebnom folderu.
