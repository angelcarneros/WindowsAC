using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WindowsAC.Nucleo
{
    /// <summary>Datos del equipo para el panel principal (solo lectura).</summary>
    public class InfoEquipo
    {
        public string Windows = "";
        public string Procesador = "";
        public string Grafica = "";
        public long RamTotal;
        public long RamLibre;
        public long DiscoTotal;
        public long DiscoLibre;
        public string Unidad = "C:";
        public TimeSpan Encendido;
        public string Equipo = Environment.MachineName;

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        public static InfoEquipo Leer()
        {
            InfoEquipo i = new InfoEquipo();
            try
            {
                using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                {
                    using (RegistryKey k = b.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    {
                        if (k != null)
                        {
                            string nombre = Convert.ToString(k.GetValue("ProductName"));
                            int build;
                            int.TryParse(Convert.ToString(k.GetValue("CurrentBuildNumber")), out build);
                            if (build >= 22000) nombre = nombre.Replace("Windows 10", "Windows 11"); // ProductName no se actualizó en 11
                            string version = Convert.ToString(k.GetValue("DisplayVersion"));
                            i.Windows = nombre + (version.Length > 0 ? " " + version : "") + L.T(" (compilación ", " (build ") + build + "." + k.GetValue("UBR", 0) + ")";
                        }
                    }
                    using (RegistryKey k = b.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    {
                        if (k != null) i.Procesador = Convert.ToString(k.GetValue("ProcessorNameString")).Trim();
                    }
                    using (RegistryKey k = b.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                    {
                        if (k != null)
                        {
                            List<string> gpus = new List<string>();
                            foreach (string sub in k.GetSubKeyNames().Where(s => s.Length == 4))
                            {
                                try
                                {
                                    using (RegistryKey g = k.OpenSubKey(sub))
                                    {
                                        string d = g == null ? null : g.GetValue("DriverDesc") as string;
                                        if (!string.IsNullOrEmpty(d) && !d.Contains("Basic") && !gpus.Contains(d)) gpus.Add(d);
                                    }
                                }
                                catch { }
                            }
                            i.Grafica = string.Join(" + ", gpus.ToArray());
                        }
                    }
                }
            }
            catch { }

            MEMORYSTATUSEX m = new MEMORYSTATUSEX();
            m.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref m))
            {
                i.RamTotal = (long)m.ullTotalPhys;
                i.RamLibre = (long)m.ullAvailPhys;
            }

            try
            {
                string raiz = Path.GetPathRoot(Environment.SystemDirectory);
                DriveInfo d = new DriveInfo(raiz);
                i.Unidad = raiz.TrimEnd('\\');
                i.DiscoTotal = d.TotalSize;
                i.DiscoLibre = d.AvailableFreeSpace;
            }
            catch { }

            i.Encendido = TimeSpan.FromMilliseconds(GetTickCount64());
            return i;
        }
    }

    /// <summary>Resultado del análisis completo del panel principal.</summary>
    public class ResultadoAnalisis
    {
        public long Basura;
        public int EntradasRegistro;
        public int CarpetasSobrantes;
        public int ProgramasInicio;
        public Dictionary<string, int[]> Ajustes = new Dictionary<string, int[]>(); // categoría → {aplicados, total, recomendadosPendientes}
        public DateTime Fecha;

        public int Puntuacion(InfoEquipo eq)
        {
            double p = 100;
            int[] priv;
            if (Ajustes.TryGetValue(Catalogo.Privacidad, out priv) && priv[1] > 0) p -= 30.0 * (priv[1] - priv[0]) / priv[1];
            int[] rend;
            if (Ajustes.TryGetValue(Catalogo.Rendimiento, out rend) && rend[1] > 0) p -= 15.0 * (rend[1] - rend[0]) / rend[1];
            p -= Math.Min(15, Basura / (1024.0 * 1024 * 1024) * 5);
            p -= Math.Min(10, Math.Max(0, ProgramasInicio - 6) * 2);
            if (eq.DiscoTotal > 0)
            {
                double libre = (double)eq.DiscoLibre / eq.DiscoTotal;
                if (libre < 0.10) p -= 15;
                else if (libre < 0.20) p -= 6;
            }
            p -= Math.Min(5, EntradasRegistro / 60.0);
            return (int)Math.Round(Math.Max(0, Math.Min(100, p)));
        }

        public static ResultadoAnalisis Ejecutar(Action<string> estado)
        {
            ResultadoAnalisis r = new ResultadoAnalisis();
            estado(L.T("Midiendo temporales y cachés…", "Measuring temporary files and caches…"));
            foreach (CategoriaLimpieza c in Limpieza.Catalogo().Where(x => x.PorDefecto))
            {
                Limpieza.Medir(c);
                r.Basura += c.Tamano;
            }
            estado(L.T("Revisando el registro…", "Checking the registry…"));
            r.EntradasRegistro = LimpiezaRegistro.Analizar().Count;
            estado(L.T("Buscando restos de programas…", "Looking for program leftovers…"));
            r.CarpetasSobrantes = Restos.Analizar().Count;
            estado(L.T("Contando programas de inicio…", "Counting startup apps…"));
            r.ProgramasInicio = Inicio.Listar().Count(e => e.Activado);
            estado(L.T("Comprobando los ajustes…", "Checking tweaks…"));
            r.Ajustes = EstadoAjustes();
            r.Fecha = DateTime.Now;
            Registro.Info(L.T("Análisis del sistema: ", "System scan: ") + Sistema.FormatearTamano(r.Basura) + L.T(" de temporales, ", " of temporary files, ") + r.EntradasRegistro +
                          L.T(" entradas huérfanas, ", " orphaned entries, ") + r.CarpetasSobrantes + L.T(" carpetas sobrantes, ", " leftover folders, ") + r.ProgramasInicio + L.T(" programas de inicio.", " startup apps."));
            return r;
        }

        public static Dictionary<string, int[]> EstadoAjustes()
        {
            Tareas.Listar(true);
            Dictionary<string, int[]> d = new Dictionary<string, int[]>();
            foreach (string cat in Catalogo.Categorias) d[cat] = new int[3];
            foreach (Ajuste a in Catalogo.Todos)
            {
                bool ap;
                try { ap = GestorAjustes.EstaAplicado(a); }
                catch { ap = false; }
                int[] v = d[a.Categoria];
                if (ap) v[0]++;
                v[1]++;
                if (!ap && a.Recomendado) v[2]++;
            }
            return d;
        }
    }
}
