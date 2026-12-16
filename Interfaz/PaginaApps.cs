using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaApps : Pagina
    {
        private readonly ListView tienda;
        private readonly ListView quitadas;
        private readonly ListView programas;
        private readonly CheckBox chkTodas;
        private readonly CajaTexto filtro;
        private List<ProgramaInstalado> todosProgramas = new List<ProgramaInstalado>();

        public PaginaApps()
        {
            Titulo = L.T("Aplicaciones", "Apps");
            Subtitulo = L.T("Quita apps preinstaladas que no usas (se pueden volver a instalar) y desinstala programas de escritorio.", "Remove preinstalled apps you don't use (they can be reinstalled) and uninstall desktop programs.");

            Pestanas tabs = new Pestanas();
            tabs.Dock = DockStyle.Fill;

            // --- apps de la Tienda ---
            Panel t1 = Tema.Pestana(L.T("Apps preinstaladas", "Preinstalled apps"));
            FlowLayoutPanel b1 = Tema.BarraBotones();
            b1.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { CargarTienda(); }));
            b1.Controls.Add(Tema.Boton(L.T("Quitar lo marcado", "Remove selected"), true, delegate { QuitarMarcadas(); }));
            chkTodas = Tema.Casilla(L.T("Mostrar también el resto de apps de la Tienda", "Also show the other Store apps"));
            chkTodas.CheckedChanged += delegate { CargarTienda(); };
            b1.Controls.Add(chkTodas);
            tienda = Tema.Lista(true, "App", L.T("Paquete", "Package"), L.T("Nota", "Note"));
            t1.Controls.Add(Tema.Envolver(tienda));
            t1.Controls.Add(Tema.Nota(L.T("Las apps se quitan solo para tu usuario. Para recuperarlas usa la pestaña «Apps quitadas»: " +
                                      "se vuelven a registrar desde Windows o, si no es posible, se abre su página en Microsoft Store.", "Apps are removed only for your user. To get them back use the \"Removed apps\" tab: they are re-registered from Windows or, if that's not possible, their Microsoft Store page opens.")));
            t1.Controls.Add(b1);

            // --- quitadas ---
            Panel t2 = Tema.Pestana(L.T("Apps quitadas", "Removed apps"));
            FlowLayoutPanel b2 = Tema.BarraBotones();
            b2.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { CargarQuitadas(); }));
            b2.Controls.Add(Tema.Boton(L.T("Volver a instalar lo marcado", "Reinstall selected"), true, delegate { Reinstalar(); }));
            quitadas = Tema.Lista(true, "App", L.T("Paquete", "Package"), L.T("Cuándo", "When"));
            t2.Controls.Add(Tema.Envolver(quitadas));
            t2.Controls.Add(b2);

            // --- programas de escritorio ---
            Panel t3 = Tema.Pestana(L.T("Programas instalados", "Installed programs"));
            FlowLayoutPanel b3 = Tema.BarraBotones();
            b3.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { CargarProgramas(); }));
            b3.Controls.Add(Tema.Boton(L.T("Desinstalar el seleccionado", "Uninstall selected"), true, delegate { Desinstalar(); }));
            filtro = Tema.Buscador(L.T("Buscar programas…", "Search programs…"), 230);
            filtro.TextoCambiado += delegate { MostrarProgramas(); };
            b3.Controls.Add(filtro);
            programas = Tema.Lista(false, L.T("Programa", "Program"), L.T("Editor", "Publisher"), L.T("Versión", "Version"), L.T("Tamaño", "Size"));
            programas.MultiSelect = false;
            t3.Controls.Add(Tema.Envolver(programas));
            t3.Controls.Add(Tema.Nota(L.T("Se abre el desinstalador del propio programa. Esto NO se puede deshacer desde WindowsAC: " +
                                      "para recuperarlo tendrías que volver a instalarlo (o usar el punto de restauración).", "The program's own uninstaller opens. This can NOT be undone from WindowsAC: to get it back you would have to reinstall it (or use the restore point).")));
            t3.Controls.Add(b3);

            tabs.Agregar(t1);
            tabs.Agregar(t2);
            tabs.Agregar(t3);
            tabs.Cambio += delegate
            {
                if (tabs.Seleccionada == 1) CargarQuitadas();
                else if (tabs.Seleccionada == 2 && todosProgramas.Count == 0) CargarProgramas();
            };
            Controls.Add(tabs);
        }

        protected override void AlMostrarPrimeraVez()
        {
            CargarTienda();
        }

        private async void CargarTienda()
        {
            bool todas = chkTodas.Checked;
            List<AppTienda> l = null;
            if (!await Trabajar(L.T("Leyendo las apps instaladas…", "Reading installed apps…"), delegate { l = Aplicaciones.ListarTienda(todas); })) return;
            tienda.BeginUpdate();
            tienda.Items.Clear();
            foreach (AppTienda a in l)
            {
                ListViewItem it = new ListViewItem(a.Nombre);
                it.SubItems.Add(a.Paquete);
                it.SubItems.Add(a.Sugerida ? (a.Nota.Length > 0 ? a.Nota : L.T("Prescindible", "Not needed")) : "");
                it.Tag = a;
                if (!a.Sugerida) it.ForeColor = Tema.TextoSuave;
                tienda.Items.Add(it);
            }
            tienda.EndUpdate();
            Tema.AjustarColumnas(tienda);
        }

        private async void QuitarMarcadas()
        {
            List<AppTienda> sel = Tema.Marcados<AppTienda>(tienda);
            if (sel.Count == 0)
            {
                Info(L.T("Marca las apps que quieras quitar.", "Select the apps you want to remove."));
                return;
            }
            if (!Confirmar(L.T("Se quitarán estas apps:\n\n", "These apps will be removed:\n\n") + string.Join("\n", sel.Select(a => "• " + a.Nombre).ToArray()) +
                           L.T("\n\nPodrás volver a instalarlas desde «Apps quitadas». ¿Continuar?", "\n\nYou can reinstall them from \"Removed apps\". Continue?"))) return;
            if (!await AsegurarPuntoRestauracion()) return;
            List<string> errores = new List<string>();
            await Trabajar(L.T("Quitando apps…", "Removing apps…"), delegate
            {
                foreach (AppTienda a in sel)
                {
                    Progreso(sel.IndexOf(a), sel.Count);
                    Estado(L.T("Quitando ", "Removing ") + a.Nombre + "…");
                    try { Aplicaciones.Quitar(a); }
                    catch (Exception ex) { errores.Add(a.Nombre + ": " + ex.Message); }
                }
            });
            if (errores.Count > 0) Error(L.T("Algunas apps no se pudieron quitar:\n\n", "Some apps could not be removed:\n\n") + string.Join("\n", errores));
            CargarTienda();
        }

        private async void CargarQuitadas()
        {
            List<AppTienda> l = null;
            if (!await Trabajar(L.T("Leyendo…", "Reading…"), delegate { l = Aplicaciones.Quitadas(); })) return;
            quitadas.BeginUpdate();
            quitadas.Items.Clear();
            foreach (AppTienda a in l)
            {
                ListViewItem it = new ListViewItem(a.Nombre);
                it.SubItems.Add(a.Paquete);
                it.SubItems.Add(a.Nota);
                it.Tag = a;
                quitadas.Items.Add(it);
            }
            quitadas.EndUpdate();
            Tema.AjustarColumnas(quitadas);
        }

        private async void Reinstalar()
        {
            List<AppTienda> sel = Tema.Marcados<AppTienda>(quitadas);
            if (sel.Count == 0)
            {
                Info(L.T("Marca las apps que quieras recuperar.", "Select the apps you want to get back."));
                return;
            }
            List<string> enTienda = new List<string>();
            await Trabajar(L.T("Volviendo a instalar…", "Reinstalling…"), delegate
            {
                foreach (AppTienda a in sel)
                {
                    Progreso(sel.IndexOf(a), sel.Count);
                    Estado(L.T("Reinstalando ", "Reinstalling ") + a.Nombre + "…");
                    if (!Aplicaciones.Reinstalar(a)) enTienda.Add(a.Nombre);
                }
            });
            if (enTienda.Count > 0)
                Info(L.T("Estas apps hay que instalarlas desde Microsoft Store (se ha abierto su página):\n\n", "These apps must be installed from Microsoft Store (their page has been opened):\n\n") + string.Join("\n", enTienda));
            else
                Info(L.T("Apps recuperadas.", "Apps restored."));
            CargarQuitadas();
        }

        private async void CargarProgramas()
        {
            List<ProgramaInstalado> l = null;
            if (!await Trabajar(L.T("Leyendo los programas instalados…", "Reading installed programs…"), delegate { l = Aplicaciones.ListarProgramas(); })) return;
            todosProgramas = l;
            MostrarProgramas();
        }

        private void MostrarProgramas()
        {
            string f = filtro.Text.Trim();
            programas.BeginUpdate();
            programas.Items.Clear();
            foreach (ProgramaInstalado p in todosProgramas)
            {
                if (f.Length > 0 && p.Nombre.IndexOf(f, StringComparison.CurrentCultureIgnoreCase) < 0 &&
                    p.Editor.IndexOf(f, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                ListViewItem it = new ListViewItem(p.Nombre);
                it.SubItems.Add(p.Editor);
                it.SubItems.Add(p.Version);
                it.SubItems.Add(p.TamanoKb > 0 ? Sistema.FormatearTamano(p.TamanoKb * 1024L) : "");
                it.Tag = p;
                programas.Items.Add(it);
            }
            programas.EndUpdate();
            Tema.AjustarColumnas(programas);
        }

        private void Desinstalar()
        {
            ProgramaInstalado p = Tema.Seleccionados<ProgramaInstalado>(programas).FirstOrDefault();
            if (p == null)
            {
                Info(L.T("Selecciona un programa.", "Select a program."));
                return;
            }
            if (!Confirmar(L.T("Se abrirá el desinstalador de «" + p.Nombre + "».\n\nEsto no se puede deshacer desde WindowsAC. ¿Continuar?", "The uninstaller for \"" + p.Nombre + "\" will open.\n\nThis can't be undone from WindowsAC. Continue?"))) return;
            try
            {
                Aplicaciones.Desinstalar(p);
                Info(L.T("Sigue los pasos del desinstalador. Cuando termine, pulsa «Actualizar».\n\n" +
                     "Después puedes pasar por «Restos de programas» y «Registro de Windows» para quitar lo que haya dejado.",
                     "Follow the uninstaller's steps. When it finishes, click \"Refresh\".\n\n" +
                     "Then you can visit \"Leftover folders\" and \"Windows Registry\" to remove anything it left behind."));
            }
            catch (Exception ex)
            {
                Error(L.T("No se pudo abrir el desinstalador: ", "Couldn't open the uninstaller: ") + ex.Message);
            }
        }
    }
}
