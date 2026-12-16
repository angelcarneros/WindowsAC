using System;
using System.Collections.Generic;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaInicio : Pagina
    {
        private readonly ListView lista;

        public PaginaInicio()
        {
            Titulo = L.T("Programas de inicio", "Startup apps");
            Subtitulo = L.T("Elige qué se abre al encender el equipo. Desactivar no borra nada: igual que en el Administrador de tareas.", "Choose what opens when your PC starts. Disabling deletes nothing, just like in Task Manager.");

            FlowLayoutPanel botones = Tema.BarraBotones();
            botones.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { Cargar(); }));
            botones.Controls.Add(Tema.Boton(L.T("Desactivar", "Disable"), true, delegate { Cambiar(false); }));
            botones.Controls.Add(Tema.Boton(L.T("Activar", "Enable"), false, delegate { Cambiar(true); }));

            lista = Tema.Lista(false, L.T("Programa", "Program"), L.T("Estado", "Status"), L.T("Origen", "Source"), L.T("Comando", "Command"));
            Controls.Add(Tema.Envolver(lista));
            Controls.Add(Tema.Nota(L.T("Selecciona uno o varios (Ctrl o Mayús) y pulsa Desactivar o Activar. Los cambios se notan en el próximo inicio de sesión.", "Select one or more (Ctrl or Shift) and click Disable or Enable. Changes take effect at your next sign-in.")));
            Controls.Add(botones);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Cargar();
        }

        private async void Cargar()
        {
            List<ElementoInicio> l = null;
            if (!await Trabajar(L.T("Leyendo los programas de inicio…", "Reading startup apps…"), delegate { l = Inicio.Listar(); })) return;
            lista.BeginUpdate();
            lista.Items.Clear();
            foreach (ElementoInicio e in l)
            {
                ListViewItem it = new ListViewItem(e.Nombre);
                it.SubItems.Add(e.Activado ? L.T("Activado", "Enabled") : L.T("Desactivado", "Disabled"));
                it.SubItems.Add(e.Origen);
                it.SubItems.Add(e.Comando);
                it.Tag = e;
                if (!e.Activado) it.ForeColor = Tema.TextoSuave;
                lista.Items.Add(it);
            }
            lista.EndUpdate();
            Tema.AjustarColumnas(lista);
        }

        private async void Cambiar(bool activar)
        {
            List<ElementoInicio> sel = Tema.Seleccionados<ElementoInicio>(lista).FindAll(e => e.Activado != activar);
            if (sel.Count == 0)
            {
                Info(activar ? L.T("Selecciona programas que estén desactivados.", "Select programs that are disabled.") : L.T("Selecciona programas que estén activados.", "Select programs that are enabled."));
                return;
            }
            if (!await AsegurarPuntoRestauracion()) return;
            List<string> errores = new List<string>();
            await Trabajar(activar ? L.T("Activando…", "Enabling…") : L.T("Desactivando…", "Disabling…"), delegate
            {
                foreach (ElementoInicio e in sel)
                {
                    Progreso(sel.IndexOf(e), sel.Count);
                    try { Inicio.CambiarEstado(e, activar); }
                    catch (Exception ex)
                    {
                        errores.Add(e.Nombre + ": " + ex.Message);
                        Registro.Error("Inicio: " + e.Nombre + ": " + ex.Message);
                    }
                }
            });
            if (errores.Count > 0) Error(string.Join("\n", errores));
            Cargar();
        }
    }
}
