using System;
using System.Globalization;
using Microsoft.Win32;

namespace WindowsAC
{
    /// <summary>
    /// Idioma de la interfaz. El inglés es el principal; el español es la alternativa.
    /// Cada texto se escribe en los dos idiomas en el mismo sitio: L.T("español", "English").
    /// </summary>
    public static class L
    {
        private const string Clave = @"Software\WindowsAC";
        private const string Valor = "Language";

        /// <summary>True: inglés (por defecto). False: español.</summary>
        public static bool Ingles = true;

        /// <summary>Solo para pruebas: cambia el idioma sin guardarlo en el registro.</summary>
        internal static bool SoloMemoria = false;

        /// <summary>Elige el texto del idioma actual.</summary>
        public static string T(string es, string en)
        {
            return Ingles ? en : es;
        }

        /// <summary>Código corto del idioma actual: "en" o "es".</summary>
        public static string Codigo
        {
            get { return Ingles ? "en" : "es"; }
        }

        /// <summary>Lee el idioma guardado. Sin preferencia guardada, inglés.</summary>
        public static void Cargar()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Clave))
                {
                    string v = k == null ? null : k.GetValue(Valor) as string;
                    Ingles = !string.Equals(v, "es", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                Ingles = true;
            }
        }

        /// <summary>Cambia el idioma y lo recuerda para la próxima vez (en HKCU, solo la preferencia de la app).</summary>
        public static void Guardar(bool ingles)
        {
            Ingles = ingles;
            if (SoloMemoria) return;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Clave))
                {
                    k.SetValue(Valor, Codigo, RegistryValueKind.String);
                }
            }
            catch { }
        }

        /// <summary>Fecha corta: 16/12/2026 o Dec 16, 2026.</summary>
        public static string Fecha(DateTime d)
        {
            return Ingles ? d.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) : d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>Fecha y hora: 16/12/2026 09:42 o Dec 16, 2026 09:42 (con segundos si se pide).</summary>
        public static string FechaHora(DateTime d, bool segundos = false)
        {
            string h = segundos ? " HH:mm:ss" : " HH:mm";
            return d.ToString((Ingles ? "MMM d, yyyy" : "dd/MM/yyyy") + h, CultureInfo.InvariantCulture);
        }

        /// <summary>Formato de números según el idioma (1,234.5 en inglés; 1.234,5 en español).</summary>
        public static CultureInfo Cultura
        {
            get { return Ingles ? CultureInfo.GetCultureInfo("en-US") : CultureInfo.GetCultureInfo("es-ES"); }
        }
    }
}
