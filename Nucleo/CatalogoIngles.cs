using System.Collections.Generic;

namespace WindowsAC.Nucleo
{
    /// <summary>
    /// Textos en inglés del catálogo de ajustes, por id del ajuste (nombre y descripción)
    /// y por nombre del grupo en español. Si falta alguno, se queda el texto en español.
    /// </summary>
    internal static class CatalogoIngles
    {
        private static readonly Dictionary<string, string> grupos = new Dictionary<string, string>
        {
            { "Telemetría y diagnóstico", "Telemetry and diagnostics" },
            { "Anuncios y contenido sugerido", "Ads and suggested content" },
            { "Inteligencia artificial", "Artificial intelligence" },
            { "Ubicación, actividad y permisos", "Location, activity and permissions" },
            { "Navegadores", "Browsers" },
            { "Efectos visuales", "Visual effects" },
            { "Arranque y segundo plano", "Startup and background" },
            { "Juegos y multimedia", "Gaming and multimedia" },
            { "Energía y disco", "Power and disk" },
            { "Windows Update", "Windows Update" },
            { "Almacenamiento y memoria", "Storage and memory" },
            { "Arranque, seguridad y controladores", "Boot, security and drivers" },
            { "Teclado y ratón", "Keyboard and mouse" },
            { "Explorador de archivos", "File Explorer" },
            { "Barra de tareas", "Taskbar" },
            { "Menú Inicio", "Start menu" },
            { "Apariencia", "Appearance" },
        };

