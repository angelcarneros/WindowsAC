using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace WindowsAC.Nucleo
{
    public class CarpetaSobrante
    {
        public string Ruta;
        public string Motivo;
        public long Tamano;
        public DateTime UltimoCambio;
        public bool Vacia;
    }

    public class ElementoCuarentena
    {
        public string CarpetaCuarentena; // carpeta que contiene "contenido" y "origen.txt"
        public string RutaOriginal;
        public DateTime Fecha;
        public long Tamano;
    }

    /// <summary>
    /// Busca carpetas que dejaron programas ya desinstalados. Nunca borra directamente: las mueve a
    /// una cuarentena (Escritorio\Backups WindowsAC\cuarentena) desde la que se pueden devolver a su sitio.
    /// </summary>
    public static class Restos
    {
        private const int DiasSinUso = 30;

        // Carpetas que nunca se proponen (del sistema, controladores o compartidas).
        private static readonly string[] Protegidas =
        {
            "microsoft", "windows", "common files", "internet explorer", "windowsapps", "modifiablewindowsapps",
            "reference assemblies", "msbuild", "dotnet", "package cache", "packages", "temp", "nvidia", "nvidia corporation",
            "intel", "amd", "realtek", "lenovo", "dolby", "waves", "comms", "connecteddevicesplatform", "d3dscache",
            "crashdumps", "peerdistrepub", "programs", "publishers", "ssh", "usoshared", "usoprivate", "softwaredistribution",
            "afinawin", "regid.1991-06.com.microsoft", "desktop", "documents", "start menu", "templates", "application data",
            "history", "temporary internet files", "virtualstore", "mozilla", "google", "packagemanagement", "windowspowershell",
            "uninstall information", "msecache", "installshield installation information", "nuget", "github", "git",
            "microsoft visual studio", "visual studio code", "code", "riotclient", "epic", "steam", "battle.net", "ubisoft", "ea"
        };

        public static string CarpetaCuarentena
        {
            get { return Path.Combine(Sistema.CarpetaDatos, "cuarentena"); }
        }

        private static string Normalizar(string s)
        {
            return Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z0-9]", "");
        }

        private class Huellas
        {
            public List<string> Rutas = new List<string>();
            public List<string> Nombres = new List<string>();
        }

        /// <summary>Reúne todo lo que indica que un programa sigue instalado o en uso.</summary>
        private static Huellas ReunirHuellas()
        {
            Huellas h = new Huellas();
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
                                AgregarNombre(h, s.GetValue("DisplayName") as string);
                                AgregarNombre(h, s.GetValue("Publisher") as string);
                                AgregarRuta(h, s.GetValue("InstallLocation") as string);
                                AgregarRuta(h, LimpiezaRegistro.RutaDeComando(s.GetValue("UninstallString") as string));
                                AgregarRuta(h, LimpiezaRegistro.RutaDeComando(s.GetValue("DisplayIcon") as string));
                            }
                        }
                    }
                }
            }
            // Servicios y controladores instalados.
            using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Services", false))
            {
                if (k != null)
                {
                    foreach (string sub in k.GetSubKeyNames())
                    {
                        using (RegistryKey s = k.OpenSubKey(sub, false))
                        {
                            if (s != null) AgregarRuta(h, LimpiezaRegistro.RutaDeComando(s.GetValue("ImagePath") as string));
                        }
                    }
                }
            }
            // Accesos directos del menú Inicio (nombres de carpetas y de programas).
            foreach (string menu in new[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Environment.GetFolderPath(Environment.SpecialFolder.Programs) })
            {
                if (!Directory.Exists(menu)) continue;
                try
                {
                    foreach (string e in Directory.EnumerateFileSystemEntries(menu, "*", SearchOption.AllDirectories))
                        AgregarNombre(h, Path.GetFileNameWithoutExtension(e));
                }
                catch { }
            }
            // Procesos en ejecución.
            foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcesses())
            {
                try { AgregarRuta(h, p.MainModule.FileName); }
                catch { }
                finally { p.Dispose(); }
            }
            return h;
        }

        private static void AgregarNombre(Huellas h, string nombre)
        {
            string n = Normalizar(nombre);
            if (n.Length >= 3) h.Nombres.Add(n);
        }

        private static void AgregarRuta(Huellas h, string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) return;
            h.Rutas.Add(Environment.ExpandEnvironmentVariables(ruta.Trim().Trim('"')).TrimEnd('\\').ToLowerInvariant() + "\\");
        }

        private static bool EnUso(Huellas h, string carpeta)
        {
            string c = carpeta.TrimEnd('\\').ToLowerInvariant() + "\\";
            if (h.Rutas.Any(r => r.StartsWith(c))) return true;

            string nombre = Path.GetFileName(carpeta);
            string n = Normalizar(nombre);
            if (n.Length < 3) return true; // nombres demasiado cortos: no se puede decidir
            string primera = Normalizar(nombre.Split(' ', '-', '_', '.')[0]);
            foreach (string inst in h.Nombres)
            {
                if (inst.Contains(n) || (inst.Length >= 4 && n.Contains(inst))) return true;
                if (primera.Length >= 4 && inst.Contains(primera)) return true;
            }
            return false;
        }

        private static bool Protegida(string carpeta)
        {
            string nombre = Path.GetFileName(carpeta).ToLowerInvariant();
            if (nombre.StartsWith(".") || nombre.StartsWith("{") || nombre.StartsWith("microsoft") || nombre.StartsWith("windows")) return true;
            return Protegidas.Contains(nombre);
        }

        public static List<CarpetaSobrante> Analizar()
        {
            Huellas h = ReunirHuellas();
            List<CarpetaSobrante> l = new List<CarpetaSobrante>();
            string[] raices =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
            };
            foreach (string raiz in raices.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(raiz) || !Directory.Exists(raiz)) continue;
                string[] subs;
                try { subs = Directory.GetDirectories(raiz); }
                catch { continue; }
                foreach (string d in subs)
                {
                    DirectoryInfo di = new DirectoryInfo(d);
                    if ((di.Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0) continue;
                    if (Protegida(d)) continue;

                    long tam = 0;
                    long archivos = 0;
                    DateTime ultimo = di.LastWriteTime;
                    Medir(di, ref tam, ref archivos, ref ultimo);

                    if (archivos == 0)
                    {
                        l.Add(Nueva(d, L.T("Carpeta vacía", "Empty folder"), 0, ultimo, true));
                    }
                    else if ((DateTime.Now - ultimo).TotalDays > DiasSinUso && !EnUso(h, d))
                    {
                        l.Add(Nueva(d, L.T("Sin programa instalado asociado y sin cambios desde hace ", "No associated installed program and unchanged for ") +
                                       (int)(DateTime.Now - ultimo).TotalDays + L.T(" días", " days"), tam, ultimo, false));
                    }
                }
            }
            return l.OrderByDescending(c => c.Tamano).ToList();
        }

        private static CarpetaSobrante Nueva(string ruta, string motivo, long tam, DateTime ultimo, bool vacia)
        {
            CarpetaSobrante c = new CarpetaSobrante();
            c.Ruta = ruta;
            c.Motivo = motivo;
            c.Tamano = tam;
            c.UltimoCambio = ultimo;
            c.Vacia = vacia;
            return c;
        }

        private static void Medir(DirectoryInfo dir, ref long tam, ref long archivos, ref DateTime ultimo)
        {
            try
            {
                foreach (FileInfo f in dir.GetFiles())
                {
                    tam += f.Length;
                    archivos++;
                    if (f.LastWriteTime > ultimo) ultimo = f.LastWriteTime;
                }
                foreach (DirectoryInfo s in dir.GetDirectories())
                {
                    if ((s.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    Medir(s, ref tam, ref archivos, ref ultimo);
                }
            }
            catch
            {
                archivos++; // sin acceso: se considera no vacía
            }
        }

        // ------------------------------------------------------------------ Cuarentena

        public static void MoverACuarentena(CarpetaSobrante c)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se movería a la cuarentena: ", "Would move to quarantine: ") + c.Ruta);
                return;
            }
            if (!string.Equals(Path.GetPathRoot(c.Ruta), Path.GetPathRoot(CarpetaCuarentena), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(L.T("Solo se pueden poner en cuarentena carpetas de la unidad ", "Only folders on this drive can be quarantined: ") + Path.GetPathRoot(CarpetaCuarentena));

            string destino = Path.Combine(CarpetaCuarentena, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(destino);
            Directory.Move(c.Ruta, Path.Combine(destino, "contenido"));
            File.WriteAllText(Path.Combine(destino, "origen.txt"), c.Ruta, Encoding.UTF8);
            Registro.Info(L.T("Movida a la cuarentena: ", "Moved to quarantine: ") + c.Ruta + " → " + destino);
        }

        public static List<ElementoCuarentena> Cuarentena()
        {
            List<ElementoCuarentena> l = new List<ElementoCuarentena>();
            if (!Directory.Exists(CarpetaCuarentena)) return l;
            foreach (string d in Directory.GetDirectories(CarpetaCuarentena))
            {
                string origen = Path.Combine(d, "origen.txt");
                if (!File.Exists(origen)) continue;
                ElementoCuarentena e = new ElementoCuarentena();
                e.CarpetaCuarentena = d;
                e.RutaOriginal = File.ReadAllText(origen, Encoding.UTF8).Trim();
                e.Fecha = Directory.GetCreationTime(d);
                long tam = 0, n = 0;
                DateTime u = DateTime.MinValue;
                string contenido = Path.Combine(d, "contenido");
                if (Directory.Exists(contenido)) Medir(new DirectoryInfo(contenido), ref tam, ref n, ref u);
                e.Tamano = tam;
                l.Add(e);
            }
            return l.OrderByDescending(e => e.Fecha).ToList();
        }

        public static void Restaurar(ElementoCuarentena e)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se devolvería a su sitio: ", "Would restore to original place: ") + e.RutaOriginal);
                return;
            }
            if (Directory.Exists(e.RutaOriginal))
                throw new InvalidOperationException(L.T("Ya existe una carpeta en ", "A folder already exists at ") + e.RutaOriginal);
            Directory.CreateDirectory(Path.GetDirectoryName(e.RutaOriginal));
            Directory.Move(Path.Combine(e.CarpetaCuarentena, "contenido"), e.RutaOriginal);
            Directory.Delete(e.CarpetaCuarentena, true);
            Registro.Info(L.T("Restaurada desde la cuarentena: ", "Restored from quarantine: ") + e.RutaOriginal);
        }

        public static void BorrarDefinitivamente(ElementoCuarentena e)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se borraría definitivamente: ", "Would permanently delete: ") + e.RutaOriginal);
                return;
            }
            Directory.Delete(e.CarpetaCuarentena, true);
            Registro.Info(L.T("Borrada definitivamente de la cuarentena: ", "Permanently deleted from quarantine: ") + e.RutaOriginal + " (" + Sistema.FormatearTamano(e.Tamano) + ")");
        }
    }
}
