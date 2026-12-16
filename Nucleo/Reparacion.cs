using System;
using System.Diagnostics;
using System.Text;

namespace WindowsAC.Nucleo
{
    /// <summary>
    /// Búfer de consola que entiende el retorno de carro: DISM y SFC reescriben la línea de progreso.
    /// </summary>
    public class ConsolaEnVivo
    {
        private readonly object cerrojo = new object();
        private readonly StringBuilder hecho = new StringBuilder();
        private readonly StringBuilder linea = new StringBuilder();
        private bool retorno;
        private bool cambiado;

        public void Agregar(char c)
        {
            lock (cerrojo)
            {
                if (c == '\0') return;
                if (c == '\r')
                {
                    retorno = true;
                }
                else if (c == '\n')
                {
                    hecho.Append(linea).Append("\r\n");
                    linea.Length = 0;
                    retorno = false;
                }
                else
                {
                    if (retorno)
                    {
                        linea.Length = 0;
                        retorno = false;
                    }
                    linea.Append(c);
                }
                cambiado = true;
            }
        }

        public void AgregarLinea(string texto)
        {
            foreach (char c in texto) Agregar(c);
            Agregar('\n');
        }

        public void Limpiar()
        {
            lock (cerrojo)
            {
                hecho.Length = 0;
                linea.Length = 0;
                retorno = false;
                cambiado = true;
            }
        }

        /// <summary>Devuelve el texto si cambió desde la última llamada; si no, null.</summary>
        public string TomarSiCambio()
        {
            lock (cerrojo)
            {
                if (!cambiado) return null;
                cambiado = false;
                return hecho.ToString() + linea.ToString();
            }
        }
    }

    public static class Reparacion
    {
        private static Process actual;
        private static bool cancelado;

        public static bool Cancelado
        {
            get { return cancelado; }
        }

        public static void Reiniciar()
        {
            cancelado = false;
        }

        /// <summary>Ejecuta un programa de consola volcando su salida en vivo. Devuelve el código de salida.</summary>
        public static int Ejecutar(string exe, string argumentos, Encoding codificacion, ConsolaEnVivo consola)
        {
            consola.AgregarLinea("> " + exe + " " + argumentos);
            Registro.Info("Ejecutando: " + exe + " " + argumentos);
            if (Sistema.Simulacion)
            {
                consola.AgregarLinea("[SIMULACIÓN] No se ejecuta.");
                return 0;
            }

            ProcessStartInfo psi = new ProcessStartInfo(exe, argumentos);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = codificacion;
            psi.StandardErrorEncoding = codificacion;

            using (Process p = Process.Start(psi))
            {
                actual = p;
                System.Threading.Tasks.Task<string> error = p.StandardError.ReadToEndAsync();
                char[] buf = new char[256];
                int n;
                while ((n = p.StandardOutput.Read(buf, 0, buf.Length)) > 0)
                {
                    for (int i = 0; i < n; i++) consola.Agregar(buf[i]);
                }
                p.WaitForExit();
                string err = error.Result;
                if (!string.IsNullOrEmpty(err)) consola.AgregarLinea(err);
                actual = null;
                consola.AgregarLinea("");
                consola.AgregarLinea("Código de salida: " + p.ExitCode);
                Registro.Info(Path(exe) + " terminó con código " + p.ExitCode + (cancelado ? " (cancelado)" : ""));
                return p.ExitCode;
            }
        }

        private static string Path(string exe)
        {
            return System.IO.Path.GetFileName(exe);
        }

        public static void Cancelar()
        {
            cancelado = true;
            Process p = actual;
            try
            {
                if (p != null && !p.HasExited)
                {
                    p.Kill();
                    Registro.Aviso("Reparación cancelada por el usuario.");
                }
            }
            catch { }
        }

        public static int Dism(ConsolaEnVivo consola)
        {
            return Ejecutar(Sistema.RutaSistema("dism.exe"), "/Online /Cleanup-Image /RestoreHealth",
                Sistema.CodificacionOem(), consola);
        }

        public static int Sfc(ConsolaEnVivo consola)
        {
            // SFC escribe en UTF-16 cuando la salida está redirigida.
            return Ejecutar(Sistema.RutaSistema("sfc.exe"), "/scannow", Encoding.Unicode, consola);
        }
    }
}
