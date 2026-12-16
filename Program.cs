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

            string paginaInicial = null;
            foreach (string a in args)
            {
                string arg = a.TrimStart('-', '/');
                if (arg.Equals("simulacion", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("simulación", StringComparison.OrdinalIgnoreCase))
                {
                    Sistema.Simulacion = true;
                }
                else if (arg.StartsWith("pagina=", StringComparison.OrdinalIgnoreCase))
                {
                    paginaInicial = arg.Substring("pagina=".Length);
                }
            }

            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                Registro.Error("Error no controlado: " + e.Exception);
                MessageBox.Show("Se produjo un error inesperado:\n\n" + e.Exception.Message,
                    "WindowsAC", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Registro.Error("Error fatal: " + e.ExceptionObject);
            };

            Registro.Info("WindowsAC iniciado. Administrador: " + (Sistema.EsAdministrador() ? "sí" : "no") +
                          (Sistema.Simulacion ? " (modo simulación: no se modifica nada)" : ""));
            if (Sistema.MensajeTraslado != null) Registro.Info(Sistema.MensajeTraslado);
            Registro.Info("Copias y registro en: " + Sistema.CarpetaDatos);

            Application.Run(new VentanaPrincipal(paginaInicial));
        }
    }
}
