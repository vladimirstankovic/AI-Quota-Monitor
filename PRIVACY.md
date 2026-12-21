# Data and privacy

Provider choices are explicit. The monitor invokes the selected local Codex CLI in app-server mode for account and limit reads. The CLI communicates with its provider under its own configuration. The monitor checks sign-in type and handles account replies in memory. It does not copy authentication files, store account replies or send prompts. Review the executable path before enabling Codex.

Experimental Windows UI Automation reads accessible labels in Claude windows while searching for English usage fields. Only enable this if you agree to that local inspection. The parser stores numeric percentages, reset times, idle state and the source label. Manual input is parsed locally. External usage links open in your default browser.

Preferences include your local executable path. Local files can also contain quota state, reminder timestamps, rotating diagnostic logs and optional percentage history. Files are unencrypted. They may outlive a sign-out or account change. Stop the app and remove its Data folder before changing accounts or sharing a computer. Do not share logs, Data, screenshots or the entire working directory without reviewing them.

The installed profile uses %LOCALAPPDATA%\AIQuotaMonitorPreview\Data. The portable build uses Data next to the executable. Disabling history does not erase earlier records. There is no custom telemetry endpoint.

## Local records

- preferences.json contains language, service choices, the Codex path and history consent.
- options.json contains alert rules, window position and appearance options.
- state.json contains quota readings, alert markers and pause state. usage.json holds parsed Claude readings.
- history.tsv is optional. Turning history off stops new records but leaves earlier entries on disk. The app trims this file when it grows beyond its size threshold.
- activity.log and its rotated copy contain timestamps and short operational messages. Windows may keep delivered notifications separately.

Even with history off, recent readings and alert state persist so the monitor can avoid duplicate reminders. No user data belongs in release packages. Portable users should choose a private local folder and avoid shared or synced folders. The app does not verify Codex publisher identity or guarantee that a local path is free of redirects.

Beta 2 keeps deduplication timestamps in notification-state.json. Optional --claude-status parses status line input locally and writes only quota percentages, reset times and the reading timestamp to claude-code-limits.json. Disable the external hook to stop writing even when the viewer is paused or closed.

Gemini is opt-in. The service and reload preferences are saved locally. The browser connection lasts for one session. The next supported browser window selected is checked locally via Windows UI Automation. Use a dedicated single-tab window. The monitor checks the document or address bar and processes accessibility labels on the English Gemini Usage page. No Gemini data is written to history. Separate optional browser reload invokes the browser toolbar when checks pass. That normal reload contacts Google. Do not navigate that window while connected. Disconnect from the Gemini card or exit to stop.
