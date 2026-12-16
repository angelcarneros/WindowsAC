using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaReparar : Pagina
    {
        private readonly TextBox consola;
        private readonly ConsolaEnVivo bufer = new ConsolaEnVivo();
        private readonly Timer refresco = new Timer();
        private readonly Button btnCancelar;
        private readonly FlowLayoutPanel acciones;
        private bool enMarcha;

        public PaginaReparar()
        {
            Titulo = "Reparar Windows";
            Subtitulo = "DISM repara la imagen de Windows y SFC comprueba los archivos del sistema. La salida aparece en directo.";

            acciones = Tema.BarraBotones();
            acciones.Controls.Add(Tema.Boton("Reparar Windows (DISM + SFC)", true, delegate { Ejecutar(true, true); }));
            acciones.Controls.Add(Tema.Boton("Solo DISM", false, delegate { Ejecutar(true, false); }));
            acciones.Controls.Add(Tema.Boton("Solo SFC", false, delegate { Ejecutar(false, true); }));
            acciones.Controls.Add(Tema.Boton("Limpiar componentes antiguos (WinSxS)", false, delegate { Componentes(); }));
            acciones.Controls.Add(Tema.Boton("Vaciar la caché DNS", false, delegate { Dns(); }));

            FlowLayoutPanel abajo = Tema.BarraBotones();
            abajo.Dock = DockStyle.Bottom;
            abajo.Padding = new Padding(0, 8, 0, 0);
            btnCancelar = Tema.Boton("Cancelar", false, delegate
            {
                if (Confirmar("¿Cancelar la reparación en curso? Es seguro, pero tendrás que volver a empezar.")) Reparacion.Cancelar();
            });
            btnCancelar.Enabled = false;
            abajo.Controls.Add(btnCancelar);
            abajo.Controls.Add(Tema.Boton("Copiar salida", false, delegate { if (consola.TextLength > 0) Clipboard.SetText(consola.Text); }));

            consola = Tema.Consola();
            consola.Text = "Pulsa «Reparar Windows» para empezar. DISM necesita Internet y puede tardar entre 10 y 30 minutos; " +
                           "SFC, unos 10 minutos más.\r\nPuedes seguir usando el equipo mientras tanto.";

            refresco.Interval = 200;
            refresco.Tick += delegate
            {
                string t = bufer.TomarSiCambio();
                if (t == null) return;
                consola.Text = t;
                consola.SelectionStart = consola.TextLength;
                consola.ScrollToCaret();
            };

            Controls.Add(consola);
            Controls.Add(abajo);
            Controls.Add(acciones);
        }

        private void Empezar()
        {
            enMarcha = true;
            VentanaPrincipal.Bloquear();
            acciones.Enabled = false;
            btnCancelar.Enabled = true;
            Reparacion.Reiniciar();
            bufer.Limpiar();
            refresco.Start();
        }

        private void Terminar()
        {
            enMarcha = false;
            VentanaPrincipal.Desbloquear();
            acciones.Enabled = true;
            btnCancelar.Enabled = false;
            refresco.Stop();
            string t = bufer.TomarSiCambio();
            if (t != null)
            {
                consola.Text = t;
                consola.SelectionStart = consola.TextLength;
                consola.ScrollToCaret();
            }
            Estado("");
        }

        private async void Ejecutar(bool dism, bool sfc)
        {
            if (enMarcha) return;
            string que = dism && sfc ? "DISM y después SFC" : dism ? "DISM" : "SFC";
            if (!Confirmar("Se ejecutará " + que + ". Puede tardar bastante. ¿Empezar?")) return;
            Empezar();
            int cDism = 0, cSfc = 0;
            try
            {
                await Task.Run(delegate
                {
                    if (dism)
                    {
                        Estado("Ejecutando DISM /RestoreHealth…");
                        cDism = Reparacion.Dism(bufer);
                    }
                    if (sfc && !Reparacion.Cancelado)
                    {
                        bufer.AgregarLinea("");
                        Estado("Ejecutando SFC /scannow…");
                        cSfc = Reparacion.Sfc(bufer);
                    }
                });
            }
            catch (Exception ex)
            {
                bufer.AgregarLinea("ERROR: " + ex.Message);
                Registro.Error("Reparación: " + ex.Message);
            }
            Terminar();
            if (Reparacion.Cancelado) return;
            string resultado = "Reparación terminada.\n";
            if (dism) resultado += "\nDISM: " + (cDism == 0 ? "correcto." : "terminó con código " + cDism + " (revisa la salida).");
            if (sfc) resultado += "\nSFC: " + (cSfc == 0 ? "no encontró problemas o los reparó." : "terminó con código " + cSfc + " (revisa la salida; reiniciar y repetir suele ayudar).");
            Info(resultado);
        }

        private async void Componentes()
        {
            if (enMarcha) return;
            if (!Confirmar("Se eliminarán versiones antiguas de componentes de Windows que ya no se usan (DISM /StartComponentCleanup).\n\n" +
                           "No impide desinstalar actualizaciones recientes. Puede tardar varios minutos. ¿Empezar?")) return;
            Empezar();
            await Task.Run(delegate
            {
                Estado("Limpiando componentes de Windows…");
                Reparacion.Ejecutar(Sistema.RutaSistema("dism.exe"), "/Online /Cleanup-Image /StartComponentCleanup", Sistema.CodificacionOem(), bufer);
            });
            Terminar();
        }

        private async void Dns()
        {
            if (enMarcha) return;
            Empezar();
            await Task.Run(delegate
            {
                Reparacion.Ejecutar(Sistema.RutaSistema("ipconfig.exe"), "/flushdns", Sistema.CodificacionOem(), bufer);
            });
            Terminar();
        }
    }
}
