**English**  ·  [简体中文](README.zh-CN.md)

# SkydiveClash <img src="assets/Skydive.png" alt="Skydive" align="right" width="88" height="88">

Start Skydive through Clash Verge on Windows. The launcher sets a local proxy just long enough to open Skydive, then removes the settings it added.

**[Download the English app for Windows x64 ↓](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SkydiveClash.exe)** &nbsp; · &nbsp; [Release notes](https://github.com/MaxEnergy666/SkydiveClash/releases/latest) &nbsp; · &nbsp; [SHA-256 checksums](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SHA256SUMS.txt)

One portable executable. No installer, administrator access or background service required by the launcher.

## When to use it

ChatGPT works through your Windows proxy, but Skydive opens and never answers a typed message. Voice may also get stuck on “Starting voice…”. This [Windows issue report](https://github.com/openai/codex/issues/69450) describes the same symptoms.

Use SkydiveClash if you already have Clash Verge and want to keep its virtual network adapter (TUN) off. You can start Skydive without keeping a separate traffic forwarding tool running or leaving permanent proxy variables on your account.

## Quick start

1. **Check Skydive access.** Sign in to the ChatGPT desktop app for Windows. Make sure [Skydive is available in your sidebar](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows). This launcher cannot enable it for an ineligible account.
2. **Check Clash Verge.** Use a working profile and an HTTP-capable mixed port. The default here is `7897`. If Clash Verge is installed in its standard location, the launcher can start it for you.
3. **Quit any existing Skydive session** from the Windows taskbar. You can leave ChatGPT open.
4. **Run [SkydiveClash.exe](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SkydiveClash.exe)** and wait for Skydive to open. Ask a short question by text or voice. Keep Clash Verge running while you use Skydive.

For later launches, pin the downloaded file to Start or create a desktop shortcut. **Use that shortcut each time you start a new Skydive session.** The original ChatGPT sidebar button and the built-in Windows shortcut still open Skydive directly.

If your mixed port is `8080`, append `--port 8080` to the shortcut target. The same option works in PowerShell.

```powershell
.\SkydiveClash.exe --port 8080
```

## What changes on your PC

| Stage | What the launcher does |
| --- | --- |
| Before launch | Checks that the Clash Verge core owns the selected local port and responds to HTTP. Leaves conflicting proxy values untouched and stops. |
| During startup | Sets missing user-level `HTTP_PROXY` and `HTTPS_PROXY` values to `http://127.0.0.1:7897` or your selected port. Asks Windows to open the registered Skydive app. |
| Once Skydive starts | Removes the values it added if they still match. Checks for a connection from Skydive itself to Clash and exits. |
| If startup fails | Tries to undo changes immediately. A short-lived helper retries cleanup if the launcher exits unexpectedly or takes too long. |

> [!IMPORTANT]
> These temporary settings apply to your Windows user. Other apps opened during this brief window may inherit the proxy until they exit. The launcher leaves Windows system proxy settings, TUN settings and your Clash profile unchanged.

For crash recovery, the launcher creates a temporary shortcut in your Windows Startup folder. It runs only the cleanup command at the next sign-in if an interruption leaves it behind. Normal cleanup removes the shortcut. Keep the executable in place until cleanup finishes.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Skydive is already open | Fully quit Skydive, then open the launcher. An existing session keeps its original settings. |
| Clash Verge is unavailable | Confirm the mixed port and the running `verge-mihomo.exe` core. If you use a custom install location, start Clash Verge yourself. |
| Skydive opens but no connection is detected | Check `%LOCALAPPDATA%\SkydiveClash\launch.log`. A local connection confirms routing to Clash, but your profile still determines how the request reaches ChatGPT. |
| Startup was interrupted | Run `.\SkydiveClash.exe --recover` from the same location to retry cleanup without starting Skydive. |

The launcher targets 64-bit Windows with .NET Framework 4.8. Release executables are unsigned. You can compare the downloaded file with the [published checksums](https://github.com/MaxEnergy666/SkydiveClash/releases/latest/download/SHA256SUMS.txt) or build it yourself.

## Build and test

Run this from the repository root in Windows PowerShell with .NET Framework 4.8 installed.

```powershell
.\build.ps1 -Test
```

The script builds both languages, tests proxy restoration and connection detection in isolation, and puts the executables and checksums in `dist\`. To remove the tool, let cleanup finish, then delete the executable and any shortcuts you created. You can also remove the local log folder.

SkydiveClash is an independent community project. It is unaffiliated with OpenAI and Clash Verge.
