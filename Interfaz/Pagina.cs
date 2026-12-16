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
            VentanaPrincipal.Bloquear();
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
                VentanaPrincipal.Desbloquear();
                Enabled = true;
                UseWaitCursor = false;
                Estado("");
                ocupada = false;
            }
        }

        /// <summary>Crea el punto de restauración con la página bloqueada, para que un segundo clic no repita la acción.</summary>
        protected async Task<bool> AsegurarPuntoRestauracion()
        {
            if (ocupada) return false;
            ocupada = true;
            Enabled = false;
            UseWaitCursor = true;
            VentanaPrincipal.Bloquear();
            try
            {
                return await PuntoRestauracion.AsegurarAsync(FindForm(), Estado);
            }
            finally
            {
                VentanaPrincipal.Desbloquear();
                Enabled = true;
                UseWaitCursor = false;
                ocupada = false;
            }
        }

        /// <summary>Avanza la barra de progreso de la ventana (hechos de total). Se puede llamar desde el trabajo en segundo plano.</summary>
        protected static void Progreso(int hechos, int total)
        {
            VentanaPrincipal.Progreso(hechos, total);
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
