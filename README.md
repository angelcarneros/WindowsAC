# WindowsAC

Clean, speed up and protect your privacy on Windows 11.
**Every change can be undone.**

> The interface is in **English**, with **Spanish** available (switch it in the top-right corner).
>
> 🤖 **Made entirely with [Claude](https://claude.ai)** (Anthropic's AI), using Claude Code: the code, the design and the docs.

## Features

- 🧹 **Cleanup**: removes temp files, browser caches, Windows Update downloads and GPU shader caches. Shows the size before deleting.
- 🔒 **Privacy**: turns off telemetry, ads, Copilot, Recall, and the AI features in Edge, Chrome, Paint and Notepad.
- ⚡ **Performance**: fewer animations, Game Mode, priority for games and faster startup.
- 🎨 **Personalization**: left-aligned taskbar, classic context menu, file extensions, dark theme…
- 📦 **Apps**: removes preinstalled apps you don't use (they can be reinstalled).
- 🚀 **Startup and tasks**: choose what runs when your PC starts.
- 🛠️ **Repair Windows**: DISM and SFC in one click.
- 📊 **Dashboard**: scans your PC and tells you what to improve.

## Safe by design

- Nothing changes until you click **Apply changes**, and you see a summary first.
- A **restore point** is created before the first change.
- Every toggle can be **switched off to go back to how it was**.
- A **simulation mode** lets you try everything without touching your system.
- Every action is recorded in the **History**.

## Download

1. Download `WindowsAC.zip` from [Releases](../../releases/latest) and unzip it.
2. To try it safely, open **«Try without changing anything (simulation).cmd»** (simulation mode).
3. To use it for real, open **`WindowsAC.exe`** and accept the administrator prompt.

> If Windows shows "Windows protected your PC", click **More info → Run anyway**.
> The app is not digitally signed.

Requirements: 64-bit Windows 10 or 11. Nothing to install.

## Build

With the [.NET SDK](https://dotnet.microsoft.com/download) 8 or later:

```powershell
dotnet build -c Release
```

## More information

Every tweak, how undo works and the caveats are in the **[full guide](GUIDE.md)**. Also available [in Spanish](GUIA.md).

---

Built with C# and WinForms, entirely by [Claude](https://claude.ai) with Claude Code. Use at your own risk: create a restore point and try simulation mode first.
