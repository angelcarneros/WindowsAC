using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    /// <summary>Base de cada sección de la ventana.</summary>
    public class Pagina : UserControl
    {
        public string Titulo = "";
        public string Subtitulo = "";
        private bool mostrada;
        private bool ocupada;

        public Pagina()
        {
            Dock = DockStyle.Fill;
            BackColor = Tema.Fondo;
            ForeColor = Tema.Texto;
            Font = Tema.Normal;
        }

        public void Mostrar()
        {
            if (mostrada) return;
            mostrada = true;
            AlMostrarPrimeraVez();
        }

        protected virtual void AlMostrarPrimeraVez() { }

        protected void Estado(string texto)
        {
            VentanaPrincipal.Estado(texto);
        }

        protected bool Ocupada
        {
            get { return ocupada; }
        }

        /// <summary>Ejecuta trabajo en segundo plano con la página bloqueada y el estado visible.</summary>
        protected async Task<bool> Trabajar(string mensaje, Action trabajo)
        {
            if (ocupada) return false;
            ocupada = true;
            Enabled = false;
            UseWaitCursor = true;
            Estado(mensaje);
            try
            {
                await Task.Run(trabajo);
                return true;
            }
            catch (Exception ex)
            {
                Registro.Error(mensaje + " " + ex.Message);
                Error(ex.Message);
                return false;
            }
            finally
            {
                Enabled = true;
                UseWaitCursor = false;
                Estado("");
                ocupada = false;
            }
        }

        protected Task<bool> AsegurarPuntoRestauracion()
        {
            return PuntoRestauracion.AsegurarAsync(FindForm(), Estado);
        }

        protected bool Confirmar(string mensaje)
        {
            return MessageBox.Show(FindForm(), mensaje, "WindowsAC", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        protected void Info(string mensaje)
        {
            MessageBox.Show(FindForm(), mensaje, "WindowsAC", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected void Error(string mensaje)
        {
            MessageBox.Show(FindForm(), mensaje, "WindowsAC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
