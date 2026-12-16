using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace WindowsAC.Nucleo
{
    public class EntradaHuerfana
    {
        public string Tipo;
        public string Nombre;
        public string Detalle;
        public RegistryHive Hive;
        public string Ruta;
        public string Valor; // null = se borra la clave entera

        public string RutaReg
        {
            get { return (Hive == RegistryHive.LocalMachine ? "HKLM\\" : "HKCU\\") + Ruta; }
        }
    }

    public class CopiaRegistro
    {
        public string Carpeta;
        public DateTime Fecha;
        public int Entradas;
        public bool Restaurada;
    }

    /// <summary>
    /// Busca entradas del registro que apuntan a archivos o carpetas que ya no existen.
    /// Solo zonas seguras (desinstaladores, rutas de apps, DLL compartidas, cachés del Explorador).
    /// Antes de borrar exporta cada clave afectada a un .reg para poder restaurarla.
    /// </summary>
    public static class LimpiezaRegistro
    {
        private const string Uninstall = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private const string UninstallWow = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall";

        public static string CarpetaCopias
        {
            get { return Path.Combine(Sistema.CarpetaCopias, "registro"); }
        }

        // ------------------------------------------------------------------ Análisis

        public static List<EntradaHuerfana> Analizar()
        {
            List<EntradaHuerfana> l = new List<EntradaHuerfana>();
            Desinstaladores(l, RegistryHive.LocalMachine, Uninstall);
            Desinstaladores(l, RegistryHive.LocalMachine, UninstallWow);
            Desinstaladores(l, RegistryHive.CurrentUser, Uninstall);
            RutasDeApps(l, RegistryHive.LocalMachine);
            RutasDeApps(l, RegistryHive.CurrentUser);
            ValoresQueSonRutas(l, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\SharedDLLs", L.T("DLL compartida inexistente", "Missing shared DLL"), false);
            ValoresQueSonRutas(l, RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\SharedDLLs", L.T("DLL compartida inexistente", "Missing shared DLL"), false);
            ValoresQueSonRutas(l, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\Folders", L.T("Carpeta de instalador inexistente", "Missing installer folder"), true);
            ValoresQueSonRutas(l, RegistryHive.CurrentUser, @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Compatibility Assistant\Store", L.T("Historial de compatibilidad de programa inexistente", "Compatibility history of a missing program"), false);
            CacheMui(l);
            InicioRoto(l, RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run");
            InicioRoto(l, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
            InicioRoto(l, RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run");
            return l;
        }

        private static RegistryKey Abrir(RegistryHive hive, string ruta)
        {
            using (RegistryKey b = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
            {
                return b.OpenSubKey(ruta, false);
            }
        }

        /// <summary>Extrae la ruta del ejecutable de una línea de comandos. null si no es una ruta absoluta.</summary>
        public static string RutaDeComando(string comando)
        {
            if (string.IsNullOrWhiteSpace(comando)) return null;
            string c = Environment.ExpandEnvironmentVariables(comando.Trim());
            string ruta;
            if (c.StartsWith("\""))
            {
                int fin = c.IndexOf('"', 1);
                if (fin < 0) return null;
                ruta = c.Substring(1, fin - 1);
            }
            else
            {
                int exe = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                ruta = exe > 0 ? c.Substring(0, exe + 4) : c;
                int coma = ruta.IndexOf(',');
                if (coma > 0) ruta = ruta.Substring(0, coma); // iconos tipo "archivo.dll,0"
            }
            ruta = ruta.Trim();
            if (ruta.Length < 4 || ruta[1] != ':' || ruta[2] != '\\') return null; // solo rutas absolutas locales
            return ruta;
        }

        private static readonly string CarpetaWindows =
            Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\') + "\\";

        /// <summary>
        /// true si la ruta existe o si no conviene tocarla. Todo lo que está dentro de C:\Windows lo
        /// gestiona el propio Windows, así que nunca se considera huérfano.
        /// </summary>
        private static bool Existe(string ruta)
        {
            if (ruta.StartsWith(CarpetaWindows, StringComparison.OrdinalIgnoreCase)) return true;
            try { return File.Exists(ruta) || Directory.Exists(ruta); }
            catch { return true; } // ante la duda, no se toca
        }

        /// <summary>Las entradas de 32 bits (WOW6432Node) ven SysWOW64 como System32.</summary>
        private static string Ruta32(string ruta, string clave)
        {
            if (ruta == null || clave.IndexOf("WOW6432Node", StringComparison.OrdinalIgnoreCase) < 0) return ruta;
            string sys32 = Path.Combine(CarpetaWindows, "System32") + "\\";
            if (ruta.StartsWith(sys32, StringComparison.OrdinalIgnoreCase))
                return Path.Combine(CarpetaWindows, "SysWOW64") + "\\" + ruta.Substring(sys32.Length);
            return ruta;
        }

        private static void Desinstaladores(List<EntradaHuerfana> l, RegistryHive hive, string ruta)
        {
            using (RegistryKey k = Abrir(hive, ruta))
            {
                if (k == null) return;
                foreach (string sub in k.GetSubKeyNames())
                {
                    using (RegistryKey s = k.OpenSubKey(sub, false))
                    {
                        if (s == null) continue;
                        string nombre = s.GetValue("DisplayName") as string;
                        if (string.IsNullOrEmpty(nombre)) continue;
                        string desinst = s.GetValue("UninstallString") as string;
                        string ubic = s.GetValue("InstallLocation") as string;
                        if (desinst != null && desinst.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                        string exe = Ruta32(RutaDeComando(desinst), ruta);
                        string carpeta = string.IsNullOrWhiteSpace(ubic) ? null : Environment.ExpandEnvironmentVariables(ubic.Trim().Trim('"'));
                        bool exeFalta = exe != null && !Existe(exe);
                        bool carpetaFalta = carpeta != null && carpeta.Length > 3 && !Existe(carpeta);
                        bool sinDatos = exe == null && carpeta == null;
                        if (sinDatos) continue;
                        if ((exe == null || exeFalta) && (carpeta == null || carpetaFalta))
                        {
                            EntradaHuerfana e = new EntradaHuerfana();
                            e.Tipo = L.T("Programa desinstalado (entrada en «Aplicaciones instaladas»)", "Uninstalled program (entry in \"Installed apps\")");
                            e.Nombre = nombre;
                            e.Detalle = L.T("Ya no existe: ", "No longer exists: ") + (exe ?? carpeta);
                            e.Hive = hive;
                            e.Ruta = ruta + "\\" + sub;
                            l.Add(e);
                        }
                    }
                }
            }
        }

        private static void RutasDeApps(List<EntradaHuerfana> l, RegistryHive hive)
        {
            string ruta = (hive == RegistryHive.LocalMachine ? "SOFTWARE" : "Software") + @"\Microsoft\Windows\CurrentVersion\App Paths";
            using (RegistryKey k = Abrir(hive, ruta))
            {
                if (k == null) return;
                foreach (string sub in k.GetSubKeyNames())
                {
                    using (RegistryKey s = k.OpenSubKey(sub, false))
                    {
                        if (s == null) continue;
                        string exe = RutaDeComando(s.GetValue("") as string);
                        if (exe == null || Existe(exe)) continue;
                        EntradaHuerfana e = new EntradaHuerfana();
                        e.Tipo = L.T("Ruta de aplicación inexistente", "Missing app path");
                        e.Nombre = sub;
                        e.Detalle = L.T("Ya no existe: ", "No longer exists: ") + exe;
                        e.Hive = hive;
                        e.Ruta = ruta + "\\" + sub;
                        l.Add(e);
                    }
                }
            }
        }

        private static void ValoresQueSonRutas(List<EntradaHuerfana> l, RegistryHive hive, string ruta, string tipo, bool sonCarpetas)
        {
            using (RegistryKey k = Abrir(hive, ruta))
            {
                if (k == null) return;
                foreach (string valor in k.GetValueNames())
                {
                    string p = Ruta32(RutaDeComando("\"" + valor.TrimEnd('\\') + "\""), ruta);
                    if (p == null) continue;
                    if (sonCarpetas ? Directory.Exists(p) : Existe(p)) continue;
                    EntradaHuerfana e = new EntradaHuerfana();
                    e.Tipo = tipo;
                    e.Nombre = Path.GetFileName(p);
                    e.Detalle = p;
                    e.Hive = hive;
                    e.Ruta = ruta;
                    e.Valor = valor;
                    l.Add(e);
                }
            }
        }

        private static void CacheMui(List<EntradaHuerfana> l)
        {
            const string ruta = @"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\MuiCache";
            using (RegistryKey k = Abrir(RegistryHive.CurrentUser, ruta))
            {
                if (k == null) return;
                foreach (string valor in k.GetValueNames())
                {
                    int i = valor.LastIndexOf(".exe.", StringComparison.OrdinalIgnoreCase);
                    if (i < 0) continue;
                    string p = RutaDeComando("\"" + valor.Substring(0, i + 4) + "\"");
                    if (p == null || Existe(p)) continue;
                    EntradaHuerfana e = new EntradaHuerfana();
                    e.Tipo = L.T("Nombre en caché de programa inexistente", "Cached name of a missing program");
                    e.Nombre = Path.GetFileName(p);
                    e.Detalle = p;
                    e.Hive = RegistryHive.CurrentUser;
                    e.Ruta = ruta;
                    e.Valor = valor;
                    l.Add(e);
                }
            }
        }

        private static void InicioRoto(List<EntradaHuerfana> l, RegistryHive hive, string ruta)
        {
            using (RegistryKey k = Abrir(hive, ruta))
            {
                if (k == null) return;
                foreach (string valor in k.GetValueNames())
                {
                    string exe = Ruta32(RutaDeComando(k.GetValue(valor) as string), ruta);
                    if (exe == null || Existe(exe)) continue;
                    EntradaHuerfana e = new EntradaHuerfana();
                    e.Tipo = L.T("Programa de inicio inexistente", "Missing startup program");
                    e.Nombre = valor;
                    e.Detalle = L.T("Ya no existe: ", "No longer exists: ") + exe;
                    e.Hive = hive;
                    e.Ruta = ruta;
                    e.Valor = valor;
                    l.Add(e);
                }
            }
        }

        // ------------------------------------------------------------------ Limpieza con copia

        public static int Limpiar(List<EntradaHuerfana> entradas)
        {
            if (entradas.Count == 0) return 0;
            if (Sistema.Simulacion)
            {
                foreach (EntradaHuerfana e in entradas)
                    Registro.Info(L.T("Registro: se borraría ", "Registry: would delete ") + e.RutaReg + (e.Valor != null ? " → " + e.Valor : ""));
                return 0;
            }

            string carpeta = Path.Combine(CarpetaCopias, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(carpeta);

            // 1) Exportar cada clave afectada una sola vez.
            List<string> claves = entradas.Select(e => e.RutaReg).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            int n = 0;
            foreach (string clave in claves)
            {
                n++;
                string archivo = Path.Combine(carpeta, n.ToString("000") + ".reg");
                string salida;
                int c = Sistema.Ejecutar(Sistema.RutaSistema("reg.exe"), "export \"" + clave + "\" \"" + archivo + "\" /y /reg:64", out salida);
                if (c != 0)
                {
                    Registro.Error(L.T("No se pudo exportar ", "Could not export ") + clave + ": " + salida.Trim() + L.T(". No se borra nada.", ". Nothing is deleted."));
                    throw new InvalidOperationException(L.T("No se pudo hacer la copia de ", "Could not back up ") + clave + L.T(". No se ha borrado nada.", ". Nothing was deleted."));
                }
            }
            StringBuilder resumen = new StringBuilder();
            foreach (EntradaHuerfana e in entradas)
                resumen.AppendLine(e.Tipo + "\t" + e.RutaReg + "\t" + (e.Valor ?? L.T("(clave completa)", "(whole key)")) + "\t" + e.Detalle);
            File.WriteAllText(Path.Combine(carpeta, "resumen.txt"), resumen.ToString(), Encoding.UTF8);
            Registro.Info(L.T("Copia del registro guardada en ", "Registry backup saved in ") + carpeta);

            // 2) Borrar.
            int borradas = 0;
            foreach (EntradaHuerfana e in entradas)
            {
                try
                {
                    using (RegistryKey b = RegistryKey.OpenBaseKey(e.Hive, RegistryView.Registry64))
                    {
                        if (e.Valor == null)
                        {
                            b.DeleteSubKeyTree(e.Ruta, false);
                        }
                        else
                        {
                            using (RegistryKey k = b.OpenSubKey(e.Ruta, true))
                            {
                                if (k != null) k.DeleteValue(e.Valor, false);
                            }
                        }
                    }
                    borradas++;
                    Registro.Info(L.T("Registro: borrado ", "Registry: deleted ") + e.RutaReg + (e.Valor != null ? " → " + e.Valor : "") + " (" + e.Tipo + ")");
                }
                catch (Exception ex)
                {
                    Registro.Error(L.T("Registro: no se pudo borrar ", "Registry: could not delete ") + e.RutaReg + ": " + ex.Message);
                }
            }
            return borradas;
        }

        public static List<CopiaRegistro> Copias()
        {
            List<CopiaRegistro> l = new List<CopiaRegistro>();
            if (!Directory.Exists(CarpetaCopias)) return l;
            foreach (string d in Directory.GetDirectories(CarpetaCopias).OrderByDescending(x => x))
            {
                CopiaRegistro c = new CopiaRegistro();
                c.Carpeta = d;
                c.Fecha = Directory.GetCreationTime(d);
                string resumen = Path.Combine(d, "resumen.txt");
                c.Entradas = File.Exists(resumen) ? File.ReadAllLines(resumen).Length : 0;
                c.Restaurada = File.Exists(Path.Combine(d, "restaurada.txt"));
                l.Add(c);
            }
            return l;
        }

        public static void Restaurar(CopiaRegistro copia)
        {
            if (Sistema.Simulacion)
            {
                Registro.Info(L.T("Se importarían las copias del registro de ", "Would import the registry backups from ") + copia.Carpeta);
                return;
            }
            foreach (string reg in Directory.GetFiles(copia.Carpeta, "*.reg").OrderBy(x => x))
            {
                string salida;
                int c = Sistema.Ejecutar(Sistema.RutaSistema("reg.exe"), "import \"" + reg + "\" /reg:64", out salida);
                if (c != 0) throw new InvalidOperationException(L.T("Error al importar ", "Error importing ") + Path.GetFileName(reg) + ": " + salida.Trim());
            }
            File.WriteAllText(Path.Combine(copia.Carpeta, "restaurada.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Registro.Info(L.T("Registro restaurado desde ", "Registry restored from ") + copia.Carpeta);
        }
    }
}
