# Windows acceptance checklist

All rows require verification on a Windows machine. Use a fresh standard user with no earlier monitor installed.

| Scenario | Expected |
| --- | --- |
| Cancel first run | No polling, no tray process |
| Claude only, scan off | Manual input works without installing either CLI |
| Codex only | No Claude UI scan and no Claude reminders |
| Both, one offline | Remaining provider still works; stale values marked |
| Invalid Codex path | Clear validation, no executable launched |
| Reopen settings | Preferences preserved, services can be switched |
| History disabled | No new history rows |
| Tray, mini view, 125% and 150% DPI | Controls readable and no overlapping fields |
| Sleep / resume | Refresh and no duplicate reminder |
| Clean install twice and uninstall | One app, shortcuts removed, data retained |
| Existing private 4.x build | Old folder and task unchanged |

Verify the portable archive contains no Data files. Compare current percentages and local reset times to each service. Report only redacted diagnostics.

## Beta release checks

- Confirm both CLI approval buttons work and that declining never launches the selected executable.
- Verify first install and upgrade from Alpha 5 with the sign-in option on and off.
- Test X, tray exit, Escape and Enter in the confirmation prompt.
- Test sound on and off, Windows notification policy, quiet hours, and alerts after manual clock changes.
- Verify stale Claude readings and expired five-hour windows cannot generate fresh quota claims.
- Check retained files and remove the test profile after testing.

Beta 2: On Windows 10/11 test 100–200% scaling, move all dialogs and both layouts across monitors in both languages. Check clipping, taskbar, resume, repeated identical reads, unavailable Desktop, disabled Code input, and one alert across a restart.
