using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace WindowsAC.Nucleo
{
    public class Objetivo
    {
        public string Carpeta;
        public string Patron;
        public bool Recursivo;

        public Objetivo(string carpeta, string patron, bool recursivo)
        {
            Carpeta = carpeta;
            Patron = patron;
            Recursivo = recursivo;
        }
    }

    public class CategoriaLimpieza
    {
        public string Nombre;
        public string Descripcion;
        public bool PorDefecto;
        public bool EsPapelera;
        public bool DetenerWindowsUpdate;
        public List<Objetivo> Objetivos = new List<Objetivo>();
        public long Tamano;
        public long Archivos;

        public CategoriaLimpieza(string nombre, string descripcion, bool porDefecto)
        {
            Nombre = nombre;
            Descripcion = descripcion;
            PorDefecto = porDefecto;
        }

        public CategoriaLimpieza Carpeta(string ruta)
        {
            Objetivos.Add(new Objetivo(ruta, "*", true));
            return this;
        }

        public CategoriaLimpieza Archivos_(string carpeta, string patron)
        {
            Objetivos.Add(new Objetivo(carpeta, patron, false));
            return this;
        }

        public bool Existe
        {
            get { return EsPapelera || Objetivos.Any(o => Directory.Exists(o.Carpeta)); }
        }
    }

    /// <summary>Análisis y borrado de temporales y cachés.</summary>
    public static class Limpieza
    {
        public static List<CategoriaLimpieza> Catalogo()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string localLow = Path.Combine(Path.GetDirectoryName(local), "LocalLow");
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string datosProgramas = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

            List<CategoriaLimpieza> lista = new List<CategoriaLimpieza>();

            lista.Add(new CategoriaLimpieza("Temporales del usuario",
                "Carpeta %TEMP%: restos de instaladores y programas.", true)
                .Carpeta(Path.GetTempPath()));

            lista.Add(new CategoriaLimpieza("Temporales de Windows",
                @"C:\Windows\Temp.", true)
                .Carpeta(Path.Combine(windows, "Temp")));

            AgregarChromium(lista, "Google Chrome", Path.Combine(local, @"Google\Chrome\User Data"));
            AgregarChromium(lista, "Microsoft Edge", Path.Combine(local, @"Microsoft\Edge\User Data"));
            AgregarChromium(lista, "Brave", Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data"));
            AgregarChromium(lista, "Vivaldi", Path.Combine(local, @"Vivaldi\User Data"));
            AgregarChromium(lista, "Opera", Path.Combine(local, @"Opera Software\Opera Stable"));
            AgregarChromium(lista, "Opera GX", Path.Combine(local, @"Opera Software\Opera GX Stable"));

            string perfilesFirefox = Path.Combine(local, @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(perfilesFirefox))
            {
                CategoriaLimpieza ff = new CategoriaLimpieza("Caché de Mozilla Firefox",
                    "Caché web de los perfiles. No borra historial, contraseñas ni sesiones. Cierra el navegador antes.", true);
                foreach (string perfil in DirectoriosSeguros(perfilesFirefox))
                {
                    ff.Carpeta(Path.Combine(perfil, "cache2"));
                    ff.Carpeta(Path.Combine(perfil, "startupCache"));
                }
                lista.Add(ff);
            }

            CategoriaLimpieza wu = new CategoriaLimpieza("Descargas de Windows Update",
                @"Paquetes ya descargados en SoftwareDistribution\Download. Se detiene Windows Update mientras se borran.", true)
                .Carpeta(Path.Combine(windows, @"SoftwareDistribution\Download"));
            wu.DetenerWindowsUpdate = true;
            lista.Add(wu);

            lista.Add(new CategoriaLimpieza("Caché de sombreadores de DirectX",
                "Se regenera sola. Los primeros arranques de juegos pueden tardar algo más.", true)
                .Carpeta(Path.Combine(local, "D3DSCache")));

            lista.Add(new CategoriaLimpieza("Caché de sombreadores de NVIDIA",
                "DXCache, GLCache y NV_Cache. Se regeneran solas.", true)
                .Carpeta(Path.Combine(local, @"NVIDIA\DXCache"))
                .Carpeta(Path.Combine(local, @"NVIDIA\GLCache"))
                .Carpeta(Path.Combine(localLow, @"NVIDIA\PerDriverVersion\DXCache"))
                .Carpeta(Path.Combine(localLow, @"NVIDIA\PerDriverVersion\GLCache"))
                .Carpeta(Path.Combine(datosProgramas, @"NVIDIA Corporation\NV_Cache")));

            lista.Add(new CategoriaLimpieza("Caché de sombreadores de AMD e Intel",
                "Cachés de sombreadores de otras tarjetas gráficas.", true)
                .Carpeta(Path.Combine(local, @"AMD\DxCache"))
                .Carpeta(Path.Combine(local, @"AMD\DxcCache"))
                .Carpeta(Path.Combine(local, @"AMD\GLCache"))
                .Carpeta(Path.Combine(local, @"AMD\VkCache"))
                .Carpeta(Path.Combine(localLow, @"Intel\ShaderCache")));

            lista.Add(new CategoriaLimpieza("Informes de errores y volcados",
                "Informes de Windows Error Reporting y volcados de programas que se cerraron.", true)
                .Carpeta(Path.Combine(datosProgramas, @"Microsoft\Windows\WER\ReportArchive"))
                .Carpeta(Path.Combine(datosProgramas, @"Microsoft\Windows\WER\ReportQueue"))
                .Carpeta(Path.Combine(local, @"Microsoft\Windows\WER\ReportArchive"))
                .Carpeta(Path.Combine(local, @"Microsoft\Windows\WER\ReportQueue"))
                .Carpeta(Path.Combine(local, "CrashDumps")));

            string explorer = Path.Combine(local, @"Microsoft\Windows\Explorer");
            lista.Add(new CategoriaLimpieza("Caché de miniaturas",
                "Miniaturas de imágenes y vídeos. El Explorador bloquea algunas mientras está abierto.", false)
                .Archivos_(explorer, "thumbcache_*.db")
                .Archivos_(explorer, "iconcache_*.db"));

            CategoriaLimpieza papelera = new CategoriaLimpieza("Papelera de reciclaje",
                "Vacía la papelera de todas las unidades. Esto sí borra archivos tuyos que ya enviaste a la papelera.", false);
            papelera.EsPapelera = true;
            lista.Add(papelera);

            return lista.Where(c => c.Existe).ToList();
        }

        private static void AgregarChromium(List<CategoriaLimpieza> lista, string navegador, string datosUsuario)
        {
            if (!Directory.Exists(datosUsuario)) return;
            CategoriaLimpieza c = new CategoriaLimpieza("Caché de " + navegador,
                "Caché web y de GPU de todos los perfiles. No borra historial, contraseñas ni sesiones. Cierra el navegador antes.", true);

            foreach (string sub in new[] { "ShaderCache", "GrShaderCache", "GraphiteDawnCache", "Cache", "Code Cache", "GPUCache" })
                c.Carpeta(Path.Combine(datosUsuario, sub));

            foreach (string perfil in DirectoriosSeguros(datosUsuario))
            {
                string nombre = Path.GetFileName(perfil);
                if (nombre == "Default" || nombre.StartsWith("Profile ") || nombre == "Guest Profile")
                {
                    foreach (string sub in new[] { "Cache", "Code Cache", "GPUCache" })
                        c.Carpeta(Path.Combine(perfil, sub));
                }
            }
            lista.Add(c);
        }

        private static string[] DirectoriosSeguros(string ruta)
        {
            try { return Directory.GetDirectories(ruta); }
            catch { return new string[0]; }
        }

        // ---------- Análisis ----------

        public static void Medir(CategoriaLimpieza c)
        {
            long tam = 0, num = 0;
            if (c.EsPapelera)
            {
                Papelera(out tam, out num);
            }
            else
            {
                foreach (Objetivo o in ObjetivosUnicos(c))
                {
                    Recorrer(o, delegate(FileInfo f)
                    {
                        try { tam += f.Length; num++; }
                        catch { }
                    });
                }
            }
            c.Tamano = tam;
            c.Archivos = num;
        }

        private static IEnumerable<Objetivo> ObjetivosUnicos(CategoriaLimpieza c)
        {
            HashSet<string> vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Objetivo o in c.Objetivos)
            {
                if (vistos.Add(o.Carpeta + "|" + o.Patron)) yield return o;
            }
        }

        /// <summary>Recorre los archivos sin seguir uniones ni enlaces simbólicos.</summary>
        private static void Recorrer(Objetivo o, Action<FileInfo> alArchivo)
        {
            DirectoryInfo raiz = new DirectoryInfo(o.Carpeta);
            if (!raiz.Exists) return;
            RecorrerCarpeta(raiz, o.Patron, o.Recursivo, alArchivo);
        }

        private static void RecorrerCarpeta(DirectoryInfo dir, string patron, bool recursivo, Action<FileInfo> alArchivo)
        {
            FileInfo[] archivos;
            try { archivos = dir.GetFiles(patron); }
            catch { archivos = new FileInfo[0]; }
            foreach (FileInfo f in archivos) alArchivo(f);

            if (!recursivo) return;
            DirectoryInfo[] subs;
            try { subs = dir.GetDirectories(); }
            catch { subs = new DirectoryInfo[0]; }
            foreach (DirectoryInfo s in subs)
            {
                if ((s.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                RecorrerCarpeta(s, "*", true, alArchivo);
            }
        }

        // ---------- Borrado ----------

        /// <summary>Borra el contenido de la categoría y devuelve los bytes liberados.</summary>
        public static long Limpiar(CategoriaLimpieza c)
        {
            if (Sistema.Simulacion)
            {
                Medir(c);
                Registro.Info("Limpieza '" + c.Nombre + "': se borrarían " + Sistema.FormatearTamano(c.Tamano) +
                              " (" + c.Archivos + " archivos).");
                return 0;
            }

            if (c.EsPapelera)
            {
                long tam, num;
                Papelera(out tam, out num);
                int r = SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
                if (r != 0 && num > 0)
                    Registro.Aviso("Vaciar la papelera devolvió el código 0x" + r.ToString("X8"));
                Registro.Info("Limpieza 'Papelera de reciclaje': liberados " + Sistema.FormatearTamano(tam) + " (" + num + " elementos).");
                return tam;
            }

            bool reanudarWu = false;
            if (c.DetenerWindowsUpdate) reanudarWu = DetenerServicio("wuauserv");

            long liberado = 0, borrados = 0, omitidos = 0;
            try
            {
                foreach (Objetivo o in ObjetivosUnicos(c))
                {
                    Recorrer(o, delegate(FileInfo f)
                    {
                        try
                        {
                            long len = f.Length;
                            if ((f.Attributes & FileAttributes.ReadOnly) != 0) f.Attributes = FileAttributes.Normal;
                            f.Delete();
                            liberado += len;
                            borrados++;
                        }
                        catch
                        {
                            omitidos++;
                        }
                    });
                    if (o.Recursivo && Directory.Exists(o.Carpeta))
                        BorrarCarpetasVacias(new DirectoryInfo(o.Carpeta), true);
                }
            }
            finally
            {
                if (reanudarWu) IniciarServicio("wuauserv");
            }

            Registro.Info("Limpieza '" + c.Nombre + "': liberados " + Sistema.FormatearTamano(liberado) + " (" +
                          borrados + " archivos borrados, " + omitidos + " omitidos por estar en uso o protegidos).");
            return liberado;
        }

        private static void BorrarCarpetasVacias(DirectoryInfo dir, bool esRaiz)
        {
            DirectoryInfo[] subs;
            try { subs = dir.GetDirectories(); }
            catch { return; }
            foreach (DirectoryInfo s in subs)
            {
                if ((s.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                BorrarCarpetasVacias(s, false);
            }
            if (esRaiz) return;
            try
            {
                if (!dir.EnumerateFileSystemInfos().Any()) dir.Delete(false);
            }
            catch { }
        }

        private static bool DetenerServicio(string nombre)
        {
            string salida;
            Sistema.Ejecutar(Sistema.RutaSistema("sc.exe"), "query " + nombre, out salida);
            bool enMarcha = salida.Contains("RUNNING");
            if (enMarcha)
            {
                Registro.Info("Deteniendo el servicio " + nombre + "…");
                Sistema.Ejecutar(Sistema.RutaSistema("net.exe"), "stop " + nombre + " /y", out salida);
            }
            return enMarcha;
        }

        private static void IniciarServicio(string nombre)
        {
            string salida;
            Registro.Info("Reiniciando el servicio " + nombre + "…");
            Sistema.Ejecutar(Sistema.RutaSistema("net.exe"), "start " + nombre, out salida);
        }

        // ---------- Papelera ----------

        [StructLayout(LayoutKind.Sequential)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        private const uint SHERB_NOCONFIRMATION = 0x1;
        private const uint SHERB_NOPROGRESSUI = 0x2;
        private const uint SHERB_NOSOUND = 0x4;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        private static void Papelera(out long tam, out long num)
        {
            SHQUERYRBINFO info = new SHQUERYRBINFO();
            info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO));
            if (SHQueryRecycleBin(null, ref info) == 0)
            {
                tam = info.i64Size;
                num = info.i64NumItems;
            }
            else
            {
                tam = 0;
                num = 0;
            }
        }
    }
}
