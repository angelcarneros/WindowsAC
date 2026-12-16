using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace WindowsAC.Nucleo
{
    /// <summary>Utilidades comunes: rutas, ejecución de procesos y modo simulación.</summary>
    public static class Sistema
    {
        /// <summary>Si es true, ninguna operación modifica el equipo: solo se registra lo que se haría.</summary>
        public static bool Simulacion;

        /// <summary>Nombre de la carpeta de copias que se crea en el Escritorio.</summary>
        public const string NombreCarpetaDatos = "Backups WindowsAC";

        // Ubicación de la versión 1.0.0; si existe, se traslada al Escritorio.
        private static readonly string carpetaAntigua = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WindowsAC");

        private static string carpetaDatos;

        /// <summary>Mensaje del traslado desde la ubicación antigua, para anotarlo en el registro al arrancar.</summary>
        public static string MensajeTraslado;

        /// <summary>
        /// Carpeta con el registro de acciones, las copias de cada ajuste, las copias del registro y la cuarentena:
        /// «Escritorio\Backups WindowsAC».
        /// </summary>
        public static string CarpetaDatos
        {
            get
            {
                if (carpetaDatos == null) carpetaDatos = ResolverCarpetaDatos();
                return carpetaDatos;
            }
        }

        /// <summary>Solo para pruebas: usa otra carpeta de datos.</summary>
        internal static void FijarCarpetaDatos(string ruta)
        {
            carpetaDatos = ruta;
        }

        private static string ResolverCarpetaDatos()
        {
            return ResolverCarpetaDatos(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), carpetaAntigua);
        }

        /// <summary>Elige la carpeta de datos y traslada la antigua si hace falta (separado para poder probarlo).</summary>
        internal static string ResolverCarpetaDatos(string escritorio, string carpetaAntigua)
        {
            if (string.IsNullOrEmpty(escritorio)) return carpetaAntigua;
            string nueva = Path.Combine(escritorio, NombreCarpetaDatos);

            bool hayAntigua;
            try { hayAntigua = Directory.Exists(carpetaAntigua) && Directory.EnumerateFileSystemEntries(carpetaAntigua).Any(); }
            catch { hayAntigua = false; }
            if (!hayAntigua) return nueva;

            // En simulación no se mueve nada: se sigue usando la carpeta antigua.
            if (Simulacion) return carpetaAntigua;

            try
            {
                if (!Directory.Exists(nueva) &&
                    string.Equals(Path.GetPathRoot(nueva), Path.GetPathRoot(carpetaAntigua), StringComparison.OrdinalIgnoreCase))
                {
                    Directory.Move(carpetaAntigua, nueva);
                }
                else
                {
                    CopiarCarpeta(carpetaAntigua, nueva);
                    Directory.Delete(carpetaAntigua, true);
                }
                MensajeTraslado = L.T("Copias trasladadas de ", "Backups moved from ") + carpetaAntigua + L.T(" a ", " to ") + nueva + ".";
                return nueva;
            }
            catch (Exception ex)
            {
                // Si no se puede trasladar, se sigue usando la antigua para no repartir las copias en dos sitios.
                MensajeTraslado = L.T("No se pudieron trasladar las copias al Escritorio (", "Could not move the backups to the Desktop (") + ex.Message + L.T("); se siguen usando en ", "); still using ") + carpetaAntigua + ".";
                return carpetaAntigua;
            }
        }

        private static void CopiarCarpeta(string origen, string destino)
        {
            Directory.CreateDirectory(destino);
            foreach (string f in Directory.GetFiles(origen))
            {
                string d = Path.Combine(destino, Path.GetFileName(f));
                if (!File.Exists(d)) File.Copy(f, d);
                else if (Path.GetFileName(f).Equals("registro.log", StringComparison.OrdinalIgnoreCase))
                    File.WriteAllText(d, File.ReadAllText(f, Encoding.UTF8) + File.ReadAllText(d, Encoding.UTF8), Encoding.UTF8);
            }
            foreach (string sub in Directory.GetDirectories(origen))
                CopiarCarpeta(sub, Path.Combine(destino, Path.GetFileName(sub)));
        }

        /// <summary>Crea la carpeta de datos con una nota que explica para qué sirve.</summary>
        public static void AsegurarCarpetaDatos()
        {
            Directory.CreateDirectory(CarpetaDatos);
            string nota = Path.Combine(CarpetaDatos, "README.txt");
            if (File.Exists(nota)) return;
            try
            {
                File.WriteAllText(nota,
                    "This folder is created by WindowsAC.\r\n\r\n" +
                    "It holds what is needed to UNDO changes:\r\n" +
                    "  copias\\            original state of each tweak (used when you switch it off)\r\n" +
                    "  copias\\registro\\   .reg backups of the registry before cleaning it\r\n" +
                    "  cuarentena\\        leftover folders that were moved (they can be restored from the app)\r\n" +
                    "  registro.log       everything the app has done\r\n\r\n" +
                    "Don't delete it while you may want to undo changes.\r\n" +
                    "If you move it, WindowsAC will create a new one and won't find the backups.\r\n\r\n" +
                    "------------------------------------------------------------\r\n\r\n" +
                    "Esta carpeta la crea WindowsAC.\r\n\r\n" +
                    "Contiene lo necesario para DESHACER los cambios:\r\n" +
                    "  copias\\            estado original de cada ajuste (se usa al apagar el interruptor)\r\n" +
                    "  copias\\registro\\   copias .reg del registro antes de limpiarlo\r\n" +
                    "  cuarentena\\        carpetas sobrantes movidas (se pueden devolver desde la app)\r\n" +
                    "  registro.log       todo lo que ha hecho la app\r\n\r\n" +
                    "No la borres mientras quieras poder deshacer cambios.\r\n" +
                    "Si la mueves de sitio, WindowsAC creará otra nueva y no encontrará las copias.\r\n",
                    Encoding.UTF8);
            }
            catch { }
        }

        public static string CarpetaCopias
        {
            get { return Path.Combine(CarpetaDatos, "copias"); }
        }

        public static bool EsAdministrador()
        {
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            {
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        public static string RutaSistema(string exe)
        {
            return Path.Combine(Environment.SystemDirectory, exe);
        }

        public static int Ejecutar(string exe, string argumentos, out string salida)
        {
            return Ejecutar(exe, argumentos, null, out salida);
        }

        public static int Ejecutar(string exe, string argumentos, Encoding codificacion, out string salida)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, argumentos);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            if (codificacion != null)
            {
                psi.StandardOutputEncoding = codificacion;
                psi.StandardErrorEncoding = codificacion;
            }
            using (Process p = Process.Start(psi))
            {
                Task<string> error = p.StandardError.ReadToEndAsync();
                string texto = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                salida = (texto + error.Result).TrimStart('﻿');
                return p.ExitCode;
            }
        }

        /// <summary>Ejecuta un script de Windows PowerShell 5.1 y devuelve su salida en UTF-8.</summary>
        public static int PowerShell(string script, out string salida)
        {
            string completo = "$ProgressPreference='SilentlyContinue';" +
                              "[Console]::OutputEncoding=New-Object System.Text.UTF8Encoding $false;" + script;
            string b64 = Convert.ToBase64String(Encoding.Unicode.GetBytes(completo));
            string ps = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            return Ejecutar(ps, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + b64,
                new UTF8Encoding(false), out salida);
        }

        /// <summary>Cadena literal de PowerShell entre comillas simples.</summary>
        public static string Literal(string s)
        {
            return "'" + s.Replace("'", "''") + "'";
        }

        [DllImport("kernel32.dll")]
        private static extern int GetOEMCP();

        public static Encoding CodificacionOem()
        {
            try { return Encoding.GetEncoding(GetOEMCP()); }
            catch { return Encoding.UTF8; }
        }

        /// <summary>Reinicia el Explorador para que se apliquen ajustes de la barra de tareas y del Explorador.</summary>
        public static void ReiniciarExplorador()
        {
            if (Simulacion)
            {
                Registro.Info(L.T("Se reiniciaría el Explorador de Windows.", "Windows Explorer would be restarted."));
                return;
            }
            Registro.Info(L.T("Reiniciando el Explorador de Windows…", "Restarting Windows Explorer…"));
            foreach (Process p in Process.GetProcessesByName("explorer"))
            {
                try { p.Kill(); p.WaitForExit(5000); }
                catch { }
                finally { p.Dispose(); }
            }
            // Windows vuelve a abrir el Explorador solo (y sin privilegios de administrador).
            // Solo si no lo hace en unos segundos se abre desde aquí.
            for (int i = 0; i < 10 && Process.GetProcessesByName("explorer").Length == 0; i++)
                System.Threading.Thread.Sleep(500);
            if (Process.GetProcessesByName("explorer").Length == 0)
                Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
        }

        public static string FormatearTamano(long bytes)
        {
            string[] unidades = { "B", "KB", "MB", "GB", "TB" };
            double v = bytes;
            int i = 0;
            while (v >= 1024 && i < unidades.Length - 1)
            {
                v /= 1024;
                i++;
            }
            CultureInfo es = L.Cultura;
            return (i == 0 ? v.ToString("0", es) : v.ToString("0.0", es)) + " " + unidades[i];
        }
    }
}
