# WindowsAC: full guide

A desktop tool to **clean, optimize and protect your privacy on Windows 11**, built around one rule:
**every change can be undone**. It is written from scratch in C# (WinForms, .NET) and uses a dark purple theme.

> The app's interface is in Spanish. Section and button names below are given in English, with the Spanish label
> in brackets where it helps you find them. A Spanish version of this guide is in [GUIA.md](GUIA.md).

WindowsAC always asks for administrator rights when it opens. It needs them to change HKLM, services,
scheduled tasks, DISM and SFC.

🤖 Made entirely with [Claude](https://claude.ai) (Anthropic's AI) using Claude Code.

---

## What it does

The sidebar has four groups.

### General

| Section | What it shows |
|---|---|
| **Dashboard** (*Panel*) | The home page. Four figures: free space on C:, cleanable space, memory and tweaks applied. The big **«Iniciar análisis del sistema»** (*Start system scan*) button measures temp files and checks the registry, leftover program folders, startup programs and tweaks. It then gives a **score from 0 to 100** and a checklist with «Revisar →» (*Review*) links to the right section. It also shows your PC details (Windows, CPU, GPU, memory, uptime), the progress of each tweak category and four **quick actions**: Full privacy, Optimize performance, Free up space and Repair Windows. |

### Cleanup

| Section | What it does | Can it be undone? |
|---|---|---|
| **Cleanup** (*Limpieza*) | Measures and deletes the following, showing the size before deleting: <ul><li>user and Windows temp files</li><li>Chrome, Edge, Brave, Vivaldi, Opera and Firefox caches</li><li>Windows Update downloads</li><li>shader caches (DirectX, NVIDIA, AMD, Intel)</li><li>error reports</li><li>thumbnails and the Recycle Bin</li></ul> | No, because these are temporary files that get recreated. The Recycle Bin is unticked by default. |
| **Leftover folders** (*Restos de programas*) | Finds empty folders and folders of uninstalled programs in Program Files, ProgramData and AppData. | Yes. Nothing is deleted: folders go to a **quarantine** and can be restored with one click. |
| **Windows Registry** (*Registro de Windows*) | Finds orphaned entries: <ul><li>uninstall entries for programs that no longer exist</li><li>app paths and shared DLLs</li><li>installer folders</li><li>Explorer caches</li><li>broken startup entries</li></ul> It never touches anything inside `C:\Windows`. | Yes. Keys are exported to `.reg` before deleting, and can be restored from «Copias de seguridad» (*Backups*). |
| **Apps** (*Aplicaciones*) | Removes preinstalled apps. It recognizes about 60 Microsoft apps (News, MSN, Solitaire, Clipchamp, Paint 3D, old Mail, Copilot…) and about 40 third-party ones (Candy Crush, TikTok, Netflix, Disney+, Spotify, McAfee…). It also lists desktop programs and opens their uninstaller. | Store apps, yes: they are removed for your user only and can be reinstalled from «Apps quitadas» (*Removed apps*). Desktop programs, no: their own uninstaller is used. |

### Optimization: 67 reversible toggles

All four pages work the same way:

- **Cards by group**, in two or three columns depending on the window width.
- **«Selección rápida ▾»** (*Quick select*): recommended, everything, or untick everything.
- **«Limpiar selección»** (*Clear selection*): back to how it was.
- **«Volver a detectar»** (*Detect again*): rereads the real state of the PC.
- **Search box**: ignores case and accents; with 3 letters or fewer it matches the start of words.
- **Bottom bar**: shows pending changes and the **«Aplicar cambios»** (*Apply changes*) button.

| Section | Groups and tweaks |
|---|---|
| **Privacy** (*Privacidad*, 27) | <ul><li>*Telemetry and diagnostics*: DiagTrack, CEIP tasks, feedback prompts, error reporting, .NET/PowerShell and NVIDIA telemetry</li><li>*Ads and suggested content*: advertising ID, tips and suggested apps, lock screen tips, Bing in search, Settings home page, notifications</li><li>*Artificial intelligence*: Copilot, Recall, Click to Do, AI in Edge, Chrome, Paint and Notepad</li><li>*Location, activity and permissions*: activity history, typing and speech data, cloud clipboard, app permissions, location, Find my device</li><li>*Browsers*: Edge data collection, Edge ads and news</li></ul> |
| **Performance** (*Rendimiento*, 12) | <ul><li>*Visual effects*: animations, transparency, faster menus</li><li>*Startup and background*: startup delay, background apps, faster closing of hung apps</li><li>*Games and multimedia*: Game DVR, Game Mode, hardware-accelerated GPU scheduling, multimedia priority</li><li>*Power and disk*: High performance power plan, NTFS last-access timestamp</li></ul> |
| **System** (*Sistema*, 13) | <ul><li>*Windows Update*: P2P delivery, no automatic restart, no preview features, no companion apps, no drivers</li><li>*Storage and memory*: Storage Sense, automatic paging file, hibernation</li><li>*Startup, security and drivers*: fast startup, automatic BitLocker encryption, NVIDIA update tasks</li><li>*Keyboard and mouse*: mouse acceleration, Sticky Keys shortcut</li></ul> |
| **Personalization** (*Personalización*, 15) | <ul><li>*File Explorer*: open in «This PC», file extensions, hidden files, hide «Home» and «Gallery», classic context menu</li><li>*Taskbar*: left alignment, search as icon, hide Task View, Widgets, «End task», last active click, never combine buttons</li><li>*Start menu*: hide «Recommended»</li><li>*Appearance*: dark theme</li></ul> |

Several tweaks, especially the AI, taskbar, Explorer and Windows Update ones, are inspired by the feature list of the
open-source project Win11Debloat. They are rewritten from scratch and all of them can be undone. When a tweak needs
Explorer to restart, WindowsAC offers to do it at the end.

### Tools

| Section | What it does | Can it be undone? |
|---|---|---|
| **Startup programs** (*Programas de inicio*) | Turns on and off what opens when you sign in, the same way Task Manager does (`StartupApproved` keys). | Yes, with the opposite button. |
| **Scheduled tasks** (*Tareas programadas*) | Lists, searches, enables and disables tasks. Microsoft tasks are hidden by default. | Yes, with the opposite button. |
| **Repair Windows** (*Reparar Windows*) | `DISM /RestoreHealth` + `sfc /scannow` with live output and a Cancel button. It can also clean up old components (WinSxS) and flush the DNS cache. | Not applicable: these repair, they don't change settings. |
| **History** (*Historial*) | Everything done (or simulated), with date and time. | — |

### How undo works for toggles

1. The first time you **apply** a tweak, WindowsAC saves the exact previous state of everything it touches
   (registry value, service start type, task state, power plan…) in
   `Desktop\Backups WindowsAC\copias\<tweak>.txt`.
2. When you **switch it off**, it restores that exact state and deletes the backup. If the tweak created new keys,
   it only removes the ones left empty.
3. If there is no backup (for example, because the setting was already like that, set by hand or by another tool),
   it goes back to the **Windows defaults**.

A toggle that is on means «tweak applied». WindowsAC **detects on startup** what is already configured, so settings you
already had appear switched on and are left untouched. A pending change is shown in amber, and nothing is changed until
you click **«Aplicar cambios»**, which shows a summary first.

> Note: if you switch off a setting that was already active before you used WindowsAC, there is no earlier backup to
> return to, so it goes back to the Windows default. The summary lists it before anything is applied.

### Restore point and log

- Before the **first change** of each session, a system restore point is created. You can turn this on or off with the
  toggle at the bottom of the sidebar. If System Protection is off on C:, the app warns you and lets you choose whether to continue.
- Everything is logged to `Desktop\Backups WindowsAC\registro.log` (the **History** section).

| What | Where |
|---|---|
| Action log | `Desktop\Backups WindowsAC\registro.log` |
| Tweak backups | `Desktop\Backups WindowsAC\copias\*.txt` |
| Registry backups (.reg) | `Desktop\Backups WindowsAC\copias\registro\<date>\` |
| Removed apps | `Desktop\Backups WindowsAC\copias\apps-quitadas.txt` |
| Folder quarantine | `Desktop\Backups WindowsAC\cuarentena\` |

The **Backups WindowsAC** folder is created on your Desktop the first time the app saves something. Don't delete it while
you may want to undo changes. If you used version 1.0.0, the backups in `C:\ProgramData\WindowsAC` are moved here
automatically when you open 1.0.1.

---

## Download and use

1. Download `WindowsAC.zip` from [Releases](../../releases/latest) and unzip it.
2. **Try simulation mode first**. It changes nothing and only records what it would do. Open
   **«Probar sin cambiar nada (simulacion).cmd»**, or run:

   ```powershell
   .\WindowsAC.exe --simulacion
   ```

   The header shows a «Modo simulación» badge and the History says what would have been done.
3. To use it for real, open `WindowsAC.exe` and accept the administrator prompt.
   If Windows shows "Windows protected your PC", click **More info → Run anyway**: the app is not digitally signed.
4. Suggested path:
   - **Dashboard** → *Start system scan* → follow the «Revisar →» links.
   - **Cleanup** → check the sizes → *Limpiar lo marcado* (*Clean selected*). Close your browsers first.
   - **Privacy** → *Selección rápida ▾ → Privacidad total* (*Full privacy*) → review → *Aplicar cambios*.
   - **Performance**, **System** and **Personalization** → *Selección rápida ▾ → Marcar los recomendados* (*Select recommended*) → *Aplicar cambios*.
   - Some tweaks require **signing out, restarting, or restarting Explorer**. Their label and the final summary say so.
5. To undo: switch the toggle off and click *Aplicar cambios*. You can also use *Selección rápida ▾ → Desmarcar todo* (*Untick everything*).

To open a section directly:

`--pagina=panel|limpieza|restos|registro|apps|privacidad|rendimiento|sistema|personalizacion|inicio|tareas|reparar|historial`

### Caveats

- **Leftover folders** uses a heuristic: folders that are not empty are *suspicious*, not safe to delete
  (they may be game saves or data from portable programs). That's why they are not ticked and go to quarantine.
- **Registry cleanup** barely speeds Windows up. It is useful to remove leftovers and broken entries.
- **High performance plan**, **Disable hibernation** and **Fast startup** use more battery or slow down boot.
  They are not part of «Recommended».
- **Hide «Recommended» in Start** may have no effect on some Windows 11 Home editions.
- **Block background apps** may delay notifications from Store apps.
- On Windows 11 Home some policies (for example `AllowTelemetry=0`) apply as the lowest level the edition allows.
- The app works on the user it runs as administrator. If you use a standard account plus a separate administrator
  account, user-level tweaks apply to the administrator account.

---

## Build

### Requirements

- 64-bit Windows 10 or 11.
- **.NET SDK 8 or later**. .NET 10 (LTS) is recommended, because .NET 8 and 9 no longer get patches.
  SDK 10 builds this project, which targets `net8.0-windows`, without problems.

  ```powershell
  winget install Microsoft.DotNet.SDK.10
  ```

  Check it with `dotnet --list-sdks`.

### Build and run

From the project folder (where `WindowsAC.csproj` is):

```powershell
dotnet build -c Release
```

The executable ends up in `bin\Release\net8.0-windows\WindowsAC.exe`. When you open it, Windows asks for administrator rights.

The project uses `RollForward=LatestMajor`, so it runs on desktop runtime 8, 9 or 10, whichever you have.

### Single .exe for another PC (optional)

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

It ends up in `bin\Release\net8.0-windows\win-x64\publish\WindowsAC.exe` and doesn't need .NET installed.

> The release `.exe` is built with the C# compiler included in Windows (`csc.exe` from .NET Framework 4.8), so it runs
> with nothing to install. The code deliberately avoids C# features newer than version 5 to make this possible.

---

## Code structure

```
WindowsAC.csproj       Project (.NET 8, WinForms, x64)
app.manifest           Requests administrator rights (requireAdministrator)
app.ico                Icon
Program.cs             Startup and arguments (--simulacion, --pagina=)
Nucleo/                Core logic
  Sistema.cs           Paths, processes, PowerShell, simulation mode, Explorer restart
  Registro.cs          Action log (registro.log)
  PuntoRestauracion.cs Restore point before the first change
  Ajustes.cs           Reversible steps (registry, service, task, power) and backup manager
  Catalogo.cs          The 67 toggles, by category and group
  InfoEquipo.cs        PC details and the dashboard scan
  Limpieza.cs          Measuring and deleting temp files and caches
  Restos.cs            Leftover folders and quarantine
  LimpiezaRegistro.cs  Orphaned entries with .reg backup
  Aplicaciones.cs      Store apps and installed programs
  Inicio.cs            Startup programs (StartupApproved)
  Tareas.cs            Scheduled tasks
  Reparacion.cs        DISM/SFC with live output
Interfaz/              User interface
  Tema.cs              Colours, fonts, icons and dark control factories
  Controles.cs         Buttons, cards, tabs, bars, search box, sidebar items and logo
  Interruptor.cs       Hand-drawn toggle switch
  VentanaPrincipal.cs  Main window with the sectioned sidebar
  PaginaPanel.cs       Dashboard
  PaginaAjustes.cs     Toggle pages with cards, search and quick select
  Pagina*.cs           Other sections
```

To add a new toggle, add one entry to `Nucleo/Catalogo.cs` in the right group. If it only uses registry, service
or task steps, undo works automatically.

---

Use at your own risk: keep the restore point on and try simulation mode first.