        // id → { nombre, descripción }
        private static readonly Dictionary<string, string[]> ajustes = new Dictionary<string, string[]>
        {
            // ---- Privacy
            { "telemetria", new[] { "Disable Windows telemetry",
                "Diagnostic data set to the minimum; disables DiagTrack (\"Connected User Experiences and Telemetry\") and the WAP push message service." } },
            { "tareas_telemetria", new[] { "Disable data collection tasks",
                "Customer Experience Improvement Program, compatibility appraiser and disk diagnostic tasks." } },
            { "comentarios", new[] { "Don't ask for feedback",
                "Turns off the pop-ups that ask for your opinion about Windows." } },
            { "errores", new[] { "Disable Windows Error Reporting",
                "Program crashes are no longer sent to Microsoft." } },
            { "telemetria_dev", new[] { "Disable .NET and PowerShell telemetry",
                "Environment variables that tell the .NET CLI and PowerShell 7 not to send usage data." } },
            { "nvidia_telemetria", new[] { "Disable NVIDIA telemetry",
                "NVIDIA reporting tasks (NvTmRep, NvTmMon) and its telemetry container, if present." } },
            { "publicidad", new[] { "Disable the advertising ID",
                "Apps can no longer use an identifier to show you personalized ads." } },
            { "experiencias", new[] { "Remove tips, tricks and suggested content",
                "No suggested apps in Start, tips in Settings, silently installed apps or recommendations based on your data." } },
            { "pantalla_bloqueo", new[] { "Remove tips and tricks from the lock screen",
                "The lock screen only shows your background, with no fun facts or ads." } },
            { "bing", new[] { "Remove Bing and Copilot from search",
                "Start search only searches your PC: faster, and what you type is not sent online." } },
            { "config_home", new[] { "Hide the Settings Home page",
                "Removes the Settings landing page, where Windows shows ads for Microsoft 365, Copilot and Game Pass." } },
            { "notificaciones", new[] { "Disable all notifications",
                "No app or Windows will show pop-up notifications. Good for focus; note this includes messaging apps." } },
            { "copilot", new[] { "Disable Microsoft Copilot",
                "Removes the Windows Copilot assistant and its taskbar button." } },
            { "recall", new[] { "Disable Windows Recall",
                "Stops Windows from taking periodic screenshots to \"remember\" what you did." } },
            { "clicktodo", new[] { "Disable Click to Do (text and image analysis)",
                "Windows stops analyzing what's on screen with AI." } },
            { "ia_edge", new[] { "Disable AI in Microsoft Edge",
                "Removes Copilot from the sidebar, writing assistance and Copilot's access to page content." } },
            { "ia_chrome", new[] { "Disable AI in Google Chrome",
                "Disables Gemini, the on-device AI model, \"Help me write\" and AI tab comparison." } },
            { "ia_paint", new[] { "Disable AI in Paint",
                "Removes Cocreator, generative fill and erase, Image Creator and background removal." } },
            { "ia_notepad", new[] { "Disable AI in Notepad",
                "Removes Notepad's AI rewrite and summarize features." } },
            { "actividad", new[] { "Disable activity history",
                "Windows stops saving and sending the apps and files you use." } },
            { "escritura", new[] { "Don't collect typing, inking or speech data",
                "Windows stops learning from what you type and say and sending it to improve recognition." } },
            { "portapapeles", new[] { "Don't sync the clipboard to the cloud",
                "Clipboard history still works, but only on this PC." } },
            { "permisos", new[] { "Block apps from accessing diagnostics and account info",
                "Store apps can't read your name, your account picture or other apps' diagnostics." } },
            { "ubicacion", new[] { "Disable location access",
                "No app can use your location (maps, local weather…)." } },
            { "buscar_dispositivo", new[] { "Disable \"Find my device\"",
                "Windows stops periodically sending your laptop's location to your Microsoft account." } },
            { "edge", new[] { "Limit Microsoft Edge data collection",
                "No optional diagnostic data, ad personalization or search suggestions." } },
            { "edge_anuncios", new[] { "Remove ads, suggestions and news from Edge",
                "New tab page without news or sponsored sites; no shopping assistant, rewards or promotional tabs." } },

            // ---- Performance
            { "animaciones", new[] { "Reduce animations and visual effects",
                "Removes window and taskbar animations, Aero Peek and icon shadows. Windows feels snappier." } },
            { "transparencia", new[] { "Disable transparency effects",
                "Less work for the GPU and the battery." } },
            { "menus", new[] { "Faster menus and tooltips",
                "Menus open without the default 400 ms delay." } },
            { "retraso_inicio", new[] { "Remove the startup apps delay",
                "Windows doesn't wait a few seconds before launching startup apps." } },
            { "segundo_plano", new[] { "Stop Store apps from running in the background",
                "Saves memory and battery. Some Store apps may deliver notifications later." } },
            { "cerrar_rapido", new[] { "Close unresponsive apps faster",
                "When shutting down, Windows waits less for hung programs. A frozen program may close without saving." } },
            { "gamedvr", new[] { "Disable background recording (Game DVR)",
                "Game Bar stops constantly recording the last minutes of gameplay: frees GPU and disk." } },
            { "modo_juego", new[] { "Turn on Game Mode",
                "Windows prioritizes the game in the foreground and postpones Windows Update while you play." } },
            { "hags", new[] { "Hardware-accelerated GPU scheduling",
                "The graphics card (RTX and similar) manages its own memory: lower latency in games." } },
            { "multimedia", new[] { "Prioritize games and multimedia",
                "Less CPU reserved for background tasks and higher CPU, GPU and disk priority for games. No network throttling during playback." } },
            { "plan_energia", new[] { "High performance power plan",
                "The CPU lowers its clock speed less. Ideal when plugged in; uses more battery. Undo restores your plan." } },
            { "ntfs", new[] { "Don't record the last access time of files",
                "Saves a disk write every time a file is read." } },

            // ---- System
            { "p2p", new[] { "Don't share updates with other PCs",
                "Windows Update only downloads from Microsoft and doesn't use your connection to send updates to others (P2P delivery)." } },
            { "no_reinicio", new[] { "Don't restart automatically after updates while signed in",
                "Windows Update waits for you to restart if you're using the PC." } },
            { "actualizaciones_pronto", new[] { "Don't get the latest updates as soon as they're available",
                "Turns off \"Get the latest updates as soon as they're available\" (features still in testing)." } },
            { "apps_complemento", new[] { "Don't auto-install device companion apps",
                "Windows stops downloading manufacturer apps when you connect mice, printers, headsets…" } },
            { "drivers_wu", new[] { "Don't install drivers from Windows Update",
                "Prevents Windows from replacing your NVIDIA or other drivers with generic or older versions." } },
            { "sensor", new[] { "Turn on Storage Sense",
                "Windows deletes temporary files and empties the Recycle Bin periodically when space runs low." } },
            { "paginacion", new[] { "Automatically managed paging file",
                "Windows decides the paging file size. Undo restores your previous setting." } },
            { "hibernacion", new[] { "Disable hibernation",
                "Frees hiberfil.sys (≈40% of RAM: about 9-10 GB with 24 GB). Also turns off fast startup." } },
            { "inicio_rapido", new[] { "Disable fast startup",
                "Shutting down is a full shutdown: avoids issues with drivers and pending updates. Boots slightly slower." } },
            { "bitlocker", new[] { "Prevent automatic device encryption (BitLocker)",
                "Stops Windows from encrypting the drive on its own when you sign in with a Microsoft account. Doesn't decrypt an already encrypted drive." } },
            { "nvidia_update", new[] { "Disable NVIDIA update tasks",
                "NVIDIA's automatic driver and profile checks stop running." } },
            { "raton", new[] { "Disable Enhance pointer precision (mouse acceleration)",
                "The pointer always moves the same distance per movement: more precise in games." } },
            { "teclas_especiales", new[] { "Disable the Sticky Keys shortcut (5 × Shift)",
                "Pressing Shift five times no longer opens the Sticky Keys prompt (annoying while gaming)." } },

            // ---- Personalization
            { "abrir_este_equipo", new[] { "Open File Explorer to \"This PC\"",
                "File Explorer opens showing your drives instead of \"Home\"." } },
            { "extensiones", new[] { "Show file name extensions",
                "Helps spot dangerous files such as \"invoice.pdf.exe\"." } },
            { "ocultos", new[] { "Show hidden files, folders and drives", "" } },
            { "ocultar_inicio_nav", new[] { "Hide \"Home\" from the navigation pane", "" } },
            { "ocultar_galeria", new[] { "Hide \"Gallery\" from the navigation pane", "" } },
            { "menu_clasico", new[] { "Classic context menu (Windows 10 style)",
                "Right-click shows the full menu straight away, without \"Show more options\"." } },
            { "alinear_izquierda", new[] { "Align the taskbar to the left",
                "Start button and apps on the left, like Windows 10." } },
            { "busqueda_icono", new[] { "Search as an icon on the taskbar",
                "Replaces the search box with an icon to save space." } },
            { "ocultar_vista_tareas", new[] { "Hide the \"Task view\" button", "" } },
            { "widgets", new[] { "Disable Widgets (taskbar and lock screen)",
                "Removes the news and interests panel and its background processes." } },
            { "finalizar_tarea", new[] { "Show \"End task\" when right-clicking an app",
                "Force-close a hung program from the taskbar." } },
            { "ultimo_clic", new[] { "Clicking a grouped app opens its last window",
                "\"Last Active Click\" behavior: no need to pick from the thumbnails." } },
            { "no_combinar", new[] { "Never combine taskbar buttons",
                "Each window gets its own button with its title." } },
            { "ocultar_recomendados", new[] { "Hide the \"Recommended\" section of the Start menu",
                "Removes recent files and suggested apps from Start. May have no effect on some Windows Home editions." } },
            { "tema_oscuro", new[] { "Dark theme for Windows and apps", "" } },
        };

        public static string Grupo(string grupoEs)
        {
            string en;
            return grupoEs != null && grupos.TryGetValue(grupoEs, out en) ? en : grupoEs;
        }

        public static void Traducir(Ajuste a)
        {
            string[] t;
            if (!ajustes.TryGetValue(a.Id, out t)) return;
            a.Nombre = t[0];
            a.Descripcion = t[1];
        }

        /// <summary>Ids sin traducción (para comprobarlo en las pruebas).</summary>
        internal static List<string> SinTraducir(IEnumerable<Ajuste> todos)
        {
            List<string> l = new List<string>();
            foreach (Ajuste a in todos) if (!ajustes.ContainsKey(a.Id)) l.Add(a.Id);
            return l;
        }
    }
}
