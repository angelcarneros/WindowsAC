using System;
using System.IO;
using System.Text;

namespace WindowsAC.Nucleo
{
    /// <summary>Registro de todo lo que hace la aplicación (archivo + eventos para la interfaz).</summary>
    public static class Registro
    {
        private static readonly object cerrojo = new object();

        public static event Action<string> LineaNueva;

        public static string Archivo
        {
            get { return Path.Combine(Sistema.CarpetaDatos, "registro.log"); }
        }

        public static void Info(string mensaje) { Escribir("INFO ", mensaje); }
        public static void Aviso(string mensaje) { Escribir("AVISO", mensaje); }
        public static void Error(string mensaje) { Escribir("ERROR", mensaje); }

        private static void Escribir(string nivel, string mensaje)
        {
            string linea = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + nivel + "] " +
                           (Sistema.Simulacion ? "[SIMULACIÓN] " : "") + mensaje;
            lock (cerrojo)
            {
                try
                {
                    Directory.CreateDirectory(Sistema.CarpetaDatos);
                    File.AppendAllText(Archivo, linea + Environment.NewLine, Encoding.UTF8);
                }
                catch
                {
                    // Si no se puede escribir el archivo, al menos se muestra en pantalla.
                }
            }
            Action<string> h = LineaNueva;
            if (h != null) h(linea);
        }

        public static string LeerTodo()
        {
            lock (cerrojo)
            {
                try { return File.Exists(Archivo) ? File.ReadAllText(Archivo, Encoding.UTF8) : ""; }
                catch (Exception ex) { return "No se pudo leer el registro: " + ex.Message; }
            }
        }
    }
}
