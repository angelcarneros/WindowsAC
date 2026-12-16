using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaHistorial : Pagina
    {
        private readonly TextBox texto;

        public PaginaHistorial()
        {
            Titulo = L.T("Historial", "History");
            Subtitulo = L.T("Todo lo que WindowsAC ha hecho (o simulado), con fecha y hora. También se guarda en registro.log.", "Everything WindowsAC has done (or simulated), with date and time. It is also saved in registro.log.");

            FlowLayoutPanel botones = Tema.BarraBotones();
            botones.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { Cargar(); }));
            botones.Controls.Add(Tema.Boton(L.T("Abrir registro.log", "Open registro.log"), false, delegate { Abrir(Registro.Archivo); }));
            botones.Controls.Add(Tema.Boton(L.T("Abrir carpeta de copias", "Open backups folder"), false, delegate
            {
                Directory.CreateDirectory(Sistema.CarpetaCopias);
                Abrir(Sistema.CarpetaCopias);
            }));

            texto = Tema.Consola();
            Controls.Add(Tema.Envolver(texto));
            Controls.Add(botones);

            Registro.LineaNueva += AlEscribir;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Registro.LineaNueva -= AlEscribir;
            base.Dispose(disposing);
        }

        private void AlEscribir(string linea)
        {
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    texto.AppendText(linea + Environment.NewLine);
                }));
            }
            catch (InvalidOperationException)
            {
            }
        }

        protected override void AlMostrarPrimeraVez()
        {
            Cargar();
        }

        private void Cargar()
        {
            texto.Text = Registro.LeerTodo();
            texto.SelectionStart = texto.TextLength;
            texto.ScrollToCaret();
        }

        private static void Abrir(string ruta)
        {
            try { Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true }); }
            catch { }
        }
    }
}
