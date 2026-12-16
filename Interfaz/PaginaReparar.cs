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
            Titulo = L.T("Reparar Windows", "Repair Windows");
            Subtitulo = L.T("DISM repara la imagen de Windows y SFC comprueba los archivos del sistema. La salida aparece en directo.", "DISM repairs the Windows image and SFC checks system files. Output appears live.");

            acciones = Tema.BarraBotones();
            acciones.Controls.Add(Tema.Boton(L.T("Reparar Windows (DISM + SFC)", "Repair Windows (DISM + SFC)"), true, delegate { Ejecutar(true, true); }));
            acciones.Controls.Add(Tema.Boton(L.T("Solo DISM", "DISM only"), false, delegate { Ejecutar(true, false); }));
            acciones.Controls.Add(Tema.Boton(L.T("Solo SFC", "SFC only"), false, delegate { Ejecutar(false, true); }));
            acciones.Controls.Add(Tema.Boton(L.T("Limpiar componentes antiguos (WinSxS)", "Clean up old components (WinSxS)"), false, delegate { Componentes(); }));
            acciones.Controls.Add(Tema.Boton(L.T("Vaciar la caché DNS", "Flush DNS cache"), false, delegate { Dns(); }));

            FlowLayoutPanel abajo = Tema.BarraBotones();
            abajo.Dock = DockStyle.Bottom;
            abajo.Padding = new Padding(0, 8, 0, 0);
            btnCancelar = Tema.Boton(L.T("Cancelar", "Cancel"), false, delegate
            {
                if (Confirmar(L.T("¿Cancelar la reparación en curso? Es seguro, pero tendrás que volver a empezar.", "Cancel the repair in progress? It's safe, but you'll have to start again."))) Reparacion.Cancelar();
            });
            btnCancelar.Enabled = false;
            abajo.Controls.Add(btnCancelar);
            abajo.Controls.Add(Tema.Boton(L.T("Copiar salida", "Copy output"), false, delegate { if (consola.TextLength > 0) Clipboard.SetText(consola.Text); }));

            consola = Tema.Consola();
            consola.Text = L.T("Pulsa «Reparar Windows» para empezar. DISM necesita Internet y puede tardar entre 10 y 30 minutos; " +
                           "SFC, unos 10 minutos más.\r\nPuedes seguir usando el equipo mientras tanto.", "Click \"Repair Windows\" to start. DISM needs Internet and may take 10 to 30 minutes; SFC, about 10 more minutes.\r\nYou can keep using your PC meanwhile.");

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
            string que = dism && sfc ? L.T("DISM y después SFC", "DISM and then SFC") : dism ? "DISM" : "SFC";
            if (!Confirmar(L.T("Se ejecutará " + que + ". Puede tardar bastante. ¿Empezar?", que + " will run. It may take quite a while. Start?"))) return;
            Empezar();
            int cDism = 0, cSfc = 0;
            try
            {
                await Task.Run(delegate
                {
                    if (dism)
                    {
                        Estado(L.T("Ejecutando DISM /RestoreHealth…", "Running DISM /RestoreHealth…"));
                        cDism = Reparacion.Dism(bufer);
                    }
                    if (sfc && !Reparacion.Cancelado)
                    {
                        bufer.AgregarLinea("");
                        Estado(L.T("Ejecutando SFC /scannow…", "Running SFC /scannow…"));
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
            string resultado = L.T("Reparación terminada.\n", "Repair finished.\n");
            if (dism) resultado += "\nDISM: " + (cDism == 0 ? L.T("correcto.", "OK.") : L.T("terminó con código ", "ended with code ") + cDism + L.T(" (revisa la salida).", " (check the output)."));
            if (sfc) resultado += "\nSFC: " + (cSfc == 0 ? L.T("no encontró problemas o los reparó.", "found no problems or repaired them.") : L.T("terminó con código ", "ended with code ") + cSfc + L.T(" (revisa la salida; reiniciar y repetir suele ayudar).", " (check the output; restarting and running it again usually helps)."));
            Info(resultado);
        }

        private async void Componentes()
        {
            if (enMarcha) return;
            if (!Confirmar(L.T("Se eliminarán versiones antiguas de componentes de Windows que ya no se usan (DISM /StartComponentCleanup).\n\nNo impide desinstalar actualizaciones recientes. Puede tardar varios minutos. ¿Empezar?", "Old versions of Windows components that are no longer used will be removed (DISM /StartComponentCleanup).\n\nIt doesn't prevent uninstalling recent updates. It may take several minutes. Start?"))) return;
            Empezar();
            await Task.Run(delegate
            {
                Estado(L.T("Limpiando componentes de Windows…", "Cleaning up Windows components…"));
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
