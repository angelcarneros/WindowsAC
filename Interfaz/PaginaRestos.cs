using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using WindowsAC.Nucleo;

namespace WindowsAC.Interfaz
{
    public class PaginaRestos : Pagina
    {
        private readonly ListView sobrantes;
        private readonly ListView cuarentena;
        private readonly Label resumen;

        public PaginaRestos()
        {
            Titulo = L.T("Restos de programas", "Leftover folders");
            Subtitulo = L.T("Carpetas vacías o de programas ya desinstalados. No se borran: van a una cuarentena desde la que puedes devolverlas.", "Empty folders or folders of uninstalled programs. They are not deleted: they go to a quarantine you can restore them from.");

            Pestanas tabs = new Pestanas();
            tabs.Dock = DockStyle.Fill;

            // --- análisis ---
            Panel t1 = Tema.Pestana(L.T("Carpetas sobrantes", "Leftover folders"));
            FlowLayoutPanel b1 = Tema.BarraBotones();
            b1.Controls.Add(Tema.Boton(L.T("Analizar", "Scan"), false, delegate { Analizar(); }));
            b1.Controls.Add(Tema.Boton(L.T("Mover lo marcado a la cuarentena", "Move selected to quarantine"), true, delegate { MoverMarcadas(); }));
            resumen = Tema.EtiquetaEstado();
            b1.Controls.Add(resumen);
            sobrantes = Tema.Lista(true, L.T("Carpeta", "Folder"), L.T("Tamaño", "Size"), L.T("Último cambio", "Last modified"), L.T("Motivo", "Reason"));
            sobrantes.DoubleClick += delegate { AbrirEnExplorador(Tema.Seleccionados<CarpetaSobrante>(sobrantes).Select(c => c.Ruta).FirstOrDefault()); };
            t1.Controls.Add(Tema.Envolver(sobrantes));
            t1.Controls.Add(Tema.Nota(L.T("Las carpetas vacías vienen marcadas. Las demás son sospechosas, no seguras: revisa cada una " +
                                      "(doble clic para abrirla). Pueden ser partidas guardadas o datos de programas portátiles.", "Empty folders come selected. The others are suspicious, not safe: check each one (double-click to open it). They may be saved games or data from portable programs.")));
            t1.Controls.Add(b1);

            // --- cuarentena ---
            Panel t2 = Tema.Pestana(L.T("Cuarentena", "Quarantine"));
            FlowLayoutPanel b2 = Tema.BarraBotones();
            b2.Controls.Add(Tema.Boton(L.T("Actualizar", "Refresh"), false, delegate { CargarCuarentena(); }));
            b2.Controls.Add(Tema.Boton(L.T("Devolver a su sitio", "Restore to original place"), true, delegate { Devolver(); }));
            b2.Controls.Add(Tema.Boton(L.T("Borrar definitivamente", "Delete permanently"), false, delegate { BorrarDefinitivo(); }));
            cuarentena = Tema.Lista(true, L.T("Carpeta original", "Original folder"), L.T("Tamaño", "Size"), L.T("Movida el", "Moved on"));
            t2.Controls.Add(Tema.Envolver(cuarentena));
            t2.Controls.Add(Tema.Nota(L.T("Cuando lleves unos días sin echar nada en falta, puedes borrarlas definitivamente para recuperar el espacio.", "Once a few days have passed without missing anything, you can delete them permanently to reclaim the space.")));
            t2.Controls.Add(b2);

            tabs.Agregar(t1);
            tabs.Agregar(t2);
            tabs.Cambio += delegate { if (tabs.Seleccionada == 1) CargarCuarentena(); };
            Controls.Add(tabs);
        }

        protected override void AlMostrarPrimeraVez()
        {
            Analizar();
        }

