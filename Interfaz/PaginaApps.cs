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
            Titulo = "Aplicaciones";
            Subtitulo = "Quita apps preinstaladas que no usas (se pueden volver a instalar) y desinstala programas de escritorio.";

            Pestanas tabs = new Pestanas();
            tabs.Dock = DockStyle.Fill;

            // --- apps de la Tienda ---
            Panel t1 = Tema.Pestana("Apps preinstaladas");
            FlowLayoutPanel b1 = Tema.BarraBotones();
            b1.Controls.Add(Tema.Boton("Actualizar", false, delegate { CargarTienda(); }));
            b1.Controls.Add(Tema.Boton("Quitar lo marcado", true, delegate { QuitarMarcadas(); }));
            chkTodas = Tema.Casilla("Mostrar también el resto de apps de la Tienda");
            chkTodas.CheckedChanged += delegate { CargarTienda(); };
            b1.Controls.Add(chkTodas);
            tienda = Tema.Lista(true, "App", "Paquete", "Nota");
            t1.Controls.Add(Tema.Envolver(tienda));
            t1.Controls.Add(Tema.Nota("Las apps se quitan solo para tu usuario. Para recuperarlas usa la pestaña «Apps quitadas»: " +
                                      "se vuelven a registrar desde Windows o, si no es posible, se abre su página en Microsoft Store."));
            t1.Controls.Add(b1);

            // --- quitadas ---
            Panel t2 = Tema.Pestana("Apps quitadas");
            FlowLayoutPanel b2 = Tema.BarraBotones();
            b2.Controls.Add(Tema.Boton("Actualizar", false, delegate { CargarQuitadas(); }));
            b2.Controls.Add(Tema.Boton("Volver a instalar lo marcado", true, delegate { Reinstalar(); }));
            quitadas = Tema.Lista(true, "App", "Paquete", "Cuándo");
            t2.Controls.Add(Tema.Envolver(quitadas));
            t2.Controls.Add(b2);

            // --- programas de escritorio ---
            Panel t3 = Tema.Pestana("Programas instalados");
            FlowLayoutPanel b3 = Tema.BarraBotones();
            b3.Controls.Add(Tema.Boton("Actualizar", false, delegate { CargarProgramas(); }));
            b3.Controls.Add(Tema.Boton("Desinstalar el seleccionado", true, delegate { Desinstalar(); }));
            filtro = Tema.Buscador("Buscar programas…", 230);
            filtro.TextoCambiado += delegate { MostrarProgramas(); };
            b3.Controls.Add(filtro);
            programas = Tema.Lista(false, "Programa", "Editor", "Versión", "Tamaño");
            programas.MultiSelect = false;
            t3.Controls.Add(Tema.Envolver(programas));
            t3.Controls.Add(Tema.Nota("Se abre el desinstalador del propio programa. Esto NO se puede deshacer desde WindowsAC: " +
                                      "para recuperarlo tendrías que volver a instalarlo (o usar el punto de restauración)."));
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
            if (!await Trabajar("Leyendo las apps instaladas…", delegate { l = Aplicaciones.ListarTienda(todas); })) return;
            tienda.BeginUpdate();
            tienda.Items.Clear();
            foreach (AppTienda a in l)
            {
                ListViewItem it = new ListViewItem(a.Nombre);
                it.SubItems.Add(a.Paquete);
                it.SubItems.Add(a.Sugerida ? (a.Nota.Length > 0 ? a.Nota : "Prescindible") : "");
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
                Info("Marca las apps que quieras quitar.");
                return;
            }
            if (!Confirmar("Se quitarán estas apps:\n\n" + string.Join("\n", sel.Select(a => "• " + a.Nombre).ToArray()) +
                           "\n\nPodrás volver a instalarlas desde «Apps quitadas». ¿Continuar?")) return;
            if (!await AsegurarPuntoRestauracion()) return;
            List<string> errores = new List<string>();
            await Trabajar("Quitando apps…", delegate
            {
                foreach (AppTienda a in sel)
                {
                    Progreso(sel.IndexOf(a), sel.Count);
                    Estado("Quitando " + a.Nombre + "…");
                    try { Aplicaciones.Quitar(a); }
                    catch (Exception ex) { errores.Add(a.Nombre + ": " + ex.Message); }
                }
            });
            if (errores.Count > 0) Error("Algunas apps no se pudieron quitar:\n\n" + string.Join("\n", errores));
            CargarTienda();
        }

        private async void CargarQuitadas()
        {
            List<AppTienda> l = null;
            if (!await Trabajar("Leyendo…", delegate { l = Aplicaciones.Quitadas(); })) return;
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
                Info("Marca las apps que quieras recuperar.");
                return;
            }
            List<string> enTienda = new List<string>();
            await Trabajar("Volviendo a instalar…", delegate
            {
                foreach (AppTienda a in sel)
                {
                    Progreso(sel.IndexOf(a), sel.Count);
                    Estado("Reinstalando " + a.Nombre + "…");
                    if (!Aplicaciones.Reinstalar(a)) enTienda.Add(a.Nombre);
                }
            });
            if (enTienda.Count > 0)
                Info("Estas apps hay que instalarlas desde Microsoft Store (se ha abierto su página):\n\n" + string.Join("\n", enTienda));
            else
                Info("Apps recuperadas.");
            CargarQuitadas();
        }

        private async void CargarProgramas()
        {
            List<ProgramaInstalado> l = null;
            if (!await Trabajar("Leyendo los programas instalados…", delegate { l = Aplicaciones.ListarProgramas(); })) return;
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
                Info("Selecciona un programa.");
                return;
            }
            if (!Confirmar("Se abrirá el desinstalador de «" + p.Nombre + "».\n\nEsto no se puede deshacer desde WindowsAC. ¿Continuar?")) return;
            try
            {
                Aplicaciones.Desinstalar(p);
                Info("Sigue los pasos del desinstalador. Cuando termine, pulsa «Actualizar».\n\n" +
                     "Después puedes pasar por «Restos de programas» y «Registro de Windows» para quitar lo que haya dejado.");
            }
            catch (Exception ex)
            {
                Error("No se pudo abrir el desinstalador: " + ex.Message);
            }
        }
    }
}
