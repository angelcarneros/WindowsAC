using System;
using System.Collections.Generic;

namespace WindowsAC.Nucleo
{
    public class TareaProgramada
    {
        public string Carpeta;
        public string Nombre;
        public string Estado; // Ready, Running, Disabled, Queued, Unknown (no dependen del idioma)
        public string Autor;
        public string Descripcion;

        public string RutaCompleta
        {
            get { return Carpeta + Nombre; }
        }

        public bool Deshabilitada
        {
            get { return string.Equals(Estado, "Disabled", StringComparison.OrdinalIgnoreCase); }
        }

        public bool EsDeMicrosoft
        {
            get { return Carpeta.StartsWith(@"\Microsoft\", StringComparison.OrdinalIgnoreCase); }
        }

        public string EstadoTexto
        {
            get
            {
                switch (Estado)
                {
                    case "Disabled": return L.T("Desactivada", "Disabled");
                    case "Ready": return L.T("Activada", "Enabled");
                    case "Running": return L.T("En ejecución", "Running");
                    case "Queued": return L.T("En cola", "Queued");
                    default: return Estado;
                }
            }
        }
    }

    /// <summary>Lectura y cambio de tareas programadas mediante los cmdlets de ScheduledTasks.</summary>
    public static class Tareas
    {
        private static readonly object cerrojo = new object();
        private static List<TareaProgramada> cache;

        private const string ScriptListar =
            "Get-ScheduledTask | ForEach-Object { " +
            "$a = [string]$_.Author; $d = [string]$_.Description; " +
            "($_.TaskPath, $_.TaskName, [string]$_.State, ($a -replace '[\\t\\r\\n]',' '), ($d -replace '[\\t\\r\\n]',' ')) -join \"`t\" }";

        public static List<TareaProgramada> Listar(bool forzar)
        {
            lock (cerrojo)
            {
                if (cache != null && !forzar) return cache;
                List<TareaProgramada> lista = new List<TareaProgramada>();
                string salida;
                Sistema.PowerShell(ScriptListar, out salida);
                foreach (string linea in salida.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] p = linea.Split('\t');
                    if (p.Length < 3 || !p[0].StartsWith("\\")) continue;
                    TareaProgramada t = new TareaProgramada();
                    t.Carpeta = p[0];
                    t.Nombre = p[1];
                    t.Estado = p[2];
                    t.Autor = p.Length > 3 ? p[3] : "";
                    t.Descripcion = p.Length > 4 ? p[4] : "";
                    lista.Add(t);
                }
                cache = lista;
                return cache;
            }
        }

        public static TareaProgramada Buscar(string rutaCompleta)
        {
            foreach (TareaProgramada t in Listar(false))
            {
                if (string.Equals(t.RutaCompleta, rutaCompleta, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Activa o desactiva una tarea. Lanza una excepción si Windows lo rechaza.</summary>
        public static void CambiarEstado(TareaProgramada t, bool activar)
        {
            string accion = (activar ? L.T("Activar tarea ", "Enable task ") : L.T("Desactivar tarea ", "Disable task ")) + t.RutaCompleta;
            if (Sistema.Simulacion)
            {
                Registro.Info(accion);
                return;
            }
            string cmdlet = activar ? "Enable-ScheduledTask" : "Disable-ScheduledTask";
            string script = "try { " + cmdlet + " -TaskPath " + Sistema.Literal(t.Carpeta) +
                            " -TaskName " + Sistema.Literal(t.Nombre) + " -ErrorAction Stop | Out-Null; 'RESULTADO:OK' } " +
                            "catch { 'RESULTADO:ERROR ' + $_.Exception.Message }";
            string salida;
            Sistema.PowerShell(script, out salida);
            if (salida.Contains("RESULTADO:OK"))
            {
                t.Estado = activar ? "Ready" : "Disabled";
                Registro.Info(accion + L.T(": hecho.", ": done."));
                return;
            }
            string error = salida.Trim();
            int i = error.IndexOf("RESULTADO:ERROR", StringComparison.Ordinal);
            if (i >= 0) error = error.Substring(i + "RESULTADO:ERROR".Length).Trim();
            Registro.Error(accion + ": " + error);
            throw new InvalidOperationException(error);
        }
    }
}
