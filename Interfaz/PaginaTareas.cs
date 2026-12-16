using System;
using System.Collections.Generic;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaTareas : Pagina
    {
        private readonly ListView lista;
        private readonly CajaTexto filtro;
        private readonly CheckBox chkMicrosoft;
        private List<TareaProgramada> todas = new List<TareaProgramada>();

        public PaginaTareas()
        {
            Titulo = L.T("Tareas programadas", "Scheduled tasks");
            Subtitulo = L.T("Tareas que Windows y los programas ejecutan solas (actualizadores, telemetría…). Se pueden volver a activar cuando quieras.", "Tasks that Windows and programs run on their own (updaters, telemetry…). You can turn them back on whenever you like.");

            FlowLayoutPanel botones = Tema.BarraBotones();
            botones.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { Cargar(); }));
            botones.Controls.Add(Tema.Boton(L.T("Desactivar", "Disable"), true, delegate { Cambiar(false); }));
            botones.Controls.Add(Tema.Boton(L.T("Activar", "Enable"), false, delegate { Cambiar(true); }));
            filtro = Tema.Buscador(L.T("Buscar tareas…", "Search tasks…"), 220);
            filtro.TextoCambiado += delegate { Filtrar(); };
            botones.Controls.Add(filtro);
            chkMicrosoft = Tema.Casilla(L.T("Incluir tareas de Microsoft", "Include Microsoft tasks"));
            chkMicrosoft.CheckedChanged += delegate { Filtrar(); };
            botones.Controls.Add(chkMicrosoft);

            lista = Tema.Lista(false, L.T("Tarea", "Task"), L.T("Estado", "Status"), L.T("Carpeta", "Folder"), L.T("Autor", "Author"), L.T("Descripción", "Description"));
            Controls.Add(Tema.Envolver(lista));
            Controls.Add(Tema.Nota(L.T("Desactiva solo lo que reconozcas. Las tareas de Microsoft están ocultas por defecto porque muchas son necesarias " +
                                   "(las de telemetría se gestionan mejor desde «Privacidad»).",
                                   "Only disable what you recognize. Microsoft tasks are hidden by default because many are needed " +
                                   "(telemetry ones are better handled from \"Privacy\").")));
            Controls.Add(botones);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Cargar();
        }

        private async void Cargar()
        {
            List<TareaProgramada> l = null;
            if (!await Trabajar(L.T("Leyendo las tareas programadas…", "Reading scheduled tasks…"), delegate { l = Tareas.Listar(true); })) return;
            todas = l;
            Filtrar();
        }

        private void Filtrar()
        {
            string f = filtro.Text.Trim();
            lista.BeginUpdate();
            lista.Items.Clear();
            foreach (TareaProgramada t in todas)
            {
                if (!chkMicrosoft.Checked && t.EsDeMicrosoft) continue;
                if (f.Length > 0 && t.RutaCompleta.IndexOf(f, StringComparison.CurrentCultureIgnoreCase) < 0 &&
                    t.Autor.IndexOf(f, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                ListViewItem it = new ListViewItem(t.Nombre);
                it.SubItems.Add(t.EstadoTexto);
                it.SubItems.Add(t.Carpeta);
                it.SubItems.Add(t.Autor);
                it.SubItems.Add(t.Descripcion);
                it.Tag = t;
                if (t.Deshabilitada) it.ForeColor = Tema.TextoSuave;
                lista.Items.Add(it);
            }
            lista.EndUpdate();
            Tema.AjustarColumnas(lista);
        }

        private async void Cambiar(bool activar)
        {
            List<TareaProgramada> sel = Tema.Seleccionados<TareaProgramada>(lista).FindAll(t => t.Deshabilitada == activar);
            if (sel.Count == 0)
            {
                Info(activar ? L.T("Selecciona tareas que estén desactivadas.", "Select tasks that are disabled.") : L.T("Selecciona tareas que estén activadas.", "Select tasks that are enabled."));
                return;
            }
            if (!await AsegurarPuntoRestauracion()) return;
            List<string> errores = new List<string>();
            await Trabajar(activar ? L.T("Activando tareas…", "Enabling tasks…") : L.T("Desactivando tareas…", "Disabling tasks…"), delegate
            {
                foreach (TareaProgramada t in sel)
                {
                    Progreso(sel.IndexOf(t), sel.Count);
                    try { Tareas.CambiarEstado(t, activar); }
                    catch (Exception ex) { errores.Add(t.RutaCompleta + ": " + ex.Message); }
                }
            });
            if (errores.Count > 0) Error(L.T("Windows no permitió cambiar algunas tareas:\n\n", "Windows didn't allow changing some tasks:\n\n") + string.Join("\n", errores));
            Filtrar();
        }
    }
}
