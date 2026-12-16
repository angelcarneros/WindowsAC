using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace WindowsAC.Nucleo
{
    public class AppTienda
    {
        public string Nombre;          // nombre amigable
        public string Paquete;         // Name, p. ej. Microsoft.BingNews
        public string NombreCompleto;  // PackageFullName
        public string Familia;         // PackageFamilyName
        public bool Sugerida;          // está en la lista de apps prescindibles
        public string Nota;
    }

    public class ProgramaInstalado
    {
        public string Nombre;
        public string Editor;
        public string Version;
        public long TamanoKb;
        public string Desinstalador;
        public string DesinstaladorSilencioso;
    }

    /// <summary>Apps preinstaladas de la Tienda (bloatware) y programas de escritorio instalados.</summary>
    public static class Aplicaciones
    {
        // Paquete → (nombre, nota, name, note). Solo apps que se pueden quitar sin romper Windows.
        private static readonly Dictionary<string, string[]> Prescindibles = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Microsoft.BingNews", new[] { "Noticias (Microsoft Start)", "", "News (Microsoft Start)", "" } },
            { "Microsoft.BingWeather", new[] { "El Tiempo", "", "Weather", "" } },
            { "Microsoft.BingSearch", new[] { "Búsqueda de Bing", "", "Bing Search", "" } },
            { "Microsoft.GetHelp", new[] { "Obtener ayuda", "", "Get Help", "" } },
            { "Microsoft.Getstarted", new[] { "Consejos", "", "Tips", "" } },
            { "Microsoft.MicrosoftSolitaireCollection", new[] { "Microsoft Solitaire Collection", "Juego con anuncios", "Microsoft Solitaire Collection", "Game with ads" } },
            { "Microsoft.MicrosoftOfficeHub", new[] { "Microsoft 365 (Office)", "Lanzador de Office; no quita Office", "Microsoft 365 (Office)", "Office launcher; does not remove Office" } },
            { "Microsoft.People", new[] { "Contactos", "", "People", "" } },
            { "Microsoft.WindowsFeedbackHub", new[] { "Centro de opiniones", "", "Feedback Hub", "" } },
            { "Microsoft.ZuneVideo", new[] { "Películas y TV", "", "Movies & TV", "" } },
            { "Microsoft.WindowsMaps", new[] { "Mapas", "", "Maps", "" } },
            { "Microsoft.MixedReality.Portal", new[] { "Portal de realidad mixta", "", "Mixed Reality Portal", "" } },
            { "Microsoft.SkypeApp", new[] { "Skype", "", "Skype", "" } },
            { "Microsoft.PowerAutomateDesktop", new[] { "Power Automate", "", "Power Automate", "" } },
            { "Microsoft.Todos", new[] { "Microsoft To Do", "", "Microsoft To Do", "" } },
            { "Microsoft.549981C3F5F10", new[] { "Cortana", "", "Cortana", "" } },
            { "Microsoft.Copilot", new[] { "Copilot (app)", "", "Copilot (app)", "" } },
            { "Microsoft.Windows.DevHome", new[] { "Dev Home", "", "Dev Home", "" } },
            { "Microsoft.OutlookForWindows", new[] { "Outlook (nuevo)", "Quítala solo si no usas el correo de Windows", "Outlook (new)", "Remove it only if you don't use Windows mail" } },
            { "Microsoft.YourPhone", new[] { "Enlace móvil", "Quítala solo si no conectas el móvil", "Phone Link", "Remove it only if you don't connect your phone" } },
            { "Microsoft.WindowsSoundRecorder", new[] { "Grabadora de sonido", "", "Sound Recorder", "" } },
            { "Microsoft.WindowsAlarms", new[] { "Reloj", "", "Clock", "" } },
            { "Microsoft.Windows.Ai.Copilot.Provider", new[] { "Proveedor de Copilot", "", "Copilot Provider", "" } },
            { "MicrosoftCorporationII.QuickAssist", new[] { "Asistencia rápida", "", "Quick Assist", "" } },
            { "MicrosoftCorporationII.MicrosoftFamily", new[] { "Microsoft Family Safety", "", "Microsoft Family Safety", "" } },
            { "MicrosoftTeams", new[] { "Microsoft Teams (personal)", "", "Microsoft Teams (personal)", "" } },
            { "MSTeams", new[] { "Microsoft Teams", "Quítala solo si no la usas", "Microsoft Teams", "Remove it only if you don't use it" } },
            { "Clipchamp.Clipchamp", new[] { "Clipchamp", "Editor de vídeo", "Clipchamp", "Video editor" } },
            { "Disney.37853FC22B2CE", new[] { "Disney+", "", "Disney+", "" } },
            { "SpotifyAB.SpotifyMusic", new[] { "Spotify", "Quítala solo si no la usas", "Spotify", "Remove it only if you don't use it" } },
            { "king.com.CandyCrushSaga", new[] { "Candy Crush Saga", "", "Candy Crush Saga", "" } },
            { "king.com.CandyCrushSodaSaga", new[] { "Candy Crush Soda Saga", "", "Candy Crush Soda Saga", "" } },
            { "Facebook.Facebook", new[] { "Facebook", "", "Facebook", "" } },
            { "BytedancePte.Ltd.TikTok", new[] { "TikTok", "", "TikTok", "" } },
            { "AmazonVideo.PrimeVideo", new[] { "Prime Video", "", "Prime Video", "" } },
            { "5A894077.McAfeeSecurity", new[] { "McAfee (prueba)", "", "McAfee (trial)", "" } },
            { "E046963F.LenovoCompanion", new[] { "Lenovo Vantage", "Útil para el modo de batería y la garantía en portátiles Lenovo", "Lenovo Vantage", "Useful for battery mode and warranty on Lenovo laptops" } },
            { "E0469640.LenovoUtility", new[] { "Lenovo Utility", "Útil para las teclas de función en portátiles Lenovo", "Lenovo Utility", "Useful for function keys on Lenovo laptops" } },
            { "Microsoft.BingFinance", new[] { "Finanzas (MSN)", "", "Money (MSN)", "" } },
            { "Microsoft.BingSports", new[] { "Deportes (MSN)", "", "Sports (MSN)", "" } },
            { "Microsoft.BingTranslator", new[] { "Traductor de Bing", "", "Bing Translator", "" } },
            { "Microsoft.BingFoodAndDrink", new[] { "Comida y bebida (MSN)", "", "Food & Drink (MSN)", "" } },
            { "Microsoft.BingHealthAndFitness", new[] { "Salud y bienestar (MSN)", "", "Health & Fitness (MSN)", "" } },
            { "Microsoft.BingTravel", new[] { "Viajes (MSN)", "", "Travel (MSN)", "" } },
            { "Microsoft.News", new[] { "Microsoft News", "", "Microsoft News", "" } },
            { "Microsoft.Messaging", new[] { "Mensajes", "", "Messaging", "" } },
            { "Microsoft.Office.OneNote", new[] { "OneNote para Windows 10", "", "OneNote for Windows 10", "" } },
            { "Microsoft.Office.Sway", new[] { "Sway", "", "Sway", "" } },
            { "Microsoft.OneConnect", new[] { "Planes móviles", "", "Mobile Plans", "" } },
            { "Microsoft.Print3D", new[] { "Print 3D", "", "Print 3D", "" } },
            { "Microsoft.3DBuilder", new[] { "3D Builder", "", "3D Builder", "" } },
            { "Microsoft.Microsoft3DViewer", new[] { "Visor 3D", "", "3D Viewer", "" } },
            { "Microsoft.MSPaint", new[] { "Paint 3D", "No es el Paint clásico", "Paint 3D", "Not the classic Paint" } },
            { "Microsoft.NetworkSpeedTest", new[] { "Prueba de velocidad de red", "", "Network Speed Test", "" } },
            { "Microsoft.MicrosoftJournal", new[] { "Microsoft Journal", "", "Microsoft Journal", "" } },
            { "Microsoft.Wallet", new[] { "Microsoft Pay", "", "Microsoft Pay", "" } },
            { "Microsoft.MicrosoftPowerBIForWindows", new[] { "Power BI", "", "Power BI", "" } },
            { "microsoft.windowscommunicationsapps", new[] { "Correo y Calendario (antiguo)", "Quítala solo si no usas Correo ni Calendario", "Mail and Calendar (old)", "Remove it only if you don't use Mail or Calendar" } }
        };

        // Fragmentos de nombre de paquete de apps de terceros que Windows instala como «sugerencias».
        private static readonly string[] Terceros =
        {
            "Netflix", "Hulu", "Instagram", "Twitter", "Facebook", "TikTok", "Disney", "CandyCrush", "BubbleWitch", "king.com",
            "Asphalt", "MarchofEmpires", "RoyalRevolt", "FarmVille", "CaesarsSlots", "COOKINGFEVER", "HiddenCity", "Duolingo",
            "Flipboard", "Shazam", "PandoraMedia", "iHeartRadio", "TuneInRadio", "Plex", "SlingTV", "LinkedIn", "Viber",
            "WinZipUniversal", "PicsArt", "Polarr", "PhotoshopExpress", "AutodeskSketchBook", "CyberLinkMediaSuite",
            "DrawboardPDF", "EclipseManager", "Wunderlist", "XING", "Amazon.com.Amazon", "PrimeVideo", "McAfee"
        };

        private static bool EsPrescindible(string paquete, out string[] info)
        {
            if (Prescindibles.TryGetValue(paquete, out info))
            {
                info = L.Ingles ? new[] { info[2], info[3] } : new[] { info[0], info[1] };
                return true;
            }
            foreach (string t in Terceros)
            {
                if (paquete.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    int punto = paquete.IndexOf('.');
                    info = new[] { punto > 0 && punto < paquete.Length - 1 ? paquete.Substring(punto + 1) : paquete, L.T("App de terceros preinstalada", "Preinstalled third-party app") };
                    return true;
                }
            }
            return false;
        }

        private static string RegistroQuitadas
        {
            get { return Path.Combine(Sistema.CarpetaCopias, "apps-quitadas.txt"); }
        }

        public static List<AppTienda> ListarTienda(bool todas)
        {
            const string script =
                "Get-AppxPackage | Where-Object { -not $_.IsFramework -and -not $_.NonRemovable -and [string]$_.SignatureKind -ne 'System' } | " +
                "ForEach-Object { ($_.Name, $_.PackageFullName, $_.PackageFamilyName) -join \"`t\" }";
            string salida;
            Sistema.PowerShell(script, out salida);
            List<AppTienda> l = new List<AppTienda>();
            foreach (string linea in salida.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = linea.Split('\t');
                if (p.Length < 3) continue;
                string[] info;
                bool sugerida = EsPrescindible(p[0], out info);
                if (!sugerida && !todas) continue;
                AppTienda a = new AppTienda();
                a.Paquete = p[0];
                a.NombreCompleto = p[1];
                a.Familia = p[2];
                a.Sugerida = sugerida;
                a.Nombre = sugerida ? info[0] : p[0];
                a.Nota = sugerida ? info[1] : "";
                l.Add(a);
            }
            return l.OrderBy(a => a.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>Quita la app solo para el usuario actual (el paquete sigue en el sistema y se puede volver a registrar).</summary>
        public static void Quitar(AppTienda a)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se quitaría la app ", "Would remove app ") + a.Nombre + " (" + a.NombreCompleto + ")");
                return;
            }
            string salida;
            Sistema.PowerShell("try { Remove-AppxPackage -Package " + Sistema.Literal(a.NombreCompleto) +
                               " -ErrorAction Stop; 'RESULTADO:OK' } catch { 'RESULTADO:ERROR ' + $_.Exception.Message }", out salida);
            if (!salida.Contains("RESULTADO:OK"))
            {
                string err = salida.Substring(Math.Max(0, salida.IndexOf("RESULTADO:ERROR", StringComparison.Ordinal))).Replace("RESULTADO:ERROR", "").Trim();
                Registro.Error(L.T("No se pudo quitar ", "Could not remove ") + a.Nombre + ": " + err);
                throw new InvalidOperationException(err);
            }
            Directory.CreateDirectory(Sistema.CarpetaCopias);
            File.AppendAllText(RegistroQuitadas, a.Paquete + "\t" + a.Familia + "\t" + a.Nombre + "\t" +
                               DateTime.Now.ToString("yyyy-MM-dd HH:mm") + Environment.NewLine, Encoding.UTF8);
            Registro.Info(L.T("App quitada: ", "App removed: ") + a.Nombre + " (" + a.NombreCompleto + ")");
        }

        public static List<AppTienda> Quitadas()
        {
            List<AppTienda> l = new List<AppTienda>();
            if (!File.Exists(RegistroQuitadas)) return l;
            HashSet<string> vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string linea in File.ReadAllLines(RegistroQuitadas, Encoding.UTF8).Reverse())
            {
                string[] p = linea.Split('\t');
                if (p.Length < 3 || !vistos.Add(p[0])) continue;
                AppTienda a = new AppTienda();
                a.Paquete = p[0];
                a.Familia = p[1];
                a.Nombre = p[2];
                a.Nota = p.Length > 3 ? L.T("Quitada el ", "Removed on ") + p[3] : "";
                l.Add(a);
            }
            return l;
        }

        /// <summary>
        /// Vuelve a instalar una app quitada. Devuelve true si se reinstaló; false si hay que hacerlo
        /// desde Microsoft Store (se abre su página).
        /// </summary>
        public static bool Reinstalar(AppTienda a)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se reinstalaría la app ", "Would reinstall app ") + a.Nombre);
                return true;
            }
            string script =
                "$n = " + Sistema.Literal(a.Paquete) + "; " +
                "$p = Get-AppxPackage -AllUsers -Name $n | Where-Object { $_.InstallLocation -and (Test-Path (Join-Path $_.InstallLocation 'AppxManifest.xml')) } | Select-Object -First 1; " +
                "if ($p) { try { Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $p.InstallLocation 'AppxManifest.xml') -ErrorAction Stop; 'RESULTADO:OK' } " +
                "catch { 'RESULTADO:ERROR ' + $_.Exception.Message } } else { 'RESULTADO:TIENDA' }";
            string salida;
            Sistema.PowerShell(script, out salida);
            if (salida.Contains("RESULTADO:OK"))
            {
                Registro.Info(L.T("App reinstalada: ", "App reinstalled: ") + a.Nombre);
                QuitarDelRegistroDeQuitadas(a.Paquete);
                return true;
            }
            Registro.Aviso(L.T("No se pudo volver a registrar ", "Could not re-register ") + a.Nombre + L.T(" desde el sistema; se abre Microsoft Store. ", " from the system; opening Microsoft Store. ") + salida.Trim());
            try { Process.Start(new ProcessStartInfo("ms-windows-store://pdp/?PFN=" + a.Familia) { UseShellExecute = true }); }
            catch { }
            return false;
        }

        private static void QuitarDelRegistroDeQuitadas(string paquete)
        {
            if (!File.Exists(RegistroQuitadas)) return;
            string[] lineas = File.ReadAllLines(RegistroQuitadas, Encoding.UTF8)
                .Where(x => !x.StartsWith(paquete + "\t", StringComparison.OrdinalIgnoreCase)).ToArray();
            File.WriteAllLines(RegistroQuitadas, lineas, Encoding.UTF8);
        }

        // ------------------------------------------------------------------ Programas de escritorio

        public static List<ProgramaInstalado> ListarProgramas()
        {
            Dictionary<string, ProgramaInstalado> d = new Dictionary<string, ProgramaInstalado>(StringComparer.OrdinalIgnoreCase);
            foreach (RegistryHive hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
            {
                foreach (string ruta in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
                {
                    using (RegistryKey b = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                    using (RegistryKey k = b.OpenSubKey(ruta, false))
                    {
                        if (k == null) continue;
                        foreach (string sub in k.GetSubKeyNames())
                        {
                            using (RegistryKey s = k.OpenSubKey(sub, false))
                            {
                                if (s == null) continue;
                                string nombre = s.GetValue("DisplayName") as string;
                                string desinst = s.GetValue("UninstallString") as string;
                                if (string.IsNullOrEmpty(nombre) || string.IsNullOrEmpty(desinst)) continue;
                                if (Convert.ToInt32(s.GetValue("SystemComponent", 0)) == 1) continue;
                                if (s.GetValue("ParentKeyName") != null) continue; // actualizaciones de otro programa
                                ProgramaInstalado p = new ProgramaInstalado();
                                p.Nombre = nombre;
                                p.Editor = s.GetValue("Publisher") as string ?? "";
                                p.Version = s.GetValue("DisplayVersion") as string ?? "";
                                object tam = s.GetValue("EstimatedSize");
                                p.TamanoKb = tam is int ? (int)tam : 0;
                                p.Desinstalador = desinst;
                                p.DesinstaladorSilencioso = s.GetValue("QuietUninstallString") as string;
                                d[nombre + "|" + p.Version] = p;
                            }
                        }
                    }
                }
            }
            return d.Values.OrderBy(p => p.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>Abre el desinstalador del propio programa (con su interfaz). Esto no se puede deshacer.</summary>
        public static void Desinstalar(ProgramaInstalado p)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se abriría el desinstalador de ", "Would open the uninstaller of ") + p.Nombre + ": " + p.Desinstalador);
                return;
            }
            Registro.Info(L.T("Abriendo el desinstalador de ", "Opening the uninstaller of ") + p.Nombre + " " + p.Version + ": " + p.Desinstalador);
            ProcessStartInfo psi = new ProcessStartInfo(Sistema.RutaSistema("cmd.exe"), "/d /s /c \"" + p.Desinstalador + "\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            Process.Start(psi);
        }
    }
}
