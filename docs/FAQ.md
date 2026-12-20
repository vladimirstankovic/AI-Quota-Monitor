# FAQ

## Where is `codex.exe`? (ChatGPT / Codex setup)

The ChatGPT / Codex card needs the full path to the official Codex CLI executable. Select it with **Browse...** on that card. The app only reads the Codex limit information. It does not start sessions or send prompts.

### 1. Check whether it is already on your PATH

In PowerShell:

```powershell
Get-Command codex -All | Select-Object Source
```

If this prints a path ending in `codex.exe`, use that file. A `codex.cmd` or `codex.ps1` file is only a launcher and will not work. Continue with step 2.

### 2. Search the usual install locations

```powershell
Get-ChildItem "$env:USERPROFILE\.vscode\extensions","$env:LOCALAPPDATA","$env:USERPROFILE\.codex","$env:USERPROFILE\.local" -Recurse -Filter codex.exe -ErrorAction SilentlyContinue | Select-Object -First 10 FullName
```

The search can take a minute. Typical results:

| Location | What it is | Use it? |
| --- | --- | --- |
| `%LOCALAPPDATA%\OpenAI\Codex\bin\<version-folder>\codex.exe` | Main executable installed with the Codex app | **Yes** |
| `%USERPROFILE%\.local\bin\codex.exe` or `%USERPROFILE%\.codex\bin\codex.exe` | Checked automatically by the monitor | Yes |
| `%APPDATA%\npm\node_modules\@openai\codex\...\codex.exe` | Installed with npm | Yes |
| `%USERPROFILE%\.codex\.sandbox-bin\codex.exe` | Sandbox helper | No |
| `%USERPROFILE%\.codex\plugins\...\codex.exe` | Plugin app server | No |

The `<version-folder>` name changes when Codex updates. If the monitor stops reading ChatGPT limits after an update, repeat the search and select the new `codex.exe`.

### 3. If nothing is found

Codex CLI is not installed. Install [Node.js LTS](https://nodejs.org), reopen PowerShell, then run:

```powershell
npm i -g @openai/codex
codex login
```

Sign in with your ChatGPT account when prompted. Then search for `codex.exe` again as in step 2.

### 4. Only use a trusted executable

Select only an executable from the official OpenAI install location or from a package you installed yourself. Do not select a `codex.exe` from an unknown download or a shared folder. See [SECURITY.md](../SECURITY.md).

## I do not use ChatGPT / Codex

Turn off the **ChatGPT / Codex** switch in the app. The Claude card works without any CLI and uses the optional Claude Desktop reading or manual paste.

## The ChatGPT / Codex card shows no data

- Confirm you are signed in to Codex with your ChatGPT account (`codex login`).
- Re-select `codex.exe` if Codex was updated.
- Click **Refresh** on the card.
- Missing data is shown as a dash. The app never starts a new five-hour window to get a reading.
