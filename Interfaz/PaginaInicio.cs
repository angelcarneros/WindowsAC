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
            Titulo = "Programas de inicio";
            Subtitulo = "Elige qué se abre al encender el equipo. Desactivar no borra nada: igual que en el Administrador de tareas.";

            FlowLayoutPanel botones = Tema.BarraBotones();
            botones.Controls.Add(Tema.Boton("Actualizar", false, delegate { Cargar(); }));
            botones.Controls.Add(Tema.Boton("Desactivar", true, delegate { Cambiar(false); }));
            botones.Controls.Add(Tema.Boton("Activar", false, delegate { Cambiar(true); }));

            lista = Tema.Lista(false, "Programa", "Estado", "Origen", "Comando");
            Controls.Add(Tema.Envolver(lista));
            Controls.Add(Tema.Nota("Selecciona uno o varios (Ctrl o Mayús) y pulsa Desactivar o Activar. Los cambios se notan en el próximo inicio de sesión."));
            Controls.Add(botones);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Cargar();
        }

        private async void Cargar()
        {
            List<ElementoInicio> l = null;
            if (!await Trabajar("Leyendo los programas de inicio…", delegate { l = Inicio.Listar(); })) return;
            lista.BeginUpdate();
            lista.Items.Clear();
            foreach (ElementoInicio e in l)
            {
                ListViewItem it = new ListViewItem(e.Nombre);
                it.SubItems.Add(e.Activado ? "Activado" : "Desactivado");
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
                Info("Selecciona programas que estén " + (activar ? "desactivados." : "activados."));
                return;
            }
            if (!await AsegurarPuntoRestauracion()) return;
            List<string> errores = new List<string>();
            await Trabajar(activar ? "Activando…" : "Desactivando…", delegate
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
