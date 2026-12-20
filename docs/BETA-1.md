# AI Quota Monitor v1.0.0-beta.1

A Windows beta for people who want to see remaining AI allowances and reset times without leaving their desktop.

## Included

- Full and pinned mini views in English and Serbian Latin.
- Codex App Server quota reads using your existing ChatGPT sign-in.
- Experimental Claude Desktop readings or local manual entry.
- Configurable reminders, weekly thresholds and optional local history.

## Choose a download

- AI-Quota-Monitor-1.0.0-beta.1-portable-x64.zip for a new folder without installation.
- AI-Quota-Monitor-1.0.0-beta.1-setup-x64.exe for a per-user installation.
- SHA256SUMS.txt for integrity checks.

Both builds are unsigned. Windows may warn about an unknown publisher. Do not disable security protections. See [verification](../README.md#verify-or-build).

## Upgrading

Use Exit from the old monitor before installing. The installed beta retains the preview data directory. Keep a backup before testing upgrades. Extract portable builds separately and do not import someone else's Data folder. Do not run an older prototype alongside the beta.

## Known limitations

- No live quota guarantee. The app shows the provider data available to it and never starts a new window.
- Claude Desktop needs an accessible English Usage page. Unchanged readings may become stale and suppress reminders.
- Local history and configuration are unencrypted. Clear the monitor's own data when switching accounts.
- System appearance support is partial. The beta has no dark mode.
- Windows notification delivery, live account matching and high-DPI behavior require field testing.

Please report your version, Windows build, language, scaling and steps to reproduce. Remove all account details. Use [private reporting](../SECURITY.md) for security issues.
