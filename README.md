# AI Quota Monitor

Windows desktop preview · 1.0.0-alpha.5 · English and Serbian (Latin) interface

Check remaining five-hour and weekly allowances, compare reset times and keep a small window on top. The monitor never sends a prompt to start a session. This independent project is unaffiliated with OpenAI and Anthropic.

**Status** — Source preview. Check the latest Windows workflow for build and clean-machine test results. No public installer is published. Do not distribute the development folder as a ready-to-run release.

## Choose your providers

| Provider | Input | Limitations |
| --- | --- | --- |
| ChatGPT / Codex | Locally installed Codex CLI with ChatGPT sign-in | Reads the Codex bucket returned by the App Server. Shared limits depend on the plan. |
| Claude | Paste the English Usage section manually | The saved snapshot does not refresh itself. |
| Claude Desktop (experimental) | Explicit opt-in to Windows UI Automation | Requires the English Usage screen to be open and accessible. A UI change can break detection. |

You can enable either service or both. Missing data is shown as a dash. An expired countdown does not confirm that an allowance has renewed. Compare stale values with the official usage view. No model key or Python runtime is required. This alpha does not import the prototype's CLI status-line bridge.

## Test from source on Windows

1. Use Windows 10 or 11 x64 with Windows PowerShell 5.1 and .NET Framework 4.8, including WPF assemblies. Extract the complete archive into a new writable folder.
2. Review and run **Test-Portable.cmd** as a standard user. This builds locally, runs offline tests and opens a separate preview. Close the preview before building again.
3. Pick a language on first launch or change it under Settings → Language and providers. Check the selected Codex executable path before enabling it. For Claude-only mode leave Codex unchecked. Local history and Desktop scanning are off by default.
4. Exit from the tray menu. Delete the extracted test directory to remove the portable preview and its data. Keep any history you want first.

The preview has a separate mutex and data directory from the previous personal build. Close that build during testing to avoid duplicate status reads and reminders.

[Uputstvo na srpskom](docs/START.txt) · [Privacy](PRIVACY.md) · [Test matrix](tests/MANUAL.md)

## Build and package

Run Windows PowerShell from the repository root. Run `./build.ps1` to build the portable package. For the installer use `./build.ps1 -Installer` with Inno Setup 6 on PATH or in its standard installation folder. Outputs go to **dist**. The build never includes the portable Data directory.

The Windows workflow builds on push, pull request or manual dispatch. It uploads a portable ZIP, per-user installer and SHA-256 file as workflow artifacts after smoke testing. No release or remote publication is automatic. Use a disposable Windows machine to verify sign-in, refresh and uninstall before tagging a release.

## Before public release

Choose licensing and copyright ownership, review brand graphics, run Windows tests, verify the experimental provider, and evaluate signing the installer. No open-source license has been granted yet. Keep the repository private until those decisions are made.

## Alpha 5

Use Notifications to test Windows alerts or set reminder time and separate five-hour and weekly thresholds. Alerts require a recent reading with a valid reset time. Claude Desktop reads the visible Usage text and cannot guarantee the page itself was refreshed. Reset alerts require an observed transition between periods. Windows notification settings may suppress banners or sounds.

History is optional. The chart shows the last recorded five-hour percentage per day, not total usage. General settings control sign-in startup (installed copy only), close behavior, pinning and history. System theme follows the Windows control background on the main dashboard only. No dark mode. Click the version label for About.
