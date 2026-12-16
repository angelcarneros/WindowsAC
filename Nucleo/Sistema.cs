using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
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

        public static readonly string CarpetaDatos = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WindowsAC");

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
                Registro.Info("Se reiniciaría el Explorador de Windows.");
                return;
            }
            Registro.Info("Reiniciando el Explorador de Windows…");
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
            CultureInfo es = new CultureInfo("es-ES");
            return (i == 0 ? v.ToString("0", es) : v.ToString("0.0", es)) + " " + unidades[i];
        }
    }
}