        private static void AbrirEnExplorador(string ruta)
        {
            if (string.IsNullOrEmpty(ruta)) return;
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + ruta + "\"") { UseShellExecute = true }); }
            catch { }
        }

        private async void Analizar()
        {
            List<CarpetaSobrante> l = null;
            if (!await Trabajar(L.T("Buscando carpetas sobrantes (puede tardar un poco)…", "Looking for leftover folders (this may take a while)…"), delegate { l = Restos.Analizar(); })) return;
            sobrantes.BeginUpdate();
            sobrantes.Items.Clear();
            foreach (CarpetaSobrante c in l)
            {
                ListViewItem it = new ListViewItem(c.Ruta);
                it.SubItems.Add(c.Vacia ? "—" : Sistema.FormatearTamano(c.Tamano));
                it.SubItems.Add(L.Fecha(c.UltimoCambio));
                it.SubItems.Add(c.Motivo);
                it.Tag = c;
                it.Checked = c.Vacia;
                sobrantes.Items.Add(it);
            }
            sobrantes.EndUpdate();
            Tema.AjustarColumnas(sobrantes);
            resumen.Text = l.Count + L.T(" carpetas encontradas (", " folders found (") + l.Count(c => c.Vacia) + L.T(" vacías, ", " empty, ") +
                           Sistema.FormatearTamano(l.Sum(c => c.Tamano)) + L.T(" en total).", " in total).");
        }

        private async void MoverMarcadas()
        {
            List<CarpetaSobrante> sel = Tema.Marcados<CarpetaSobrante>(sobrantes);
            if (sel.Count == 0)
            {
                Info(L.T("Marca al menos una carpeta.", "Select at least one folder."));
                return;
            }
            if (!Confirmar(L.T("Se moverán ", "") + sel.Count + L.T(" carpetas a la cuarentena (", " folders will be moved to quarantine (") + Sistema.FormatearTamano(sel.Sum(c => c.Tamano)) +
                           L.T(").\nPodrás devolverlas desde la pestaña «Cuarentena». ¿Continuar?", ").\nYou can restore them from the \"Quarantine\" tab. Continue?"))) return;
            if (!await AsegurarPuntoRestauracion()) return;

            List<string> errores = new List<string>();
            await Trabajar(L.T("Moviendo a la cuarentena…", "Moving to quarantine…"), delegate
            {
                foreach (CarpetaSobrante c in sel)
                {
                    Progreso(sel.IndexOf(c), sel.Count);
                    try { Restos.MoverACuarentena(c); }
                    catch (Exception ex)
                    {
                        errores.Add(c.Ruta + ": " + ex.Message);
                        Registro.Error("Cuarentena: " + c.Ruta + ": " + ex.Message);
                    }
                }
            });
            if (errores.Count > 0) Error(L.T("Algunas carpetas no se pudieron mover (suelen estar en uso):\n\n", "Some folders could not be moved (they are usually in use):\n\n") + string.Join("\n", errores.Take(15)));
            Analizar();
        }

        private async void CargarCuarentena()
        {
            List<ElementoCuarentena> l = null;
            if (!await Trabajar(L.T("Leyendo la cuarentena…", "Reading quarantine…"), delegate { l = Restos.Cuarentena(); })) return;
            cuarentena.BeginUpdate();
            cuarentena.Items.Clear();
            foreach (ElementoCuarentena e in l)
            {
                ListViewItem it = new ListViewItem(e.RutaOriginal);
                it.SubItems.Add(Sistema.FormatearTamano(e.Tamano));
                it.SubItems.Add(L.FechaHora(e.Fecha));
                it.Tag = e;
                cuarentena.Items.Add(it);
            }
            cuarentena.EndUpdate();
            Tema.AjustarColumnas(cuarentena);
        }

        private async void Devolver()
        {
            List<ElementoCuarentena> sel = Tema.Marcados<ElementoCuarentena>(cuarentena);
            if (sel.Count == 0)
            {
                Info(L.T("Marca al menos una carpeta.", "Select at least one folder."));
                return;
            }
            List<string> errores = new List<string>();
            await Trabajar(L.T("Devolviendo carpetas…", "Restoring folders…"), delegate
            {
                foreach (ElementoCuarentena e in sel)
                {
                    Progreso(sel.IndexOf(e), sel.Count);
                    try { Restos.Restaurar(e); }
                    catch (Exception ex) { errores.Add(e.RutaOriginal + ": " + ex.Message); }
                }
            });
            if (errores.Count > 0) Error(string.Join("\n", errores));
            else Info(L.T("Carpetas devueltas a su sitio.", "Folders restored to their original place."));
            CargarCuarentena();
        }

        private async void BorrarDefinitivo()
        {
            List<ElementoCuarentena> sel = Tema.Marcados<ElementoCuarentena>(cuarentena);
            if (sel.Count == 0)
            {
                Info(L.T("Marca al menos una carpeta.", "Select at least one folder."));
                return;
            }
            if (!Confirmar(L.T("Se borrarán DEFINITIVAMENTE ", "") + sel.Count + L.T(" carpetas (", " folders will be PERMANENTLY deleted (") + Sistema.FormatearTamano(sel.Sum(e => e.Tamano)) +
                           L.T(").\nEsto no se puede deshacer. ¿Continuar?", ").\nThis can't be undone. Continue?"))) return;
            List<string> errores = new List<string>();
            await Trabajar(L.T("Borrando…", "Deleting…"), delegate
            {
                foreach (ElementoCuarentena e in sel)
                {
                    Progreso(sel.IndexOf(e), sel.Count);
                    try { Restos.BorrarDefinitivamente(e); }
                    catch (Exception ex) { errores.Add(e.RutaOriginal + ": " + ex.Message); }
                }
            });
            if (errores.Count > 0) Error(string.Join("\n", errores));
            CargarCuarentena();
        }
    }
}
