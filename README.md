**Beta 3 experimental branch** · After configuring Codex or Claude, open Settings → Providers → Gemini → Save & configure → Connect window. Select a dedicated non-minimized single-tab browser window on https://gemini.google.com/usage in English. Keep it on that page. Reads run every minute. Optional five-minute reload uses the browser toolbar only in the background when recognized. Disable it before reusing the window. A requested reload does not confirm server freshness. Source time is approximate. No Gemini alerts or history. Reconnect after restart. The public download below is the earlier release.

<div align="center">
<img src="src/Brand.svg" width="82" alt="">

# AI Quota Monitor

**See how much of your AI quota remains and when it resets.**

Windows 10/11 x64 · English / Srpski · MIT · v1.0.0-beta.1

[Download](https://github.com/vladimirstankovic/AI-Quota-Monitor/releases/tag/v1.0.0-beta.1) · [Windows builds](https://github.com/vladimirstankovic/AI-Quota-Monitor/actions/workflows/windows.yml) · [Srpski](docs/START.txt) · [Privacy](PRIVACY.md) · [Beta notes](docs/BETA-1.md) · [FAQ](docs/FAQ.md)
</div>

![Windows dashboard showing ChatGPT and Claude quotas](docs/dashboard.png)

*Windows build, version 1.0.0 beta 1. The two percentages belong to separate services.*

## Try the beta

This is a testing build. The installer and executable are **unsigned**. Windows may show an unknown publisher warning. See the [code signing policy](CODE_SIGNING.md). The SignPath Foundation did not accept the free code signing application yet because the project is new, so releases stay unsigned for now. Check the source and file hashes before running anything. Keep Windows security protections enabled.

1. Open the [v1.0.0-beta.1 release](https://github.com/vladimirstankovic/AI-Quota-Monitor/releases/tag/v1.0.0-beta.1) and download the package you want under Assets. No GitHub account is needed. Also download `SHA256SUMS.txt` to verify the files.
2. Pick **one** package below. Close any running monitor using **Exit** before upgrading. Clicking × normally leaves it running.
3. Choose your language and services. Confirm the full path to your trusted Codex CLI if prompted. Neither Python nor a separate API key is required.

| Package | Best for | How to start |
| --- | --- | --- |
| Portable ZIP | Trying the app without installing | Extract into a new writable folder and run AIQuotaMonitor.exe. Keep portable.flag beside it. |
| Setup EXE | Regular use on one Windows account | Run the installer as a standard user. Review desktop and sign-in shortcuts. |

Requires .NET Framework 4.8. Use an existing provider account for live readings. The monitor does not install provider software or send prompts.

## What the numbers mean

The ring shows the percentage **remaining** in the five-hour window. The bar shows the weekly balance. The timer counts down to a reported reset in local time. A timer reaching zero does not confirm a new allowance. Missing data is shown as a dash.

| Service | How it works | Limitations |
| --- | --- | --- |
| ChatGPT / Codex | Checks the Codex limit bucket via the local Codex App Server about once a minute. Sign in to the official CLI with ChatGPT. [Where is codex.exe?](docs/FAQ.md#where-is-codexexe-chatgpt--codex-setup) | This is not a token counter. Other ChatGPT limits may differ by plan. |
| Claude Desktop | Optional Windows accessibility scan of the open English **Settings → Usage** screen. | Experimental. Closed, stale or translated screens can prevent updates. |
| Claude manual | Choose **••• → Paste usage** and paste just the English usage section from Current session through This week. | A snapshot only. No Claude CLI required. |

## Keep the countdown in view

![Compact Windows view](docs/mini.png)

- Select **Mini view** to pin the timer above other applications. Drag the header to move it.
- Use **Notifications** to set advance reminders and low-balance thresholds. Test delivery before relying on alerts. They require recent readings and valid reset times. In the [Beta 2 development build](docs/BETA-2.md), Claude readings expire after two minutes without a successful read. An unchanged Desktop screen can still be stale upstream.
- Enable local history to see recorded changes. The seven-day chart uses each day's last recorded five-hour balance. Gaps mean no stored reading.
- Click the version label to open **About**. The system theme follows the main window background only. Dark mode is not included.

## Frequently asked questions

**Does this start a new five-hour session?** No. Monitoring only reads available quota information. It never submits a model request, purchases credits or uses a saved reset.

**Where are my data and settings?** Installed copies use `%LOCALAPPDATA%\AIQuotaMonitorPreview\Data`. Portable copies use the adjacent `Data` folder. Files are unencrypted. See [privacy details](PRIVACY.md) before sharing screenshots or changing accounts.

**How do I remove it?** Exit the app. Uninstall the installed version in Windows Settings → Apps, or delete the extracted portable folder. To remove retained data, delete only the monitor's own Data folder after backing up any history you wish to keep.

## Verify or build

From PowerShell in the folder with the downloaded files, compare the file hashes against SHA256SUMS.txt.

```powershell
Get-FileHash -Algorithm SHA256 -Path .\*.exe, .\*.zip
Get-Content .\SHA256SUMS.txt
```

A matching hash from the same archive checks file integrity, not publisher identity. For a local build, review the source and run `Test-Portable.cmd` from a fresh checkout. It compiles the application, runs offline tests and opens the portable build. To build the installer, install Inno Setup 6 and run `.\build.ps1 -Installer` with Windows PowerShell 5.1. See the [manual checklist](tests/MANUAL.md).

## Feedback and license

[Report a bug](https://github.com/vladimirstankovic/ai-quota-monitor/issues) with the app version, Windows build, display scaling and redacted reproduction steps. See [security reporting](SECURITY.md) for sensitive issues.

© 2026 Vladimir Stanković · [MIT License](LICENSE). Independent project, unaffiliated with OpenAI or Anthropic. Product names and marks belong to their respective owners.
