using System;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using WindowsAC.Interfaz;
using WindowsAC.Nucleo;

namespace WindowsAC
{
    // Nota: el código se mantiene compatible con C# 5 a propósito, para poder
    // comprobarlo también con el compilador que trae Windows (csc de .NET Framework).
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
#if NET
            // DISM escribe en la página de códigos OEM (850 en español).
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            L.Cargar();
            string paginaInicial = null;
            foreach (string a in args)
            {
                string arg = a.TrimStart('-', '/');
                if (arg.Equals("simulacion", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("simulación", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("simulation", StringComparison.OrdinalIgnoreCase))
                {
                    Sistema.Simulacion = true;
                }
                else if (arg.StartsWith("pagina=", StringComparison.OrdinalIgnoreCase))
                {
                    paginaInicial = arg.Substring("pagina=".Length);
                }
                else if (arg.StartsWith("page=", StringComparison.OrdinalIgnoreCase))
                {
                    paginaInicial = arg.Substring("page=".Length);
                }
                else if (arg.StartsWith("lang=", StringComparison.OrdinalIgnoreCase))
                {
                    // Solo para esta ejecución: no cambia la preferencia guardada.
                    L.Ingles = !arg.Substring("lang=".Length).Equals("es", StringComparison.OrdinalIgnoreCase);
                }
            }

            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                Registro.Error("Error no controlado: " + e.Exception);
                MessageBox.Show(L.T("Se produjo un error inesperado:\n\n", "An unexpected error occurred:\n\n") + e.Exception.Message,
                    "WindowsAC", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Registro.Error("Error fatal: " + e.ExceptionObject);
            };

            Registro.Info(L.T("WindowsAC iniciado. Administrador: ", "WindowsAC started. Administrator: ") +
                          (Sistema.EsAdministrador() ? L.T("sí", "yes") : "no") +
                          (Sistema.Simulacion ? L.T(" (modo simulación: no se modifica nada)", " (simulation mode: nothing is changed)") : ""));
            if (Sistema.MensajeTraslado != null) Registro.Info(Sistema.MensajeTraslado);
            Registro.Info(L.T("Copias y registro en: ", "Backups and log in: ") + Sistema.CarpetaDatos);

            // Al cambiar de idioma la ventana se cierra y se vuelve a crear en el mismo sitio,
            // sin reiniciar el proceso (así se conserva, por ejemplo, el punto de restauración ya creado).
            VentanaPrincipal v = new VentanaPrincipal(paginaInicial);
            while (true)
            {
                Application.Run(v);
                if (v.ReabrirEn == null) break;
                VentanaPrincipal nueva = new VentanaPrincipal(v.ReabrirEn);
                nueva.StartPosition = FormStartPosition.Manual;
                nueva.Bounds = v.LimitesAlCerrar;
                nueva.WindowState = v.EstadoAlCerrar;
                v.Dispose();
                v = nueva;
            }
        }
    }
}
